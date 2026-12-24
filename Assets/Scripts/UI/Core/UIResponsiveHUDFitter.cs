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
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 1.77f;
            bool isNarrowOrPortrait = aspect < 1.0f || Screen.width < 900 || (size.x > 1f && size.x < 920f);
            // Keep minimum scale >= 0.80f so Vietnamese diacritics stay crisp and touch targets stay tappable
            float compactScale = isNarrowOrPortrait ? 0.84f : 1f;

            SetScale("LeftBranchBar", compactScale);
            SetScale("HUD_QuestTracker", compactScale);
            SetScale("RightActionBar", compactScale);
            SetScale("Bottom_ActionDock", compactScale);
            SetScale("PiggyBank_Widget", isNarrowOrPortrait ? 0.82f : 1f);
            SetScale("OpenWorld_MinimapHUD", isNarrowOrPortrait ? 0.82f : 1f);
            SetScale("NetworkQuality_Badge", isNarrowOrPortrait ? 0.86f : 1f);
            SetScale("Virtual_Joystick", isNarrowOrPortrait ? 0.86f : 1f);

            // Reflow bottom action buttons without crushing below 0.80f
            SetButtonLayout("Phục vụ Cafe", isNarrowOrPortrait ? 0.82f : 1f, isNarrowOrPortrait ? new Vector2(0f, 24f) : new Vector2(0f, 32f));
            SetButtonLayout("MobileQuickPet_Button", isNarrowOrPortrait ? 0.80f : 1f, isNarrowOrPortrait ? new Vector2(-150f, 24f) : new Vector2(-212f, 32f));
            SetButtonLayout("Sprint_Button", isNarrowOrPortrait ? 0.80f : 1f, isNarrowOrPortrait ? new Vector2(142f, 24f) : new Vector2(198f, 32f));

            Transform questTracker = transform.Find("HUD_QuestTracker");
            if (questTracker != null)
            {
                RectTransform qtRt = questTracker.GetComponent<RectTransform>();
                if (qtRt != null)
                {
                    qtRt.anchoredPosition = isNarrowOrPortrait ? new Vector2(12f, -118f) : new Vector2(18f, -76f);
                }
            }

            if (OpenWorldMinimapHUD.Instance != null)
            {
                RectTransform mmRt = OpenWorldMinimapHUD.Instance.GetComponent<RectTransform>();
                if (mmRt != null)
                {
                    mmRt.anchoredPosition = isNarrowOrPortrait ? new Vector2(12f, 224f) : new Vector2(18f, 146f);
                }
            }

            Transform topHud = transform.Find("TopHUD_Bar");
            if (topHud != null)
            {
                Transform leftCluster = topHud.Find("TopLeft_Cluster");
                Transform rightMedallions = topHud.Find("TopRight_Medallions");
                if (leftCluster != null)
                {
                    leftCluster.localScale = isNarrowOrPortrait ? new Vector3(0.86f, 0.86f, 1f) : Vector3.one;
                    RectTransform lRt = leftCluster.GetComponent<RectTransform>();
                    if (lRt != null)
                    {
                        lRt.anchoredPosition = isNarrowOrPortrait ? new Vector2(12f, -10f) : new Vector2(18f, -14f);
                    }
                    SetChildActive(leftCluster, "BranchPill", !isNarrowOrPortrait);
                    SetChildActive(leftCluster, "GemsPill", !isNarrowOrPortrait);
                }
                if (rightMedallions != null)
                {
                    // Clean 2-row top HUD on narrow portrait so medallions never collide with currency pills or clip off-screen
                    rightMedallions.localScale = isNarrowOrPortrait ? new Vector3(0.82f, 0.82f, 1f) : Vector3.one;
                    RectTransform rRt = rightMedallions.GetComponent<RectTransform>();
                    if (rRt != null)
                    {
                        rRt.anchoredPosition = isNarrowOrPortrait ? new Vector2(-12f, -58f) : new Vector2(-18f, -12f);
                    }
                }
            }

            Transform pcHint = transform.Find("PC_ShortcutHintBar");
            if (pcHint != null)
            {
                pcHint.gameObject.SetActive(false);
            }
        }

        private void SetButtonLayout(string childName, float scale, Vector2 anchoredPos)
        {
            Transform t = transform.Find(childName);
            if (t == null) return;
            t.localScale = new Vector3(scale, scale, 1f);
            RectTransform rt = t.GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition = anchoredPos;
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
