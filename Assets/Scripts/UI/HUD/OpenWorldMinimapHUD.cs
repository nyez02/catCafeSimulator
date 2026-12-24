using System.Collections.Generic;
using CatCafe.Core;
using CatCafe.Localization;
using CatCafe.Multiplayer;
using CatCafe.OpenWorld;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.UI
{
    /// <summary>
    /// Minimap Tròn Thế Giới Mở 164x164px + Đồng Hồ Ngày/Đêm xoay (Cozy Open-World 2026):
    /// - Dùng 2D Vector UI Markers (không dùng camera RenderTexture thứ 2) để đạt 0 chi phí GPU thêm trên WebGL & Mobile.
    /// - Hiển thị vị trí người chơi, đồng đội Co-op, 7 điểm nguyên liệu còn sẵn và đồng hồ thời khắc.
    /// - Nhấp vào Minimap để mở Hải Đồ Thế Giới Mở ([M]).
    /// </summary>
    public class OpenWorldMinimapHUD : MonoBehaviour
    {
        public static OpenWorldMinimapHUD Instance { get; private set; }

        private const float WorldHalfWidth = 68f;
        private const float WorldHalfDepth = 36f;
        private const float MapViewSize = 148f;

        private static Sprite _playerPointerSprite;
        private RectTransform _rootRt;
        private RectTransform _playerArrow;
        private Image _clockIcon;
        private TextMeshProUGUI _clockText;
        private readonly List<RectTransform> _foragePins = new List<RectTransform>();
        private readonly List<RectTransform> _allyPins = new List<RectTransform>();
        private readonly List<OpenWorldForageNode> _cachedNodes = new List<OpenWorldForageNode>();
        private float _nextRefreshTime;
        private float _nextNodeScanTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Instance = null;
            _playerPointerSprite = null;
        }

        public static OpenWorldMinimapHUD EnsureCreated(Transform parentCanvas)
        {
            if (Instance != null) return Instance;
            if (parentCanvas == null) parentCanvas = UIModalBuilder.EnsureDynamicHudCanvas().transform;

            Transform existing = parentCanvas.Find("OpenWorld_MinimapHUD");
            if (existing != null)
            {
                Instance = existing.GetComponent<OpenWorldMinimapHUD>() ?? existing.gameObject.AddComponent<OpenWorldMinimapHUD>();
                Instance.BindAndRefreshExisting(existing);
                return Instance;
            }

            GameObject root = new GameObject("OpenWorld_MinimapHUD");
            root.transform.SetParent(parentCanvas, false);
            Instance = root.AddComponent<OpenWorldMinimapHUD>();
            Instance.BuildUI(root);
            return Instance;
        }

        private void BindAndRefreshExisting(Transform root)
        {
            _rootRt = root.GetComponent<RectTransform>();
            RawImage mapRaw = root.Find("MapCircle/CartographyTex")?.GetComponent<RawImage>();
            if (mapRaw != null) mapRaw.texture = CreateTownCartographyTexture();

            Transform pTr = root.Find("MapCircle/PlayerPin");
            if (pTr != null)
            {
                _playerArrow = pTr.GetComponent<RectTransform>();
                _playerArrow.sizeDelta = new Vector2(18f, 18f);
                Image pImg = pTr.GetComponent<Image>();
                if (pImg != null)
                {
                    pImg.sprite = GetPlayerPointerSprite();
                    pImg.color = Color.white;
                }
            }

            Transform clockTr = root.Find("ClockPill");
            if (clockTr != null)
            {
                Image cBg = clockTr.GetComponent<Image>();
                if (cBg != null)
                {
                    cBg.color = new Color(0.11f, 0.075f, 0.055f, 0.86f);
                    UIRoundedSpriteHelper.ApplyPill(cBg);
                }
                _clockIcon = clockTr.Find("PhaseIcon")?.GetComponent<Image>();
                _clockText = clockTr.Find("ClockTxt")?.GetComponent<TextMeshProUGUI>();
                if (_clockText != null) _clockText.fontSize = 12.5f;
            }
        }

        private void BuildUI(GameObject root)
        {
            _rootRt = root.AddComponent<RectTransform>();
            _rootRt.anchorMin = new Vector2(0f, 0f);
            _rootRt.anchorMax = new Vector2(0f, 0f);
            _rootRt.pivot = new Vector2(0f, 0f);
            _rootRt.anchoredPosition = new Vector2(18f, 146f);
            _rootRt.sizeDelta = new Vector2(168f, 198f);

            // Circular Map Backdrop + Mask
            GameObject mapCircle = new GameObject("MapCircle");
            mapCircle.transform.SetParent(root.transform, false);
            RectTransform mcRt = mapCircle.AddComponent<RectTransform>();
            mcRt.anchorMin = new Vector2(0.5f, 1f);
            mcRt.anchorMax = new Vector2(0.5f, 1f);
            mcRt.pivot = new Vector2(0.5f, 1f);
            mcRt.anchoredPosition = Vector2.zero;
            mcRt.sizeDelta = new Vector2(MapViewSize, MapViewSize);

            Image maskImg = mapCircle.AddComponent<Image>();
            maskImg.sprite = UIRoundedSpriteHelper.GetRoundedSprite(48);
            maskImg.color = Color.white;
            Mask mask = mapCircle.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject mapTexObj = new GameObject("CartographyTex");
            mapTexObj.transform.SetParent(mapCircle.transform, false);
            RectTransform mtRt = mapTexObj.AddComponent<RectTransform>();
            mtRt.anchorMin = Vector2.zero;
            mtRt.anchorMax = Vector2.one;
            mtRt.sizeDelta = Vector2.zero;
            RawImage mapRaw = mapTexObj.AddComponent<RawImage>();
            mapRaw.texture = CreateTownCartographyTexture();
            mapRaw.raycastTarget = false;

            // Ornate Compass Ring Overlay
            GameObject ringObj = new GameObject("CompassRing");
            ringObj.transform.SetParent(root.transform, false);
            RectTransform rRt = ringObj.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 1f);
            rRt.anchorMax = new Vector2(0.5f, 1f);
            rRt.pivot = new Vector2(0.5f, 1f);
            rRt.anchoredPosition = new Vector2(0f, 6f);
            rRt.sizeDelta = new Vector2(MapViewSize + 12f, MapViewSize + 12f);
            Image ringImg = ringObj.AddComponent<Image>();
            ringImg.sprite = UIArtPackGenerator.GetMinimapRingSprite();
            ringImg.raycastTarget = false;

            // Directional Compass Pointer Marker (replaces gacha lantern icon)
            GameObject pObj = new GameObject("PlayerPin");
            pObj.transform.SetParent(mapCircle.transform, false);
            _playerArrow = pObj.AddComponent<RectTransform>();
            _playerArrow.sizeDelta = new Vector2(18f, 18f);
            Image pImg = pObj.AddComponent<Image>();
            pImg.sprite = GetPlayerPointerSprite();
            pImg.color = Color.white;
            pImg.raycastTarget = false;

            // Click overlay to open WorldMapUI
            Button openMapBtn = mapCircle.AddComponent<Button>();
            openMapBtn.transition = Selectable.Transition.None;
            openMapBtn.onClick.AddListener(() =>
            {
                SoundManager.Instance?.PlayClick();
                WorldMapUI.Toggle();
            });

            // Clock Pill under Minimap
            GameObject clockObj = new GameObject("ClockPill");
            clockObj.transform.SetParent(root.transform, false);
            RectTransform cRt = clockObj.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0f);
            cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = new Vector2(172f, 34f);

            Image cBg = clockObj.AddComponent<Image>();
            cBg.color = new Color(0.11f, 0.075f, 0.055f, 0.86f);
            UIRoundedSpriteHelper.ApplyPill(cBg);
            UIDesignTokens.ApplyBorder(clockObj, UIDesignTokens.Border, 1.1f);
            cBg.raycastTarget = false;

            GameObject iconObj = new GameObject("PhaseIcon");
            iconObj.transform.SetParent(clockObj.transform, false);
            RectTransform icRt = iconObj.AddComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0f, 0.5f);
            icRt.anchorMax = new Vector2(0f, 0.5f);
            icRt.pivot = new Vector2(0f, 0.5f);
            icRt.anchoredPosition = new Vector2(10f, 0f);
            icRt.sizeDelta = new Vector2(18f, 18f);
            _clockIcon = iconObj.AddComponent<Image>();
            _clockIcon.sprite = UIArtPackGenerator.GetIcon(UIIconKind.Sun);
            _clockIcon.color = Color.white;
            _clockIcon.raycastTarget = false;

            _clockText = UIModalBuilder.CreateTMPText(clockObj.transform, "ClockTxt", "09:30 • Trưa Nắng", 12.5f, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
            _clockText.fontStyle = FontStyles.Bold;
            _clockText.enableAutoSizing = true;
            _clockText.fontSizeMin = 12f;
            _clockText.fontSizeMax = 13f;
            RectTransform ctRt = _clockText.GetComponent<RectTransform>();
            ctRt.anchorMin = Vector2.zero;
            ctRt.anchorMax = Vector2.one;
            ctRt.offsetMin = new Vector2(32f, 2f);
            ctRt.offsetMax = new Vector2(-8f, -2f);
        }

        private void Update()
        {
            if (_rootRt == null || Time.unscaledTime < _nextRefreshTime) return;
            _nextRefreshTime = Time.unscaledTime + 0.1f; // 10Hz refresh (Zero-GC)

            if (Time.unscaledTime >= _nextNodeScanTime)
            {
                _nextNodeScanTime = Time.unscaledTime + 3f;
                RefreshCachedForageNodes();
            }

            UpdatePlayerMarker();
            UpdateForageMarkers();
            UpdateAllyMarkers();
            UpdateClockDisplay();
        }

        private void RefreshCachedForageNodes()
        {
            _cachedNodes.Clear();
            OpenWorldForageNode[] found = FindObjectsByType<OpenWorldForageNode>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null) _cachedNodes.Add(found[i]);
            }
        }

        private void UpdatePlayerMarker()
        {
            if (_playerArrow == null || PlayerMove.Instance == null) return;
            _playerArrow.anchoredPosition = WorldToMinimapPos(PlayerMove.Instance.transform.position);
            _playerArrow.localRotation = Quaternion.Euler(0f, 0f, -PlayerMove.Instance.transform.eulerAngles.y);
        }

        private void UpdateForageMarkers()
        {
            EnsurePoolSize(_foragePins, _cachedNodes.Count, _playerArrow != null ? _playerArrow.parent : transform, new Color(0.45f, 0.92f, 0.60f, 0.95f), 7f);
            for (int i = 0; i < _foragePins.Count; i++)
            {
                bool show = i < _cachedNodes.Count && _cachedNodes[i] != null && _cachedNodes[i].IsAvailable;
                _foragePins[i].gameObject.SetActive(show);
                if (show)
                {
                    _foragePins[i].anchoredPosition = WorldToMinimapPos(_cachedNodes[i].transform.position);
                }
            }
        }

        private void UpdateAllyMarkers()
        {
            var allies = NetworkPlayerController.ActivePlayers;
            EnsurePoolSize(_allyPins, allies.Count, _playerArrow != null ? _playerArrow.parent : transform, new Color(0.45f, 0.85f, 1f, 1f), 9f);
            for (int i = 0; i < _allyPins.Count; i++)
            {
                bool show = i < allies.Count && allies[i] != null && !allies[i].IsOwner;
                _allyPins[i].gameObject.SetActive(show);
                if (show)
                {
                    _allyPins[i].anchoredPosition = WorldToMinimapPos(allies[i].transform.position);
                }
            }
        }

        private void UpdateClockDisplay()
        {
            WorldTimeWeatherManager wt = WorldTimeWeatherManager.Instance;
            if (wt == null || _clockText == null) return;
            _clockText.text = $"{wt.GetFormattedClock()} • {wt.GetPhaseDisplayName()}";
            if (_clockIcon != null)
            {
                bool isNight = wt.CurrentPhase == WorldTimePhase.Night;
                _clockIcon.sprite = UIArtPackGenerator.GetIcon(isNight ? UIIconKind.Moon : UIIconKind.Sun);
                _clockIcon.color = isNight ? new Color(0.75f, 0.84f, 1f, 1f) : UIDesignTokens.TextGold;
            }
        }

        private static void EnsurePoolSize(List<RectTransform> pool, int target, Transform parent, Color col, float size)
        {
            while (pool.Count < target)
            {
                GameObject dot = new GameObject($"MapPin_{pool.Count}");
                dot.transform.SetParent(parent, false);
                dot.transform.SetAsFirstSibling();
                RectTransform rt = dot.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(size, size);
                Image img = dot.AddComponent<Image>();
                img.sprite = UIRoundedSpriteHelper.GetRoundedSprite(8);
                img.color = col;
                img.raycastTarget = false;
                pool.Add(rt);
            }
        }

        public static Vector2 WorldToMinimapPos(Vector3 worldPos)
        {
            float nx = Mathf.Clamp(worldPos.x / WorldHalfWidth, -1f, 1f);
            float nz = Mathf.Clamp((worldPos.z + 36f) / 48f, -1f, 1f);
            float half = MapViewSize * 0.44f;
            return new Vector2(nx * half, nz * half);
        }

        public static Texture2D CreateTownCartographyTexture()
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "TownCartography_Proc",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color32[] px = new Color32[size * size];
            // Warm parchment cartography palette
            Color sagePark = new Color(0.56f, 0.67f, 0.50f, 1f);
            Color sageHill = new Color(0.64f, 0.73f, 0.55f, 1f);
            Color warmSand = new Color(0.92f, 0.84f, 0.66f, 1f);
            Color seaFoam = new Color(0.84f, 0.93f, 0.91f, 1f);
            Color coastalTeal = new Color(0.38f, 0.66f, 0.70f, 1f);
            Color roadCurb = new Color(0.71f, 0.61f, 0.47f, 1f);
            Color creamRoad = new Color(0.94f, 0.88f, 0.75f, 1f);
            Color terracottaRoof = new Color(0.82f, 0.42f, 0.27f, 1f);
            Color terracottaRim = new Color(0.56f, 0.26f, 0.16f, 1f);
            Color sakuraPark = new Color(0.88f, 0.70f, 0.75f, 1f);
            Color parchmentPlaza = new Color(0.90f, 0.84f, 0.71f, 1f);
            Color edgeSepia = new Color(0.42f, 0.32f, 0.22f, 1f);

            for (int y = 0; y < size; y++)
            {
                float nz = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float wave = Mathf.Sin(nz * 10f) * 0.025f;
                    float coastX = -0.74f + wave;

                    Color c = Color.Lerp(sagePark, sageHill, Mathf.Clamp01((nx + 0.3f) * 0.6f));
                    if (nx < coastX) c = coastalTeal;
                    else if (nx < coastX + 0.048f) c = Color.Lerp(coastalTeal, seaFoam, (nx - coastX) / 0.048f);
                    else if (nx < -0.34f && nz < 0.36f) c = Color.Lerp(warmSand, c, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((nx + 0.40f) * 16f)));
                    else if (nx > 0.32f && nz > -0.26f && nz < 0.38f) c = sakuraPark;
                    else if (nz < -0.36f && nx > -0.28f) c = parchmentPlaza;

                    float dMain = (nz > -0.58f && nz < 0.65f) ? Mathf.Abs(nx) : 1f;
                    float dCross = (nx > -0.78f && nx < 0.68f) ? Mathf.Abs(nz - 0.04f) : 1f;
                    float dEast = (nz > -0.45f && nz < 0.04f) ? Mathf.Abs(nx - 0.51f) : 1f;
                    float dWest = (nx > -0.45f && nx < -0.18f) ? Mathf.Abs((nz + 0.42f) - (-0.28f * (nx + 0.35f))) : 1f;
                    float dRoad = Mathf.Min(Mathf.Min(dMain, dCross), Mathf.Min(dEast, dWest));

                    if (dRoad < 0.078f)
                    {
                        float tRoad = 1f - Mathf.SmoothStep(0.055f, 0.078f, dRoad);
                        Color rc = dRoad > 0.058f ? roadCurb : creamRoad;
                        c = Color.Lerp(c, rc, tRoad * 0.96f);
                    }

                    // Warm terracotta cafe roof with subtle roof eaves outline
                    if (Mathf.Abs(nx) < 0.17f && nz > 0.51f && nz < 0.81f)
                    {
                        bool isEave = Mathf.Abs(nx) > 0.145f || nz < 0.535f || nz > 0.785f;
                        c = isEave ? terracottaRim : terracottaRoof;
                    }

                    // Subtle antique parchment radial vignette
                    float rad = Mathf.Sqrt(nx * nx + nz * nz);
                    float vig = Mathf.SmoothStep(0.72f, 1.05f, rad) * 0.24f;
                    c = Color.Lerp(c, edgeSepia, vig);
                    c.a = 1f;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private static Sprite GetPlayerPointerSprite()
        {
            if (_playerPointerSprite != null) return _playerPointerSprite;
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Proc_PlayerCompassPointer",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color32[] px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - c) / c;
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x - c) / c);
                    // Upward-pointing compass chevron
                    float tipLimit = (0.82f - ny) * 0.52f;
                    float notchLimit = -0.34f + nx * 0.48f;
                    float dOuter = Mathf.Max(nx - tipLimit, Mathf.Max(ny - 0.82f, notchLimit - ny));
                    float rimA = Mathf.Clamp01((0.09f - dOuter) * 14f);
                    float fillA = Mathf.Clamp01((-dOuter) * 14f);

                    Color col = new Color(0.18f, 0.11f, 0.07f, rimA);
                    Color gold = Color.Lerp(new Color(0.95f, 0.72f, 0.26f, 1f), new Color(1f, 0.96f, 0.82f, 1f), Mathf.Clamp01(ny * 0.5f + 0.5f));
                    gold.a = fillA;
                    float outA = gold.a + col.a * (1f - gold.a);
                    Color finalCol = outA > 0.001f ? (gold * gold.a + col * col.a * (1f - gold.a)) / outA : Color.clear;
                    finalCol.a = outA;
                    px[y * size + x] = finalCol;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            _playerPointerSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _playerPointerSprite.name = "PlayerCompassPointer";
            return _playerPointerSprite;
        }
    }
}
