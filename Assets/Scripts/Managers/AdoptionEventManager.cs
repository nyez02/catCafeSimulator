using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatCafe.UI;

namespace CatCafe.Branches
{
    [Serializable]
    public class AdoptionRequest
    {
        public string requestId;
        public string visitorName;
        public string requestedBreed;
        public float minHappiness = 65f;
        public float rewardMoney = 160f;
        public int rewardGems = 8;
        public float remainingSeconds = 40f;
        public bool isCompleted = false;
    }

    /// <summary>
    /// Sự Kiện Ngày Hội Nhận Nuôi (Adoption Event Manager):
    /// Định kỳ hoặc khi người chơi kích hoạt, khách đặc biệt sẽ tới quán mang theo bong bóng yêu cầu
    /// giống mèo & độ vui vẻ cụ thể. Kết nối thành công nhận thưởng lớn Coins, pawGems & Star EXP.
    /// </summary>
    public class AdoptionEventManager : MonoBehaviour
    {
        public static AdoptionEventManager Instance { get; private set; }

        [Header("Schedule Settings")]
        public float eventCooldownSeconds = 45f;
        public float eventDurationSeconds = 40f;

        public AdoptionRequest currentRequest;
        public CustomerAI activeVisitor;

        public bool HasActiveRequest => currentRequest != null && !currentRequest.isCompleted && currentRequest.remainingSeconds > 0f;

        public event Action<AdoptionRequest> OnAdoptionEventStarted;
        public event Action<AdoptionRequest, bool> OnAdoptionEventEnded;

        private float nextEventTimer = 18f;

        // Self-built Adoption Modal UI
        private GameObject windowRoot;
        private TextMeshProUGUI requestSummaryText;
        private Transform catCandidatesContainer;

        private static readonly string[] VisitorNames =
        {
            "Cô Linh Yêu Mèo", "Anh Minh Thiết Kế", "Bé Na Học Sinh", "Bà Hoàng Nghệ Sĩ", "Anh Tuấn Photographer"
        };

        private static readonly string[] FallbackBreeds =
        {
            "Tam Thể", "Mướp Vàng", "Xiêm", "Ba Tư"
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            if (HasActiveRequest)
            {
                currentRequest.remainingSeconds -= Time.deltaTime;
                if (currentRequest.remainingSeconds <= 0f)
                {
                    EndCurrentEvent(false);
                }
                else if (windowRoot != null && windowRoot.activeSelf && requestSummaryText != null)
                {
                    requestSummaryText.text = FormatRequestSummary(currentRequest);
                }
            }
            else
            {
                nextEventTimer -= Time.deltaTime;
                if (nextEventTimer <= 0f)
                {
                    nextEventTimer = eventCooldownSeconds;
                    if (CatManager.Instance != null && CatManager.Instance.GetCatCount() > 0)
                    {
                        StartAdoptionEvent();
                    }
                }
            }
        }

        public AdoptionRequest StartAdoptionEvent(bool spawnVisitor = true)
        {
            string chosenBreed = PickRequestedBreed();
            float minHap = UnityEngine.Random.Range(60f, 76f);

            currentRequest = new AdoptionRequest
            {
                requestId = Guid.NewGuid().ToString("N").Substring(0, 6),
                visitorName = VisitorNames[UnityEngine.Random.Range(0, VisitorNames.Length)],
                requestedBreed = chosenBreed,
                minHappiness = Mathf.Round(minHap),
                rewardMoney = 140f + UnityEngine.Random.Range(0, 4) * 30f,
                rewardGems = UnityEngine.Random.Range(7, 13),
                remainingSeconds = eventDurationSeconds,
                isCompleted = false
            };

            if (spawnVisitor && CustomerManager.Instance != null)
            {
                activeVisitor = CustomerManager.Instance.SpawnAdoptionVisitor(currentRequest);
            }

            ToastManager.Instance?.ShowToast(
                $"NGÀY HỘI NHẬN NUÔI: {currentRequest.visitorName} tìm mèo {chosenBreed} (Vui >= {currentRequest.minHappiness:0}%)!",
                "🏡",
                new Color(0.22f, 0.72f, 0.56f, 0.98f));

            OnAdoptionEventStarted?.Invoke(currentRequest);
            return currentRequest;
        }

        private string PickRequestedBreed()
        {
            if (CatManager.Instance != null)
            {
                var cats = CatManager.Instance.GetAllCats();
                if (cats != null && cats.Count > 0)
                {
                    var valid = cats.FindAll(c => c != null);
                    if (valid.Count > 0)
                    {
                        var chosen = valid[UnityEngine.Random.Range(0, valid.Count)];
                        return chosen.GetBreedDisplayName();
                    }
                }

                if (CatManager.Instance.availableBreeds != null && CatManager.Instance.availableBreeds.Count > 0)
                {
                    var bd = CatManager.Instance.availableBreeds[UnityEngine.Random.Range(0, CatManager.Instance.availableBreeds.Count)];
                    if (bd != null && !string.IsNullOrEmpty(bd.breed)) return bd.breed;
                }
            }

            return FallbackBreeds[UnityEngine.Random.Range(0, FallbackBreeds.Length)];
        }

        public bool IsCatEligibleForRequest(CatAI cat, AdoptionRequest req, out string reason)
        {
            reason = string.Empty;
            if (cat == null || req == null)
            {
                reason = "Dữ liệu không hợp lệ";
                return false;
            }

            if (!cat.MatchesBreedKeyword(req.requestedBreed))
            {
                reason = $"Cần giống {req.requestedBreed}";
                return false;
            }

            if (cat.happiness < req.minHappiness)
            {
                reason = $"Cần độ vui vẻ >= {req.minHappiness:0}% (hiện {cat.happiness:0}%)";
                return false;
            }

            return true;
        }

        public bool TryMatchCatWithCurrentRequest(CatAI cat, bool showFailureToast = true)
        {
            if (!HasActiveRequest)
            {
                if (showFailureToast) ToastManager.Instance?.ShowToast("Hiện chưa có sự kiện Ngày Hội Nhận Nuôi đang diễn ra.", "🏡");
                return false;
            }

            if (!IsCatEligibleForRequest(cat, currentRequest, out string reason))
            {
                if (showFailureToast) ToastManager.Instance?.ShowToast($"Chưa phù hợp: {reason}", "ℹ️");
                return false;
            }

            // Hoàn thành kết nối nhận nuôi!
            currentRequest.isCompleted = true;

            float mult = BranchProgressionManager.Instance != null ? BranchProgressionManager.Instance.GetRevenueMultiplier() : 1f;
            float totalMoney = currentRequest.rewardMoney * mult;

            MoneyManager.Instance?.AddMoney(totalMoney);
            GameManager.Instance?.AddGems(currentRequest.rewardGems);
            LevelManager.Instance?.AddExp(45);
            cat.AddStarExp(40f);
            BranchProgressionManager.Instance?.AddRevenueProgress(totalMoney);
            StageChallengeManager.Instance?.RecordCustomerServed(totalMoney, currentRequest.rewardMoney * 0.5f, false, true, 1);

            SoundManager.Instance?.PlayUpgrade();
            CatVFXManager.Instance?.SpawnHeartBurst(cat.transform.position + Vector3.up * 0.8f);
            CatVFXManager.Instance?.SpawnConfettiCelebration(cat.transform.position + Vector3.up * 1.2f);
            UIManager.Instance?.ShowFloatingText($"🏡 Kết nối thành công! +${totalMoney:0} +{currentRequest.rewardGems}🐾", cat.transform.position + Vector3.up * 1.8f, Color.green);
            ToastManager.Instance?.ShowToast(
                $"Chúc mừng! {currentRequest.visitorName} đã kết thân cùng {cat.catName}! +${totalMoney:0} & +{currentRequest.rewardGems} pawGems!",
                "🎉",
                new Color(0.25f, 0.72f, 0.42f, 0.98f));

            if (activeVisitor != null)
            {
                activeVisitor.MarkAdoptionMatched();
                activeVisitor = null;
            }

            AdoptionRequest finished = currentRequest;
            currentRequest = null;
            nextEventTimer = eventCooldownSeconds;
            OnAdoptionEventEnded?.Invoke(finished, true);
            SaveManager.Instance?.SaveGame();

            if (windowRoot != null && windowRoot.activeSelf) RefreshPanel();
            return true;
        }

        public bool TryAutoMatchBestCat()
        {
            if (!HasActiveRequest || CatManager.Instance == null) return false;
            foreach (var cat in CatManager.Instance.GetAllCats())
            {
                if (cat != null && IsCatEligibleForRequest(cat, currentRequest, out _))
                {
                    return TryMatchCatWithCurrentRequest(cat, false);
                }
            }
            ToastManager.Instance?.ShowToast($"Chưa có mèo đạt yêu cầu ({currentRequest.requestedBreed}, vui >= {currentRequest.minHappiness:0}%)! Hãy vuốt ve mèo trước.", "🐾");
            return false;
        }

        private void EndCurrentEvent(bool success)
        {
            AdoptionRequest ended = currentRequest;
            currentRequest = null;
            nextEventTimer = eventCooldownSeconds;

            if (!success && activeVisitor != null)
            {
                activeVisitor.MarkAdoptionExpired();
                activeVisitor = null;
            }

            OnAdoptionEventEnded?.Invoke(ended, success);
            if (windowRoot != null && windowRoot.activeSelf) RefreshPanel();
        }

        // ============================================================
        // UI MODAL: NGÀY HỘI NHẬN NUÔI
        // ============================================================

        public void ShowAdoptionPanel()
        {
            if (!HasActiveRequest)
            {
                StartAdoptionEvent(true);
            }

            BuildUIIfNeeded();
            if (windowRoot != null)
            {
                UIAnimationHelper.ShowModal(this, windowRoot, null, 0.22f, 0.90f);
                RefreshPanel();
            }
        }

        public void CloseAdoptionPanel()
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
                "AdoptionEvent_WindowRoot",
                "🏡 SỰ KIỆN NGÀY HỘI NHẬN NUÔI MÈO",
                new Vector2(680f, 500f),
                out _,
                withScrollContent: false);

            windowRoot = refs.root;
            refs.closeButton.onClick.AddListener(CloseAdoptionPanel);

            Transform dialog = refs.dialog.transform;

            GameObject summaryCard = new GameObject("RequestSummary");
            summaryCard.transform.SetParent(dialog, false);
            RectTransform sRt = summaryCard.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 1f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.pivot = new Vector2(0.5f, 1f);
            sRt.anchoredPosition = new Vector2(0f, -66f);
            sRt.sizeDelta = new Vector2(-44f, 92f);
            summaryCard.AddComponent<Image>().color = new Color(0.16f, 0.24f, 0.30f, 0.95f);

            requestSummaryText = UIModalBuilder.CreateText(summaryCard.transform, "SummaryTxt", "", 15f, Color.white, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            RectTransform rt = requestSummaryText.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(16f, 8f);
            rt.offsetMax = new Vector2(-16f, -8f);

            GameObject scrollObj = new GameObject("CatMatchScroll");
            scrollObj.transform.SetParent(dialog, false);
            RectTransform scRt = scrollObj.AddComponent<RectTransform>();
            scRt.anchorMin = Vector2.zero;
            scRt.anchorMax = Vector2.one;
            scRt.offsetMin = new Vector2(22f, 20f);
            scRt.offsetMax = new Vector2(-22f, -168f);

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
            cRt.sizeDelta = new Vector2(0f, 240f);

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
            catCandidatesContainer = contObj.transform;

            windowRoot.SetActive(false);
        }

        private string FormatRequestSummary(AdoptionRequest req)
        {
            if (req == null) return "Chưa có yêu cầu nhận nuôi nào.";
            return $"<b>{req.visitorName}</b> muốn kết thân cùng giống mèo: <color=#FFD54F><b>{req.requestedBreed}</b></color>\n" +
                   $"Điều kiện: ❤️ Độ vui vẻ >= <b>{req.minHappiness:0}%</b>  •  ⏱️ Còn lại: <b>{Mathf.Max(0f, req.remainingSeconds):0}s</b>\n" +
                   $"<color=#81C784>Phần thưởng: +${req.rewardMoney:0}  &  +{req.rewardGems} 🐾 pawGems  &  +40 Star EXP!</color>";
        }

        private void RefreshPanel()
        {
            if (requestSummaryText != null)
            {
                requestSummaryText.text = FormatRequestSummary(currentRequest);
            }

            if (catCandidatesContainer == null) return;
            foreach (Transform child in catCandidatesContainer) Destroy(child.gameObject);

            if (CatManager.Instance == null || !HasActiveRequest) return;

            foreach (var cat in CatManager.Instance.GetAllCats())
            {
                if (cat == null) continue;
                bool ok = IsCatEligibleForRequest(cat, currentRequest, out string reason);

                GameObject row = new GameObject("AdoptRow_" + cat.catName);
                row.transform.SetParent(catCandidatesContainer, false);
                RectTransform rRt = row.AddComponent<RectTransform>();
                rRt.sizeDelta = new Vector2(610f, 58f);
                row.AddComponent<LayoutElement>().preferredHeight = 58f;
                row.AddComponent<Image>().color = ok ? new Color(0.16f, 0.30f, 0.24f, 0.95f) : new Color(0.14f, 0.16f, 0.24f, 0.92f);

                string statusColor = ok ? "#81C784" : "#FFAB91";
                string statusText = ok ? "Đủ điều kiện ✓" : reason;

                TextMeshProUGUI txt = UIModalBuilder.CreateText(
                    row.transform,
                    "Info",
                    $"<b>🐱 {cat.catName}</b> ({cat.GetBreedDisplayName()}) • ❤️ {cat.happiness:0}%\n" +
                    $"<size=12><color={statusColor}>{statusText}</color></size>",
                    14f,
                    Color.white,
                    FontStyles.Normal,
                    TextAlignmentOptions.MidlineLeft);

                RectTransform tRt = txt.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0f, 0f);
                tRt.anchorMax = new Vector2(0.74f, 1f);
                tRt.offsetMin = new Vector2(12f, 4f);
                tRt.offsetMax = new Vector2(-6f, -4f);

                Button btn = UIModalBuilder.CreateButton(
                    row.transform,
                    "MatchBtn",
                    ok ? "🤝 Kết Nối" : "👋 Vuốt Ve",
                    ok ? new Color(0.24f, 0.72f, 0.42f) : new Color(0.88f, 0.48f, 0.25f),
                    new Vector2(130f, 38f),
                    13f);

                RectTransform bRt = btn.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(1f, 0.5f);
                bRt.anchorMax = new Vector2(1f, 0.5f);
                bRt.pivot = new Vector2(1f, 0.5f);
                bRt.anchoredPosition = new Vector2(-10f, 0f);

                CatAI capturedCat = cat;
                btn.onClick.AddListener(() =>
                {
                    if (IsCatEligibleForRequest(capturedCat, currentRequest, out _))
                    {
                        TryMatchCatWithCurrentRequest(capturedCat, true);
                    }
                    else
                    {
                        capturedCat.Pet();
                        RefreshPanel();
                    }
                });
            }
        }
    }
}
