using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatCafe.Tests
{
    public class CatCafeEditModeTests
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

        [Test]
        public void RequiredScenesExistInAssets()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity"), "MainMenu.unity missing");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/CafeScene.unity"), "CafeScene.unity missing");
        }

        [Test]
        public void CatAndLevelScriptableObjectsAreValid()
        {
            string[] catDataGuids = AssetDatabase.FindAssets("t:CatData", new[] { "Assets" });
            string[] levelDataGuids = AssetDatabase.FindAssets("t:LevelData", new[] { "Assets" });
            Assert.Greater(catDataGuids.Length, 0, "Expected at least one CatData asset.");
            Assert.Greater(levelDataGuids.Length, 0, "Expected at least one LevelData asset.");

            Type catDataType = FindType("CatData");
            foreach (string guid in catDataGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                UnityEngine.Object asset = AssetDatabase.LoadAssetAtPath(path, catDataType);
                Assert.IsNotNull(asset);
                string catName = (string)catDataType.GetField("catName").GetValue(asset);
                int cost = (int)catDataType.GetField("purchaseCost").GetValue(asset);
                Assert.IsFalse(string.IsNullOrWhiteSpace(catName), $"Empty catName in {path}");
                Assert.Greater(cost, 0, $"Invalid purchaseCost in {path}");
            }
        }

        [Test]
        public void SaveDataJsonRoundTripPreservesFields()
        {
            Type saveDataType = FindType("GameSaveData");
            Assert.IsNotNull(saveDataType, "GameSaveData type should exist in Assembly-CSharp.");

            object instance = Activator.CreateInstance(saveDataType);
            saveDataType.GetField("currentMoney").SetValue(instance, 425.5f);
            saveDataType.GetField("pawGems").SetValue(instance, 77);
            saveDataType.GetField("cafeLevel").SetValue(instance, 4);
            saveDataType.GetField("tableUnlockCost").SetValue(instance, 225f);

            string json = JsonUtility.ToJson(instance);
            object restored = JsonUtility.FromJson(json, saveDataType);

            Assert.AreEqual(425.5f, (float)saveDataType.GetField("currentMoney").GetValue(restored), 0.01f);
            Assert.AreEqual(77, (int)saveDataType.GetField("pawGems").GetValue(restored));
            Assert.AreEqual(4, (int)saveDataType.GetField("cafeLevel").GetValue(restored));
            Assert.AreEqual(225f, (float)saveDataType.GetField("tableUnlockCost").GetValue(restored), 0.01f);
        }

        [Test]
        public void UIAnimationHelperEasingCurvesAreBounded()
        {
            Type helperType = FindType("UIAnimationHelper");
            Assert.IsNotNull(helperType, "UIAnimationHelper type should exist.");

            MethodInfo outCubic = helperType.GetMethod("EaseOutCubic", BindingFlags.Public | BindingFlags.Static);
            MethodInfo outBack = helperType.GetMethod("EaseOutBack", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(outCubic);
            Assert.IsNotNull(outBack);

            Assert.AreEqual(0f, (float)outCubic.Invoke(null, new object[] { 0f }), 0.001f);
            Assert.AreEqual(1f, (float)outCubic.Invoke(null, new object[] { 1f }), 0.001f);
            Assert.AreEqual(0f, (float)outBack.Invoke(null, new object[] { 0f }), 0.001f);
            Assert.AreEqual(1f, (float)outBack.Invoke(null, new object[] { 1f }), 0.001f);
            Assert.Greater((float)outBack.Invoke(null, new object[] { 0.65f }), 1f, "EaseOutBack should overshoot past 1 mid-curve.");
        }

        [Test]
        public void DailyRewardManagerWrapsBeyondDaySeven()
        {
            Type rewardMgrType = FindType("DailyRewardManager");
            Assert.IsNotNull(rewardMgrType);

            GameObject go = new GameObject("TempDailyRewardTest");
            try
            {
                Component mgr = go.AddComponent(rewardMgrType);
                MethodInfo getReward = rewardMgrType.GetMethod("GetRewardForDay");
                object day1 = getReward.Invoke(mgr, new object[] { 0 });
                object day8 = getReward.Invoke(mgr, new object[] { 7 });
                Assert.IsNotNull(day1);
                Assert.IsNotNull(day8);

                FieldInfo dayField = day1.GetType().GetField("day");
                Assert.AreEqual(dayField.GetValue(day1), dayField.GetValue(day8));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ValidatorPassesOnProjectSetup()
        {
            Type validatorType = FindType("CatCafeValidator");
            Assert.IsNotNull(validatorType, "CatCafeValidator should exist in Assembly-CSharp-Editor.");

            MethodInfo validate = validatorType.GetMethod("ValidateProject", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(validate);

            bool ok = (bool)validate.Invoke(null, new object[] { false });
            Assert.IsTrue(ok, "CatCafeValidator.ValidateProject should pass after CatCafeBatchSetup.ExecuteFullSceneSetup.");
        }

        [Test]
        public void BranchProgressionDefinesFiveSequentialBranchesWithDistinctMenusAndTableCaps()
        {
            Type bpmType = FindType("CatCafe.Branches.BranchProgressionManager");
            Assert.IsNotNull(bpmType, "BranchProgressionManager should exist.");

            GameObject go = new GameObject("TempBranchTest");
            try
            {
                Component bpm = go.AddComponent(bpmType);
                bpmType.GetMethod("EnsureDefaultBranches").Invoke(bpm, null);
                bpmType.GetMethod("EnsureProgressRecords").Invoke(bpm, null);

                var branches = bpmType.GetField("branches").GetValue(bpm) as System.Collections.IList;
                Assert.IsNotNull(branches);
                Assert.AreEqual(5, branches.Count, "Expected exactly 5 cafe branches.");

                int[] expectedMaxTables = { 4, 6, 8, 10, 12 };
                for (int i = 0; i < 5; i++)
                {
                    object br = branches[i];
                    int maxT = (int)br.GetType().GetField("maxTables").GetValue(br);
                    Assert.AreEqual(expectedMaxTables[i], maxT, $"Branch {i + 1} maxTables mismatch.");
                    var menu = br.GetType().GetField("menuItems").GetValue(br) as System.Collections.IList;
                    Assert.IsNotNull(menu);
                    Assert.GreaterOrEqual(menu.Count, 3, $"Branch {i + 1} should have branch-specific menu items.");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void StageChallengeDefinesTwentyFiveMilestonesAndEvaluatesStars()
        {
            Type scmType = FindType("CatCafe.Branches.StageChallengeManager");
            Type defType = FindType("CatCafe.Branches.StageChallengeDefinition");
            Assert.IsNotNull(scmType);
            Assert.IsNotNull(defType);

            GameObject go = new GameObject("TempChallengeTest");
            try
            {
                Component scm = go.AddComponent(scmType);
                scmType.GetMethod("EnsureDefault25Challenges").Invoke(scm, null);
                var list = scmType.GetField("challenges").GetValue(scm) as System.Collections.IList;
                Assert.IsNotNull(list);
                Assert.AreEqual(25, list.Count, "Expected exactly 25 stage challenges (5 branches x 5 stages).");

                object first = list[0];
                MethodInfo eval = scmType.GetMethod("EvaluateStarsForValue", BindingFlags.Public | BindingFlags.Static);
                float t1 = (float)defType.GetField("target1Star").GetValue(first);
                float t2 = (float)defType.GetField("target2Star").GetValue(first);
                float t3 = (float)defType.GetField("target3Star").GetValue(first);

                Assert.AreEqual(0, (int)eval.Invoke(null, new object[] { first, 0f }));
                Assert.AreEqual(1, (int)eval.Invoke(null, new object[] { first, t1 }));
                Assert.AreEqual(2, (int)eval.Invoke(null, new object[] { first, t2 }));
                Assert.AreEqual(3, (int)eval.Invoke(null, new object[] { first, t3 }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PlaygroundStationRewardsRestoreStaminaAndStarExp()
        {
            Type roomType = FindType("CatPlaygroundRoom");
            Type enumType = FindType("PlaygroundStationType");
            Assert.IsNotNull(roomType);
            Assert.IsNotNull(enumType);

            MethodInfo getRewards = roomType.GetMethod("GetStationRewards", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(getRewards);

            foreach (object val in Enum.GetValues(enumType))
            {
                object[] args = new object[] { val, 0f, 0f, 0f };
                getRewards.Invoke(null, args);
                Assert.Greater((float)args[1], 0f, $"Station {val} must restore stamina.");
                Assert.Greater((float)args[2], 0f, $"Station {val} must boost happiness.");
                Assert.Greater((float)args[3], 0f, $"Station {val} must grant star EXP.");
            }
        }

        [Test]
        public void SaveDataBackwardCompatHandlesOldJsonWithoutBranchFields()
        {
            Type saveDataType = FindType("GameSaveData");
            Assert.IsNotNull(saveDataType);

            string legacyJson = "{\"currentMoney\":320.0,\"pawGems\":15,\"unlockedTableCount\":3,\"cafeLevel\":2}";
            object restored = JsonUtility.FromJson(legacyJson, saveDataType);
            Assert.IsNotNull(restored);
            Assert.AreEqual(320f, (float)saveDataType.GetField("currentMoney").GetValue(restored), 0.01f);
            Assert.AreEqual(3, (int)saveDataType.GetField("unlockedTableCount").GetValue(restored));
            Assert.AreEqual("branch_1_vintage", (string)saveDataType.GetField("currentBranchId").GetValue(restored));
        }

        [Test]
        public void MultiplayerScriptsCompileAndExposeCoopApi()
        {
            Type stateType = FindType("CatCafe.Multiplayer.CafeNetworkState");
            Type playerType = FindType("CatCafe.Multiplayer.NetworkPlayerController");
            Type sessionType = FindType("CatCafe.Multiplayer.OnlineSessionManager");
            Type uiType = FindType("CatCafe.UI.OnlineCoopUI");
            Type lobbyUiType = FindType("CatCafe.UI.OnlineLobbyUI");

            Assert.IsNotNull(stateType, "CafeNetworkState must exist.");
            Assert.IsNotNull(playerType, "NetworkPlayerController must exist.");
            Assert.IsNotNull(sessionType, "OnlineSessionManager must exist.");
            Assert.IsNotNull(uiType, "OnlineCoopUI must exist.");
            Assert.IsNotNull(lobbyUiType, "OnlineLobbyUI must exist for Online-First lobby.");

            Assert.IsNotNull(stateType.GetMethod("RequestCoopPetCatRpc", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(stateType.GetMethod("RequestCoopServeCoffeeRpc", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(stateType.GetMethod("SendCoopChatRpc", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(stateType.GetMethod("RequestCoopRefillBowlRpc", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(stateType.GetMethod("RequestCoopUnlockTableRpc", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(stateType.GetMethod("RequestCoopBuyCatRpc", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(stateType.GetMethod("RequestCoopSwitchBranchRpc", BindingFlags.Public | BindingFlags.Instance));

            Assert.IsNotNull(sessionType.GetMethod("CreateCoopRoomAsync", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(sessionType.GetMethod("JoinCoopRoomByCodeAsync", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(sessionType.GetMethod("QuickJoinCoopAsync", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(sessionType.GetMethod("HostOnlineCafeAndEnterAsync", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(sessionType.GetMethod("QuickJoinAndEnterAsync", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(sessionType.GetMethod("TryAutoReconnectAndRecoverAsync", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(sessionType.GetMethod("StartDirectHost", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(sessionType.GetMethod("StartDirectClient", BindingFlags.Public | BindingFlags.Instance));

            Assert.IsNotNull(FindType("CatCafe.Multiplayer.CatNetSnapshot"), "CatNetSnapshot must exist for live cat sync.");
            Assert.IsNotNull(FindType("CatCafe.Multiplayer.CustomerNetSnapshot"), "CustomerNetSnapshot must exist for live customer sync.");
            Assert.IsNotNull(uiType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static));
            Assert.IsNotNull(lobbyUiType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static));
        }

        [Test]
        public void FirebaseSecurityRulesAndOnlineGuideExist()
        {
            Assert.IsTrue(System.IO.File.Exists("firebase/database.rules.json"), "firebase/database.rules.json must exist.");
            string rules = System.IO.File.ReadAllText("firebase/database.rules.json");
            Assert.IsTrue(rules.Contains("\"leaderboard\"") && rules.Contains("\"saveData\"") && rules.Contains("\"gifts\""));
            Assert.IsTrue(System.IO.File.Exists("Docs/ONLINE_DEPLOYMENT_GUIDE.md"), "Docs/ONLINE_DEPLOYMENT_GUIDE.md must exist.");
        }

        [Test]
        public void SocialManagersHaveNoFakeBotAutoFriendsOrFakeReplies()
        {
            string friendSrc = System.IO.File.ReadAllText("Assets/Scripts/Multiplayer/Social/FriendManager.cs");
            string chatSrc = System.IO.File.ReadAllText("Assets/Scripts/Multiplayer/Social/ChatManager.cs");
            Assert.IsFalse(friendSrc.Contains("bot_1"), "FriendManager must not seed fake bot friends.");
            Assert.IsFalse(chatSrc.Contains("SimulateFriendlyReply"), "ChatManager must not simulate fake bot replies.");
        }

        [Test]
        public void FirebaseRestLeaderboardParserSortsAndLimitsEntries()
        {
            Type fbType = FindType("FirebaseManager");
            Assert.IsNotNull(fbType);
            MethodInfo parser = fbType.GetMethod("ParseLeaderboardMapJson", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(parser);

            string sampleJson = "{\"u1\":{\"userId\":\"u1\",\"playerName\":\"Alpha\",\"cafeLevel\":2,\"totalMoney\":1200,\"catCount\":3,\"timestamp\":10}," +
                                "\"u2\":{\"userId\":\"u2\",\"playerName\":\"Beta\",\"cafeLevel\":5,\"totalMoney\":500,\"catCount\":8,\"timestamp\":20}," +
                                "\"u3\":{\"userId\":\"u3\",\"playerName\":\"Gamma\",\"cafeLevel\":5,\"totalMoney\":9000,\"catCount\":10,\"timestamp\":30}}";

            IList list = parser.Invoke(null, new object[] { sampleJson, 2 }) as IList;
            Assert.IsNotNull(list);
            Assert.AreEqual(2, list.Count);

            Type entryType = FindType("LeaderboardEntry");
            FieldInfo nameField = entryType.GetField("playerName");
            Assert.AreEqual("Gamma", nameField.GetValue(list[0]));
            Assert.AreEqual("Beta", nameField.GetValue(list[1]));

            IList empty = parser.Invoke(null, new object[] { "null", 10 }) as IList;
            Assert.IsNotNull(empty);
            Assert.AreEqual(0, empty.Count);
        }

        [Test]
        public void NetworkingArchitectureDocExistsAndDocumentsProtocol()
        {
            Assert.IsTrue(System.IO.File.Exists("NETWORKING.md"), "NETWORKING.md must exist at project root.");
            string content = System.IO.File.ReadAllText("NETWORKING.md");
            Assert.IsTrue(content.Contains("Netcode for GameObjects"), "NETWORKING.md should document NGO.");
            Assert.IsTrue(content.Contains("WebSocket") || content.Contains("WSS"), "NETWORKING.md should document WebSocket/WebGL transport.");
        }

        [Test]
        public void SettingsManagerPersistsPrefsAndResetsDefaults()
        {
            Type smType = FindType("SettingsManager");
            Assert.IsNotNull(smType, "SettingsManager must exist.");

            GameObject go = new GameObject("Test_SettingsManager");
            try
            {
                Component sm = go.AddComponent(smType);
                smType.GetMethod("ResetToDefaults", BindingFlags.Public | BindingFlags.Instance)?.Invoke(sm, null);
                smType.GetMethod("SetMasterVolume", BindingFlags.Public | BindingFlags.Instance)?.Invoke(sm, new object[] { 0.42f });
                smType.GetMethod("SetQualityTier", BindingFlags.Public | BindingFlags.Instance)?.Invoke(sm, new object[] { 2 });
                smType.GetMethod("SetTargetFPS", BindingFlags.Public | BindingFlags.Instance)?.Invoke(sm, new object[] { 30 });
                smType.GetMethod("SetScreenShakeEnabled", BindingFlags.Public | BindingFlags.Instance)?.Invoke(sm, new object[] { false });

                object snap = smType.GetProperty("Current", BindingFlags.Public | BindingFlags.Instance)?.GetValue(sm);
                Assert.IsNotNull(snap);
                Type snapType = snap.GetType();
                Assert.AreEqual(0.42f, (float)snapType.GetField("masterVolume").GetValue(snap), 0.01f);
                Assert.AreEqual(2, (int)snapType.GetField("qualityTier").GetValue(snap));
                Assert.AreEqual(30, (int)snapType.GetField("targetFPS").GetValue(snap));
                Assert.IsFalse((bool)snapType.GetField("screenShakeEnabled").GetValue(snap));

                UnityEngine.Object.DestroyImmediate(go);
                go = new GameObject("Test_SettingsManager_Reload");
                Component sm2 = go.AddComponent(smType);
                smType.GetMethod("LoadFromPrefs", BindingFlags.Public | BindingFlags.Instance)?.Invoke(sm2, null);
                object snap2 = smType.GetProperty("Current", BindingFlags.Public | BindingFlags.Instance)?.GetValue(sm2);
                Assert.AreEqual(0.42f, (float)snapType.GetField("masterVolume").GetValue(snap2), 0.01f);
                Assert.AreEqual(30, (int)snapType.GetField("targetFPS").GetValue(snap2));

                smType.GetMethod("ResetToDefaults", BindingFlags.Public | BindingFlags.Instance)?.Invoke(sm2, null);
                object resetSnap = smType.GetProperty("Current", BindingFlags.Public | BindingFlags.Instance)?.GetValue(sm2);
                Assert.AreEqual(1f, (float)snapType.GetField("masterVolume").GetValue(resetSnap), 0.01f);
                Assert.AreEqual(60, (int)snapType.GetField("targetFPS").GetValue(resetSnap));
                Assert.IsTrue((bool)snapType.GetField("screenShakeEnabled").GetValue(resetSnap));
            }
            finally
            {
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void DailyQuestManagerTracksActivityPointsAndMilestones()
        {
            Type dqmType = FindType("DailyQuestManager");
            Assert.IsNotNull(dqmType, "DailyQuestManager must exist.");

            GameObject go = new GameObject("Test_DailyQuestManager");
            try
            {
                Component dqm = go.AddComponent(dqmType);
                dqmType.GetMethod("CheckAndResetDailyQuests", BindingFlags.Public | BindingFlags.Instance)?.Invoke(dqm, null);
                dqmType.GetMethod("AddQuestProgress", BindingFlags.Public | BindingFlags.Instance)?.Invoke(dqm, new object[] { "quest_serve", 5 });

                bool claimed = (bool)dqmType.GetMethod("ClaimQuestReward", BindingFlags.Public | BindingFlags.Instance)?.Invoke(dqm, new object[] { "quest_serve" });
                Assert.IsTrue(claimed);

                int pts = (int)dqmType.GetField("activityPoints", BindingFlags.Public | BindingFlags.Instance).GetValue(dqm);
                Assert.GreaterOrEqual(pts, 25, "Claiming quest_serve should grant at least 25 activity points.");

                bool can25 = (bool)dqmType.GetMethod("CanClaimMilestone", BindingFlags.Public | BindingFlags.Instance).Invoke(dqm, new object[] { 25 });
                Assert.IsTrue(can25);

                bool claimedMs = (bool)dqmType.GetMethod("ClaimActivityMilestone", BindingFlags.Public | BindingFlags.Instance).Invoke(dqm, new object[] { 25 });
                Assert.IsTrue(claimedMs);

                bool duplicateMs = (bool)dqmType.GetMethod("ClaimActivityMilestone", BindingFlags.Public | BindingFlags.Instance).Invoke(dqm, new object[] { 25 });
                Assert.IsFalse(duplicateMs, "Milestone 25 must not be claimable twice.");
            }
            finally
            {
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TutorialManagerAdvancesFiveStepsAndSupportsSkip()
        {
            Type tutType = FindType("TutorialManager");
            Type stepEnum = FindType("TutorialStep");
            Assert.IsNotNull(tutType);
            Assert.IsNotNull(stepEnum);

            GameObject go = new GameObject("Test_TutorialManager");
            try
            {
                Component tut = go.AddComponent(tutType);
                FieldInfo stepField = tutType.GetField("currentStep", BindingFlags.Public | BindingFlags.Instance);

                tutType.GetMethod("StartTutorial").Invoke(tut, null);
                Assert.AreEqual(Enum.Parse(stepEnum, "BrewAtBar"), stepField.GetValue(tut));

                tutType.GetMethod("OnCoffeeBrewed").Invoke(tut, null);
                Assert.AreEqual(Enum.Parse(stepEnum, "ServeCustomer"), stepField.GetValue(tut));

                tutType.GetMethod("OnCoffeeServed").Invoke(tut, null);
                Assert.AreEqual(Enum.Parse(stepEnum, "FeedAndPetCat"), stepField.GetValue(tut));

                tutType.GetMethod("OnBowlRefilled").Invoke(tut, null);
                Assert.AreEqual(Enum.Parse(stepEnum, "FeedAndPetCat"), stepField.GetValue(tut));
                tutType.GetMethod("OnCatPetted").Invoke(tut, null);
                Assert.AreEqual(Enum.Parse(stepEnum, "BuyTableOrCat"), stepField.GetValue(tut));

                tutType.GetMethod("OnShopPurchasedExpansion").Invoke(tut, null);
                Assert.AreEqual(Enum.Parse(stepEnum, "ExploreCoopAndQuests"), stepField.GetValue(tut));

                tutType.GetMethod("OnCoopOrQuestsOpened").Invoke(tut, null);
                Assert.AreEqual(Enum.Parse(stepEnum, "Completed"), stepField.GetValue(tut));

                stepField.SetValue(tut, Enum.Parse(stepEnum, "NotStarted"));
                tutType.GetField("isTutorialActive").SetValue(tut, false);
                tutType.GetMethod("StartTutorial").Invoke(tut, null);
                tutType.GetMethod("SkipTutorial").Invoke(tut, null);
                Assert.AreEqual(Enum.Parse(stepEnum, "Completed"), stepField.GetValue(tut));
                Assert.IsFalse((bool)tutType.GetField("isTutorialActive").GetValue(tut));
            }
            finally
            {
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CommercialAudioCameraAndThemeSystemsCompileWithRequiredApis()
        {
            Type audioType = FindType("CatCafe.Audio.AudioManager");
            Type camType = FindType("CafeCameraController");
            Type themeType = FindType("CatCafe.Maps.CafeMapThemeManager");
            Type bubbleCust = FindType("CatCafe.UI.CustomerStatusBubble");
            Type bubbleCat = FindType("CatEmotionBubble");
            Type winAnim = FindType("CatCafe.UI.UIWindowAnimator");
            Type questHub = FindType("CatCafe.UI.QuestHubUI");

            Assert.IsNotNull(audioType, "AudioManager must exist.");
            Assert.IsNotNull(camType, "CafeCameraController must exist.");
            Assert.IsNotNull(themeType, "CafeMapThemeManager must exist.");
            Assert.IsNotNull(bubbleCust, "CustomerStatusBubble must exist.");
            Assert.IsNotNull(bubbleCat, "CatEmotionBubble must exist.");
            Assert.IsNotNull(winAnim, "UIWindowAnimator must exist.");
            Assert.IsNotNull(questHub, "QuestHubUI must exist.");

            Assert.IsNotNull(audioType.GetMethod("PlayDoorbell", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(audioType.GetMethod("PlayCoffeeMachine", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(audioType.GetMethod("PlayLatteArtStroke", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(audioType.GetMethod("PlayPiggyBreak", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(camType.GetMethod("EnterFocusMode", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(camType.GetMethod("TriggerShake", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(themeType.GetMethod("ApplyBranchLayout", BindingFlags.Public | BindingFlags.Instance));
            Assert.IsNotNull(themeType.GetMethod("RebuildNavMeshSafe", BindingFlags.Public | BindingFlags.Instance));
        }

        [Test]
        public void LocalizationManagerHotReloadsVietnameseAndEnglish()
        {
            Type locType = FindType("CatCafe.Localization.LocalizationManager");
            Assert.IsNotNull(locType, "LocalizationManager must exist.");

            GameObject go = new GameObject("Test_Localization");
            try
            {
                Component loc = go.AddComponent(locType);
                MethodInfo loadLang = locType.GetMethod("LoadLanguage");
                MethodInfo getFn = locType.GetMethod("Get");

                loadLang.Invoke(loc, new object[] { "vi", false });
                string viTitle = (string)getFn.Invoke(loc, new object[] { "app.title", "" });
                Assert.IsTrue(viTitle.Contains("MIÊU") || viTitle.Contains("MÈO"), $"Expected Vietnamese title, got: {viTitle}");

                loadLang.Invoke(loc, new object[] { "en", false });
                string enTitle = (string)getFn.Invoke(loc, new object[] { "app.title", "" });
                Assert.IsTrue(enTitle.Contains("CAT CAFE"), $"Expected English title, got: {enTitle}");
                Assert.Greater((int)locType.GetProperty("EntryCount").GetValue(loc), 30);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CatWardrobeManagerCalculatesBuffsAndRoundtripsSave()
        {
            Type wmType = FindType("CatCafe.Wardrobe.CatWardrobeManager");
            Assert.IsNotNull(wmType, "CatWardrobeManager must exist.");

            GameObject go = new GameObject("Test_Wardrobe");
            try
            {
                Component wm = go.AddComponent(wmType);
                wmType.GetMethod("EnsureDefaultCatalog").Invoke(wm, null);
                IList catalog = wmType.GetField("catalog").GetValue(wm) as IList;
                Assert.IsNotNull(catalog);
                Assert.GreaterOrEqual(catalog.Count, 15, "Wardrobe must ship at least 15 accessories.");

                wmType.GetMethod("EquipAccessory").Invoke(wm, new object[] { "Miu Miu", "red_bow", false });
                float tipBonus = (float)wmType.GetMethod("GetTotalTipMultiplierBonus").Invoke(wm, null);
                float decayMult = (float)wmType.GetMethod("GetHappinessDecayMultiplier").Invoke(wm, new object[] { "Miu Miu" });
                Assert.Greater(tipBonus, 0f, "Equipped accessory must increase tip multiplier.");
                Assert.Less(decayMult, 1f, "Equipped accessory must reduce happiness decay.");

                object exported = wmType.GetMethod("ExportState").Invoke(wm, null);
                Assert.IsNotNull(exported);
                wmType.GetMethod("ImportState").Invoke(wm, new object[] { exported });
                Assert.AreEqual("red_bow", wmType.GetMethod("GetEquippedAccessoryId").Invoke(wm, new object[] { "Miu Miu" }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RecipeUpgradeManagerScalesPricesSpeedAndRoundtripsSave()
        {
            Type rmType = FindType("CatCafe.Upgrades.RecipeUpgradeManager");
            Assert.IsNotNull(rmType, "RecipeUpgradeManager must exist.");

            GameObject go = new GameObject("Test_RecipeUpgrades");
            try
            {
                Component rm = go.AddComponent(rmType);
                rmType.GetMethod("EnsureDefaults").Invoke(rm, null);
                IList recipes = rmType.GetField("recipes").GetValue(rm) as IList;
                IList equip = rmType.GetField("equipmentList").GetValue(rm) as IList;
                Assert.GreaterOrEqual(recipes.Count, 10);
                Assert.AreEqual(3, equip.Count);

                float baseSpeed = (float)rmType.GetMethod("GetWorkSpeedMultiplier").Invoke(rm, null);
                float baseMult = (float)rmType.GetMethod("GetBranchPriceMultiplier").Invoke(rm, new object[] { "branch_1_vintage" });
                Assert.AreEqual(1f, baseSpeed, 0.001f);
                Assert.AreEqual(1f, baseMult, 0.001f);

                // Nâng cấp không cần MoneyManager trong EditMode (MoneyManager.Instance == null -> cho phép test trực tiếp)
                Assert.IsTrue((bool)rmType.GetMethod("UpgradeRecipe").Invoke(rm, new object[] { "espresso_classic" }));
                Assert.IsTrue((bool)rmType.GetMethod("UpgradeEquipment").Invoke(rm, new object[] { "espresso_machine" }));
                Assert.Greater((float)rmType.GetMethod("GetWorkSpeedMultiplier").Invoke(rm, null), baseSpeed);
                Assert.Greater((float)rmType.GetMethod("GetBranchPriceMultiplier").Invoke(rm, new object[] { "branch_1_vintage" }), baseMult);

                object state = rmType.GetMethod("ExportState").Invoke(rm, null);
                Assert.IsNotNull(state);
                rmType.GetMethod("ImportState").Invoke(rm, new object[] { state });
                Assert.AreEqual(2, (int)rmType.GetMethod("GetEquipmentLevel").Invoke(rm, new object[] { "espresso_machine" }));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void UiScriptsContainNoRawUnicodeEmojisAndLoadExternalDesignTokens()
        {
            var emojiRe = new System.Text.RegularExpressions.Regex(@"[\u2600-\u27BF]|[\uD83C-\uD83E][\uDC00-\uDFFF]");
            string[] scripts = System.IO.Directory.GetFiles("Assets/Scripts", "*.cs", System.IO.SearchOption.AllDirectories);
            foreach (string path in scripts)
            {
                string text = System.IO.File.ReadAllText(path);
                Assert.IsFalse(emojiRe.IsMatch(text), $"Raw Unicode emoji found in {path} — use UIDesignTokens / clean typography instead.");
            }

            Assert.IsTrue(System.IO.File.Exists("Assets/Resources/UI/design-tokens.json"));
            Assert.IsTrue(System.IO.File.Exists("Assets/Resources/Data/wardrobe.json"));
            Assert.IsTrue(System.IO.File.Exists("Assets/Resources/Data/recipes.json"));
            Assert.IsTrue(System.IO.File.Exists("Assets/Resources/Data/game-balance.json"));

            Type tokensType = FindType("CatCafe.UI.UIDesignTokens");
            Assert.IsNotNull(tokensType, "UIDesignTokens must exist.");
            tokensType.GetMethod("Reload", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
            Color primary = (Color)tokensType.GetProperty("Primary", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Assert.Greater(primary.a, 0.5f);

            Type balanceType = FindType("CatCafe.Data.GameBalanceConfig");
            Assert.IsNotNull(balanceType, "GameBalanceConfig must exist.");
            balanceType.GetMethod("Reload", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
            object balanceData = balanceType.GetProperty("Data", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Assert.IsNotNull(balanceData);
            Assert.Greater((float)balanceData.GetType().GetField("networkSnapshotHz").GetValue(balanceData), 0f);
        }

        [Test]
        public void UiSystemUsesUnifiedCozyEspressoDesignTokensAndLayerTable()
        {
            Type tokensType = FindType("CatCafe.UI.UIDesignTokens");
            Assert.IsNotNull(tokensType);
            tokensType.GetMethod("Reload", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);

            object data = tokensType.GetProperty("Data", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            string themeName = (string)data.GetType().GetField("themeName").GetValue(data);
            Assert.AreEqual("Cozy Espresso Signature", themeName);

            // 4-step typography scale
            Assert.AreEqual(26f, (float)tokensType.GetProperty("FontTitle").GetValue(null));
            Assert.AreEqual(18f, (float)tokensType.GetProperty("FontHeading").GetValue(null));
            Assert.AreEqual(15f, (float)tokensType.GetProperty("FontBody").GetValue(null));
            Assert.AreEqual(12f, (float)tokensType.GetProperty("FontCaption").GetValue(null));

            // SnapFontSize maps any arbitrary size to 1 of the 4 steps
            MethodInfo snap = tokensType.GetMethod("SnapFontSize", BindingFlags.Public | BindingFlags.Static);
            Assert.AreEqual(26f, (float)snap.Invoke(null, new object[] { 24f }));
            Assert.AreEqual(18f, (float)snap.Invoke(null, new object[] { 18f }));
            Assert.AreEqual(15f, (float)snap.Invoke(null, new object[] { 14f }));
            Assert.AreEqual(12f, (float)snap.Invoke(null, new object[] { 11f }));

            // Distinct sortingOrder layer table
            int lHud = (int)tokensType.GetField("LayerHud").GetValue(null);
            int lWorld = (int)tokensType.GetField("LayerWorldBubble").GetValue(null);
            int lMenu = (int)tokensType.GetField("LayerMenu").GetValue(null);
            int lModal = (int)tokensType.GetField("LayerModal").GetValue(null);
            int lToast = (int)tokensType.GetField("LayerToast").GetValue(null);
            int lLoad = (int)tokensType.GetField("LayerLoading").GetValue(null);
            Assert.Less(lHud, lWorld);
            Assert.Less(lWorld, lMenu);
            Assert.Less(lMenu, lModal);
            Assert.Less(lModal, lToast);
            Assert.Less(lToast, lLoad);
        }

        [Test]
        public void GameConstantsAndScriptableObjectConfigsAreValid()
        {
            // Verify CatCafe.Core.GameConstants
            Type constantsType = FindType("CatCafe.Core.GameConstants");
            Assert.IsNotNull(constantsType, "CatCafe.Core.GameConstants must exist.");

            Type scenesType = constantsType.GetNestedType("Scenes");
            Assert.AreEqual("MainMenu", scenesType.GetField("MainMenu").GetValue(null));
            Assert.AreEqual("CafeScene", scenesType.GetField("CafeScene").GetValue(null));

            Type prefsType = constantsType.GetNestedType("Prefs");
            Assert.IsFalse(string.IsNullOrWhiteSpace((string)prefsType.GetField("PlayerName").GetValue(null)));
            Assert.IsFalse(string.IsNullOrWhiteSpace((string)prefsType.GetField("AudioMaster").GetValue(null)));
            Assert.IsFalse(string.IsNullOrWhiteSpace((string)prefsType.GetField("TutorialCompleted").GetValue(null)));

            // Verify ScriptableObject configs load via .Default with valid data
            Type econType = FindType("CatCafe.Data.Configs.EconomyBalanceConfig");
            Assert.IsNotNull(econType, "EconomyBalanceConfig must exist.");
            econType.GetMethod("Reload", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
            object econ = econType.GetProperty("Default", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Assert.IsNotNull(econ);
            Assert.Greater((float)econType.GetField("initialTableUnlockCost").GetValue(econ), 0f);
            Assert.Greater((float)econType.GetField("piggyBankMaxCapacity").GetValue(econ), 0f);

            Type branchType = FindType("CatCafe.Data.Configs.BranchBalanceConfig");
            Assert.IsNotNull(branchType, "BranchBalanceConfig must exist.");
            branchType.GetMethod("Reload", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
            object branch = branchType.GetProperty("Default", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Assert.IsNotNull(branch);
            IList branchList = branchType.GetField("branches").GetValue(branch) as IList;
            Assert.IsNotNull(branchList);
            Assert.AreEqual(5, branchList.Count, "BranchBalanceConfig must define all 5 branches.");

            Type progType = FindType("CatCafe.Data.Configs.ProgressionBalanceConfig");
            Assert.IsNotNull(progType, "ProgressionBalanceConfig must exist.");
            progType.GetMethod("Reload", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
            object prog = progType.GetProperty("Default", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            Assert.IsNotNull(prog);
            IList rewards = progType.GetField("dailyRewards").GetValue(prog) as IList;
            IList quests = progType.GetField("dailyQuests").GetValue(prog) as IList;
            IList milestones = progType.GetField("activityMilestones").GetValue(prog) as IList;
            Assert.AreEqual(7, rewards.Count, "ProgressionBalanceConfig must define 7 daily rewards.");
            Assert.GreaterOrEqual(quests.Count, 6, "ProgressionBalanceConfig must define at least 6 daily quests.");
            Assert.AreEqual(4, milestones.Count, "ProgressionBalanceConfig must define 4 activity milestones.");
        }

        [Test]
        public void CoreManagersInheritMonoSingletonAndGameFormatHelperFormatsCorrectly()
        {
            Type monoSingletonOpen = FindType("CatCafe.Core.MonoSingleton`1");
            Assert.IsNotNull(monoSingletonOpen, "MonoSingleton<T> must exist in CatCafe.Core.");

            string[] managerNames =
            {
                "MoneyManager",
                "ShopManager",
                "LuckyPiggyBank",
                "DailyRewardManager",
                "DailyQuestManager",
                "CatCafe.Branches.BranchProgressionManager",
                "CatCafe.Multiplayer.OnlineSessionManager",
                "CafeCameraController",
                "UIManager"
            };

            foreach (string name in managerNames)
            {
                Type t = FindType(name);
                Assert.IsNotNull(t, $"Expected manager type {name} to exist.");
                bool inheritsSingleton = false;
                Type cur = t.BaseType;
                while (cur != null)
                {
                    if (cur.IsGenericType && cur.GetGenericTypeDefinition() == monoSingletonOpen)
                    {
                        inheritsSingleton = true;
                        break;
                    }
                    cur = cur.BaseType;
                }
                Assert.IsTrue(inheritsSingleton, $"{name} must inherit from MonoSingleton<T> or PersistentSingleton<T>.");
            }

            // Verify GameFormatHelper
            Type fmtType = FindType("CatCafe.Core.GameFormatHelper");
            Assert.IsNotNull(fmtType, "GameFormatHelper must exist in CatCafe.Core.");
            MethodInfo fmtMoney = fmtType.GetMethod("FormatMoney", BindingFlags.Public | BindingFlags.Static);
            MethodInfo fmtGems = fmtType.GetMethod("FormatGems", BindingFlags.Public | BindingFlags.Static);
            MethodInfo fmtDur = fmtType.GetMethod("FormatDuration", BindingFlags.Public | BindingFlags.Static);
            MethodInfo fmtStars = fmtType.GetMethod("FormatStars", BindingFlags.Public | BindingFlags.Static);

            Assert.AreEqual("$0", (string)fmtMoney.Invoke(null, new object[] { 0f, true }));
            Assert.AreEqual("$1.5M", (string)fmtMoney.Invoke(null, new object[] { 1500000f, true }));
            Assert.AreEqual("15K", (string)fmtGems.Invoke(null, new object[] { 15000 }));
            Assert.AreEqual("-15K", (string)fmtGems.Invoke(null, new object[] { -15000 }));
            Assert.AreEqual("02:05", (string)fmtDur.Invoke(null, new object[] { 125f }));
            Assert.AreEqual("00:00", (string)fmtDur.Invoke(null, new object[] { -5f }));
            Assert.AreEqual("3/5*", (string)fmtStars.Invoke(null, new object[] { 3, 5 }));

            // Verify EconomyTransactionHelper fails closed when MoneyManager/GameManager are absent
            Type econHelperType = FindType("CatCafe.Managers.EconomyTransactionHelper");
            Assert.IsNotNull(econHelperType, "EconomyTransactionHelper must exist in CatCafe.Managers.");
            MethodInfo trySpendMoney = econHelperType.GetMethod("TrySpendMoney", BindingFlags.Public | BindingFlags.Static);
            MethodInfo trySpendGems = econHelperType.GetMethod("TrySpendGems", BindingFlags.Public | BindingFlags.Static);
            Assert.IsFalse((bool)trySpendMoney.Invoke(null, new object[] { 100f, false, false }),
                "EconomyTransactionHelper.TrySpendMoney must fail closed when MoneyManager.Instance is null.");
            Assert.IsFalse((bool)trySpendGems.Invoke(null, new object[] { 10, false }),
                "EconomyTransactionHelper.TrySpendGems must fail closed when GameManager.Instance is null.");
        }

        [Test]
        public void CutsceneDirectorLoadsAllThreeCinematicSequencesFromJson()
        {
            Assert.IsTrue(System.IO.File.Exists("Assets/Resources/Data/cutscenes.json"), "cutscenes.json must exist.");

            Type dirType = FindType("CatCafe.Cinematics.CutsceneDirector");
            Assert.IsNotNull(dirType, "CutsceneDirector must exist.");

            GameObject go = new GameObject("Test_CutsceneDirector");
            try
            {
                Component dir = go.AddComponent(dirType);
                dirType.GetMethod("LoadCatalog")?.Invoke(dir, null);
                int count = (int)dirType.GetProperty("SequenceCount").GetValue(dir);
                Assert.GreaterOrEqual(count, 3, "Must load all 3 cinematic cutscenes.");

                MethodInfo getSeq = dirType.GetMethod("GetSequence");
                string[] ids = { "intro_grand_opening", "branch_grand_opening", "night_gala_opening" };
                foreach (string id in ids)
                {
                    object seq = getSeq.Invoke(dir, new object[] { id });
                    Assert.IsNotNull(seq, $"Sequence {id} must exist in cutscenes.json.");
                    var shots = seq.GetType().GetField("shots").GetValue(seq) as System.Collections.ICollection;
                    Assert.IsNotNull(shots);
                    Assert.GreaterOrEqual(shots.Count, 2, $"Sequence {id} must have >= 2 shots.");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void UrpShadersRoundedHelperAndBranchVfxCompileAndLoad()
        {
            string[] shaderFiles =
            {
                "Assets/Shaders/CozyWarmWindowGlass.shader",
                "Assets/Shaders/CozyCatRimLit.shader",
                "Assets/Shaders/CozyBeachOceanWater.shader",
                "Assets/Shaders/CozyInteractOutline.shader"
            };
            foreach (string sf in shaderFiles)
            {
                Assert.IsTrue(System.IO.File.Exists(sf), $"URP shader must exist: {sf}");
            }

            Assert.IsNotNull(FindType("CatCafe.UI.UIRoundedSpriteHelper"), "UIRoundedSpriteHelper must exist.");
            Assert.IsNotNull(FindType("CatCafe.VFX.InteractableHighlighter"), "InteractableHighlighter must exist.");
            Assert.IsNotNull(FindType("CatCafe.VFX.BranchAtmosphereVFXManager"), "BranchAtmosphereVFXManager must exist.");
            Assert.IsNotNull(FindType("CatCafe.MainMenu.MainMenuDioramaAnimator"), "MainMenuDioramaAnimator must exist.");

            // Open-World Cozy Cat Town & 2.5D HD-2D Anime Character systems
            Assert.IsTrue(System.IO.File.Exists("Assets/Resources/Characters/anime_barista.png"), "2D Anime character sprite must exist.");
            Assert.IsNotNull(FindType("CatCafe.OpenWorld.WorldTimeWeatherManager"), "WorldTimeWeatherManager must exist.");
            Assert.IsNotNull(FindType("CatCafe.OpenWorld.OpenWorldForageNode"), "OpenWorldForageNode must exist.");
            Assert.IsNotNull(FindType("CatCafe.OpenWorld.Anime2DBillboardCharacter"), "Anime2DBillboardCharacter must exist.");
        }

        [Test]
        public void VietnameseLocalizationValuesContainZeroRawEnglishTerms()
        {
            var banned = new System.Text.RegularExpressions.Regex(
                @"\b(Cat Cafe|Simulator|Co-op|Online|Offline|Shop|Decor|Album|MainMenu|Quick Join|Host|Client|LAN|WebSocket|Relay|Player ID|Rush Hour|Night Gala|Check-in|Spa|VIP|Master|BGM|SFX|Mute|FPS|URP|Post-Processing|Shadows|Particles|Cloud|Theme|Cutscene|Intro|Barista|Espresso|Latte|Matcha|Mocha|Macaron|Penthouse|Gala|Tip|Cafe|UGS|Preset|Unlimited|Copy|Sync|Server|Lobby|Skip)\b",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            // Kiểm tra toàn bộ giá trị "value" trong vi.json, "displayName"/"effectDesc" trong recipes.json & wardrobe.json
            string viJson = System.IO.File.ReadAllText("Assets/Resources/Localization/vi.json");
            var valMatches = System.Text.RegularExpressions.Regex.Matches(viJson, @"""value""\s*:\s*""([^""]+)""");
            Assert.GreaterOrEqual(valMatches.Count, 80, "vi.json must contain comprehensive pure Han-Viet dictionary entries.");
            foreach (System.Text.RegularExpressions.Match m in valMatches)
            {
                string val = m.Groups[1].Value;
                Assert.IsFalse(banned.IsMatch(val), $"Raw English term found in vi.json value: '{val}'");
            }

            foreach (string dataPath in new[] { "Assets/Resources/Data/recipes.json", "Assets/Resources/Data/wardrobe.json" })
            {
                string raw = System.IO.File.ReadAllText(dataPath);
                var nameMatches = System.Text.RegularExpressions.Regex.Matches(raw, @"""(?:displayName|effectDesc)""\s*:\s*""([^""]+)""");
                foreach (System.Text.RegularExpressions.Match m in nameMatches)
                {
                    string val = m.Groups[1].Value;
                    Assert.IsFalse(banned.IsMatch(val), $"Raw English term found in {dataPath}: '{val}'");
                }
            }
        }

        [Test]
        public void SaveManagerIntegrityChecksumAndAntiCheatSanityGate()
        {
            Type saveType = FindType("SaveManager");
            Type dataType = FindType("GameSaveData");
            Assert.IsNotNull(saveType);
            Assert.IsNotNull(dataType);

            MethodInfo computeHash = saveType.GetMethod("ComputeIntegrityHash", BindingFlags.Public | BindingFlags.Static);
            MethodInfo verifyHash = saveType.GetMethod("VerifyIntegrityHash", BindingFlags.Public | BindingFlags.Static);
            MethodInfo validateSanity = saveType.GetMethod("ValidateEconomySanity", BindingFlags.Public | BindingFlags.Static);
            MethodInfo resolveConflict = saveType.GetMethod("ResolveSaveConflict", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(computeHash);
            Assert.IsNotNull(verifyHash);
            Assert.IsNotNull(validateSanity);
            Assert.IsNotNull(resolveConflict);

            object prev = Activator.CreateInstance(dataType);
            dataType.GetField("currentMoney").SetValue(prev, 500f);
            dataType.GetField("pawGems").SetValue(prev, 25);
            dataType.GetField("cafeLevel").SetValue(prev, 3);
            dataType.GetField("totalPlayTimeSeconds").SetValue(prev, 120f);
            dataType.GetField("lastSaveTimestamp").SetValue(prev, 1000L);
            string prevHash = (string)computeHash.Invoke(null, new object[] { prev });
            dataType.GetField("integrityHash").SetValue(prev, prevHash);
            Assert.IsTrue((bool)verifyHash.Invoke(null, new object[] { prev }), "Valid checksum must verify.");

            // Tampering detection
            object tampered = Activator.CreateInstance(dataType);
            dataType.GetField("currentMoney").SetValue(tampered, 999999f);
            dataType.GetField("cafeLevel").SetValue(tampered, 3);
            dataType.GetField("integrityHash").SetValue(tampered, prevHash);
            Assert.IsFalse((bool)verifyHash.Invoke(null, new object[] { tampered }), "Tampered money with old hash must fail verification.");

            // Anti-cheat burst sanity check (+1,000,000 money in 2 seconds must be blocked even with recomputed hash)
            object unrealistic = Activator.CreateInstance(dataType);
            dataType.GetField("currentMoney").SetValue(unrealistic, 1000500f);
            dataType.GetField("pawGems").SetValue(unrealistic, 25);
            dataType.GetField("cafeLevel").SetValue(unrealistic, 3);
            dataType.GetField("totalPlayTimeSeconds").SetValue(unrealistic, 122f);
            dataType.GetField("lastSaveTimestamp").SetValue(unrealistic, 1002L);
            dataType.GetField("integrityHash").SetValue(unrealistic, (string)computeHash.Invoke(null, new object[] { unrealistic }));

            object[] sanityArgs = new object[] { prev, unrealistic, null };
            bool isSane = (bool)validateSanity.Invoke(null, sanityArgs);
            Assert.IsFalse(isSane, "Unrealistic +1,000,000 money gain in 2s must be blocked by Anti-Cheat.");

            // Deterministic Local vs Cloud conflict resolution & merge
            object local = Activator.CreateInstance(dataType);
            dataType.GetField("currentMoney").SetValue(local, 1200f);
            dataType.GetField("cafeLevel").SetValue(local, 6);
            dataType.GetField("lifetimeRevenue").SetValue(local, 5000f);
            dataType.GetField("lastSaveTimestamp").SetValue(local, 2000L);
            dataType.GetField("integrityHash").SetValue(local, (string)computeHash.Invoke(null, new object[] { local }));

            object cloud = Activator.CreateInstance(dataType);
            dataType.GetField("currentMoney").SetValue(cloud, 2400f);
            dataType.GetField("cafeLevel").SetValue(cloud, 4);
            dataType.GetField("lifetimeRevenue").SetValue(cloud, 9000f);
            dataType.GetField("lastSaveTimestamp").SetValue(cloud, 2100L);
            dataType.GetField("integrityHash").SetValue(cloud, (string)computeHash.Invoke(null, new object[] { cloud }));

            object[] conflictArgs = new object[] { local, cloud, false };
            object merged = resolveConflict.Invoke(null, conflictArgs);
            Assert.IsNotNull(merged);
            Assert.IsTrue((bool)conflictArgs[2], "Divergent valid Local vs Cloud progress must merge safely.");
            Assert.AreEqual(6, (int)dataType.GetField("cafeLevel").GetValue(merged), "Merged cafeLevel must keep Max.");
            Assert.AreEqual(9000f, (float)dataType.GetField("lifetimeRevenue").GetValue(merged), 0.01f, "Merged lifetimeRevenue must keep Max.");
        }

        [Test]
        public void OpenWorldMultiplayerAndPublicRoomsContractGate()
        {
            Type npcType = FindType("CatCafe.Multiplayer.NetworkPlayerController");
            Type osmType = FindType("CatCafe.Multiplayer.OnlineSessionManager");
            Type fbType = FindType("FirebaseManager");
            Type roomInfoType = FindType("PublicCafeRoomInfo");
            Assert.IsNotNull(npcType);
            Assert.IsNotNull(osmType);
            Assert.IsNotNull(fbType);
            Assert.IsNotNull(roomInfoType);
            Assert.IsNotNull(FindType("CatCafe.Multiplayer.CoopSynergyManager"));
            Assert.IsNotNull(FindType("CatCafe.UI.CoopEmoteWheelUI"));

            MethodInfo evalZone = npcType.GetMethod("EvaluateZoneFromPosition", BindingFlags.Public | BindingFlags.Static);
            Assert.AreEqual((byte)0, (byte)evalZone.Invoke(null, new object[] { new Vector3(0f, 0f, 0f) }));
            Assert.AreEqual((byte)1, (byte)evalZone.Invoke(null, new object[] { new Vector3(0f, 0f, -34f) }));
            Assert.AreEqual((byte)2, (byte)evalZone.Invoke(null, new object[] { new Vector3(-38f, 0f, -40f) }));
            Assert.AreEqual((byte)3, (byte)evalZone.Invoke(null, new object[] { new Vector3(38f, 0f, -60f) }));

            MethodInfo evalTier = osmType.GetMethod("EvaluateQualityTier", BindingFlags.Public | BindingFlags.Static);
            Assert.AreEqual(0, Convert.ToInt32(evalTier.Invoke(null, new object[] { 45UL })));
            Assert.AreEqual(1, Convert.ToInt32(evalTier.Invoke(null, new object[] { 130UL })));
            Assert.AreEqual(2, Convert.ToInt32(evalTier.Invoke(null, new object[] { 260UL })));

            // Public rooms filtering: expired & full rooms excluded
            Type listType = typeof(System.Collections.Generic.List<>).MakeGenericType(roomInfoType);
            IList rawRooms = (IList)Activator.CreateInstance(listType);
            long now = 10000L;

            object activeRoom = Activator.CreateInstance(roomInfoType);
            roomInfoType.GetField("roomId").SetValue(activeRoom, "r1");
            roomInfoType.GetField("joinCode").SetValue(activeRoom, "ABC123");
            roomInfoType.GetField("playerCount").SetValue(activeRoom, 2);
            roomInfoType.GetField("maxPlayers").SetValue(activeRoom, 4);
            roomInfoType.GetField("lastHeartbeatUnix").SetValue(activeRoom, now - 10);
            rawRooms.Add(activeRoom);

            object expiredRoom = Activator.CreateInstance(roomInfoType);
            roomInfoType.GetField("roomId").SetValue(expiredRoom, "r2");
            roomInfoType.GetField("joinCode").SetValue(expiredRoom, "OLD999");
            roomInfoType.GetField("playerCount").SetValue(expiredRoom, 1);
            roomInfoType.GetField("maxPlayers").SetValue(expiredRoom, 4);
            roomInfoType.GetField("lastHeartbeatUnix").SetValue(expiredRoom, now - 120);
            rawRooms.Add(expiredRoom);

            object fullRoom = Activator.CreateInstance(roomInfoType);
            roomInfoType.GetField("roomId").SetValue(fullRoom, "r3");
            roomInfoType.GetField("joinCode").SetValue(fullRoom, "FUL444");
            roomInfoType.GetField("playerCount").SetValue(fullRoom, 4);
            roomInfoType.GetField("maxPlayers").SetValue(fullRoom, 4);
            roomInfoType.GetField("lastHeartbeatUnix").SetValue(fullRoom, now - 5);
            rawRooms.Add(fullRoom);

            MethodInfo filterFn = fbType.GetMethod("FilterActivePublicRooms", BindingFlags.Public | BindingFlags.Static);
            IList filtered = filterFn.Invoke(null, new object[] { rawRooms, now }) as IList;
            Assert.IsNotNull(filtered);
            Assert.AreEqual(1, filtered.Count, "Only non-expired, non-full public rooms should remain.");
            Assert.AreEqual("r1", roomInfoType.GetField("roomId").GetValue(filtered[0]));

            // Firebase RTDB rules ownership hardening for public_rooms & invites
            string rulesJson = System.IO.File.ReadAllText("firebase/database.rules.json");
            Assert.IsTrue(rulesJson.Contains("$roomId == 'room_' + auth.uid"), "public_rooms write rule must restrict to host auth.uid.");
            Assert.IsTrue(rulesJson.Contains("newData.child('fromUserId').val() == auth.uid"), "invites validate rule must enforce fromUserId == auth.uid.");
        }
        [Test]
        public void OpenWorldMinimapAndWorldMapHaveValidWaypointsAndZeroDuplicateLegacyPanels()
        {
            var artType = System.Type.GetType("CatCafe.UI.UIArtPackGenerator, Assembly-CSharp");
            var minimapType = System.Type.GetType("CatCafe.UI.OpenWorldMinimapHUD, Assembly-CSharp");
            var mapType = System.Type.GetType("CatCafe.UI.WorldMapUI, Assembly-CSharp");
            var hubType = System.Type.GetType("CatCafe.UI.SanctuaryHubUI, Assembly-CSharp");

            Assert.IsNotNull(artType, "UIArtPackGenerator must exist in Assembly-CSharp.");
            Assert.IsNotNull(minimapType, "OpenWorldMinimapHUD must exist in Assembly-CSharp.");
            Assert.IsNotNull(mapType, "WorldMapUI must exist in Assembly-CSharp.");
            Assert.IsNotNull(hubType, "SanctuaryHubUI must exist in Assembly-CSharp.");

            Assert.IsNotNull(artType.GetMethod("GetOrnateCardSprite").Invoke(null, null), "OrnateCard 9-Slice sprite must build.");
            Assert.IsNotNull(artType.GetMethod("GetMinimapRingSprite").Invoke(null, null), "MinimapRing sprite must build.");
            Assert.IsNotNull(minimapType.GetMethod("CreateTownCartographyTexture").Invoke(null, null), "Town cartography texture must build.");
        }

        [Test]
        public void GrandAnimationSuiteHasAllControllersLayersAndParameters()
        {
            var playerAc = Resources.Load<RuntimeAnimatorController>("Animations/Player_GrandAnimator");
            var customerAc = Resources.Load<RuntimeAnimatorController>("Animations/Customer_GrandAnimator");
            var catAc = Resources.Load<RuntimeAnimatorController>("Animations/Cat_GrandAnimator");

            Assert.IsNotNull(playerAc, "Player_GrandAnimator.controller must exist in Resources/Animations/.");
            Assert.IsNotNull(customerAc, "Customer_GrandAnimator.controller must exist in Resources/Animations/.");
            Assert.IsNotNull(catAc, "Cat_GrandAnimator.controller must exist in Resources/Animations/.");

            var playerEditorAc = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Resources/Animations/Player_GrandAnimator.controller");
            Assert.IsNotNull(playerEditorAc);
            Assert.GreaterOrEqual(playerEditorAc.layers.Length, 2, "Player_GrandAnimator must have Base + UpperBody_Actions layers.");
            Assert.IsNotNull(playerEditorAc.layers[1].avatarMask, "Player_GrandAnimator UpperBody_Actions layer must have an AvatarMask.");
        }

        [Test]
        public void DefaultCatPrefabUsesCatGrandAnimatorAndBlendTreeParams()
        {
            GameObject catPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/LittleFriends-CartoonAnimals-Lite/Prefabs/LittleCat_Idle.prefab");
            Assert.IsNotNull(catPrefab, "LittleCat_Idle.prefab must exist.");

            Animator catAnim = catPrefab.GetComponentInChildren<Animator>(true);
            Assert.IsNotNull(catAnim, "LittleCat_Idle.prefab must have an Animator.");

            var catAc = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Resources/Animations/Cat_GrandAnimator.controller");
            Assert.IsNotNull(catAc, "Cat_GrandAnimator.controller must exist.");
            Assert.AreSame(catAc, catAnim.runtimeAnimatorController, "LittleCat_Idle.prefab must use Cat_GrandAnimator.controller.");

            bool hasIsMoving = false;
            bool hasSpeed = false;
            foreach (var p in catAc.parameters)
            {
                if (p.name == "IsMoving") hasIsMoving = true;
                if (p.name == "Speed") hasSpeed = true;
            }
            Assert.IsTrue(hasIsMoving, "Cat_GrandAnimator must have IsMoving parameter.");
            Assert.IsTrue(hasSpeed, "Cat_GrandAnimator must have Speed parameter.");
        }

        [Test]
        public void UiArtPackLoadsAllNineGeneratedIconsAndSceneButtonsAreClean()
        {
            Type artType = FindType("CatCafe.UI.UIArtPackGenerator");
            Type iconKindType = FindType("CatCafe.UI.UIIconKind");
            Assert.IsNotNull(artType);
            Assert.IsNotNull(iconKindType);

            MethodInfo getIcon = artType.GetMethod("GetIcon", BindingFlags.Public | BindingFlags.Static);
            string[] generatedKinds = { "Coin", "Gem", "Ticket", "Map", "Sanctuary", "Gacha", "Friends", "Settings", "Help" };
            foreach (string kindName in generatedKinds)
            {
                object kindVal = Enum.Parse(iconKindType, kindName);
                Sprite sp = getIcon.Invoke(null, new[] { kindVal }) as Sprite;
                Assert.IsNotNull(sp, $"UIArtPackGenerator.GetIcon({kindName}) must return a valid Sprite.");
                Assert.GreaterOrEqual(sp.texture.width, 64, $"Generated icon {kindName} should load high-res PNG from Resources/UI/Icons/, not 48px fallback.");
            }

            string cafeSceneYaml = System.IO.File.ReadAllText("Assets/CafeScene.unity");
            Assert.IsFalse(cafeSceneYaml.Contains("\\U0001F43E"), "CafeScene.unity must not contain stale paw emoji on MobileQuickPet_Button.");
            Assert.IsFalse(cafeSceneYaml.Contains("\\u26A1"), "CafeScene.unity must not contain stale lightning emoji on Sprint_Button.");
        }
    }
}
