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
        private static void ResetStatic() => Instance = null;

        public static OpenWorldMinimapHUD EnsureCreated(Transform parentCanvas)
        {
            if (Instance != null) return Instance;
            if (parentCanvas == null) parentCanvas = UIModalBuilder.EnsureDynamicHudCanvas().transform;

            Transform existing = parentCanvas.Find("OpenWorld_MinimapHUD");
            if (existing != null)
            {
                Instance = existing.GetComponent<OpenWorldMinimapHUD>() ?? existing.gameObject.AddComponent<OpenWorldMinimapHUD>();
                return Instance;
            }

            GameObject root = new GameObject("OpenWorld_MinimapHUD");
            root.transform.SetParent(parentCanvas, false);
            Instance = root.AddComponent<OpenWorldMinimapHUD>();
            Instance.BuildUI(root);
            return Instance;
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

            // Player Arrow
            GameObject pObj = new GameObject("PlayerPin");
            pObj.transform.SetParent(mapCircle.transform, false);
            _playerArrow = pObj.AddComponent<RectTransform>();
            _playerArrow.sizeDelta = new Vector2(14f, 14f);
            Image pImg = pObj.AddComponent<Image>();
            pImg.sprite = UIArtPackGenerator.GetIcon(UIIconKind.Gacha);
            pImg.color = new Color(1f, 0.90f, 0.35f, 1f);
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
            cRt.sizeDelta = new Vector2(164f, 34f);

            Image cBg = clockObj.AddComponent<Image>();
            cBg.color = UIDesignTokens.Surface;
            UIRoundedSpriteHelper.ApplyPill(cBg);
            UIDesignTokens.ApplyBorder(clockObj, UIDesignTokens.Border, 1.2f);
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
            _clockIcon.color = UIDesignTokens.TextGold;
            _clockIcon.raycastTarget = false;

            _clockText = UIModalBuilder.CreateTMPText(clockObj.transform, "ClockTxt", "09:30 • Trưa Nắng", 11.5f, UIDesignTokens.TextPrimary, TextAlignmentOptions.MidlineLeft);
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
            Color meadow = new Color(0.36f, 0.52f, 0.34f, 1f);
            Color meadowHill = new Color(0.42f, 0.58f, 0.38f, 1f);
            Color sand = new Color(0.88f, 0.78f, 0.56f, 1f);
            Color foam = new Color(0.76f, 0.92f, 0.96f, 1f);
            Color sea = new Color(0.20f, 0.54f, 0.72f, 1f);
            Color curb = new Color(0.56f, 0.46f, 0.36f, 1f);
            Color road = new Color(0.84f, 0.76f, 0.62f, 1f);
            Color cafe = new Color(0.92f, 0.62f, 0.30f, 1f);
            Color sakura = new Color(0.90f, 0.62f, 0.76f, 1f);
            Color royal = new Color(0.88f, 0.84f, 0.74f, 1f);

            for (int y = 0; y < size; y++)
            {
                float nz = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float wave = Mathf.Sin(nz * 10f) * 0.025f;
                    float coastX = -0.74f + wave;

                    Color c = Color.Lerp(meadow, meadowHill, Mathf.Clamp01((nx + 0.3f) * 0.6f));
                    if (nx < coastX) c = sea;
                    else if (nx < coastX + 0.045f) c = Color.Lerp(sea, foam, (nx - coastX) / 0.045f);
                    else if (nx < -0.34f && nz < 0.36f) c = Color.Lerp(sand, c, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((nx + 0.40f) * 16f)));
                    else if (nx > 0.32f && nz > -0.26f && nz < 0.38f) c = sakura;
                    else if (nz < -0.36f && nx > -0.28f) c = royal;

                    float dMain = (nz > -0.58f && nz < 0.65f) ? Mathf.Abs(nx) : 1f;
                    float dCross = (nx > -0.78f && nx < 0.68f) ? Mathf.Abs(nz - 0.04f) : 1f;
                    float dEast = (nz > -0.45f && nz < 0.04f) ? Mathf.Abs(nx - 0.51f) : 1f;
                    float dWest = (nx > -0.45f && nx < -0.18f) ? Mathf.Abs((nz + 0.42f) - (-0.28f * (nx + 0.35f))) : 1f;
                    float dRoad = Mathf.Min(Mathf.Min(dMain, dCross), Mathf.Min(dEast, dWest));

                    if (dRoad < 0.078f)
                    {
                        float tRoad = 1f - Mathf.SmoothStep(0.055f, 0.078f, dRoad);
                        Color rc = dRoad > 0.058f ? curb : road;
                        c = Color.Lerp(c, rc, tRoad * 0.95f);
                    }

                    if (Mathf.Abs(nx) < 0.16f && nz > 0.52f && nz < 0.80f) c = cafe;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }
    }
}
