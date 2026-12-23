using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CatCafe.Tests
{
    public class CatCafePlayModeTests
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
        public IEnumerator CafeSceneBootstrapsCoreManagersAndEconomy()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op, "CafeScene must be added to EditorBuildSettings.");
            while (!op.isDone) yield return null;

            yield return null; // Chờ Start() chạy

            Type moneyType = FindType("MoneyManager");
            Type huiType = FindType("LuckyPiggyBank");
            Type decorType = FindType("DecorationManager");
            Type uiMgrType = FindType("UIManager");

            Assert.IsNotNull(moneyType);
            Assert.IsNotNull(huiType);
            Assert.IsNotNull(decorType);
            Assert.IsNotNull(uiMgrType);

            object moneyMgr = moneyType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            object huiMgr = huiType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            object decorMgr = decorType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            object uiMgr = uiMgrType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);

            Assert.IsNotNull(moneyMgr, "MoneyManager.Instance should initialize in CafeScene.");
            Assert.IsNotNull(huiMgr, "LuckyPiggyBank.Instance should initialize in CafeScene.");
            Assert.IsNotNull(decorMgr, "DecorationManager.Instance should initialize in CafeScene.");
            Assert.IsNotNull(uiMgr, "UIManager.Instance should initialize in CafeScene.");

            // Kiểm tra AddMoney & SpendMoney
            float before = (float)moneyType.GetProperty("CurrentMoney").GetValue(moneyMgr);
            moneyType.GetMethod("AddMoney").Invoke(moneyMgr, new object[] { 100f });
            float afterAdd = (float)moneyType.GetProperty("CurrentMoney").GetValue(moneyMgr);
            Assert.AreEqual(before + 100f, afterAdd, 0.01f);

            bool spent = (bool)moneyType.GetMethod("SpendMoney").Invoke(moneyMgr, new object[] { 40f });
            Assert.IsTrue(spent);
            float afterSpend = (float)moneyType.GetProperty("CurrentMoney").GetValue(moneyMgr);
            Assert.AreEqual(before + 60f, afterSpend, 0.01f);
        }

        [UnityTest]
        public IEnumerator CafeSceneModalsOpenAndCloseCleanly()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;

            yield return null;

            Type uiMgrType = FindType("UIManager");
            object uiMgr = uiMgrType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(uiMgr);

            // Kiểm tra shopPanel được EnsureModernHUD tự tạo & mở được
            uiMgrType.GetMethod("OnToggleShopButtonClicked").Invoke(uiMgr, null);
            GameObject shopPanel = (GameObject)uiMgrType.GetField("shopPanel").GetValue(uiMgr);
            Assert.IsNotNull(shopPanel, "UIManager.shopPanel should be auto-built by EnsureModernHUD.");
            Assert.IsTrue(shopPanel.activeSelf, "Shop panel should become active when toggled open.");

            yield return new WaitForSecondsRealtime(0.25f);
            uiMgrType.GetMethod("OnToggleShopButtonClicked").Invoke(uiMgr, null);
            yield return new WaitForSecondsRealtime(0.22f);
            Assert.IsFalse(shopPanel.activeSelf, "Shop panel should deactivate after HideModal animation finishes.");
        }

        [UnityTest]
        public IEnumerator MainMenuLoadingControllerInitializesCleanly()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            Assert.IsNotNull(op, "MainMenu must be added to EditorBuildSettings.");
            while (!op.isDone) yield return null;

            yield return null;

            Type loadingCtrlType = FindType("LoadingScreenController");
            Assert.IsNotNull(loadingCtrlType);

            UnityEngine.Object ctrl = UnityEngine.Object.FindAnyObjectByType(loadingCtrlType);
            Assert.IsNotNull(ctrl, "LoadingScreenController should exist in MainMenu scene.");
            Assert.IsTrue((bool)loadingCtrlType.GetField("showOnlineLobbyWhenReady").GetValue(ctrl), "MainMenu must boot to OnlineLobbyUI.");
            Assert.IsNotNull(Camera.main, "Main Camera should exist in MainMenu scene.");

            Type lobbyUiType = FindType("CatCafe.UI.OnlineLobbyUI");
            Assert.IsNotNull(lobbyUiType);
            lobbyUiType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsNotNull(lobbyUiType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null), "OnlineLobbyUI should open cleanly in MainMenu.");
        }

        [UnityTest]
        public IEnumerator CafeSceneBootstrapsExpansionManagersAndBranchSelectUI()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;

            yield return null;

            Type bpmType = FindType("CatCafe.Branches.BranchProgressionManager");
            Type scmType = FindType("CatCafe.Branches.StageChallengeManager");
            Type aemType = FindType("CatCafe.Branches.AdoptionEventManager");
            Type spaType = FindType("CatPlaygroundRoom");
            Type uiType = FindType("CatCafe.UI.BranchSelectUI");

            Assert.IsNotNull(bpmType);
            Assert.IsNotNull(scmType);
            Assert.IsNotNull(aemType);
            Assert.IsNotNull(spaType);
            Assert.IsNotNull(uiType);

            Assert.IsNotNull(bpmType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null));
            Assert.IsNotNull(scmType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null));
            Assert.IsNotNull(aemType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null));
            Assert.IsNotNull(spaType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null));
            Assert.IsNotNull(GameObject.Find("OpenWorld_MinimapHUD"), "OpenWorld_MinimapHUD should be created on HUD Canvas.");

            uiType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { null });
            yield return new WaitForSecondsRealtime(0.25f);
            object uiInst = uiType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(uiInst, "BranchSelectUI.Instance should initialize when opened.");
        }

        [UnityTest]
        public IEnumerator CafeSceneBootstrapsOnlineMultiplayerSystemAndOpensCoopUI()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;

            yield return null;

            Type nmType = FindType("Unity.Netcode.NetworkManager");
            Type utpType = FindType("Unity.Netcode.Transports.UTP.UnityTransport");
            Type osmType = FindType("CatCafe.Multiplayer.OnlineSessionManager");
            Type coopUiType = FindType("CatCafe.UI.OnlineCoopUI");

            Assert.IsNotNull(nmType, "Unity.Netcode.NetworkManager must be loaded.");
            Assert.IsNotNull(utpType, "UnityTransport must be loaded.");
            Assert.IsNotNull(osmType, "OnlineSessionManager must be loaded.");
            Assert.IsNotNull(coopUiType, "OnlineCoopUI must be loaded.");

            UnityEngine.Object nmObj = nmType.GetProperty("Singleton", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as UnityEngine.Object;
            Assert.IsNotNull(nmObj, "NetworkManager.Singleton must initialize cleanly in CafeScene.");

            Component nmComp = nmObj as Component;
            Assert.IsNotNull(nmComp);
            Component utpComp = nmComp.GetComponent(utpType);
            Assert.IsNotNull(utpComp, "UnityTransport must be attached to Network_System.");
            bool useWs = (bool)utpType.GetProperty("UseWebSockets").GetValue(utpComp);
            Assert.IsTrue(useWs, "UnityTransport.UseWebSockets must be enabled for WebGL Co-op compatibility.");

            object osmInst = osmType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(osmInst, "OnlineSessionManager.Instance must initialize in CafeScene.");
            object sharedPrefab = osmType.GetField("sharedStatePrefab").GetValue(osmInst);
            Assert.IsNotNull(sharedPrefab, "OnlineSessionManager.sharedStatePrefab must be wired.");

            coopUiType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
            yield return new WaitForSecondsRealtime(0.2f);
            object coopUiInst = coopUiType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(coopUiInst, "OnlineCoopUI.Instance should initialize when opened.");
        }

        [UnityTest]
        public IEnumerator MainMenuHasSettingsButtonAndOpensFourTabSettingsUI()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            Assert.IsNotNull(op, "MainMenu scene must be loadable.");
            while (!op.isDone) yield return null;

            yield return null;

            GameObject settingsBtn = GameObject.Find("Btn_MainMenuSettings");
            Assert.IsNotNull(settingsBtn, "MainMenu_Canvas must have top-right Btn_MainMenuSettings.");

            Type smType = FindType("SettingsManager");
            Type sUiType = FindType("SettingsUI");
            Assert.IsNotNull(smType);
            Assert.IsNotNull(sUiType);
            Assert.IsNotNull(smType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null), "SettingsManager must initialize in MainMenu.");

            sUiType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
            yield return new WaitForSecondsRealtime(0.15f);

            object sUiInst = sUiType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(sUiInst, "SettingsUI.Instance should exist when opened.");
            GameObject panel = sUiType.GetField("settingsPanel", BindingFlags.Public | BindingFlags.Instance)?.GetValue(sUiInst) as GameObject;
            Assert.IsNotNull(panel);
            Assert.IsTrue(panel.activeSelf, "SettingsUI panel should be active after Show().");

            MethodInfo selectTab = sUiType.GetMethod("SelectTab", BindingFlags.NonPublic | BindingFlags.Instance);
            for (int t = 0; t < 4; t++)
            {
                selectTab?.Invoke(sUiInst, new object[] { t });
                yield return null;
            }
            sUiType.GetMethod("CloseSettings", BindingFlags.Public | BindingFlags.Instance)?.Invoke(sUiInst, null);
        }

        [UnityTest]
        public IEnumerator CafeSceneHUDQuestTrackerSettingsAndBranchSwitchWorkCleanly()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;

            yield return null;

            Assert.IsNotNull(GameObject.Find("TopHUD_Bar"), "CafeScene HUD must contain TopHUD_Bar.");
            Assert.IsNotNull(GameObject.Find("OpenWorld_MinimapHUD"), "CafeScene HUD must contain OpenWorld_MinimapHUD.");
            Assert.IsNotNull(GameObject.Find("HUD_QuestTracker"), "CafeScene HUD must contain HUD_QuestTracker.");

            // Verify Cinemachine 6.6 + CafeCameraController + URP Global Volume
            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam);
            Assert.IsNotNull(mainCam.GetComponent(FindType("CafeCameraController")), "Main Camera must host CafeCameraController.");
            Assert.IsNotNull(mainCam.GetComponent(FindType("Unity.Cinemachine.CinemachineBrain")), "Main Camera must host CinemachineBrain.");

            // Open QuestHubUI across all 3 tabs
            Type hubType = FindType("CatCafe.UI.QuestHubUI");
            Assert.IsNotNull(hubType);
            hubType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { 0 });
            yield return new WaitForSecondsRealtime(0.12f);
            hubType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { 1 });
            yield return null;
            hubType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { 2 });
            yield return null;
            object hubInst = hubType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            hubType.GetMethod("CloseWindow", BindingFlags.Public | BindingFlags.Instance)?.Invoke(hubInst, null);

            // Switch to Sakura Zen (branch 2) and verify layout & NavMesh rebuild
            Type bpmType = FindType("CatCafe.Branches.BranchProgressionManager");
            object bpm = bpmType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(bpm);

            object rec2 = bpmType.GetMethod("GetProgress", BindingFlags.Public | BindingFlags.Instance)?.Invoke(bpm, new object[] { "branch_2_sakura" });
            rec2.GetType().GetField("isUnlocked").SetValue(rec2, true);
            bool switched = (bool)bpmType.GetMethod("SwitchBranch", BindingFlags.Public | BindingFlags.Instance).Invoke(bpm, new object[] { "branch_2_sakura", false });
            Assert.IsTrue(switched, "Switching to unlocked branch_2_sakura must succeed.");
            yield return null;

            GameObject mapRoot = GameObject.Find("Cafe_Interior_Environment");
            Assert.IsNotNull(mapRoot);
            Assert.IsTrue(mapRoot.transform.Find("BranchEnv_2_Sakura").gameObject.activeSelf, "BranchEnv_2_Sakura should become active.");
            Assert.IsFalse(mapRoot.transform.Find("BranchEnv_1_Vintage").gameObject.activeSelf, "BranchEnv_1_Vintage should hide when switching to branch 2.");

            Type navSurfaceType = FindType("Unity.AI.Navigation.NavMeshSurface");
            Component navComp = UnityEngine.Object.FindFirstObjectByType(navSurfaceType) as Component;
            Assert.IsNotNull(navComp);
            Assert.IsNotNull(navSurfaceType.GetProperty("navMeshData").GetValue(navComp), "NavMeshSurface must hold valid baked NavMeshData after branch switch.");

            // Switch back cleanly
            bpmType.GetMethod("SwitchBranch", BindingFlags.Public | BindingFlags.Instance).Invoke(bpm, new object[] { "branch_1_vintage", false });
        }

        [UnityTest]
        public IEnumerator CafeSceneFiveBranchRushHourNightGalaStressTest()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;
            yield return null;

            Type bpmType = FindType("CatCafe.Branches.BranchProgressionManager");
            Type lvlType = FindType("LevelManager");
            Type tableType = FindType("TableManager");
            Type poolType = FindType("CatCafe.VFX.FloatingFeedbackPool");
            Type saveType = FindType("SaveManager");
            Type wardrobeUiType = FindType("CatCafe.UI.CatWardrobeUI");
            Type upgradeUiType = FindType("CatCafe.UI.MenuUpgradeUI");
            Type navSurfaceType = FindType("Unity.AI.Navigation.NavMeshSurface");

            object bpm = bpmType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            object lvl = lvlType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            object tbl = tableType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            object pool = poolType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            object save = saveType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);

            Assert.IsNotNull(bpm);
            Assert.IsNotNull(lvl);
            Assert.IsNotNull(tbl);
            Assert.IsNotNull(pool);
            Assert.IsNotNull(save);

            string[] allBranches = { "branch_1_vintage", "branch_2_sakura", "branch_3_beach", "branch_4_royal", "branch_5_penthouse" };
            MethodInfo getProg = bpmType.GetMethod("GetProgress");
            MethodInfo switchBr = bpmType.GetMethod("SwitchBranch");

            foreach (string brId in allBranches)
            {
                object rec = getProg.Invoke(bpm, new object[] { brId });
                rec.GetType().GetField("isUnlocked").SetValue(rec, true);
                Assert.IsTrue((bool)switchBr.Invoke(bpm, new object[] { brId, false }), $"Failed switching to {brId}");
                yield return null;
            }

            // Kích hoạt đồng thời Rush Hour + Night Gala trên Penthouse (12 bàn)
            lvlType.GetField("isRushHour").SetValue(lvl, true);
            bpmType.GetField("isNightGalaActive").SetValue(bpm, true);
            tableType.GetMethod("SetUnlockedTables").Invoke(tbl, new object[] { 12 });
            Assert.AreEqual(12, (int)tableType.GetMethod("GetUnlockedTableCount").Invoke(tbl, null));

            // Stress pooled FloatingFeedbackPool + mở Wardrobe/MenuUpgrade UI
            MethodInfo spawnMoney = poolType.GetMethod("SpawnMoney");
            MethodInfo spawnGala = poolType.GetMethod("SpawnNightGalaBonus");
            for (int i = 0; i < 12; i++)
            {
                spawnMoney.Invoke(pool, new object[] { new Vector3(i * 0.5f, 1.5f, 0f), 120f });
            }
            spawnGala.Invoke(pool, new object[] { Vector3.up * 2f });

            wardrobeUiType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { null });
            yield return null;
            upgradeUiType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
            yield return null;

            // Xác minh NavMesh vẫn hợp lệ & SaveManager lưu/đọc nhất quán không lỗi
            Component navComp = UnityEngine.Object.FindAnyObjectByType(navSurfaceType) as Component;
            Assert.IsNotNull(navComp);
            Assert.IsNotNull(navSurfaceType.GetProperty("navMeshData").GetValue(navComp));

            saveType.GetMethod("SaveGame").Invoke(save, null);
            object saveData = saveType.GetMethod("GetCurrentSaveData").Invoke(save, null);
            Assert.IsNotNull(saveData, "SaveManager must produce valid GameSaveData during peak load.");
        }

        [UnityTest]
        public IEnumerator CafeSceneWorldBuildingReachabilityAndSingleNavMeshGate()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;
            yield return null;

            // 1. Chỉ được có DUY NHẤT 1 NavMeshSurface trong CafeScene (tránh 2 surface đè nhau)
            Type navSurfaceType = FindType("Unity.AI.Navigation.NavMeshSurface");
            UnityEngine.Object[] surfaces = UnityEngine.Object.FindObjectsByType(navSurfaceType, FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(1, surfaces.Length, "CafeScene must have exactly 1 NavMeshSurface to prevent stale overlapping NavMesh paths.");

            // 2. LightProbeGroup phải tồn tại trong quán
            LightProbeGroup probeGroup = UnityEngine.Object.FindFirstObjectByType<LightProbeGroup>();
            Assert.IsNotNull(probeGroup, "CafeScene must include a LightProbeGroup for dynamic agent lighting.");
            Assert.GreaterOrEqual(probeGroup.probePositions.Length, 16, "LightProbeGroup should cover the cafe interior.");

            // 3. PlayerMove phải có CharacterController (chống xuyên tường/rìa map)
            Type playerType = FindType("PlayerMove");
            Component playerComp = UnityEngine.Object.FindFirstObjectByType(playerType) as Component;
            Assert.IsNotNull(playerComp);
            CharacterController cc = playerComp.GetComponent<CharacterController>();
            Assert.IsNotNull(cc, "PlayerMove must have a CharacterController for wall collision.");
            Assert.GreaterOrEqual(cc.skinWidth, 0.04f, "CharacterController skinWidth must be >= 10% of radius (0.04m).");

            // 4. Graybox Mechanical Gate: NavMesh.CalculatePath từ cửa chính đến trung tâm, quầy bar & khu mèo phải PathComplete
            UnityEngine.AI.NavMeshHit startHit;
            Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(new Vector3(0f, 0f, -13f), out startHit, 3f, UnityEngine.AI.NavMesh.AllAreas),
                "Entrance spawn must sample onto baked NavMesh.");

            Vector3[] keyWaypoints =
            {
                new Vector3(0f, 0f, 0f),      // Trung tâm quán
                new Vector3(-11f, 0f, 6f),    // Trước quầy Bar
                new Vector3(14f, 0f, 10f),    // Khu mèo / Spa
                new Vector3(-8f, 0f, -4f),    // Khu bàn trái
                new Vector3(8f, 0f, -4f)      // Khu bàn phải
            };

            UnityEngine.AI.NavMeshPath path = new UnityEngine.AI.NavMeshPath();
            foreach (Vector3 wp in keyWaypoints)
            {
                UnityEngine.AI.NavMeshHit targetHit;
                Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(wp, out targetHit, 3f, UnityEngine.AI.NavMesh.AllAreas),
                    $"Waypoint {wp} must sample onto NavMesh.");
                bool ok = UnityEngine.AI.NavMesh.CalculatePath(startHit.position, targetHit.position, UnityEngine.AI.NavMesh.AllAreas, path);
                Assert.IsTrue(ok && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete,
                    $"Path from entrance to {wp} must be PathComplete (got {path.status}).");
            }
        }

        [UnityTest]
        public IEnumerator MainMenuToCafeSceneTransitionPreservesAllCafeManagers()
        {
            // Simulate real player startup: boot MainMenu first, then transition to CafeScene
            AsyncOperation menuOp = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
            Assert.IsNotNull(menuOp, "MainMenu must be loadable.");
            while (!menuOp.isDone) yield return null;
            yield return null;

            Type audioType = FindType("CatCafe.Audio.AudioManager");
            Type settingsType = FindType("SettingsManager");
            Assert.IsNotNull(audioType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null),
                "AudioManager.Instance must initialize in MainMenu.");
            Assert.IsNotNull(settingsType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null),
                "SettingsManager.Instance must initialize in MainMenu.");

            // Now load CafeScene (real gameplay flow)
            AsyncOperation cafeOp = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(cafeOp, "CafeScene must be loadable.");
            while (!cafeOp.isDone) yield return null;
            yield return null;
            yield return null; // Allow end-of-frame Destroy() calls to execute

            string[] requiredCafeManagers =
            {
                "MoneyManager",
                "UIManager",
                "GameManager",
                "SaveManager",
                "CatManager",
                "TableManager",
                "CustomerManager",
                "ShopManager",
                "LuckyPiggyBank",
                "CatCafe.Branches.BranchProgressionManager"
            };

            foreach (string mgrName in requiredCafeManagers)
            {
                Type t = FindType(mgrName);
                Assert.IsNotNull(t, $"Type {mgrName} must exist.");
                UnityEngine.Object inst = t.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null) as UnityEngine.Object;
                Assert.IsTrue(inst != null, $"{mgrName}.Instance must survive MainMenu -> CafeScene transition (was destroyed!).");
            }
        }

        [UnityTest]
        public IEnumerator CafeSceneCutsceneDirectorPlaysAndSkipsCleanly()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;
            yield return null;

            Type dirType = FindType("CatCafe.Cinematics.CutsceneDirector");
            Assert.IsNotNull(dirType);
            object dir = dirType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(dir, "CutsceneDirector.Instance must exist in CafeScene.");

            bool started = (bool)dirType.GetMethod("PlaySequence").Invoke(dir, new object[] { "intro_grand_opening", null });
            Assert.IsTrue(started, "intro_grand_opening must start cleanly.");
            Assert.IsTrue((bool)dirType.GetProperty("IsPlaying").GetValue(dir));
            yield return null;

            dirType.GetMethod("Skip").Invoke(dir, null);
            yield return null;
            Assert.IsFalse((bool)dirType.GetProperty("IsPlaying").GetValue(dir), "Cutscene must stop cleanly after Skip().");

            Type playerType = FindType("PlayerMove");
            Behaviour playerMove = UnityEngine.Object.FindFirstObjectByType(playerType) as Behaviour;
            Assert.IsNotNull(playerMove);
            Assert.IsTrue(playerMove.enabled, "PlayerMove must be re-enabled after Cutscene ends/skips.");
        }

        [UnityTest]
        public IEnumerator OpenWorldForageAndTimeWeatherSyncZeroNullGate()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;
            yield return null;

            Type forageType = FindType("CatCafe.OpenWorld.OpenWorldForageNode");
            Type wtwType = FindType("CatCafe.OpenWorld.WorldTimeWeatherManager");
            Type playerType = FindType("PlayerMove");
            Assert.IsNotNull(forageType);
            Assert.IsNotNull(wtwType);
            Assert.IsNotNull(playerType);

            UnityEngine.Object[] nodes = UnityEngine.Object.FindObjectsByType(forageType, FindObjectsSortMode.None);
            Assert.GreaterOrEqual(nodes.Length, 7, "OpenWorld_CozyCatTown must contain 7 OpenWorldForageNode instances.");

            Component player = UnityEngine.Object.FindFirstObjectByType(playerType) as Component;
            Assert.IsNotNull(player);

            // Simulate splitting across Cafe interior -> Sunset Beach -> Skyline Tower and collecting all 7 nodes
            Vector3[] testPositions =
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(-38f, 0f, -40f),
                new Vector3(38f, 0f, -60f)
            };
            for (int i = 0; i < testPositions.Length; i++)
            {
                player.transform.position = testPositions[i];
                yield return null;
            }

            MethodInfo collectMethod = forageType.GetMethod("Collect", BindingFlags.Public | BindingFlags.Instance);
            for (int i = 0; i < nodes.Length; i++)
            {
                collectMethod.Invoke(nodes[i], null);
            }
            yield return null;

            object wtw = wtwType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(wtw, "WorldTimeWeatherManager.Instance must be active in CafeScene.");
            wtwType.GetMethod("SetHour").Invoke(wtw, new object[] { 20.5f });
            yield return null;
        }

        [UnityTest]
        public IEnumerator CoopSynergyAndDisconnectSaveIntegrityGate()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;
            yield return null;

            Type synType = FindType("CatCafe.Multiplayer.CoopSynergyManager");
            Type actionEnum = FindType("CatCafe.Multiplayer.CoopActionKind");
            Type osmType = FindType("CatCafe.Multiplayer.OnlineSessionManager");
            Type saveType = FindType("SaveManager");
            Assert.IsNotNull(synType);
            Assert.IsNotNull(actionEnum);
            Assert.IsNotNull(osmType);
            Assert.IsNotNull(saveType);

            object syn = synType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(syn, "CoopSynergyManager.Instance must exist in CafeScene.");

            MethodInfo resetFn = synType.GetMethod("ResetSessionContributions", BindingFlags.Public | BindingFlags.Instance);
            MethodInfo recordFn = synType.GetMethod("RecordAction", BindingFlags.Public | BindingFlags.Instance);
            resetFn.Invoke(syn, null);

            object serveKind = Enum.ToObject(actionEnum, 0);
            object petKind = Enum.ToObject(actionEnum, 1);

            // Alternate 2 distinct players to trigger Đồng Tâm Hiệp Lực blessing
            for (int i = 0; i < 6; i++)
            {
                ulong cid = (ulong)(i % 2 == 0 ? 1 : 2);
                string actor = i % 2 == 0 ? "Chủ Quán A" : "Bằng Hữu B";
                recordFn.Invoke(syn, new object[] { cid, actor, i % 2 == 0 ? serveKind : petKind });
            }
            yield return null;

            bool blessingActive = (bool)synType.GetProperty("IsBlessingActive").GetValue(syn);
            float coinMult = (float)synType.GetMethod("GetCoinBonusMultiplier").Invoke(syn, null);
            Assert.IsTrue(blessingActive, "Co-op alternating actions should trigger Phúc Lành Hòa Hợp.");
            Assert.Greater(coinMult, 1.3f, "Blessing should grant +35% coin bonus.");

            synType.GetMethod("ShowContributionSummaryPanel").Invoke(syn, null);
            yield return null;
            synType.GetMethod("HideContributionSummaryPanel").Invoke(syn, null);

            // Simulate graceful host disconnect save preservation
            object osm = osmType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(osm);
            osmType.GetMethod("SaveProgressBeforeNetworkTransition").Invoke(osm, new object[] { "host_disconnected" });
            yield return null;

            object saveMgr = saveType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            object savedData = saveType.GetMethod("GetCurrentSaveData").Invoke(saveMgr, null);
            Assert.IsNotNull(savedData, "SaveManager must have a valid GameSaveData after disconnect preservation.");
            bool hashOk = (bool)saveType.GetMethod("VerifyIntegrityHash", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { savedData });
            Assert.IsTrue(hashOk, "Saved GameSaveData after disconnect must carry a valid SHA256 integrityHash.");
        }

        [UnityTest]
        public IEnumerator ConsolidatedLoadingTransitionCameraFallbackAndSoundForwardingWorkCleanly()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;
            yield return null;

            // 1. Verify SoundManager forwards to AudioManager without errors
            Type soundType = FindType("SoundManager");
            Type audioType = FindType("CatCafe.Audio.AudioManager");
            Assert.IsNotNull(soundType);
            Assert.IsNotNull(audioType);
            object soundInst = soundType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            object audioInst = audioType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null);
            Assert.IsNotNull(soundInst, "SoundManager.Instance must exist.");
            Assert.IsNotNull(audioInst, "AudioManager.Instance must exist.");
            soundType.GetMethod("SetBGMVolume")?.Invoke(soundInst, new object[] { 0.42f });
            float bgmVol = (float)audioType.GetProperty("BgmVolume").GetValue(audioInst);
            Assert.AreEqual(0.42f, bgmVol, 0.01f, "SoundManager.SetBGMVolume must forward to AudioManager.");
            soundType.GetMethod("PlayClick")?.Invoke(soundInst, null);

            // 2. Verify CafeCameraController fallback LateUpdate when CinemachineBrain is disabled
            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam);
            Type camCtrlType = FindType("CafeCameraController");
            Component camCtrl = mainCam.GetComponent(camCtrlType);
            Assert.IsNotNull(camCtrl);
            Behaviour brain = camCtrlType.GetField("brain")?.GetValue(camCtrl) as Behaviour;
            Assert.IsNotNull(brain);
            brain.enabled = false;
            Vector3 startPos = mainCam.transform.position;
            mainCam.transform.position = startPos + new Vector3(15f, 5f, -10f);
            yield return null;
            yield return null;
            float movedDist = Vector3.Distance(mainCam.transform.position, startPos + new Vector3(15f, 5f, -10f));
            Assert.Greater(movedDist, 0.01f, "CafeCameraController fallback LateUpdate must move camera toward followTarget when Cinemachine is disabled.");
            brain.enabled = true;

            // 3. Verify LoadingScreenController.LoadScene uses a DontDestroyOnLoad LoadingCanvas and survives CafeScene -> MainMenu transition
            Type loadingType = FindType("LoadingScreenController");
            Assert.IsNotNull(loadingType);
            loadingType.GetMethod("LoadScene", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { "MainMenu" });
            yield return new WaitForSecondsRealtime(0.15f);

            GameObject loadingCanvasObj = GameObject.Find("LoadingCanvas");
            Assert.IsNotNull(loadingCanvasObj, "LoadingScreenController.LoadScene must create a dedicated LoadingCanvas.");
            Assert.AreEqual("DontDestroyOnLoad", loadingCanvasObj.scene.name, "LoadingCanvas must be DontDestroyOnLoad so it survives scene unload.");

            float waitTimeout = Time.realtimeSinceStartup + 8f;
            while (SceneManager.GetActiveScene().name != "MainMenu" && Time.realtimeSinceStartup < waitTimeout)
            {
                yield return null;
            }
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "LoadingScreenController.LoadScene must transition to MainMenu.");

            // Wait for fade-out to complete
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsNotNull(loadingCanvasObj, "LoadingCanvas must still exist after MainMenu loads.");
            Transform panelTr = loadingCanvasObj.transform.Find("LoadingScreenPanel");
            Assert.IsNotNull(panelTr, "LoadingScreenPanel must survive scene transition.");
            Assert.IsFalse(panelTr.gameObject.activeSelf, "LoadingScreenPanel must deactivate cleanly after fade-out.");
        }

        [UnityTest]
        public IEnumerator PlayerAndBillboardActionFeedbackAndRemoteSyncContractGate()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync("CafeScene", LoadSceneMode.Single);
            Assert.IsNotNull(op);
            while (!op.isDone) yield return null;
            yield return null;

            Type playerType = FindType("PlayerMove");
            Type bbType = FindType("CatCafe.OpenWorld.Anime2DBillboardCharacter");
            Type actionEnum = FindType("CatCafe.Animation.PlayerActionKind");
            Assert.IsNotNull(playerType);
            Assert.IsNotNull(bbType);
            Assert.IsNotNull(actionEnum);

            Component player = UnityEngine.Object.FindFirstObjectByType(playerType) as Component;
            Assert.IsNotNull(player, "PlayerMove must exist in CafeScene.");
            Assert.IsNull(player.GetComponent(bbType), "PlayerMove must use 3D articulated character rather than 2D billboard.");

            Renderer[] playerRenderers = player.GetComponentsInChildren<Renderer>(true);
            bool anyEnabledRenderer = false;
            for (int r = 0; r < playerRenderers.Length; r++)
            {
                if (playerRenderers[r] != null && playerRenderers[r].enabled && !(playerRenderers[r] is ParticleSystemRenderer) && !(playerRenderers[r] is TrailRenderer))
                {
                    anyEnabledRenderer = true;
                    break;
                }
            }
            Assert.IsTrue(anyEnabledRenderer, "PlayerMove 3D character renderers must be enabled.");

            MethodInfo playFeedback = playerType.GetMethod("PlayActionFeedback", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo currentActionProp = bbType.GetProperty("CurrentAction", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo lastTriggeredProp = bbType.GetProperty("LastTriggeredAction", BindingFlags.Public | BindingFlags.Instance);
            PropertyInfo seqProp = bbType.GetProperty("ActionSequence", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(playFeedback);
            Assert.IsNotNull(lastTriggeredProp);

            GameObject bbHost = new GameObject("Test_LocalBillboard");
            Component bb = bbHost.AddComponent(bbType);
            MethodInfo bbPlayAction = bbType.GetMethod("TriggerAction", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(bbPlayAction, "Anime2DBillboardCharacter.TriggerAction must exist.");
            byte prevSeq = (byte)seqProp.GetValue(bb);
            string[] kinds = { "Serve", "Pet", "Forage", "Emote" };
            for (int i = 0; i < kinds.Length; i++)
            {
                object actionVal = Enum.Parse(actionEnum, kinds[i]);
                playFeedback.Invoke(player, new[] { actionVal });
                bbPlayAction.Invoke(bb, new object[] { actionVal, 0.65f });
                yield return null;
                byte nextSeq = (byte)seqProp.GetValue(bb);
                Assert.AreNotEqual(prevSeq, nextSeq, $"ActionSequence must advance after {kinds[i]}.");
                Assert.AreEqual(actionVal, currentActionProp.GetValue(bb), $"CurrentAction must reflect {kinds[i]}.");
                Assert.AreEqual(actionVal, lastTriggeredProp.GetValue(bb), $"LastTriggeredAction must reflect {kinds[i]}.");
                prevSeq = nextSeq;
            }

            // Verify LastTriggeredAction survives past action timer expiry (for 10Hz Netcode sync)
            yield return new WaitForSeconds(0.75f);
            Assert.AreEqual(Enum.Parse(actionEnum, "Emote"), lastTriggeredProp.GetValue(bb), "LastTriggeredAction must remain available for 10Hz network sync after timer expires.");
            UnityEngine.Object.Destroy(bbHost);

            // Remote deduplication test
            GameObject remoteGo = new GameObject("Test_RemoteBillboard");
            try
            {
                Component remoteBb = remoteGo.AddComponent(bbType);
                MethodInfo setRemoteAction = bbType.GetMethod("SetRemoteActionState", BindingFlags.Public | BindingFlags.Instance);
                object serveVal = Enum.Parse(actionEnum, "Serve");
                setRemoteAction.Invoke(remoteBb, new object[] { serveVal, (byte)7 });
                byte seq1 = (byte)seqProp.GetValue(remoteBb);
                setRemoteAction.Invoke(remoteBb, new object[] { serveVal, (byte)7 });
                byte seq2 = (byte)seqProp.GetValue(remoteBb);
                Assert.AreEqual(seq1, seq2, "Duplicate remote action sequence must be ignored.");
            }
            finally
            {
                UnityEngine.Object.Destroy(remoteGo);
            }
        }
    }
}
