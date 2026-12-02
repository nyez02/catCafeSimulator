using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

namespace CatCafe.UI
{
    /// <summary>
    /// Mini-game Pha Chế VIP (15 giây):
    /// - Pha 1: Căn nhịp rót Espresso trên thanh dao động (tối đa 3 lần bấm / Spacebar).
    /// - Pha 2: Vẽ Latte Art hình chân mèo (chạm 5 đốm bọt sữa phát sáng tạo dấu chân mèo).
    /// Thành công nhân đôi tiền tip (x2) và điểm sao (x2) cho đơn VIP!
    /// </summary>
    public class BaristaMinigameUI : MonoBehaviour
    {
        public static BaristaMinigameUI Instance { get; private set; }

        [Header("Settings")]
        public float totalDurationSeconds = 15f;
        public float minScoreToDoubleReward = 60f;

        private bool isPlaying = false;
        private float remainingSeconds = 15f;
        private float meterCursor = 0f;
        private float meterDir = 1f;
        private int poursDone = 0;
        private int poursSuccess = 0;
        private int pawDotsLit = 0;
        private readonly bool[] dotStates = new bool[5];
        private Action<float, int> completionCallback;
        private string currentOrderLabel = "Latte VIP Hoàng Gia";
        private float lastSessionEndedTime = -30f;

        // UI refs
        private GameObject windowRoot;
        private TextMeshProUGUI timerText;
        private TextMeshProUGUI orderTitleText;
        private TextMeshProUGUI scoreText;
        private TextMeshProUGUI phaseHintText;
        private RectTransform meterNeedle;
        private Button pourButton;
        private readonly List<Button> pawPadButtons = new List<Button>();
        private readonly List<Image> pawPadImages = new List<Image>();

        public bool IsPlaying => isPlaying;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public static bool TryStartForVIP(string orderName, Action<float, int> onCompleted)
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
                GameObject obj = new GameObject("BaristaMinigame_UI_System");
                obj.transform.SetParent(canvas.transform, false);
                Instance = obj.AddComponent<BaristaMinigameUI>();
            }

            if (Instance.isPlaying || Time.time - Instance.lastSessionEndedTime < 22f)
            {
                return false;
            }

            Instance.StartMinigame(orderName, onCompleted);
            return true;
        }

        public void StartMinigame(string orderName, Action<float, int> onCompleted)
        {
            BuildUIIfNeeded();

            currentOrderLabel = string.IsNullOrEmpty(orderName) ? "VIP Cat Latte" : orderName;
            completionCallback = onCompleted;
            remainingSeconds = totalDurationSeconds;
            meterCursor = 0.1f;
            meterDir = 1f;
            poursDone = 0;
            poursSuccess = 0;
            pawDotsLit = 0;
            for (int i = 0; i < dotStates.Length; i++)
            {
                dotStates[i] = false;
                if (i < pawPadImages.Count && pawPadImages[i] != null)
                {
                    pawPadImages[i].color = new Color(0.55f, 0.45f, 0.38f, 0.9f);
                }
            }

            isPlaying = true;
            if (pourButton != null) pourButton.interactable = true;
            if (orderTitleText != null) orderTitleText.text = $"☕ ĐƠN VIP: {currentOrderLabel}";
            RefreshScoreDisplay();

            if (windowRoot != null)
            {
                UIAnimationHelper.ShowModal(this, windowRoot, null, 0.2f, 0.9f);
            }
        }

        private void Update()
        {
            if (!isPlaying) return;

            remainingSeconds -= Time.unscaledDeltaTime;

            // Di chuyển kim thanh căn nhịp pha chế
            meterCursor += meterDir * 1.45f * Time.unscaledDeltaTime;
            if (meterCursor >= 1f)
            {
                meterCursor = 1f;
                meterDir = -1f;
            }
            else if (meterCursor <= 0f)
            {
                meterCursor = 0f;
                meterDir = 1f;
            }

            if (meterNeedle != null)
            {
                float barWidth = 500f;
                meterNeedle.anchoredPosition = new Vector2((meterCursor - 0.5f) * barWidth, 0f);
            }

            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame && poursDone < 3)
            {
                OnPourClicked();
            }

            if (timerText != null)
            {
                timerText.text = $"⏱️ {Mathf.Max(0f, remainingSeconds):0.0}s";
            }

            if (remainingSeconds <= 0f)
            {
                FinishMinigame(false);
            }
        }

        public float ComputeCurrentScore()
        {
            float brewScore = (poursSuccess / 3f) * 50f + (poursDone * 3f);
            float latteScore = (pawDotsLit / 5f) * 50f;
            return Mathf.Clamp(brewScore + latteScore, 0f, 100f);
        }

        private void OnPourClicked()
        {
            if (!isPlaying || poursDone >= 3) return;
            poursDone++;

            bool hitSweetSpot = meterCursor >= 0.34f && meterCursor <= 0.66f;
            if (hitSweetSpot)
            {
                poursSuccess++;
                SoundManager.Instance?.PlayCoin();
                ToastManager.Instance?.ShowToast("Chuẩn nhịp Espresso! +PERFECT", "☕", new Color(0.25f, 0.72f, 0.45f, 0.95f));
            }
            else
            {
                SoundManager.Instance?.PlayClick();
            }

            if (poursDone >= 3 && pourButton != null)
            {
                pourButton.interactable = false;
            }

            RefreshScoreDisplay();
            CheckAutoComplete();
        }

        private void OnPawDotClicked(int idx)
        {
            if (!isPlaying || idx < 0 || idx >= dotStates.Length) return;
            if (dotStates[idx]) return;

            dotStates[idx] = true;
            pawDotsLit++;

            if (idx < pawPadImages.Count && pawPadImages[idx] != null)
            {
                pawPadImages[idx].color = new Color(1f, 0.88f, 0.55f, 1f);
                UIAnimationHelper.PunchScale(this, pawPadImages[idx].transform, 1.25f, 0.2f, true);
            }

            SoundManager.Instance?.PlayCatMeow();
            RefreshScoreDisplay();
            CheckAutoComplete();
        }

        private void CheckAutoComplete()
        {
            if (poursDone >= 3 && pawDotsLit >= 5)
            {
                FinishMinigame(false);
            }
        }

        public void OnSkipMinigameClicked()
        {
            FinishMinigame(true);
        }

        private void FinishMinigame(bool skipped)
        {
            if (!isPlaying) return;
            isPlaying = false;
            lastSessionEndedTime = Time.time;

            float score = skipped ? 0f : ComputeCurrentScore();
            bool doubled = !skipped && score >= minScoreToDoubleReward;
            float tipMult = doubled ? 2f : 1f;
            int starMult = doubled ? 2 : 1;

            if (windowRoot != null)
            {
                UIAnimationHelper.HideModal(this, windowRoot, null, 0.16f, 0.92f);
            }

            if (doubled)
            {
                SoundManager.Instance?.PlayUpgrade();
                Camera cam = Camera.main;
                Vector3 pos = cam != null ? cam.transform.position + cam.transform.forward * 2.5f : Vector3.zero;
                CatVFXManager.Instance?.SpawnConfettiCelebration(pos);
                UIManager.Instance?.ShowFloatingText($"✨ x2 VIP Tip! +50 Coin! ({score:0}%)", pos, Color.yellow);
                ToastManager.Instance?.ShowToast($"LATTE ART TUYỆT ĐỈNH ({score:0}%)! x2 Tiền Tip & x2 Điểm Sao VIP!", "🐾", new Color(0.95f, 0.65f, 0.15f, 0.98f));
            }
            else if (!skipped)
            {
                UIManager.Instance?.ShowFloatingTextAtCamera($"☕ +25 Coin Pha Chế ({score:0}%)", Color.cyan, 2.2f);
                ToastManager.Instance?.ShowToast($"Hoàn thành pha chế ({score:0}%) — Đơn VIP nhận thưởng chuẩn!", "☕");
            }
            CafeCameraController.Instance?.ExitFocusMode();

            var cb = completionCallback;
            completionCallback = null;
            cb?.Invoke(tipMult, starMult);
        }

        private void RefreshScoreDisplay()
        {
            float score = ComputeCurrentScore();
            if (scoreText != null)
            {
                scoreText.text = $"Điểm Latte VIP: <b>{score:0}%</b> (Cần >= {minScoreToDoubleReward:0}% để x2 Tip & Sao)";
            }

            if (phaseHintText != null)
            {
                phaseHintText.text = $"Bước 1: Rót Espresso ({poursDone}/3)  •  Bước 2: Chạm 5 đốm Chân Mèo trên tách Latte ({pawDotsLit}/5)";
            }
        }

        private void BuildUIIfNeeded()
        {
            if (windowRoot != null) return;

            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            var refs = UIModalBuilder.CreateScrollModal(
                canvas.transform,
                "BaristaMinigame_WindowRoot",
                "☕ MINI-GAME PHA CHẾ VIP (15 GIÂY)",
                new Vector2(640f, 540f),
                out _,
                withScrollContent: false);

            windowRoot = refs.root;
            refs.closeButton.onClick.AddListener(OnSkipMinigameClicked);

            Transform dialog = refs.dialog.transform;

            orderTitleText = UIModalBuilder.CreateText(dialog, "OrderTitle", "☕ ĐƠN VIP", 18f, new Color(1f, 0.9f, 0.55f), FontStyles.Bold, TextAlignmentOptions.Center);
            RectTransform otRt = orderTitleText.GetComponent<RectTransform>();
            otRt.anchorMin = new Vector2(0f, 1f);
            otRt.anchorMax = new Vector2(1f, 1f);
            otRt.pivot = new Vector2(0.5f, 1f);
            otRt.anchoredPosition = new Vector2(0f, -60f);
            otRt.sizeDelta = new Vector2(-40f, 30f);

            timerText = UIModalBuilder.CreateText(dialog, "TimerTxt", "⏱️ 15.0s", 20f, new Color(1f, 0.5f, 0.45f), FontStyles.Bold, TextAlignmentOptions.Center);
            RectTransform tmRt = timerText.GetComponent<RectTransform>();
            tmRt.anchorMin = new Vector2(0f, 1f);
            tmRt.anchorMax = new Vector2(1f, 1f);
            tmRt.pivot = new Vector2(0.5f, 1f);
            tmRt.anchoredPosition = new Vector2(0f, -92f);
            tmRt.sizeDelta = new Vector2(-40f, 32f);

            phaseHintText = UIModalBuilder.CreateText(dialog, "HintTxt", "", 13f, new Color(0.85f, 0.90f, 1f), FontStyles.Normal, TextAlignmentOptions.Center);
            RectTransform phRt = phaseHintText.GetComponent<RectTransform>();
            phRt.anchorMin = new Vector2(0f, 1f);
            phRt.anchorMax = new Vector2(1f, 1f);
            phRt.pivot = new Vector2(0.5f, 1f);
            phRt.anchoredPosition = new Vector2(0f, -124f);
            phRt.sizeDelta = new Vector2(-40f, 26f);

            // Rhythm Brew Bar
            GameObject barBg = new GameObject("BrewRhythmBar");
            barBg.transform.SetParent(dialog, false);
            RectTransform bRt = barBg.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 1f);
            bRt.anchorMax = new Vector2(0.5f, 1f);
            bRt.pivot = new Vector2(0.5f, 1f);
            bRt.anchoredPosition = new Vector2(0f, -158f);
            bRt.sizeDelta = new Vector2(500f, 30f);
            barBg.AddComponent<Image>().color = new Color(0.18f, 0.20f, 0.28f, 1f);

            GameObject sweetZone = new GameObject("SweetZone");
            sweetZone.transform.SetParent(barBg.transform, false);
            RectTransform szRt = sweetZone.AddComponent<RectTransform>();
            szRt.anchorMin = new Vector2(0.34f, 0f);
            szRt.anchorMax = new Vector2(0.66f, 1f);
            szRt.sizeDelta = Vector2.zero;
            sweetZone.AddComponent<Image>().color = new Color(0.24f, 0.78f, 0.45f, 0.85f);

            GameObject needle = new GameObject("Needle");
            needle.transform.SetParent(barBg.transform, false);
            meterNeedle = needle.AddComponent<RectTransform>();
            meterNeedle.sizeDelta = new Vector2(14f, 38f);
            needle.AddComponent<Image>().color = new Color(1f, 0.88f, 0.25f, 1f);

            pourButton = UIModalBuilder.CreateButton(dialog, "PourBtn", "☕ Rót Espresso Đúng Nhịp! (Space)", new Color(0.90f, 0.52f, 0.20f), new Vector2(320f, 40f), 15f);
            RectTransform pbRt = pourButton.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(0.5f, 1f);
            pbRt.anchorMax = new Vector2(0.5f, 1f);
            pbRt.pivot = new Vector2(0.5f, 1f);
            pbRt.anchoredPosition = new Vector2(0f, -198f);
            pourButton.onClick.AddListener(OnPourClicked);

            // Coffee Cup Canvas for Latte Art Paw Print (5 dots)
            GameObject cupCanvas = new GameObject("LatteCupCanvas");
            cupCanvas.transform.SetParent(dialog, false);
            RectTransform ccRt = cupCanvas.AddComponent<RectTransform>();
            ccRt.anchorMin = new Vector2(0.5f, 0f);
            ccRt.anchorMax = new Vector2(0.5f, 0f);
            ccRt.pivot = new Vector2(0.5f, 0f);
            ccRt.anchoredPosition = new Vector2(0f, 92f);
            ccRt.sizeDelta = new Vector2(210f, 180f);
            cupCanvas.AddComponent<Image>().color = new Color(0.32f, 0.20f, 0.13f, 0.98f);

            Vector2[] padPositions =
            {
                new Vector2(0f, -26f),   // Đệm lớn giữa bàn chân mèo
                new Vector2(-62f, 32f),  // Ngón 1
                new Vector2(-22f, 54f),  // Ngón 2
                new Vector2(22f, 54f),   // Ngón 3
                new Vector2(62f, 32f)    // Ngón 4
            };
            Vector2[] padSizes =
            {
                new Vector2(68f, 54f),
                new Vector2(34f, 34f),
                new Vector2(34f, 34f),
                new Vector2(34f, 34f),
                new Vector2(34f, 34f)
            };

            pawPadButtons.Clear();
            pawPadImages.Clear();

            for (int i = 0; i < padPositions.Length; i++)
            {
                Button dotBtn = UIModalBuilder.CreateButton(cupCanvas.transform, $"PawPad_{i}", "🐾", new Color(0.55f, 0.45f, 0.38f, 0.9f), padSizes[i], i == 0 ? 22f : 14f);
                RectTransform dRt = dotBtn.GetComponent<RectTransform>();
                dRt.anchoredPosition = padPositions[i];
                int capturedIdx = i;
                dotBtn.onClick.AddListener(() => OnPawDotClicked(capturedIdx));
                pawPadButtons.Add(dotBtn);
                pawPadImages.Add(dotBtn.GetComponent<Image>());
            }

            scoreText = UIModalBuilder.CreateText(dialog, "ScoreTxt", "", 15f, Color.white, FontStyles.Normal, TextAlignmentOptions.Center);
            RectTransform scRt = scoreText.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0f, 0f);
            scRt.anchorMax = new Vector2(1f, 0f);
            scRt.pivot = new Vector2(0.5f, 0f);
            scRt.anchoredPosition = new Vector2(0f, 52f);
            scRt.sizeDelta = new Vector2(-40f, 28f);

            Button skipBtn = UIModalBuilder.CreateButton(dialog, "SkipBtn", "⏩ Giao Ngay (1x)", new Color(0.35f, 0.40f, 0.50f), new Vector2(180f, 34f), 13f);
            RectTransform skRt = skipBtn.GetComponent<RectTransform>();
            skRt.anchorMin = new Vector2(0.5f, 0f);
            skRt.anchorMax = new Vector2(0.5f, 0f);
            skRt.pivot = new Vector2(0.5f, 0f);
            skRt.anchoredPosition = new Vector2(0f, 12f);
            skipBtn.onClick.AddListener(OnSkipMinigameClicked);

            windowRoot.SetActive(false);
        }
    }
}
