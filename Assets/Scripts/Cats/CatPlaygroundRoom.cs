using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatCafe.UI;

public enum PlaygroundStationType
{
    ScratchingPost,   // Trụ cào móng: +35 Stamina, +20 Happiness, +25 Star EXP
    SpaBathtub,       // Bồn tắm Spa: +60 Stamina, +35 Happiness, +45 Star EXP
    InteractiveToy    // Đồ chơi tương tác: +25 Stamina, +30 Happiness, +30 Star EXP
}

/// <summary>
/// Phòng Chơi & Spa Mèo (CatPlaygroundRoom):
/// Gồm Trụ cào móng, Bồn tắm Spa, Đồ chơi tương tác giúp mèo & nhân viên mèo hồi Thể Lực (Stamina),
/// tăng độ vui vẻ và thăng cấp Sao (Star Level 1..5).
/// </summary>
public class CatPlaygroundRoom : MonoBehaviour
{
    public static CatPlaygroundRoom Instance { get; private set; }

    [Header("3D Station Transforms (Optional - Auto Resolved)")]
    public Transform scratchingPostPoint;
    public Transform spaBathtubPoint;
    public Transform toyCornerPoint;

    [Header("Cooldown Settings")]
    public float stationCooldownSeconds = 5f;
    private readonly Dictionary<PlaygroundStationType, float> nextAvailableTimes = new Dictionary<PlaygroundStationType, float>();

    // Self-built UI
    private GameObject windowRoot;
    private Transform cardsContainer;
    private TextMeshProUGUI statusText;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ResolveSceneStations();
    }

    public void ResolveSceneStations()
    {
        if (scratchingPostPoint == null) scratchingPostPoint = FindTransformByName("Station_ScratchPost");
        if (spaBathtubPoint == null) spaBathtubPoint = FindTransformByName("Station_SpaTub");
        if (toyCornerPoint == null) toyCornerPoint = FindTransformByName("Station_Toy");
    }

    private static Transform FindTransformByName(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go.transform : null;
    }

    public Vector3 GetPlaygroundStationPosition(PlaygroundStationType type)
    {
        ResolveSceneStations();
        switch (type)
        {
            case PlaygroundStationType.ScratchingPost:
                if (scratchingPostPoint != null) return scratchingPostPoint.position;
                return new Vector3(13f, 0f, 12.5f);
            case PlaygroundStationType.SpaBathtub:
                if (spaBathtubPoint != null) return spaBathtubPoint.position;
                return new Vector3(16f, 0f, 12.5f);
            case PlaygroundStationType.InteractiveToy:
                if (toyCornerPoint != null) return toyCornerPoint.position;
                return new Vector3(19f, 0f, 12.5f);
            default:
                return new Vector3(16f, 0f, 12.5f);
        }
    }

    public bool IsStationReady(PlaygroundStationType type)
    {
        return !nextAvailableTimes.TryGetValue(type, out float readyAt) || Time.time >= readyAt;
    }

    public bool UseStation(PlaygroundStationType stationType, CatAI cat = null, CatStaffAI staff = null, bool showFeedback = true)
    {
        if (!IsStationReady(stationType))
        {
            if (showFeedback)
            {
                float remain = Mathf.Max(0f, nextAvailableTimes[stationType] - Time.time);
                ToastManager.Instance?.ShowToast($"Khu {GetStationLabel(stationType)} đang hồi phục ({remain:0.0}s)!", "🛁");
            }
            return false;
        }

        nextAvailableTimes[stationType] = Time.time + stationCooldownSeconds;

        GetStationRewards(stationType, out float staminaGain, out float happinessGain, out float starExpGain);
        int affectedCount = 0;

        if (cat != null)
        {
            cat.RestoreStamina(staminaGain);
            cat.happiness = Mathf.Min(100f, cat.happiness + happinessGain);
            cat.AddStarExp(starExpGain);
            affectedCount++;
        }

        if (staff != null)
        {
            staff.RestoreStamina(staminaGain);
            staff.isRestingAtSpa = false;
            if (stationType == PlaygroundStationType.SpaBathtub)
            {
                staff.UpgradeStar();
            }
            affectedCount++;
        }

        // Nếu không truyền đích danh -> chăm sóc mèo / nhân viên mệt nhất hoặc toàn bộ
        if (affectedCount == 0)
        {
            if (CatManager.Instance != null)
            {
                foreach (var c in CatManager.Instance.GetAllCats())
                {
                    if (c == null) continue;
                    c.RestoreStamina(staminaGain);
                    c.happiness = Mathf.Min(100f, c.happiness + happinessGain);
                    c.AddStarExp(starExpGain);
                    affectedCount++;
                }
            }
            if (StaffManager.Instance != null)
            {
                foreach (var st in StaffManager.Instance.GetActiveStaffInstances())
                {
                    if (st == null) continue;
                    st.RestoreStamina(staminaGain);
                    st.isRestingAtSpa = false;
                    affectedCount++;
                }
            }
        }

        Vector3 vfxPos = GetPlaygroundStationPosition(stationType) + Vector3.up * 0.8f;
        if (stationType == PlaygroundStationType.SpaBathtub)
        {
            CatVFXManager.Instance?.SpawnCoffeeSteam(vfxPos);
            CatVFXManager.Instance?.SpawnStarSparkleBurst(vfxPos);
            CatVFXManager.Instance?.SpawnHeartBurst(vfxPos);
        }
        else
        {
            CatVFXManager.Instance?.SpawnStarSparkleBurst(vfxPos);
            CatVFXManager.Instance?.SpawnHeartBurst(vfxPos);
        }

        SoundManager.Instance?.PlayCatMeow();

        if (showFeedback)
        {
            ToastManager.Instance?.ShowToast(
                $"{GetStationLabel(stationType)}: +{staminaGain:0} Thể Lực, +{happinessGain:0}% Vui, +{starExpGain:0} Star EXP!",
                "🛁",
                new Color(0.28f, 0.72f, 0.85f, 0.96f));
        }

        SaveManager.Instance?.SaveGame();
        return true;
    }

    public static void GetStationRewards(PlaygroundStationType stationType, out float staminaGain, out float happinessGain, out float starExpGain)
    {
        switch (stationType)
        {
            case PlaygroundStationType.ScratchingPost:
                staminaGain = 35f;
                happinessGain = 20f;
                starExpGain = 25f;
                break;
            case PlaygroundStationType.SpaBathtub:
                staminaGain = 60f;
                happinessGain = 35f;
                starExpGain = 45f;
                break;
            case PlaygroundStationType.InteractiveToy:
                staminaGain = 25f;
                happinessGain = 30f;
                starExpGain = 30f;
                break;
            default:
                staminaGain = 25f;
                happinessGain = 20f;
                starExpGain = 20f;
                break;
        }
    }

    public static string GetStationLabel(PlaygroundStationType type)
    {
        switch (type)
        {
            case PlaygroundStationType.ScratchingPost: return "Trụ Cào Móng";
            case PlaygroundStationType.SpaBathtub: return "Bồn Tắm Spa";
            case PlaygroundStationType.InteractiveToy: return "Đồ Chơi Tương Tác";
            default: return "Playground";
        }
    }

    // ============================================================
    // SELF-CONSTRUCTING SPA / PLAYGROUND UI
    // ============================================================

    public void OpenSpaUI()
    {
        BuildUIIfNeeded();
        if (windowRoot != null)
        {
            UIAnimationHelper.ShowModal(this, windowRoot, null, 0.22f, 0.90f);
            RefreshUI();
        }
    }

    public void CloseSpaUI()
    {
        if (windowRoot != null)
        {
            UIAnimationHelper.HideModal(this, windowRoot, null, 0.16f, 0.92f);
        }
    }

    private void BuildUIIfNeeded()
    {
        if (windowRoot != null) return;

        Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
        var refs = UIModalBuilder.CreateScrollModal(
            canvas.transform,
            "CatPlaygroundSpa_WindowRoot",
            "🛁 PHÒNG CHƠI & SPA MÈO (THỂ LỰC & CẤP SAO) ⭐",
            new Vector2(760f, 540f),
            out _,
            withScrollContent: false);

        windowRoot = refs.root;
        refs.closeButton.onClick.AddListener(CloseSpaUI);

        Transform dialog = refs.dialog.transform;

        // Action Bar (3 interactive stations)
        GameObject stationBar = new GameObject("StationActions");
        stationBar.transform.SetParent(dialog, false);
        RectTransform sbRt = stationBar.AddComponent<RectTransform>();
        sbRt.anchorMin = new Vector2(0f, 1f);
        sbRt.anchorMax = new Vector2(1f, 1f);
        sbRt.pivot = new Vector2(0.5f, 1f);
        sbRt.anchoredPosition = new Vector2(0f, -66f);
        sbRt.sizeDelta = new Vector2(-44f, 52f);

        HorizontalLayoutGroup hlg = stationBar.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        Button b1 = UIModalBuilder.CreateButton(stationBar.transform, "ScratchBtn", "🪵 Trụ Cào Móng (+35⚡)", new Color(0.76f, 0.48f, 0.24f), new Vector2(200f, 46f), 14f);
        b1.onClick.AddListener(() => { UseStation(PlaygroundStationType.ScratchingPost); RefreshUI(); });

        Button b2 = UIModalBuilder.CreateButton(stationBar.transform, "SpaBtn", "🛁 Bồn Tắm Spa (+60⚡ +⭐)", new Color(0.20f, 0.65f, 0.85f), new Vector2(210f, 46f), 14f);
        b2.onClick.AddListener(() => { UseStation(PlaygroundStationType.SpaBathtub); RefreshUI(); });

        Button b3 = UIModalBuilder.CreateButton(stationBar.transform, "ToyBtn", "🧶 Đồ Chơi Mèo (+30% Vui)", new Color(0.88f, 0.40f, 0.65f), new Vector2(200f, 46f), 14f);
        b3.onClick.AddListener(() => { UseStation(PlaygroundStationType.InteractiveToy); RefreshUI(); });

        statusText = UIModalBuilder.CreateText(dialog, "SpaStatusTxt", "", 13f, new Color(0.85f, 0.92f, 1f), FontStyles.Normal, TextAlignmentOptions.Center);
        RectTransform stRt = statusText.GetComponent<RectTransform>();
        stRt.anchorMin = new Vector2(0f, 1f);
        stRt.anchorMax = new Vector2(1f, 1f);
        stRt.pivot = new Vector2(0.5f, 1f);
        stRt.anchoredPosition = new Vector2(0f, -124f);
        stRt.sizeDelta = new Vector2(-44f, 26f);

        // Scrollable list of Cats & Staff Cats
        GameObject scrollObj = new GameObject("CatsSpaScroll");
        scrollObj.transform.SetParent(dialog, false);
        RectTransform scRt = scrollObj.AddComponent<RectTransform>();
        scRt.anchorMin = Vector2.zero;
        scRt.anchorMax = Vector2.one;
        scRt.offsetMin = new Vector2(22f, 18f);
        scRt.offsetMax = new Vector2(-22f, -156f);

        ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.scrollSensitivity = 28f;

        GameObject viewObj = new GameObject("Viewport");
        viewObj.transform.SetParent(scrollObj.transform, false);
        RectTransform vRt = viewObj.AddComponent<RectTransform>();
        vRt.anchorMin = Vector2.zero;
        vRt.anchorMax = Vector2.one;
        vRt.sizeDelta = Vector2.zero;
        viewObj.AddComponent<RectMask2D>();
        viewObj.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);

        GameObject contObj = new GameObject("Content");
        contObj.transform.SetParent(viewObj.transform, false);
        RectTransform cRt = contObj.AddComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.sizeDelta = new Vector2(0f, 260f);

        VerticalLayoutGroup vlg = contObj.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.spacing = 8f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        contObj.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.viewport = vRt;
        sr.content = cRt;
        cardsContainer = contObj.transform;

        windowRoot.SetActive(false);
    }

    private void RefreshUI()
    {
        if (cardsContainer == null) return;
        foreach (Transform child in cardsContainer) Destroy(child.gameObject);

        int catCount = CatManager.Instance != null ? CatManager.Instance.GetCatCount() : 0;
        int staffCount = StaffManager.Instance != null ? StaffManager.Instance.GetActiveStaffInstances().Count : 0;
        if (statusText != null)
        {
            statusText.text = $"Đang quản lý {catCount} mèo quán & {staffCount} mèo nhân viên • Dùng các trạm phía trên để hồi Thể lực & nâng cấp Sao!";
        }

        if (CatManager.Instance != null)
        {
            foreach (var cat in CatManager.Instance.GetAllCats())
            {
                if (cat == null) continue;
                CreateUnitRow(
                    $"🐱 {cat.catName} ({cat.GetBreedDisplayName()})",
                    cat.starLevel,
                    cat.stamina,
                    cat.happiness,
                    () => { UseStation(PlaygroundStationType.SpaBathtub, cat, null); RefreshUI(); });
            }
        }

        if (StaffManager.Instance != null)
        {
            foreach (var st in StaffManager.Instance.GetActiveStaffInstances())
            {
                if (st == null) continue;
                CreateUnitRow(
                    $"👔 NV: {st.staffName} ({st.role})",
                    st.starLevel,
                    st.stamina,
                    100f,
                    () => { UseStation(PlaygroundStationType.SpaBathtub, null, st); RefreshUI(); });
            }
        }
    }

    private void CreateUnitRow(string title, int starLevel, float stamina, float happiness, Action onSpaClick)
    {
        GameObject row = new GameObject("SpaUnitRow");
        row.transform.SetParent(cardsContainer, false);
        RectTransform rt = row.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(680f, 58f);
        row.AddComponent<LayoutElement>().preferredHeight = 58f;
        row.AddComponent<Image>().color = new Color(0.14f, 0.17f, 0.25f, 0.94f);

        TextMeshProUGUI txt = UIModalBuilder.CreateText(
            row.transform,
            "UnitTxt",
            $"<b>{title}</b>   <color=#FFD54F>{starLevel}★</color>\n" +
            $"<size=12><color=#81D4FA>⚡ Thể lực: {stamina:0}%</color>   •   <color=#F48FB1>❤️ Vui vẻ: {happiness:0}%</color></size>",
            14f,
            Color.white,
            FontStyles.Normal,
            TextAlignmentOptions.MidlineLeft);

        RectTransform tRt = txt.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0f, 0f);
        tRt.anchorMax = new Vector2(0.76f, 1f);
        tRt.offsetMin = new Vector2(14f, 4f);
        tRt.offsetMax = new Vector2(-6f, -4f);

        Button btn = UIModalBuilder.CreateButton(row.transform, "SpaSingleBtn", "🛁 Spa Riêng", new Color(0.24f, 0.65f, 0.85f), new Vector2(130f, 38f), 13f);
        RectTransform bRt = btn.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(1f, 0.5f);
        bRt.anchorMax = new Vector2(1f, 0.5f);
        bRt.pivot = new Vector2(1f, 0.5f);
        bRt.anchoredPosition = new Vector2(-12f, 0f);
        btn.onClick.AddListener(() => onSpaClick?.Invoke());
    }
}
