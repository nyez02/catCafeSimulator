using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CatCafe.Core;
using CatCafe.UI;
using CatCafe.Audio;
using CatCafe.Localization;
using CatCafe.Branches;

namespace CatCafe.Cinematics
{
    [Serializable]
    public class CutsceneShotData
    {
        public string shotId;
        public float duration = 2.5f;
        public float[] startPos = { 0f, 5f, -15f };
        public float[] endPos = { 0f, 4f, -10f };
        public float[] lookAt = { 0f, 1.2f, 0f };
        public float fov = 54f;
        public string subtitleKey;
        public string stingerSfx;
        public bool playConfetti;

        public Vector3 GetStartPos() => ToVec3(startPos, new Vector3(0f, 5f, -15f));
        public Vector3 GetEndPos() => ToVec3(endPos, new Vector3(0f, 4f, -10f));
        public Vector3 GetLookAt() => ToVec3(lookAt, Vector3.zero);

        private static Vector3 ToVec3(float[] arr, Vector3 fallback)
        {
            if (arr == null || arr.Length < 3) return fallback;
            return new Vector3(arr[0], arr[1], arr[2]);
        }
    }

    [Serializable]
    public class CutsceneSequenceData
    {
        public string id;
        public string titleKey;
        public string bgmMood;
        public List<CutsceneShotData> shots = new List<CutsceneShotData>();
    }

    [Serializable]
    public class CutsceneCatalogData
    {
        public List<CutsceneSequenceData> sequences = new List<CutsceneSequenceData>();
    }

    /// <summary>
    /// Đạo diễn Cutscene điện ảnh cho Unity 6 (Master Edit -> Shot List nạp từ Resources/Data/cutscenes.json).
    /// Quản lý 3 Cutscene chính: Intro Khai Trương Quán, Khai Trương Chi Nhánh Mới, và Mở Màn Tiệc Đêm Night Gala.
    /// Hiển thị Letterbox chuẩn Cozy Espresso Signature, phụ đề song ngữ Việt-Anh và nút Bỏ Qua [Esc / Space].
    /// </summary>
    public class CutsceneDirector : MonoSingleton<CutsceneDirector>
    {
        public const string IdIntroOpening = "intro_grand_opening";
        public const string IdBranchOpening = "branch_grand_opening";
        public const string IdNightGalaOpening = "night_gala_opening";

        public bool IsPlaying { get; private set; }
        public string CurrentSequenceId { get; private set; }

        public event Action<string> OnCutsceneStarted;
        public event Action<string> OnCutsceneFinished;

        private readonly Dictionary<string, CutsceneSequenceData> _catalog = new Dictionary<string, CutsceneSequenceData>();
        private Coroutine _playRoutine;

        // UI Letterbox Overlay (Cozy Espresso Signature)
        private GameObject _overlayRoot;
        private Canvas _overlayCanvas;
        private RectTransform _topBar;
        private RectTransform _bottomBar;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _subtitleText;
        private Button _skipButton;

        // Cached gameplay components paused during cutscene
        private Camera _mainCam;
        private CafeCameraController _cafeCamCtrl;
        private PlayerMove _playerMove;
        private bool _wasCafeCamCtrlEnabled;
        private bool _wasPlayerMoveEnabled;
        private float _savedFov = 60f;
        private string _dynamicTitleOverride;

        protected override void OnSingletonAwake()
        {
            LoadCatalog();
        }

        private void Start()
        {
            HookBranchEvents(true);
            // Tự phát Intro lần đầu khi người chơi mới mở quán (không tự chặn trong PlayMode test trừ khi được gọi)
            if (!Application.isBatchMode && PlayerPrefs.GetInt(GameConstants.Prefs.IntroCutscenePlayed, 0) == 0)
            {
                if (PlaySequence(IdIntroOpening))
                {
                    PlayerPrefs.SetInt(GameConstants.Prefs.IntroCutscenePlayed, 1);
                    PlayerPrefs.Save();
                }
            }
        }

        protected override void OnDestroy()
        {
            HookBranchEvents(false);
            base.OnDestroy();
        }

        private void Update()
        {
            if (!IsPlaying) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            {
                Skip();
            }
        }

        public void LoadCatalog()
        {
            _catalog.Clear();
            TextAsset asset = Resources.Load<TextAsset>(GameConstants.ResourcesPaths.CutscenesData);
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                try
                {
                    CutsceneCatalogData data = JsonUtility.FromJson<CutsceneCatalogData>(asset.text);
                    if (data != null && data.sequences != null)
                    {
                        for (int i = 0; i < data.sequences.Count; i++)
                        {
                            CutsceneSequenceData seq = data.sequences[i];
                            if (seq != null && !string.IsNullOrEmpty(seq.id))
                            {
                                _catalog[seq.id] = seq;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[CutsceneDirector] Lỗi nạp cutscenes.json: {ex.Message}");
                }
            }
        }

        public int SequenceCount => _catalog.Count;

        public CutsceneSequenceData GetSequence(string sequenceId)
        {
            if (_catalog.Count == 0) LoadCatalog();
            return (!string.IsNullOrEmpty(sequenceId) && _catalog.TryGetValue(sequenceId, out CutsceneSequenceData seq)) ? seq : null;
        }

        public bool PlaySequence(string sequenceId, string customTitle = null)
        {
            CutsceneSequenceData seq = GetSequence(sequenceId);
            if (seq == null || seq.shots == null || seq.shots.Count == 0) return false;

            if (IsPlaying)
            {
                StopAndRestore(invokeFinished: false);
            }

            _dynamicTitleOverride = customTitle;
            CurrentSequenceId = seq.id;
            IsPlaying = true;

            CaptureAndPauseGameplayRig();
            EnsureOverlayUI();
            SetOverlayVisible(true);
            UpdateTitleAndSubtitle(seq.titleKey, seq.shots[0].subtitleKey);

            if (!string.IsNullOrEmpty(seq.bgmMood) && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBranchMusic(seq.bgmMood);
            }

            OnCutsceneStarted?.Invoke(seq.id);
            _playRoutine = StartCoroutine(RunSequenceRoutine(seq));
            return true;
        }

        public void PlayIntroReplay()
        {
            PlaySequence(IdIntroOpening);
        }

        public void PlayBranchOpening(BranchDefinition branch)
        {
            if (branch == null) return;
            string prefKey = GameConstants.Prefs.BranchCutscenePrefix + branch.branchId;
            if (PlayerPrefs.GetInt(prefKey, 0) == 1) return;

            string seqId = branch.branchId switch
            {
                GameConstants.Branches.Sakura => "branch_open_sakura",
                GameConstants.Branches.Beach => "branch_open_beach",
                GameConstants.Branches.Royal => "branch_open_royal",
                GameConstants.Branches.Penthouse => "branch_open_penthouse",
                _ => IdBranchOpening
            };
            if (GetSequence(seqId) == null) seqId = IdBranchOpening;

            string header = LocalizationManager.Tr("cutscene.branch.title", "KHAI QUÁN CHI NHÁNH MỚI") + " — " + branch.branchName;
            if (PlaySequence(seqId, header))
            {
                PlayerPrefs.SetInt(prefKey, 1);
                PlayerPrefs.Save();
            }
        }

        public bool PlayFinaleIfMastered()
        {
            BranchProgressionManager bpm = BranchProgressionManager.Instance;
            if (bpm == null || bpm.GetTotalStarsEarned() < 75) return false;
            const string finalePref = "Cutscene_Finale_75Stars_Played";
            if (PlayerPrefs.GetInt(finalePref, 0) == 1) return false;
            if (PlaySequence("finale_mastery_epilogue"))
            {
                PlayerPrefs.SetInt(finalePref, 1);
                PlayerPrefs.Save();
                return true;
            }
            return false;
        }

        public void PlayNightGalaOpening()
        {
            PlaySequence(IdNightGalaOpening);
        }

        public void Skip()
        {
            if (!IsPlaying) return;
            AudioManager.Instance?.PlayClick();
            StopAndRestore(invokeFinished: true);
        }

        private IEnumerator RunSequenceRoutine(CutsceneSequenceData seq)
        {
            for (int i = 0; i < seq.shots.Count; i++)
            {
                CutsceneShotData shot = seq.shots[i];
                if (shot == null) continue;

                UpdateTitleAndSubtitle(seq.titleKey, shot.subtitleKey);
                TriggerShotStinger(shot.stingerSfx);
                if (shot.playConfetti && CatVFXManager.Instance != null)
                {
                    CatVFXManager.Instance.PlayConfetti(shot.GetLookAt() + Vector3.up * 1.5f);
                }

                float dur = Mathf.Max(0.4f, shot.duration);
                float elapsed = 0f;
                Vector3 startPos = shot.GetStartPos();
                Vector3 endPos = shot.GetEndPos();
                Vector3 lookTarget = shot.GetLookAt();
                float startFov = _mainCam != null ? _mainCam.fieldOfView : shot.fov;
                float targetFov = Mathf.Clamp(shot.fov, 30f, 75f);

                while (elapsed < dur)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / dur);
                    // Smoothstep cubic easing
                    float eased = t * t * (3f - 2f * t);

                    if (_mainCam != null)
                    {
                        _mainCam.transform.position = Vector3.Lerp(startPos, endPos, eased);
                        _mainCam.transform.LookAt(lookTarget);
                        _mainCam.fieldOfView = Mathf.Lerp(startFov, targetFov, eased);
                    }
                    yield return null;
                }
            }

            StopAndRestore(invokeFinished: true);
        }

        private void StopAndRestore(bool invokeFinished)
        {
            if (_playRoutine != null)
            {
                StopCoroutine(_playRoutine);
                _playRoutine = null;
            }

            string finishedId = CurrentSequenceId;
            IsPlaying = false;
            CurrentSequenceId = null;
            _dynamicTitleOverride = null;

            SetOverlayVisible(false);
            RestoreGameplayRig();

            if (invokeFinished && !string.IsNullOrEmpty(finishedId))
            {
                OnCutsceneFinished?.Invoke(finishedId);
                if (finishedId == IdIntroOpening)
                {
                    CatCafe.UI.PlayGuideOverlayUI.ShowIfFirstTime();
                }
            }
        }

        private void CaptureAndPauseGameplayRig()
        {
            _mainCam = Camera.main;
            if (_mainCam != null)
            {
                _savedFov = _mainCam.fieldOfView;
                _cafeCamCtrl = _mainCam.GetComponent<CafeCameraController>();
                if (_cafeCamCtrl != null)
                {
                    _wasCafeCamCtrlEnabled = _cafeCamCtrl.enabled;
                    _cafeCamCtrl.enabled = false;
                }
            }

            _playerMove = PlayerMove.Instance;
            if (_playerMove != null)
            {
                _wasPlayerMoveEnabled = _playerMove.enabled;
                _playerMove.enabled = false;
            }
        }

        private void RestoreGameplayRig()
        {
            if (_mainCam != null)
            {
                _mainCam.fieldOfView = _savedFov;
            }
            if (_cafeCamCtrl != null)
            {
                _cafeCamCtrl.enabled = _wasCafeCamCtrlEnabled;
            }
            if (_playerMove != null)
            {
                _playerMove.enabled = _wasPlayerMoveEnabled;
            }
        }

        private void TriggerShotStinger(string stinger)
        {
            if (string.IsNullOrEmpty(stinger) || AudioManager.Instance == null) return;
            switch (stinger.ToLowerInvariant())
            {
                case "doorbell": AudioManager.Instance.PlayDoorbell(); break;
                case "coffee": AudioManager.Instance.PlayCoffeeMachine(); break;
                case "meow": AudioManager.Instance.PlayCatMeow(); break;
                case "chest": AudioManager.Instance.PlayChestOpen(); break;
                case "coin": AudioManager.Instance.PlayCoin(); break;
            }
        }

        private void HookBranchEvents(bool bind)
        {
            BranchProgressionManager bpm = BranchProgressionManager.Instance;
            if (bpm == null) return;
            bpm.OnBranchChanged -= HandleBranchChanged;
            bpm.OnNightGalaChanged -= HandleNightGalaChanged;
            if (bind)
            {
                bpm.OnBranchChanged += HandleBranchChanged;
                bpm.OnNightGalaChanged += HandleNightGalaChanged;
            }
        }

        private void HandleBranchChanged(BranchDefinition branch)
        {
            if (Application.isBatchMode || branch == null) return;
            if (branch.branchId == GameConstants.Branches.Vintage) return;
            PlayBranchOpening(branch);
        }

        private void HandleNightGalaChanged(bool active)
        {
            if (Application.isBatchMode || !active) return;
            PlayNightGalaOpening();
        }

        private void EnsureOverlayUI()
        {
            if (_overlayRoot != null) return;

            _overlayRoot = new GameObject("Cutscene_Letterbox_Canvas");
            _overlayCanvas = _overlayRoot.AddComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = UIDesignTokens.LayerModal + 5;

            CanvasScaler scaler = _overlayRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _overlayRoot.AddComponent<GraphicRaycaster>();

            // Top Letterbox Bar (Cozy Espresso Dark)
            GameObject topObj = new GameObject("TopLetterbox");
            topObj.transform.SetParent(_overlayRoot.transform, false);
            _topBar = topObj.AddComponent<RectTransform>();
            _topBar.anchorMin = new Vector2(0f, 0.90f);
            _topBar.anchorMax = Vector2.one;
            _topBar.offsetMin = Vector2.zero;
            _topBar.offsetMax = Vector2.zero;
            Image topImg = topObj.AddComponent<Image>();
            topImg.color = UIDesignTokens.SurfaceInput;
            topImg.raycastTarget = false;

            // Title text in top bar
            _titleText = UIModalBuilder.CreateTMPText(topObj.transform, "CutsceneTitle", "", UIDesignTokens.FontHeading, UIDesignTokens.TextGold, TextAlignmentOptions.Left);
            _titleText.fontStyle = FontStyles.Bold;
            RectTransform tRt = _titleText.rectTransform;
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(48f, 0f);
            tRt.offsetMax = new Vector2(-240f, 0f);

            // Skip Button (top-right, Cozy Espresso Primary/Neutral with UIButtonMotion)
            string skipLabel = LocalizationManager.Tr("cutscene.skip", "Bỏ Qua [Esc]");
            _skipButton = UIModalBuilder.CreateButton(topObj.transform, "SkipCutsceneBtn", skipLabel, UIDesignTokens.Neutral, new Vector2(184f, 48f), UIDesignTokens.FontBody);
            RectTransform skipRt = _skipButton.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(1f, 0.5f);
            skipRt.anchorMax = new Vector2(1f, 0.5f);
            skipRt.pivot = new Vector2(1f, 0.5f);
            skipRt.anchoredPosition = new Vector2(-36f, 0f);
            _skipButton.onClick.AddListener(Skip);

            // Bottom Letterbox Bar + Gold Hairline Top Divider + Subtitle
            GameObject botObj = new GameObject("BottomLetterbox");
            botObj.transform.SetParent(_overlayRoot.transform, false);
            _bottomBar = botObj.AddComponent<RectTransform>();
            _bottomBar.anchorMin = Vector2.zero;
            _bottomBar.anchorMax = new Vector2(1f, 0.14f);
            _bottomBar.offsetMin = Vector2.zero;
            _bottomBar.offsetMax = Vector2.zero;
            Image botImg = botObj.AddComponent<Image>();
            botImg.color = UIDesignTokens.SurfaceInput;
            botImg.raycastTarget = false;

            GameObject lineObj = new GameObject("GoldDivider");
            lineObj.transform.SetParent(botObj.transform, false);
            RectTransform lRt = lineObj.AddComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0f, 1f);
            lRt.anchorMax = new Vector2(1f, 1f);
            lRt.pivot = new Vector2(0.5f, 1f);
            lRt.sizeDelta = new Vector2(0f, 2f);
            Image lineImg = lineObj.AddComponent<Image>();
            lineImg.color = UIDesignTokens.Border;
            lineImg.raycastTarget = false;

            _subtitleText = UIModalBuilder.CreateTMPText(botObj.transform, "CutsceneSubtitle", "", UIDesignTokens.FontHeading, UIDesignTokens.TextPrimary, TextAlignmentOptions.Center);
            RectTransform sRt = _subtitleText.rectTransform;
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(80f, 10f);
            sRt.offsetMax = new Vector2(-80f, -10f);
        }

        private void UpdateTitleAndSubtitle(string titleKey, string subtitleKey)
        {
            if (_titleText != null)
            {
                _titleText.text = !string.IsNullOrEmpty(_dynamicTitleOverride)
                    ? _dynamicTitleOverride
                    : LocalizationManager.Tr(titleKey, "TIỂU QUÁN MIÊU TRÀ");
            }
            if (_subtitleText != null)
            {
                _subtitleText.text = LocalizationManager.Tr(subtitleKey, "");
            }
        }

        private void SetOverlayVisible(bool visible)
        {
            if (_overlayRoot != null)
            {
                _overlayRoot.SetActive(visible);
            }
        }
    }
}
