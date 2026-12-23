using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.UI
{
    /// <summary>
    /// Tự động điều chỉnh tỷ lệ các cụm HUD phụ (LeftBranchBar, RightActionBar, Bottom_ActionDock, PiggyBank_Widget, TopHUD_Bar)
    /// khi màn hình chuyển sang chế độ Mobile dọc (390x844) hoặc Desktop (1280x720) để không bị tràn mép.
    /// </summary>
    public class UIResponsiveHUDFitter : MonoBehaviour
    {
        private RectTransform _canvasRect;
        private int _lastScreenW;
        private int _lastScreenH;

        private void OnEnable() => RefreshLayout(true);

        private void Update()
        {
            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH)
            {
                RefreshLayout(true);
            }
        }

        public void RefreshLayout(bool force = false)
        {
            if (_canvasRect == null) _canvasRect = GetComponent<RectTransform>();
            if (_canvasRect == null) return;

            if (!force && Screen.width == _lastScreenW && Screen.height == _lastScreenH) return;
            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;

            Vector2 size = _canvasRect.rect.size;
            bool isPortraitMobile = Screen.width < Screen.height || (size.x > 1f && size.x < 920f);
            float sideScale = isPortraitMobile ? 0.60f : 1f;

            SetScale("LeftBranchBar", sideScale);
            SetScale("HUD_QuestTracker", sideScale);
            SetScale("RightActionBar", sideScale);
            SetScale("Bottom_ActionDock", isPortraitMobile ? 0.52f : 1f);
            SetScale("PiggyBank_Widget", isPortraitMobile ? 0.62f : 1f);
            SetScale("OpenWorld_MinimapHUD", isPortraitMobile ? 0.64f : 1f);
            SetScale("NetworkQuality_Badge", isPortraitMobile ? 0.72f : 1f);
            SetScale("Virtual_Joystick", isPortraitMobile ? 0.76f : 1f);

            if (OpenWorldMinimapHUD.Instance != null)
            {
                RectTransform mmRt = OpenWorldMinimapHUD.Instance.GetComponent<RectTransform>();
                if (mmRt != null)
                {
                    mmRt.anchoredPosition = isPortraitMobile ? new Vector2(18f, 254f) : new Vector2(18f, 146f);
                }
            }

            Transform topHud = transform.Find("TopHUD_Bar");
            if (topHud != null)
            {
                Transform leftCluster = topHud.Find("TopLeft_Cluster");
                Transform rightMedallions = topHud.Find("TopRight_Medallions");
                if (leftCluster != null)
                {
                    leftCluster.localScale = isPortraitMobile ? new Vector3(0.72f, 0.72f, 1f) : Vector3.one;
                    SetChildActive(leftCluster, "BranchPill", !isPortraitMobile);
                    SetChildActive(leftCluster, "GemsPill", !isPortraitMobile);
                }
                if (rightMedallions != null)
                {
                    rightMedallions.localScale = isPortraitMobile ? new Vector3(0.68f, 0.68f, 1f) : Vector3.one;
                }
            }

            Transform pcHint = transform.Find("PC_ShortcutHintBar");
            if (pcHint != null)
            {
                pcHint.gameObject.SetActive(false);
            }
        }

        private void SetScale(string childName, float scale)
        {
            Transform t = transform.Find(childName);
            if (t != null) t.localScale = new Vector3(scale, scale, 1f);
        }

        private static void SetChildActive(Transform parent, string childName, bool active)
        {
            Transform c = parent.Find(childName);
            if (c != null && c.gameObject.activeSelf != active)
            {
                c.gameObject.SetActive(active);
            }
        }
    }
}
