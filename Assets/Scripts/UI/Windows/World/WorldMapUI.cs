using System.Collections.Generic;
using CatCafe.Audio;
using CatCafe.Localization;
using CatCafe.OpenWorld;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.UI
{
    /// <summary>
    /// Hải Đồ Phố Mèo Thế Giới Mở Toàn Màn Hình ([M] hoặc nhấp Minimap):
    /// - Phong cách bản đồ cổ điển giấy da ấm & mực nâu Espresso (Vintage Parchment Cartography).
    /// - Hỗ trợ Dịch Chuyển Tức Thời (Fast Travel) miễn phí đến 5 điểm mốc chính kèm vòng sáng vàng kim.
    /// </summary>
    public class WorldMapUI : MonoBehaviour
    {
        public static WorldMapUI Instance { get; private set; }

        private struct MapWaypoint
        {
            public string key;
            public string fallbackName;
            public string fallbackDesc;
            public Vector3 worldPos;
        }

        private GameObject _root;
        private RectTransform _dialogRt;
        private TextMeshProUGUI _selectedInfoText;
        private RectTransform _playerPin;
        private readonly List<RectTransform> _foragePins = new List<RectTransform>();
        private readonly List<Image> _pinBackgrounds = new List<Image>();
        private readonly List<Outline> _pinRings = new List<Outline>();
        private readonly List<TextMeshProUGUI> _pinLabels = new List<TextMeshProUGUI>();
        private bool _showForageLayer = true;
        private int _selectedIndex = 0;
        private MapWaypoint _selectedWaypoint;
        private static Texture2D _cachedParchmentMap;

        private static readonly MapWaypoint[] Waypoints = new MapWaypoint[]
        {
            new MapWaypoint { key = "map.wp_cafe", fallbackName = "Tiểu Quán Trà Quán", fallbackDesc = "Sảnh pha chế, đón khách và Dưỡng Tâm Các (Tầng 1).", worldPos = new Vector3(0f, 0.1f, -2f) },
            new MapWaypoint { key = "map.wp_plaza", fallbackName = "Quảng Trường Mèo Vàng", fallbackDesc = "Ngã tư Phố Mèo, Biển Chỉ Đường & Đài Lưu Ảnh Đôi (Tầng 1).", worldPos = new Vector3(0f, 0.1f, -26f) },
            new MapWaypoint { key = "map.wp_sakura", fallbackName = "Đồi Trà Anh Đào", fallbackDesc = "Đồi cao (+1.8m) qua Cổng Torii với lá trà & hoa anh đào.", worldPos = new Vector3(41f, 1.9f, -34f) },
            new MapWaypoint { key = "map.wp_beach", fallbackName = "Bờ Biển Hoàng Hôn", fallbackDesc = "Bãi cát thấp (-1.2m) & Cầu Tàu gỗ hướng ra biển.", worldPos = new Vector3(-42f, -1.1f, -34f) },
            new MapWaypoint { key = "map.wp_tower", fallbackName = "Tháp Vân Đỉnh", fallbackDesc = "Sân thượng Hoàng Gia cao nhất (+3.6m) ngắm toàn cảnh Phố Mèo.", worldPos = new Vector3(28f, 3.7f, -62f) }
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Instance = null;
            _cachedParchmentMap = null;
        }

        public static void Toggle()
        {
            if (Instance != null && Instance._root != null && Instance._root.activeSelf)
            {
                Instance.Hide();
            }
            else
            {
                Show();
            }
        }

        public static void Show()
        {
            if (Instance == null)
            {
                Canvas canvas = UIModalBuilder.EnsureFullscreenMenuCanvas();
                GameObject host = new GameObject("WorldMap_Controller");
                host.transform.SetParent(canvas.transform, false);
                Instance = host.AddComponent<WorldMapUI>();
            }
            Instance.BuildIfNeeded();
            Instance.RefreshDynamicPins();
            Instance._root.transform.SetAsLastSibling();
            UIAnimationHelper.ShowModal(Instance, Instance._root, Instance._dialogRt);
            UIAnimationHelper.AttachButtonMotion(Instance._root);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        private void BuildIfNeeded()
        {
            if (_root != null) return;
            Canvas canvas = UIModalBuilder.EnsureFullscreenMenuCanvas();
            var refs = UIModalBuilder.CreateScrollModal(
                canvas.transform,
                "WorldMap_FullscreenRoot",
                LocalizationManager.Tr("map.title", "HẢI ĐỒ PHỐ MÈO THẾ GIỚI MỞ"),
                new Vector2(1020f, 620f),
                out _,
                withScrollContent: false);

            _root = refs.root;
            _dialogRt = refs.dialog.GetComponent<RectTransform>();
            refs.closeButton.onClick.AddListener(Hide);

            GameObject body = new GameObject("MapBody");
            body.transform.SetParent(refs.dialog.transform, false);
            RectTransform bRt = body.AddComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(20f, 20f);
            bRt.offsetMax = new Vector2(-20f, -74f);

            // Left: Vintage Parchment Map Frame (66%)
            GameObject mapFrame = new GameObject("MapFrame");
            mapFrame.transform.SetParent(body.transform, false);
            RectTransform mfRt = mapFrame.AddComponent<RectTransform>();
            mfRt.anchorMin = new Vector2(0f, 0f);
            mfRt.anchorMax = new Vector2(0.67f, 1f);
            mfRt.sizeDelta = Vector2.zero;
            Image mfBg = mapFrame.AddComponent<Image>();
            mfBg.color = UIDesignTokens.SurfaceElevated;
            UIRoundedSpriteHelper.ApplyRounded(mfBg, 18);
            UIDesignTokens.ApplyBorder(mapFrame, UIDesignTokens.Border, 1.8f);

            GameObject texObj = new GameObject("Cartography");
            texObj.transform.SetParent(mapFrame.transform, false);
            RectTransform tRt = texObj.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(12f, 12f);
            tRt.offsetMax = new Vector2(-12f, -12f);
            RawImage raw = texObj.AddComponent<RawImage>();
            raw.texture = GetOrCreateVintageCartographyTexture();
            raw.raycastTarget = false;
            UIDesignTokens.ApplyBorder(texObj, new Color(0.32f, 0.22f, 0.14f, 0.85f), 2f);

            BuildWaypointPins(texObj.transform);

            // Player marker (warm gold pin on espresso base)
            GameObject pPinObj = new GameObject("PlayerMapPin");
            pPinObj.transform.SetParent(texObj.transform, false);
            _playerPin = pPinObj.AddComponent<RectTransform>();
            _playerPin.sizeDelta = new Vector2(22f, 22f);
            Image ppBg = pPinObj.AddComponent<Image>();
            ppBg.sprite = UIRoundedSpriteHelper.GetRoundedSprite(14);
            ppBg.color = UIDesignTokens.Surface;
            UIDesignTokens.ApplyBorder(pPinObj, UIDesignTokens.TextGold, 2f);
            ppBg.raycastTarget = false;

            GameObject pDotObj = new GameObject("PlayerDot");
            pDotObj.transform.SetParent(pPinObj.transform, false);
            RectTransform pdRt = pDotObj.AddComponent<RectTransform>();
            pdRt.anchorMin = new Vector2(0.22f, 0.22f);
            pdRt.anchorMax = new Vector2(0.78f, 0.78f);
            pdRt.sizeDelta = Vector2.zero;
            Image ppImg = pDotObj.AddComponent<Image>();
            ppImg.sprite = UIArtPackGenerator.GetIcon(UIIconKind.Gacha);
            ppImg.color = UIDesignTokens.TextGold;
            ppImg.raycastTarget = false;

            // Right: Details, Filter & Fast Travel (31%)
            BuildRightSidebar(body.transform);
            SelectWaypoint(0);
        }

        private void BuildWaypointPins(Transform mapContainer)
        {
            _pinBackgrounds.Clear();
            _pinRings.Clear();
            _pinLabels.Clear();

            for (int i = 0; i < Waypoints.Length; i++)
            {
                int capturedIdx = i;
                MapWaypoint wp = Waypoints[i];
                Vector2 norm = new Vector2(
                    Mathf.Clamp((wp.worldPos.x / 68f + 1f) * 0.5f, 0.12f, 0.88f),
                    Mathf.Clamp(((wp.worldPos.z + 36f) / 48f + 1f) * 0.5f, 0.10f, 0.90f));

                Button pinBtn = UIModalBuilder.CreateButton(
                    mapContainer,
                    $"WP_{i}",
                    LocalizationManager.Tr(wp.key, wp.fallbackName),
                    UIDesignTokens.Surface,
                    new Vector2(156f, 36f),
                    12.5f);
                RectTransform pRt = pinBtn.GetComponent<RectTransform>();
                pRt.anchorMin = norm;
                pRt.anchorMax = norm;
                pRt.pivot = new Vector2(0.5f, 0.5f);
                pRt.anchoredPosition = Vector2.zero;

                Image bg = pinBtn.GetComponent<Image>();
                Outline ring = pinBtn.GetComponent<Outline>();
                if (ring == null) ring = pinBtn.gameObject.AddComponent<Outline>();
                TextMeshProUGUI lbl = pinBtn.GetComponentInChildren<TextMeshProUGUI>();

                _pinBackgrounds.Add(bg);
                _pinRings.Add(ring);
                _pinLabels.Add(lbl);

                pinBtn.onClick.AddListener(() => SelectWaypoint(capturedIdx));
            }
        }

        private void BuildRightSidebar(Transform body)
        {
            GameObject side = new GameObject("MapSidebar");
            side.transform.SetParent(body, false);
            RectTransform sRt = side.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.69f, 0f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.sizeDelta = Vector2.zero;
            Image sBg = side.AddComponent<Image>();
            sBg.color = UIDesignTokens.SurfaceElevated;
            UIRoundedSpriteHelper.ApplyRounded(sBg, 18);
            UIDesignTokens.ApplyBorder(side, UIDesignTokens.Border, 1.5f);

            VerticalLayoutGroup vlg = side.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 16, 16);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            _selectedInfoText = UIModalBuilder.CreateTMPText(side.transform, "SelectedInfo", "", 14f, UIDesignTokens.TextPrimary, TextAlignmentOptions.TopLeft);
            _selectedInfoText.gameObject.AddComponent<LayoutElement>().preferredHeight = 172f;

            Button filterBtn = UIModalBuilder.CreateButton(side.transform, "FilterForageBtn", LocalizationManager.Tr("map.toggle_forage", "Ẩn/Hiện Điểm Nguyên Liệu"), UIDesignTokens.Secondary, new Vector2(0f, 44f), 13.5f);
            filterBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            filterBtn.onClick.AddListener(() =>
            {
                _showForageLayer = !_showForageLayer;
                RefreshDynamicPins();
            });

            Button tpBtn = UIModalBuilder.CreateButton(side.transform, "FastTravelBtn", LocalizationManager.Tr("map.fast_travel", "Dịch Chuyển Tức Thời"), UIDesignTokens.Primary, new Vector2(0f, 48f), 15f);
            tpBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            tpBtn.onClick.AddListener(ExecuteFastTravel);
        }

        private void SelectWaypoint(int index)
        {
            _selectedIndex = Mathf.Clamp(index, 0, Waypoints.Length - 1);
            _selectedWaypoint = Waypoints[_selectedIndex];

            for (int i = 0; i < _pinBackgrounds.Count; i++)
            {
                bool active = i == _selectedIndex;
                if (_pinBackgrounds[i] != null)
                {
                    _pinBackgrounds[i].color = active ? UIDesignTokens.Primary : UIDesignTokens.Surface;
                }
                if (_pinRings[i] != null)
                {
                    _pinRings[i].effectColor = active ? UIDesignTokens.TextGold : UIDesignTokens.Border;
                    _pinRings[i].effectDistance = active ? new Vector2(2.4f, -2.4f) : new Vector2(1.2f, -1.2f);
                }
                if (_pinLabels[i] != null)
                {
                    _pinLabels[i].color = active ? UIDesignTokens.TextPrimary : UIDesignTokens.TextGold;
                }
            }

            if (_selectedInfoText != null)
            {
                string title = LocalizationManager.Tr(_selectedWaypoint.key, _selectedWaypoint.fallbackName);
                _selectedInfoText.text = $"<b><color=#FFD966>{title}</color></b>\n\n{_selectedWaypoint.fallbackDesc}\n\n<color=#D8C3AE>{LocalizationManager.Tr("map.free_travel_hint", "Miễn phí Dịch Chuyển Tức Thời giữa mọi địa danh Phố Mèo.")}</color>";
            }
        }

        private void ExecuteFastTravel()
        {
            if (PlayerMove.Instance == null) return;
            CharacterController cc = PlayerMove.Instance.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            PlayerMove.Instance.transform.position = _selectedWaypoint.worldPos;
            if (cc != null) cc.enabled = true;

            AudioManager.Instance?.PlayCoin();
            ToastManager.Instance?.ShowToast(
                string.Format(LocalizationManager.Tr("map.arrived_fmt", "Đã dịch chuyển tới {0}!"), LocalizationManager.Tr(_selectedWaypoint.key, _selectedWaypoint.fallbackName)),
                "", UIDesignTokens.Success);
            Hide();
        }

        private void RefreshDynamicPins()
        {
            if (_playerPin != null && PlayerMove.Instance != null)
            {
                Vector3 pos = PlayerMove.Instance.transform.position;
                Vector2 norm = new Vector2(Mathf.Clamp((pos.x / 68f + 1f) * 0.5f, 0.04f, 0.96f), Mathf.Clamp(((pos.z + 36f) / 48f + 1f) * 0.5f, 0.04f, 0.96f));
                _playerPin.anchorMin = norm;
                _playerPin.anchorMax = norm;
                _playerPin.anchoredPosition = Vector2.zero;
            }

            if (_playerPin == null || _playerPin.parent == null) return;
            OpenWorldForageNode[] nodes = FindObjectsByType<OpenWorldForageNode>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            while (_foragePins.Count < nodes.Length)
            {
                GameObject dot = new GameObject($"MapForage_{_foragePins.Count}");
                dot.transform.SetParent(_playerPin.parent, false);
                dot.transform.SetAsFirstSibling();
                RectTransform rt = dot.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(12f, 12f);
                Image img = dot.AddComponent<Image>();
                img.sprite = UIRoundedSpriteHelper.GetRoundedSprite(8);
                img.color = UIDesignTokens.Secondary;
                UIDesignTokens.ApplyBorder(dot, UIDesignTokens.Surface, 1f);
                img.raycastTarget = false;
                _foragePins.Add(rt);
            }

            for (int i = 0; i < _foragePins.Count; i++)
            {
                bool active = _showForageLayer && i < nodes.Length && nodes[i] != null && nodes[i].IsAvailable;
                _foragePins[i].gameObject.SetActive(active);
                if (active)
                {
                    Vector3 p = nodes[i].transform.position;
                    Vector2 norm = new Vector2(Mathf.Clamp((p.x / 68f + 1f) * 0.5f, 0.05f, 0.95f), Mathf.Clamp(((p.z + 36f) / 48f + 1f) * 0.5f, 0.05f, 0.95f));
                    _foragePins[i].anchorMin = norm;
                    _foragePins[i].anchorMax = norm;
                    _foragePins[i].anchoredPosition = Vector2.zero;
                }
            }
        }

        /// <summary>
        /// Tạo bản đồ minh họa cổ điển (Vintage Parchment & Sepia Ink):
        /// biển xanh ngọc trầm, đất liền giấy da kem ấm, đường phố nâu sepia và viền cổ điển.
        /// </summary>
        private static Texture2D GetOrCreateVintageCartographyTexture()
        {
            if (_cachedParchmentMap != null) return _cachedParchmentMap;

            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "VintageParchmentCartography_Proc",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] px = new Color32[size * size];
            Color oceanDeep = new Color(0.20f, 0.34f, 0.39f, 1f);     // Muted deep ocean teal
            Color oceanShallow = new Color(0.30f, 0.46f, 0.50f, 1f);  // Soft coastal teal
            Color shoreline = new Color(0.76f, 0.72f, 0.60f, 1f);     // Warm parchment foam
            Color beachSand = new Color(0.87f, 0.79f, 0.64f, 1f);     // Soft warm sand
            Color parchment = new Color(0.90f, 0.84f, 0.72f, 1f);     // Warm cream parchment
            Color highland = new Color(0.84f, 0.78f, 0.66f, 1f);      // Subtle elevation shade
            Color sakuraTint = new Color(0.87f, 0.75f, 0.71f, 1f);    // Muted dusty rose parchment
            Color royalTerrace = new Color(0.83f, 0.77f, 0.65f, 1f);  // Aged ivory stone
            Color roadInk = new Color(0.45f, 0.33f, 0.23f, 1f);       // Dark sepia ink border
            Color roadFill = new Color(0.73f, 0.62f, 0.48f, 1f);      // Warm sepia road
            Color cafeRoof = new Color(0.38f, 0.24f, 0.15f, 1f);      // Espresso landmark
            Color cafeGold = new Color(0.85f, 0.65f, 0.34f, 1f);      // Gold landmark trim
            Color gridInk = new Color(0.42f, 0.31f, 0.21f, 1f);       // Faint cartographic grid

            for (int y = 0; y < size; y++)
            {
                float nz = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float wave = Mathf.Sin(nz * 9f) * 0.025f + Mathf.Cos(nz * 17f) * 0.01f;
                    float coastX = -0.68f + wave;

                    // Subtle organic parchment grain
                    float grain = (Mathf.Sin(nx * 53f + nz * 31f) * Mathf.Cos(nx * 29f - nz * 47f)) * 0.018f;

                    Color c;
                    if (nx < coastX)
                    {
                        float depthT = Mathf.Clamp01((coastX - nx) * 2.6f);
                        c = Color.Lerp(oceanShallow, oceanDeep, depthT);
                    }
                    else if (nx < coastX + 0.045f)
                    {
                        c = Color.Lerp(oceanShallow, shoreline, (nx - coastX) / 0.045f);
                    }
                    else
                    {
                        c = Color.Lerp(parchment, highland, Mathf.Clamp01((nx + 0.25f) * 0.55f));
                        if (nx < -0.34f && nz < 0.38f)
                        {
                            c = Color.Lerp(beachSand, c, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((nx + 0.42f) * 12f)));
                        }
                        else if (nx > 0.30f && nz > -0.26f && nz < 0.40f)
                        {
                            float dSakura = Vector2.Distance(new Vector2(nx, nz), new Vector2(0.58f, 0.08f));
                            c = Color.Lerp(sakuraTint, c, Mathf.SmoothStep(0.16f, 0.36f, dSakura));
                        }
                        else if (nz < -0.36f && nx > -0.24f)
                        {
                            c = Color.Lerp(royalTerrace, c, Mathf.SmoothStep(-0.62f, -0.34f, nz));
                        }
                    }

                    // Subtle sepia roads
                    float dMain = (nz > -0.58f && nz < 0.65f) ? Mathf.Abs(nx) : 1f;
                    float dCross = (nx > -0.72f && nx < 0.68f) ? Mathf.Abs(nz - 0.04f) : 1f;
                    float dEast = (nz > -0.46f && nz < 0.04f) ? Mathf.Abs(nx - 0.51f) : 1f;
                    float dWest = (nx > -0.45f && nx < -0.18f) ? Mathf.Abs((nz + 0.42f) - (-0.28f * (nx + 0.35f))) : 1f;
                    float dRoad = Mathf.Min(Mathf.Min(dMain, dCross), Mathf.Min(dEast, dWest));
                    if (dRoad < 0.068f)
                    {
                        float tRoad = 1f - Mathf.SmoothStep(0.046f, 0.068f, dRoad);
                        Color rc = dRoad > 0.048f ? roadInk : roadFill;
                        c = Color.Lerp(c, rc, tRoad * 0.90f);
                    }

                    // Espresso & gold cafe footprint
                    float cafeDx = Mathf.Abs(nx);
                    float cafeDz = Mathf.Abs(nz - 0.66f);
                    if (cafeDx < 0.14f && cafeDz < 0.11f)
                    {
                        c = (cafeDx > 0.115f || cafeDz > 0.088f) ? cafeGold : cafeRoof;
                    }

                    // Faint cartographic grid & warm sepia edge vignette
                    if (x % 64 == 0 || y % 64 == 0)
                    {
                        c = Color.Lerp(c, gridInk, 0.08f);
                    }
                    float edgeDist = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(nz));
                    float vignette = Mathf.SmoothStep(0.74f, 1.0f, edgeDist) * 0.24f;
                    c = Color.Lerp(c, new Color(0.24f, 0.16f, 0.10f, 1f), vignette);
                    c = new Color(
                        Mathf.Clamp01(c.r + grain),
                        Mathf.Clamp01(c.g + grain),
                        Mathf.Clamp01(c.b + grain * 0.8f),
                        1f);

                    px[y * size + x] = c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            _cachedParchmentMap = tex;
            return tex;
        }
    }
}
