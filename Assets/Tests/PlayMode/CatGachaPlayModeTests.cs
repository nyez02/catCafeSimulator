using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CatCafe.Tests
{
    public class CatGachaPlayModeTests
    {
        private static Type FindType(string fullName)
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }

        [UnityTest]
        public IEnumerator CafeSceneBootstrapsGachaSystemOpensUIAndPerformsSummon()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op, "CafeScene must be loadable.");
            while (!op.isDone) yield return null;
            yield return null;

            Type gachaMgrType = FindType("CatCafe.Gacha.CatGachaManager");
            Type gachaUiType = FindType("CatCafe.UI.CatGachaUI");
            Type gmType = FindType("GameManager");
            Assert.IsNotNull(gachaMgrType, "CatGachaManager must exist.");
            Assert.IsNotNull(gachaUiType, "CatGachaUI must exist.");
            Assert.IsNotNull(gmType, "GameManager must exist.");

            object gachaMgr = gachaMgrType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            object gm = gmType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(gachaMgr, "CatGachaManager.Instance must initialize in CafeScene.");
            Assert.IsNotNull(gm, "GameManager.Instance must initialize in CafeScene.");

            // Open CatGachaUI and switch across all 3 tabs (Quẻ Thường Trực / Quẻ Sự Kiện / Đột Phá)
            gachaUiType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { 0 });
            yield return new WaitForSecondsRealtime(0.15f);

            object uiInst = gachaUiType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(uiInst, "CatGachaUI.Instance should initialize when opened.");
            Assert.IsTrue((bool)gachaUiType.GetProperty("IsOpen").GetValue(uiInst), "CatGachaUI should be open.");

            MethodInfo selectTab = gachaUiType.GetMethod("SelectTab", BindingFlags.Public | BindingFlags.Instance);
            selectTab.Invoke(uiInst, new object[] { 1 });
            yield return null;
            selectTab.Invoke(uiInst, new object[] { 2 });
            yield return null;
            selectTab.Invoke(uiInst, new object[] { 0 });
            yield return null;

            // Grant currency and execute 1x (ticket) + 10x (135 gems) pulls via actual CatGachaUI buttons
            gachaMgrType.GetMethod("AddSummonTickets").Invoke(gachaMgr, new object[] { 1 });
            gmType.GetMethod("AddGems").Invoke(gm, new object[] { 135 });
            gachaUiType.GetMethod("RefreshView", BindingFlags.Public | BindingFlags.Instance).Invoke(uiInst, null);
            yield return null;

            GameObject gachaRoot = GameObject.Find("CatGacha_WindowRoot");
            Assert.IsNotNull(gachaRoot, "CatGacha_WindowRoot must exist.");

            UnityEngine.UI.Button singleBtn = FindButtonByName(gachaRoot.transform, "Btn_PullSingle");
            Assert.IsNotNull(singleBtn, "Btn_PullSingle must exist in CatGachaUI.");
            singleBtn.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.18f);

            Transform revealOverlay = gachaRoot.transform.Find("GachaReveal_Overlay");
            Assert.IsNotNull(revealOverlay, "GachaReveal_Overlay must exist.");
            Assert.IsTrue(revealOverlay.gameObject.activeSelf, "GachaReveal_Overlay must activate after 1x summon.");

            Transform revealGrid = revealOverlay.Find("RevealDialog/RevealGrid");
            Assert.IsNotNull(revealGrid);
            Assert.AreEqual(1, revealGrid.childCount, "1x summon must reveal 1 card.");

            UnityEngine.UI.Button confirmBtn = FindButtonByName(revealOverlay, "ConfirmRevealBtn");
            Assert.IsNotNull(confirmBtn, "ConfirmRevealBtn must exist on reveal overlay.");
            confirmBtn.onClick.Invoke();
            yield return null;
            Assert.IsFalse(revealOverlay.gameObject.activeSelf, "ConfirmRevealBtn must close GachaReveal_Overlay.");

            UnityEngine.UI.Button tenBtn = FindButtonByName(gachaRoot.transform, "Btn_PullTen");
            Assert.IsNotNull(tenBtn, "Btn_PullTen must exist in CatGachaUI.");
            tenBtn.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.25f);

            Assert.IsTrue(revealOverlay.gameObject.activeSelf, "GachaReveal_Overlay must activate after 10x summon.");
            Assert.AreEqual(10, revealGrid.childCount, "10x summon must reveal 10 cards.");
            confirmBtn.onClick.Invoke();
            yield return null;

            gachaUiType.GetMethod("Close", BindingFlags.Public | BindingFlags.Instance).Invoke(uiInst, null);
            yield return new WaitForSecondsRealtime(0.22f);
            Assert.IsFalse((bool)gachaUiType.GetProperty("IsOpen").GetValue(uiInst), "CatGachaUI should close cleanly.");
        }

        private static UnityEngine.UI.Button FindButtonByName(Transform root, string targetName)
        {
            if (root == null) return null;
            foreach (UnityEngine.UI.Button btn in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                if (btn != null && btn.name == targetName) return btn;
            }
            return null;
        }
    }
}
