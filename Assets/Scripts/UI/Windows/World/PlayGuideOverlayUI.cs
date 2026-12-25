using System;
using CatCafe.Core;
using CatCafe.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.UI
{
    /// <summary>
    /// Bảng Hướng Dẫn Nhập Môn 5 Bước trực quan (100% thuần Hán Việt):
    /// - Tự động mở lần đầu khi vào CafeScene, có thể mở lại bất cứ lúc nào từ nút '?' trên TopHUD hoặc trong Thiết Lập.
    /// </summary>
    public class PlayGuideOverlayUI : MonoSingleton<PlayGuideOverlayUI>
    {
        private const string PREF_GUIDE_DISMISSED = "catcafe_play_guide_dismissed";

        [Serializable]
        private struct GuideStepData
        {
            public string keyPrefix;
            public string badge;
            public string title;
            public string summary;
            public string controlsHint;
            public Color accentColor;
        }

        private GameObject _root;
        private TextMeshProUGUI _stepBadgeText;
        private TextMeshProUGUI _stepTitleText;
        private TextMeshProUGUI _stepBodyText;
        private TextMeshProUGUI _stepControlsText;
        private Image _heroCardBg;
        private Button _prevBtn;
        private Button _nextBtn;
        private TextMeshProUGUI _nextBtnLabel;
        private Toggle _dontShowAgainToggle;
        private readonly Image[] _stepDots = new Image[5];
        private int _currentStep;

        private static readonly GuideStepData[] Steps =
        {
            new GuideStepData
            {
                keyPrefix = "guide.step1",
                badge = "BƯỚC 1 / 5  •  DI CHUYỂN & QUAN SÁT",
                title = "Làm Chủ Không Gian Trà Quán",
                summary = "Điều khiển nhân vật dạo bước quanh sảnh trà quán, quầy pha chế, khu Dưỡng Tâm Các và bước ra Phố Mèo Thế Giới Mở ngay trước cửa chính.",
                controlsHint = "PC: [WASD] / Phím Mũi Tên di chuyển  •  [Shift] Chạy nhanh  •  [Q/E] hoặc Chuột Phải xoay góc nhìn.\nDi động: Dùng cần điều khiển cảm ứng góc trái & nút Chạy.",
                accentColor = new Color(0.90f, 0.54f, 0.22f, 1f)
            },
            new GuideStepData
            {
                keyPrefix = "guide.step2",
                badge = "BƯỚC 2 / 5  •  PHA CHẾ & PHỤNG TRÀ",
                title = "Đón Thực Khách & Pha Chế Tinh Hoa",
                summary = "Khi khách ngồi vào bàn và gọi món, hãy đến gần quầy pha chế hoặc bàn khách để pha trà, cà phê thượng hạng, tích lũy Ngân Lượng và Danh Tiếng.",
                controlsHint = "Nhấn phím [E] hoặc bấm nút 'Phụng Trà Đón Khách' ở giữa cạnh dưới màn hình.\nMở 'Nâng Cấp Món' ở thanh trái để tăng giá trị từng thức uống.",
                accentColor = new Color(0.79f, 0.29f, 0.24f, 1f)
            },
            new GuideStepData
            {
                keyPrefix = "guide.step3",
                badge = "BƯỚC 3 / 5  •  CHĂM SÓC LINH MIÊU",
                title = "Nuôi Dưỡng & Kết Duyên Miêu Bảo",
                summary = "Đổ đầy bát thức ăn, vuốt ve mèo để tăng Tâm Trạng và nhận Ngọc Trảo. Mở 'Miêu Duyên Chiêu Triệu' để triệu hồi các bé Linh Miêu quý hiếm!",
                controlsHint = "Lại gần mèo bấm [E] hoặc dùng nút 'Vuốt Mèo' / 'Dưỡng Tâm Các' để chăm sóc, tắm Spa và nâng cấp Sao.",
                accentColor = new Color(0.61f, 0.45f, 0.81f, 1f)
            },
            new GuideStepData
            {
                keyPrefix = "guide.step4",
                badge = "BƯỚC 4 / 5  •  PHỐ MÈO & CHI NHÁNH",
                title = "Dạo Phố Mèo & Mở Rộng 5 Chi Nhánh",
                summary = "Bước qua cổng chính ra Phố Mèo Thế Giới Mở để săn nguyên liệu quý (Lá Trà, Cánh Hoa Anh Đào, Dừa Biển...) và chinh phục 25 thử thách 3 Sao.",
                controlsHint = "Phím tắt: [Tab] Thương Xá  •  [B] Bản Đồ 5 Chi Nhánh  •  [J] Ủy Thác Nhật Thường.\nĐập 'Hũ Tụ Bảo Chiêu Tài' ở góc dưới trái khi đầy để nhận thưởng lớn.",
                accentColor = new Color(0.24f, 0.56f, 0.41f, 1f)
            },
            new GuideStepData
            {
                keyPrefix = "guide.step5",
                badge = "BƯỚC 5 / 5  •  BẰNG HỮU & ĐỒNG TÂM",
                title = "Kết Giao Bằng Hữu & Đồng Tâm Hiệp Lực",
                summary = "Mở 'Hội Ngộ Bằng Hữu' để tạo phòng hoặc nhập mã phòng ghé thăm quán bạn bè. Cùng pha chế, vuốt ve mèo và chụp ảnh đôi để nhân đôi phần thưởng!",
                controlsHint = "Bấm nút trạng thái Online trên thanh trên cùng hoặc 'Bằng Hữu & Lễ Vật' ở góc dưới phải.\nCó thể mở lại bảng hướng dẫn này bất cứ lúc nào qua nút '?' trên thanh trên cùng.",
                accentColor = new Color(0.92f, 0.72f, 0.24f, 1f)
            }
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;

        protected override void OnSingletonAwake() { }

        private void OnEnable()
        {
            if (LocalizationManager.Instance != null)
                LocalizationManager.Instance.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            if (LocalizationManager.Instance != null)
                LocalizationManager.Instance.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged(string _) => RefreshStepView();

        public static void ShowIfFirstTime()
        {
            if (PlayerPrefs.GetInt(PREF_GUIDE_DISMISSED, 0) == 1) return;
            Show(0);
        }

        public static void Show(int startStep = 0)
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
                GameObject obj = new GameObject("PlayGuide_UI_System");
                obj.transform.SetParent(canvas.transform, false);
                Instance = obj.AddComponent<PlayGuideOverlayUI>();
            }
            Instance.Open(startStep);
        }

        public void Open(int startStep = 0)
        {
            BuildUIIfNeeded();
            _currentStep = Mathf.Clamp(startStep, 0, Steps.Length - 1);
            if (_dontShowAgainToggle != null)
            {
                _dontShowAgainToggle.isOn = PlayerPrefs.GetInt(PREF_GUIDE_DISMISSED, 0) == 1;
            }
            RefreshStepView();
            if (_root != null)
            {
                UIAnimationHelper.ShowModal(this, _root, null, 0.22f, 0.92f);
            }
        }

        public void Close()
        {
            if (_dontShowAgainToggle != null && _dontShowAgainToggle.isOn)
            {
                PlayerPrefs.SetInt(PREF_GUIDE_DISMISSED, 1);
                PlayerPrefs.Save();
            }
            if (_root != null)
            {
                UIAnimationHelper.HideModal(this, _root, null, 0.16f, 0.94f);
            }
        }

        private void BuildUIIfNeeded()
        {
            if (_root != null) return;

            Canvas canvas = UIModalBuilder.EnsureOverlayCanvas();
            var refs = UIModalBuilder.CreateScrollModal(
                canvas.transform,
                "PlayGuide_WindowRoot",
                LocalizationManager.Tr("guide.title", "HƯỚNG DẪN NHẬP MÔN TRÀ QUÁN"),
                new Vector2(760f, 520f),
                out _,
                withScrollContent: false);

            refs.titleText?.BindI18n("guide.title");
            _root = refs.root;
            refs.closeButton.onClick.RemoveAllListeners();
            refs.closeButton.onClick.AddListener(Close);

            Transform dialog = refs.dialog.transform;

            // Step indicator dots
            GameObject dotsRow = new GameObject("StepDotsRow");
            dotsRow.transform.SetParent(dialog, false);
            RectTransform drRt = dotsRow.AddComponent<RectTransform>();
            drRt.anchorMin = new Vector2(0.5f, 1f);
            drRt.anchorMax = new Vector2(0.5f, 1f);
            drRt.pivot = new Vector2(0.5f, 1f);
            drRt.anchoredPosition = new Vector2(0f, -74f);
            drRt.sizeDelta = new Vector2(220f, 16f);

            HorizontalLayoutGroup dotsHlg = dotsRow.AddComponent<HorizontalLayoutGroup>();
            dotsHlg.spacing = 10f;
            dotsHlg.childAlignment = TextAnchor.MiddleCenter;
            dotsHlg.childControlWidth = false;
            dotsHlg.childControlHeight = false;

            for (int i = 0; i < Steps.Length; i++)
            {
                GameObject dot = new GameObject($"Dot_{i}");
                dot.transform.SetParent(dotsRow.transform, false);
                dot.AddComponent<RectTransform>().sizeDelta = new Vector2(30f, 10f);
                Image dImg = dot.AddComponent<Image>();
                UIRoundedSpriteHelper.ApplyPill(dImg);
                _stepDots[i] = dImg;
            }

            // Hero card
            GameObject card = new GameObject("GuideHeroCard");
            card.transform.SetParent(dialog, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 0f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.offsetMin = new Vector2(24f, 110f);
            cRt.offsetMax = new Vector2(-24f, -102f);

            _heroCardBg = card.AddComponent<Image>();
            _heroCardBg.color = UIDesignTokens.SurfaceElevated;
            UIRoundedSpriteHelper.ApplyRounded(_heroCardBg, 20);
            UIDesignTokens.ApplyBorder(card, UIDesignTokens.Border, 1.5f);

            VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 18, 18);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _stepBadgeText = UIModalBuilder.CreateTMPText(card.transform, "StepBadge", "", 13f, UIDesignTokens.TextGold, TextAlignmentOptions.Left);
            _stepBadgeText.fontStyle = FontStyles.Bold;

            _stepTitleText = UIModalBuilder.CreateTMPText(card.transform, "StepTitle", "", 22f, UIDesignTokens.TextPrimary, TextAlignmentOptions.Left);
            _stepTitleText.fontStyle = FontStyles.Bold;
            _stepTitleText.textWrappingMode = TextWrappingModes.Normal;

            _stepBodyText = UIModalBuilder.CreateTMPText(card.transform, "StepBody", "", 15f, UIDesignTokens.TextSecondary, TextAlignmentOptions.Left);
            _stepBodyText.textWrappingMode = TextWrappingModes.Normal;

            GameObject hintBox = new GameObject("ControlsHintBox");
            hintBox.transform.SetParent(card.transform, false);
            Image hbImg = hintBox.AddComponent<Image>();
            hbImg.color = UIDesignTokens.SurfaceCard;
            UIRoundedSpriteHelper.ApplyRounded(hbImg, 14);
            UIDesignTokens.ApplyBorder(hintBox, UIDesignTokens.Border, 1f);

            VerticalLayoutGroup hVlg = hintBox.AddComponent<VerticalLayoutGroup>();
            hVlg.padding = new RectOffset(14, 14, 10, 10);
            hVlg.childControlWidth = true;
            hVlg.childControlHeight = true;
            hVlg.childForceExpandWidth = true;

            _stepControlsText = UIModalBuilder.CreateTMPText(hintBox.transform, "ControlsTxt", "", 14f, UIDesignTokens.TextGold, TextAlignmentOptions.Left);
            _stepControlsText.textWrappingMode = TextWrappingModes.Normal;

            // Bottom Footer (Don't show again + Prev/Next)
            BuildFooter(dialog);
        }

        private void BuildFooter(Transform dialog)
        {
            GameObject footer = new GameObject("GuideFooter");
            footer.transform.SetParent(dialog, false);
            RectTransform fRt = footer.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.pivot = new Vector2(0.5f, 0f);
            fRt.anchoredPosition = new Vector2(0f, 18f);
            fRt.sizeDelta = new Vector2(-48f, 76f);

            // Toggle "Không tự động hiện lại"
            GameObject toggleObj = new GameObject("DontShowAgainToggle");
            toggleObj.transform.SetParent(footer.transform, false);
            RectTransform tRt = toggleObj.AddComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = Vector2.zero;
            tRt.sizeDelta = new Vector2(0f, 24f);

            _dontShowAgainToggle = toggleObj.AddComponent<Toggle>();
            GameObject box = new GameObject("Box");
            box.transform.SetParent(toggleObj.transform, false);
            RectTransform bRt = box.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 0.5f);
            bRt.anchorMax = new Vector2(0f, 0.5f);
            bRt.pivot = new Vector2(0f, 0.5f);
            bRt.sizeDelta = new Vector2(20f, 20f);
            Image boxImg = box.AddComponent<Image>();
            boxImg.color = UIDesignTokens.SurfaceCard;
            UIRoundedSpriteHelper.ApplyRounded(boxImg, 6);
            UIDesignTokens.ApplyBorder(box, UIDesignTokens.Border, 1f);

            GameObject check = new GameObject("Check");
            check.transform.SetParent(box.transform, false);
            RectTransform ckRt = check.AddComponent<RectTransform>();
            ckRt.anchorMin = new Vector2(0.2f, 0.2f);
            ckRt.anchorMax = new Vector2(0.8f, 0.8f);
            ckRt.sizeDelta = Vector2.zero;
            Image ckImg = check.AddComponent<Image>();
            ckImg.color = UIDesignTokens.Success;
            UIRoundedSpriteHelper.ApplyRounded(ckImg, 4);

            _dontShowAgainToggle.targetGraphic = boxImg;
            _dontShowAgainToggle.graphic = ckImg;

            TextMeshProUGUI tLabel = UIModalBuilder.CreateTMPText(toggleObj.transform, "Label", LocalizationManager.Tr("guide.dont_show_again", "Không tự động mở lại vào lần đăng nhập sau"), 13f, UIDesignTokens.TextSecondary, TextAlignmentOptions.MidlineLeft);
            tLabel.BindI18n("guide.dont_show_again");
            tLabel.rectTransform.anchorMin = Vector2.zero;
            tLabel.rectTransform.anchorMax = Vector2.one;
            tLabel.rectTransform.offsetMin = new Vector2(28f, 0f);
            tLabel.rectTransform.offsetMax = Vector2.zero;

            // Nav Buttons
            GameObject btnRow = new GameObject("NavButtons");
            btnRow.transform.SetParent(footer.transform, false);
            RectTransform brRt = btnRow.AddComponent<RectTransform>();
            brRt.anchorMin = new Vector2(0f, 0f);
            brRt.anchorMax = new Vector2(1f, 0f);
            brRt.pivot = new Vector2(0.5f, 0f);
            brRt.anchoredPosition = Vector2.zero;
            brRt.sizeDelta = new Vector2(0f, 44f);

            HorizontalLayoutGroup hlg = btnRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            _prevBtn = UIModalBuilder.CreateButton(btnRow.transform, "Btn_Prev", LocalizationManager.Tr("guide.btn.prev", "Bước Trước"), UIDesignTokens.Neutral, new Vector2(200f, 44f), 15f);
            _prevBtn.GetComponentInChildren<TextMeshProUGUI>()?.BindI18n("guide.btn.prev");
            _prevBtn.onClick.AddListener(OnPrevClicked);

            _nextBtn = UIModalBuilder.CreateButton(btnRow.transform, "Btn_Next", LocalizationManager.Tr("guide.btn.next", "Tiếp Theo"), UIDesignTokens.Primary, new Vector2(280f, 44f), 15f);
            _nextBtnLabel = _nextBtn.GetComponentInChildren<TextMeshProUGUI>();
            _nextBtn.onClick.AddListener(OnNextClicked);
        }

        private void OnPrevClicked()
        {
            if (_currentStep <= 0) return;
            _currentStep--;
            SoundManager.Instance?.PlayClick();
            RefreshStepView();
        }

        private void OnNextClicked()
        {
            SoundManager.Instance?.PlayClick();
            if (_currentStep >= Steps.Length - 1)
            {
                PlayerPrefs.SetInt(PREF_GUIDE_DISMISSED, 1);
                PlayerPrefs.Save();
                Close();
                return;
            }
            _currentStep++;
            RefreshStepView();
        }

        private void RefreshStepView()
        {
            GuideStepData step = Steps[_currentStep];
            if (_stepBadgeText != null) _stepBadgeText.text = LocalizationManager.Tr(step.keyPrefix + ".badge", step.badge);
            if (_stepTitleText != null) _stepTitleText.text = LocalizationManager.Tr(step.keyPrefix + ".title", step.title);
            if (_stepBodyText != null) _stepBodyText.text = LocalizationManager.Tr(step.keyPrefix + ".summary", step.summary);
            if (_stepControlsText != null) _stepControlsText.text = LocalizationManager.Tr(step.keyPrefix + ".controls", step.controlsHint);
            if (_heroCardBg != null)
            {
                UIDesignTokens.ApplyBorder(_heroCardBg.gameObject, step.accentColor, 2f);
            }

            for (int i = 0; i < _stepDots.Length; i++)
            {
                if (_stepDots[i] != null)
                {
                    _stepDots[i].color = i == _currentStep ? step.accentColor : UIDesignTokens.Neutral;
                }
            }

            if (_prevBtn != null) _prevBtn.interactable = _currentStep > 0;
            if (_nextBtnLabel != null)
            {
                _nextBtnLabel.text = _currentStep >= Steps.Length - 1
                    ? LocalizationManager.Tr("guide.btn.finish", "Hoàn Tất & Bắt Đầu")
                    : LocalizationManager.Tr("guide.btn.next", "Tiếp Theo");
            }
        }
    }
}
