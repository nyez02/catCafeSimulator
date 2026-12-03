using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatCafe.Core;
using CatCafe.Localization;
using CatCafe.UI;

namespace CatCafe.Multiplayer
{
    public enum CoopActionKind
    {
        BrewOrServe = 0,
        PetOrClean = 1,
        Forage = 2
    }

    [Serializable]
    public class PlayerContributionRecord
    {
        public ulong clientId;
        public string playerName;
        public int serveCount;
        public int petOrCleanCount;
        public int forageCount;

        public int TotalActions => serveCount + petOrCleanCount + forageCount;
    }

    /// <summary>
    /// Quản lý cơ chế "Đồng Tâm Hiệp Lực" (Co-op Synergy) cho phòng 2-4 người chơi:
    /// - Theo dõi chuỗi hành động phối hợp giữa các ClientId khác nhau trong cửa sổ 12 giây.
    /// - Tích lũy thanh Hòa Hợp (0..100) đồng bộ qua CafeNetworkState; đạt 100% kích hoạt Phúc Lành Hòa Hợp 20 giây (+35% Kim Xu, +25% Lộc Thưởng).
    /// - Ghi nhận đóng góp từng người chơi và hiển thị Bảng Tổng Kết Đóng Góp cuối ngày / cuối sự kiện bằng giao diện 9-Slice.
    /// </summary>
    public class CoopSynergyManager : MonoSingleton<CoopSynergyManager>
    {
        public const float SYNERGY_WINDOW_SECONDS = 12f;
        public const float BLESSING_DURATION_SECONDS = 20f;
        public const float BLESSING_COIN_MULTIPLIER = 1.35f;
        public const float BLESSING_TIP_MULTIPLIER = 1.25f;

        private static readonly Color ColorCream = new Color(1.00f, 0.973f, 0.941f, 0.96f);
        private static readonly Color ColorEspresso = new Color(0.290f, 0.208f, 0.145f, 1f);
        private static readonly Color ColorMatcha = new Color(0.345f, 0.647f, 0.486f, 1f);
        private static readonly Color ColorCaramel = new Color(0.902f, 0.541f, 0.224f, 1f);
        private static readonly Color ColorSoftBorder = new Color(0.84f, 0.76f, 0.67f, 0.90f);

        public float SynergyProgress { get; private set; }
        public bool IsBlessingActive { get; private set; }
        public float BlessingRemainingSeconds { get; private set; }
        public int ComboStreak { get; private set; }

        public event Action<float, bool> OnSynergyStateChanged;

        private readonly Dictionary<ulong, PlayerContributionRecord> _contributions = new Dictionary<ulong, PlayerContributionRecord>();
        private ulong _lastActorClientId = ulong.MaxValue;
        private float _lastActionTime = -100f;

        private GameObject _hudBarRoot;
        private Image _hudFillBar;
        private TextMeshProUGUI _hudStatusText;
        private GameObject _summaryModalRoot;
        private Transform _summaryListContent;
        private Sprite _fillBarSprite;

        protected override void OnSingletonAwake() { }

        private void Start()
        {
            if (CatCafe.Branches.BranchProgressionManager.Instance != null)
            {
                CatCafe.Branches.BranchProgressionManager.Instance.OnNightGalaChanged += HandleNightGalaChanged;
            }
        }

        protected override void OnSingletonDestroy()
        {
            if (CatCafe.Branches.BranchProgressionManager.Instance != null)
            {
                CatCafe.Branches.BranchProgressionManager.Instance.OnNightGalaChanged -= HandleNightGalaChanged;
            }
        }

        private void HandleNightGalaChanged(bool active)
        {
            if (!active && _contributions.Count > 0)
            {
                ShowContributionSummaryPanel();
            }
        }

        private void Update()
        {
            if (CafeNetworkState.IsConnectedRemoteClient && CafeNetworkState.Instance != null)
            {
                float netVal = CafeNetworkState.Instance.CoopSynergyProgress.Value;
                bool netBless = CafeNetworkState.Instance.CoopSynergyBlessingActive.Value;
                if (!Mathf.Approximately(netVal, SynergyProgress) || netBless != IsBlessingActive)
                {
                    SynergyProgress = netVal;
                    IsBlessingActive = netBless;
                    OnSynergyStateChanged?.Invoke(SynergyProgress, IsBlessingActive);
                }
            }
            else if (IsBlessingActive)
            {
                BlessingRemainingSeconds -= Time.deltaTime;
                if (BlessingRemainingSeconds <= 0f)
                {
                    BlessingRemainingSeconds = 0f;
                    IsBlessingActive = false;
                    SynergyProgress = 0f;
                    PushToNetworkState();
                    OnSynergyStateChanged?.Invoke(SynergyProgress, IsBlessingActive);
                }
            }

            UpdateSynergyHudVisual();
        }

        public float GetCoinBonusMultiplier() => IsBlessingActive ? BLESSING_COIN_MULTIPLIER : 1.0f;
        public float GetTipBonusMultiplier() => IsBlessingActive ? BLESSING_TIP_MULTIPLIER : 1.0f;

        public IReadOnlyCollection<PlayerContributionRecord> GetContributions() => _contributions.Values;

        public void RecordAction(ulong actorClientId, string actorName, CoopActionKind kind)
        {
            string safeName = string.IsNullOrWhiteSpace(actorName)
                ? LocalizationManager.Tr("default_owner_name", "Chủ Quán")
                : actorName;

            if (!_contributions.TryGetValue(actorClientId, out PlayerContributionRecord rec))
            {
                rec = new PlayerContributionRecord { clientId = actorClientId, playerName = safeName };
                _contributions[actorClientId] = rec;
            }
            else if (!string.IsNullOrWhiteSpace(safeName))
            {
                rec.playerName = safeName;
            }

            switch (kind)
            {
                case CoopActionKind.BrewOrServe: rec.serveCount++; break;
                case CoopActionKind.PetOrClean: rec.petOrCleanCount++; break;
                case CoopActionKind.Forage: rec.forageCount++; break;
            }

            float now = Time.unscaledTime;
            bool isPartnerChain = _lastActorClientId != ulong.MaxValue &&
                                  _lastActorClientId != actorClientId &&
                                  (now - _lastActionTime) <= SYNERGY_WINDOW_SECONDS;

            _lastActorClientId = actorClientId;
            _lastActionTime = now;

            if (IsBlessingActive) return;

            bool isEventBoost = CatCafe.Branches.BranchProgressionManager.Instance != null &&
                                CatCafe.Branches.BranchProgressionManager.Instance.isNightGalaActive;

            float gain = isPartnerChain ? (isEventBoost ? 30f : 22f) : 6f;
            ComboStreak = isPartnerChain ? ComboStreak + 1 : 1;
            SynergyProgress = Mathf.Clamp(SynergyProgress + gain, 0f, 100f);

            if (SynergyProgress >= 100f)
            {
                ActivateSynergyBlessing();
            }
            else
            {
                PushToNetworkState();
                OnSynergyStateChanged?.Invoke(SynergyProgress, IsBlessingActive);
            }
        }

        private void ActivateSynergyBlessing()
        {
            IsBlessingActive = true;
            BlessingRemainingSeconds = BLESSING_DURATION_SECONDS;
            SynergyProgress = 100f;
            PushToNetworkState();
            OnSynergyStateChanged?.Invoke(SynergyProgress, IsBlessingActive);

            ToastManager.Instance?.ShowToast(
                LocalizationManager.Tr("synergy_blessing_toast", "Đồng Tâm Hiệp Lực! Phúc Lành Hòa Hợp +35% Kim Xu & +25% Lộc Thưởng trong 20 giây!"),
                "",
                ColorCaramel);
        }

        private void PushToNetworkState()
        {
            if (CafeNetworkState.Instance != null && CafeNetworkState.Instance.IsSpawned && CafeNetworkState.Instance.IsServer)
            {
                CafeNetworkState.Instance.CoopSynergyProgress.Value = SynergyProgress;
                CafeNetworkState.Instance.CoopSynergyBlessingActive.Value = IsBlessingActive;
            }
        }

        public void ResetSessionContributions()
        {
            _contributions.Clear();
            SynergyProgress = 0f;
            IsBlessingActive = false;
            BlessingRemainingSeconds = 0f;
            ComboStreak = 0;
            _lastActorClientId = ulong.MaxValue;
            PushToNetworkState();
            OnSynergyStateChanged?.Invoke(SynergyProgress, IsBlessingActive);
        }

        public void ShowContributionSummaryPanel()
        {
            BuildSummaryModalIfNeeded();
            if (_summaryModalRoot == null || _summaryListContent == null) return;

            for (int i = _summaryListContent.childCount - 1; i >= 0; i--)
            {
                Destroy(_summaryListContent.GetChild(i).gameObject);
            }

            if (_contributions.Count == 0)
            {
                TextMeshProUGUI empty = UIModalBuilder.CreateText(
                    _summaryListContent,
                    "EmptyNote",
                    LocalizationManager.Tr("synergy_summary_empty", "Hôm nay quán vận hành thật thanh bình. Hãy cùng bằng hữu phối hợp để nhận Phúc Lành Hòa Hợp!"),
                    UIDesignTokens.FontBody,
                    ColorEspresso,
                    FontStyles.Italic,
                    TextAlignmentOptions.Center);
                empty.rectTransform.sizeDelta = new Vector2(460f, 60f);
            }
            else
            {
                foreach (PlayerContributionRecord rec in _contributions.Values)
                {
                    CreateSummaryRow(rec);
                }
            }

            _summaryModalRoot.SetActive(true);
        }

        public void HideContributionSummaryPanel()
        {
            if (_summaryModalRoot != null) _summaryModalRoot.SetActive(false);
        }

        private void UpdateSynergyHudVisual()
        {
            bool shouldShow = SynergyProgress > 0.5f || IsBlessingActive ||
                              (CafeNetworkState.Instance != null && CafeNetworkState.Instance.IsSpawned && CafeNetworkState.Instance.ConnectedPlayerCount.Value > 1);

            if (!shouldShow)
            {
                if (_hudBarRoot != null && _hudBarRoot.activeSelf) _hudBarRoot.SetActive(false);
                return;
            }

            if (_hudBarRoot == null) BuildSynergyHudBar();
            if (_hudBarRoot != null && !_hudBarRoot.activeSelf) _hudBarRoot.SetActive(true);

            if (_hudFillBar != null)
            {
                _hudFillBar.fillAmount = Mathf.Clamp01(SynergyProgress / 100f);
                _hudFillBar.color = IsBlessingActive ? ColorCaramel : ColorMatcha;
            }

            if (_hudStatusText != null)
            {
                _hudStatusText.text = IsBlessingActive
                    ? LocalizationManager.Tr("synergy_hud_blessing", "Phúc Lành Hòa Hợp (+35%)")
                    : $"{LocalizationManager.Tr("synergy_hud_label", "Hòa Hợp")}: {Mathf.RoundToInt(SynergyProgress)}%";
            }
        }

        private void BuildSynergyHudBar()
        {
            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            _hudBarRoot = new GameObject("CoopSynergy_HUD_Bar");
            _hudBarRoot.transform.SetParent(canvas.transform, false);

            RectTransform rt = _hudBarRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -72f);
            rt.sizeDelta = new Vector2(260f, 34f);

            Image bg = _hudBarRoot.AddComponent<Image>();
            bg.color = ColorCream;
            UIRoundedSpriteHelper.ApplyPill(bg);
            UIDesignTokens.ApplyBorder(_hudBarRoot, ColorSoftBorder, 1.5f);

            Button hudBtn = _hudBarRoot.AddComponent<Button>();
            hudBtn.transition = Selectable.Transition.None;
            hudBtn.onClick.AddListener(ShowContributionSummaryPanel);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(_hudBarRoot.transform, false);
            RectTransform fRt = fillObj.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(4f, 4f);
            fRt.offsetMax = new Vector2(-4f, -4f);

            if (_fillBarSprite == null)
            {
                // Image.Type.Filled yêu cầu phải có Sprite gắn vào thì fillAmount mới hoạt động trên uGUI.
                Texture2D whiteTex = Texture2D.whiteTexture;
                _fillBarSprite = Sprite.Create(whiteTex, new Rect(0f, 0f, whiteTex.width, whiteTex.height), new Vector2(0.5f, 0.5f));
            }

            _hudFillBar = fillObj.AddComponent<Image>();
            _hudFillBar.sprite = _fillBarSprite;
            _hudFillBar.color = ColorMatcha;
            _hudFillBar.type = Image.Type.Filled;
            _hudFillBar.fillMethod = Image.FillMethod.Horizontal;
            _hudFillBar.fillAmount = 0f;

            _hudStatusText = UIModalBuilder.CreateText(
                _hudBarRoot.transform,
                "SynergyText",
                LocalizationManager.Tr("synergy_hud_label", "Hòa Hợp"),
                UIDesignTokens.FontCaption,
                ColorEspresso,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            _hudStatusText.rectTransform.anchorMin = Vector2.zero;
            _hudStatusText.rectTransform.anchorMax = Vector2.one;
            _hudStatusText.rectTransform.sizeDelta = Vector2.zero;
        }

        private void BuildSummaryModalIfNeeded()
        {
            if (_summaryModalRoot != null) return;

            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            _summaryModalRoot = new GameObject("CoopSynergy_SummaryModal");
            _summaryModalRoot.transform.SetParent(canvas.transform, false);

            RectTransform rootRt = _summaryModalRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.sizeDelta = Vector2.zero;

            Image dim = _summaryModalRoot.AddComponent<Image>();
            dim.color = new Color(0.14f, 0.09f, 0.06f, 0.54f);

            GameObject dialog = new GameObject("Dialog");
            dialog.transform.SetParent(_summaryModalRoot.transform, false);
            RectTransform dRt = dialog.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 0.5f);
            dRt.anchorMax = new Vector2(0.5f, 0.5f);
            dRt.sizeDelta = new Vector2(540f, 360f);

            Image dlgImg = dialog.AddComponent<Image>();
            dlgImg.color = ColorCream;
            UIRoundedSpriteHelper.ApplyRounded(dlgImg, 24);
            UIDesignTokens.ApplyBorder(dialog, ColorSoftBorder, 2f);

            TextMeshProUGUI title = UIModalBuilder.CreateText(
                dialog.transform,
                "Title",
                LocalizationManager.Tr("synergy_summary_title", "Tổng Kết Đồng Tâm Hiệp Lực"),
                UIDesignTokens.FontHeading,
                ColorEspresso,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            title.rectTransform.sizeDelta = new Vector2(-32f, 36f);

            GameObject listObj = new GameObject("ContributionList");
            listObj.transform.SetParent(dialog.transform, false);
            RectTransform lRt = listObj.AddComponent<RectTransform>();
            lRt.anchorMin = Vector2.zero;
            lRt.anchorMax = Vector2.one;
            lRt.offsetMin = new Vector2(20f, 66f);
            lRt.offsetMax = new Vector2(-20f, -58f);

            VerticalLayoutGroup vlg = listObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            _summaryListContent = listObj.transform;

            GameObject closeObj = new GameObject("CloseBtn");
            closeObj.transform.SetParent(dialog.transform, false);
            RectTransform cRt = closeObj.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 16f);
            cRt.sizeDelta = new Vector2(160f, 40f);

            Image cImg = closeObj.AddComponent<Image>();
            cImg.color = ColorMatcha;
            UIRoundedSpriteHelper.ApplyPill(cImg);
            Button closeBtn = closeObj.AddComponent<Button>();
            closeBtn.onClick.AddListener(HideContributionSummaryPanel);

            TextMeshProUGUI cTxt = UIModalBuilder.CreateText(
                closeObj.transform,
                "Label",
                LocalizationManager.Tr("btn_close_nice", "Hoan Hỉ Đóng Lại"),
                UIDesignTokens.FontBody,
                Color.white,
                FontStyles.Bold,
                TextAlignmentOptions.Center);
            cTxt.rectTransform.anchorMin = Vector2.zero;
            cTxt.rectTransform.anchorMax = Vector2.one;
            cTxt.rectTransform.sizeDelta = Vector2.zero;

            _summaryModalRoot.SetActive(false);
        }

        private void CreateSummaryRow(PlayerContributionRecord rec)
        {
            GameObject row = new GameObject($"Contrib_{rec.clientId}");
            row.transform.SetParent(_summaryListContent, false);
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(480f, 48f);

            Image img = row.AddComponent<Image>();
            img.color = new Color(0.96f, 0.925f, 0.878f, 0.98f);
            UIRoundedSpriteHelper.ApplyRounded(img, 14);

            string line = string.Format(
                LocalizationManager.Tr("synergy_summary_row", "<b>{0}</b> — Phục vụ: {1} • Chăm mèo: {2} • Thu hoạch: {3}"),
                rec.playerName,
                rec.serveCount,
                rec.petOrCleanCount,
                rec.forageCount);

            TextMeshProUGUI txt = UIModalBuilder.CreateText(row.transform, "Line", line, UIDesignTokens.FontCaption, ColorEspresso, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(14f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-14f, -4f);
        }
    }
}
