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
    /// - Trình bày bản đồ minh họa 4 vùng địa danh (136m x 72m), chú giải & bộ lọc lớp.
    /// - Hỗ trợ Dịch Chuyển Tức Thời (Fast Travel) miễn phí đến 4 điểm mốc chính kèm âm thanh chuông nhẹ.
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
            public Color pinColor;
        }

        private GameObject _root;
        private RectTransform _dialogRt;
        private TextMeshProUGUI _selectedInfoText;
        private RectTransform _playerPin;
        private readonly List<RectTransform> _foragePins = new List<RectTransform>();
        private bool _showForageLayer = true;
        private MapWaypoint _selectedWaypoint;

        private static readonly MapWaypoint[] Waypoints = new MapWaypoint[]
        {
            new MapWaypoint { key = "map.wp_cafe", fallbackName = "Tiểu Quán Trà Quán", fallbackDesc = "Sảnh pha chế, đón khách và Dưỡng Tâm Các (Tầng 1).", worldPos = new Vector3(0f, 0.1f, -2f), pinColor = new Color(0.95f, 0.64f, 0.28f, 1f) },
            new MapWaypoint { key = "map.wp_plaza", fallbackName = "Quảng Trường Mèo Vàng", fallbackDesc = "Ngã tư Phố Mèo, Biển Chỉ Đường & Đài Lưu Ảnh Đôi (Tầng 1).", worldPos = new Vector3(0f, 0.1f, -26f), pinColor = new Color(1f, 0.85f, 0.36f, 1f) },
            new MapWaypoint { key = "map.wp_sakura", fallbackName = "Đồi Trà Anh Đào", fallbackDesc = "Đồi cao (+1.8m) qua Cổng Torii với lá trà & hoa anh đào.", worldPos = new Vector3(41f, 1.9f, -34f), pinColor = new Color(0.96f, 0.56f, 0.72f, 1f) },
            new MapWaypoint { key = "map.wp_beach", fallbackName = "Bờ Biển Hoàng Hôn", fallbackDesc = "Bãi cát thấp (-1.2m) & Cầu Tàu gỗ hướng ra biển.", worldPos = new Vector3(-42f, -1.1f, -34f), pinColor = new Color(0.42f, 0.82f, 0.96f, 1f) },
            new MapWaypoint { key = "map.wp_tower", fallbackName = "Tháp Vân Đỉnh", fallbackDesc = "Sân thượng Hoàng Gia cao nhất (+3.6m) ngắm toàn cảnh Phố Mèo.", worldPos = new Vector3(28f, 3.7f, -62f), pinColor = new Color(0.72f, 0.58f, 0.96f, 1f) }
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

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

            // Left: Illustrated Map Area (66%)
            GameObject mapFrame = new GameObject("MapFrame");
            mapFrame.transform.SetParent(body.transform, false);
            RectTransform mfRt = mapFrame.AddComponent<RectTransform>();
            mfRt.anchorMin = new Vector2(0f, 0f);
            mfRt.anchorMax = new Vector2(0.67f, 1f);
            mfRt.sizeDelta = Vector2.zero;
            Image mfBg = mapFrame.AddComponent<Image>();
            mfBg.color = UIDesignTokens.SurfaceCard;
            UIArtPackGenerator.ApplyOrnateCard(mfBg);

            GameObject texObj = new GameObject("Cartography");
            texObj.transform.SetParent(mapFrame.transform, false);
            RectTransform tRt = texObj.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(12f, 12f);
            tRt.offsetMax = new Vector2(-12f, -12f);
            RawImage raw = texObj.AddComponent<RawImage>();
            raw.texture = OpenWorldMinimapHUD.CreateTownCartographyTexture();
            raw.raycastTarget = false;

            BuildWaypointPins(texObj.transform);

            GameObject pPinObj = new GameObject("PlayerMapPin");
            pPinObj.transform.SetParent(texObj.transform, false);
            _playerPin = pPinObj.AddComponent<RectTransform>();
            _playerPin.sizeDelta = new Vector2(20f, 20f);
            Image ppImg = pPinObj.AddComponent<Image>();
            ppImg.sprite = UIArtPackGenerator.GetIcon(UIIconKind.Gacha);
            ppImg.color = Color.white;
            ppImg.raycastTarget = false;

            // Right: Details, Filter & Fast Travel (31%)
            BuildRightSidebar(body.transform);
            SelectWaypoint(Waypoints[0]);
        }

        private void BuildWaypointPins(Transform mapContainer)
        {
            for (int i = 0; i < Waypoints.Length; i++)
            {
                MapWaypoint wp = Waypoints[i];
                Vector2 norm = new Vector2(
                    Mathf.Clamp((wp.worldPos.x / 68f + 1f) * 0.5f, 0.08f, 0.92f),
                    Mathf.Clamp(((wp.worldPos.z + 36f) / 48f + 1f) * 0.5f, 0.08f, 0.92f));

                Button pinBtn = UIModalBuilder.CreateButton(mapContainer, $"WP_{i}", LocalizationManager.Tr(wp.key, wp.fallbackName), wp.pinColor, new Vector2(146f, 34f), 11.5f);
                RectTransform pRt = pinBtn.GetComponent<RectTransform>();
                pRt.anchorMin = norm;
                pRt.anchorMax = norm;
                pRt.pivot = new Vector2(0.5f, 0.5f);
                pRt.anchoredPosition = Vector2.zero;
                pinBtn.onClick.AddListener(() => SelectWaypoint(wp));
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
            UIArtPackGenerator.ApplyOrnateCard(sBg);

            VerticalLayoutGroup vlg = side.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            _selectedInfoText = UIModalBuilder.CreateTMPText(side.transform, "SelectedInfo", "", 14f, UIDesignTokens.TextPrimary, TextAlignmentOptions.TopLeft);
            _selectedInfoText.gameObject.AddComponent<LayoutElement>().preferredHeight = 160f;

            Button filterBtn = UIModalBuilder.CreateButton(side.transform, "FilterForageBtn", LocalizationManager.Tr("map.toggle_forage", "Ẩn/Hiện Điểm Nguyên Liệu"), UIDesignTokens.Secondary, new Vector2(0f, 42f), 13f);
            filterBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;
            filterBtn.onClick.AddListener(() =>
            {
                _showForageLayer = !_showForageLayer;
                RefreshDynamicPins();
            });

            Button tpBtn = UIModalBuilder.CreateButton(side.transform, "FastTravelBtn", LocalizationManager.Tr("map.fast_travel", "Dịch Chuyển Tức Thời"), UIDesignTokens.Primary, new Vector2(0f, 48f), 15f);
            tpBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            tpBtn.onClick.AddListener(ExecuteFastTravel);
        }

        private void SelectWaypoint(MapWaypoint wp)
        {
            _selectedWaypoint = wp;
            if (_selectedInfoText != null)
            {
                string title = LocalizationManager.Tr(wp.key, wp.fallbackName);
                _selectedInfoText.text = $"<b><color=#FFD966>{title}</color></b>\n\n{wp.fallbackDesc}\n\n{LocalizationManager.Tr("map.free_travel_hint", "Miễn phí Dịch Chuyển Tức Thời giữa mọi địa danh Phố Mèo.")}";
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
                img.color = new Color(0.42f, 0.95f, 0.58f, 1f);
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
    }
}
