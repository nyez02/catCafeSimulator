#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CatCafe.EditorTools
{
    /// <summary>
    /// Trình dựng bộ AnimatorController & AnimationClip đồ sộ chuẩn Unity 6 cho toàn dự án:
    /// - Player_GrandAnimator (Base Locomotion BlendTree + UpperBody Override Mask Layer cho Phụng Trà/Vuốt Mèo/Hái/Biểu Cảm)
    /// - Customer_GrandAnimator (Locomotion BlendTree + Ngồi Uống Trà + Cảm Xúc Win/Lose)
    /// - Cat_GrandAnimator (Locomotion BlendTree 3 cấp từ 9 clip LittleCat thật + Chào/Ăn/Nhảy/Ngủ 3 biến thể)
    /// </summary>
    public static class CatCafeAnimationSuiteBuilder
    {
        private const string ClipsDir = "Assets/Animations/Clips";
        private const string ControllersDir = "Assets/Resources/Animations";
        private const string StarterHumanoidAnimDir = "Assets/SourceFiles/StarterAssets/ThirdPersonController/Character/Animations";
        private const string PartyAnimDir = "Assets/ThirdParty/FREE/Pack_FREE_PartyCharacters/Animations";
        private const string CatAnimDir = "Assets/ThirdParty/LittleFriends-CartoonAnimals-Lite/Animations";
        private const string DefaultCatPrefabPath = "Assets/ThirdParty/LittleFriends-CartoonAnimals-Lite/Prefabs/LittleCat_Idle.prefab";

        public static void BuildOrUpdateAnimationSuite()
        {
            EnsureFolder("Assets/Animations");
            EnsureFolder(ClipsDir);
            EnsureFolder("Assets/Resources");
            EnsureFolder(ControllersDir);

            AnimationClip partyIdle = LoadClip($"{PartyAnimDir}/Idle.anim");
            AnimationClip partyRun = LoadClip($"{PartyAnimDir}/running default.anim");
            AnimationClip partyJump = LoadClip($"{PartyAnimDir}/Jump.anim");
            AnimationClip partyFall = LoadClip($"{PartyAnimDir}/fall.anim");
            AnimationClip partyWin = LoadClip($"{PartyAnimDir}/Win.anim");
            AnimationClip partyLose = LoadClip($"{PartyAnimDir}/Lose.anim");

            // Prefer real Humanoid skeletal clips from StarterAssets for Player_GrandAnimator (PFB_Chibi_Base uses Humanoid Avatar)
            AnimationClip humanoidIdle = LoadFbxClip($"{StarterHumanoidAnimDir}/Stand--Idle.anim.fbx");
            AnimationClip humanoidWalk = LoadFbxClip($"{StarterHumanoidAnimDir}/Locomotion--Walk_N.anim.fbx");
            AnimationClip humanoidRun = LoadFbxClip($"{StarterHumanoidAnimDir}/Locomotion--Run_N.anim.fbx");
            AnimationClip humanoidJump = LoadFbxClip($"{StarterHumanoidAnimDir}/Jump--Jump.anim.fbx");
            AnimationClip humanoidFall = LoadFbxClip($"{StarterHumanoidAnimDir}/Jump--InAir.anim.fbx");

            AnimationClip walkGentle = BuildProceduralClip("Player_Walk_Gentle", 0.70f, true, 0.045f, 4.5f, 0f);
            AnimationClip serveTea = BuildProceduralClip("Player_ServeTea", 0.55f, false, 0.03f, 0f, 14f);
            AnimationClip petCat = BuildProceduralClip("Player_PetCat", 0.60f, false, -0.05f, 0f, 18f);
            AnimationClip foragePick = BuildProceduralClip("Player_ForagePick", 0.50f, false, -0.08f, 0f, 22f);
            AnimationClip emoteWave = BuildProceduralClip("Player_EmoteWave", 0.75f, false, 0.06f, 8f, -6f);
            AnimationClip sitDrink = BuildProceduralClip("Customer_SitDrink", 1.20f, true, 0.015f, 2f, 4f);

            AnimationClip playerIdle = humanoidIdle ?? partyIdle;
            AnimationClip playerWalk = humanoidWalk ?? walkGentle;
            AnimationClip playerRun = humanoidRun ?? partyRun;
            AnimationClip playerJump = humanoidJump ?? partyJump;
            AnimationClip playerFall = humanoidFall ?? partyFall;

            AvatarMask upperMask = BuildUpperBodyMask();
            BuildPlayerController(playerIdle, playerWalk, playerRun, playerJump, playerFall, serveTea, petCat, foragePick, emoteWave, upperMask);
            BuildCustomerController(partyIdle, walkGentle, partyRun, sitDrink, partyWin, partyLose);
            AnimatorController catAc = BuildCatController();
            BindCatGrandAnimatorToDefaultPrefab(catAc);

            AssetDatabase.SaveAssets();
            Debug.Log("[CatCafeAnimationSuiteBuilder] Đã dựng thành công bộ Animation Suite (3 Grand AnimatorControllers + 6 Action Clips + UpperBody AvatarMask).");
        }

        private static void BuildPlayerController(
            AnimationClip idle, AnimationClip walk, AnimationClip run,
            AnimationClip jump, AnimationClip fall,
            AnimationClip serve, AnimationClip pet, AnimationClip forage, AnimationClip emote,
            AvatarMask upperMask)
        {
            string path = $"{ControllersDir}/Player_GrandAnimator.controller";
            AnimatorController ac = CreateOrResetController(path);
            AddStandardParams(ac);

            // Layer 0: Base Locomotion (Idle <-> 1D Speed BlendTree + Jump + Fall)
            AnimatorStateMachine sm0 = ac.layers[0].stateMachine;
            AnimatorState idleState = sm0.AddState("Idle");
            idleState.motion = idle ?? walk;
            sm0.defaultState = idleState;

            BlendTree locoTree;
            AnimatorState locoState = ac.CreateBlendTreeInController("Locomotion", out locoTree, 0);
            locoTree.blendType = BlendTreeType.Simple1D;
            locoTree.blendParameter = "Speed";
            locoTree.useAutomaticThresholds = false;
            locoTree.AddChild(idle ?? walk, 0f);
            locoTree.AddChild(walk, 2.5f);
            locoTree.AddChild(run ?? walk, 5.5f);

            AddBoolTransition(idleState, locoState, "IsMoving", true, 0.12f);
            AddBoolTransition(locoState, idleState, "IsMoving", false, 0.15f);

            if (jump != null)
            {
                AnimatorState jumpState = sm0.AddState("Jump");
                jumpState.motion = jump;
                var anyToJump = sm0.AddAnyStateTransition(jumpState);
                anyToJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
                anyToJump.duration = 0.08f;
                anyToJump.hasExitTime = false;
                anyToJump.interruptionSource = TransitionInterruptionSource.Source;

                var jumpToIdle = jumpState.AddTransition(idleState);
                jumpToIdle.hasExitTime = true;
                jumpToIdle.exitTime = 0.88f;
                jumpToIdle.duration = 0.12f;
            }

            if (fall != null)
            {
                AnimatorState fallState = sm0.AddState("Fall");
                fallState.motion = fall;
                AddBoolTransition(locoState, fallState, "Grounded", false, 0.10f);
                AddBoolTransition(fallState, idleState, "Grounded", true, 0.10f);
            }

            // Layer 1: UpperBody Actions (Override + AvatarMask)
            ac.AddLayer("UpperBody_Actions");
            AnimatorControllerLayer[] layers = ac.layers;
            layers[1].defaultWeight = 1f;
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            layers[1].avatarMask = upperMask;
            ac.layers = layers;

            AnimatorStateMachine sm1 = ac.layers[1].stateMachine;
            AnimatorState emptyState = sm1.AddState("Empty");
            sm1.defaultState = emptyState;

            AddOneShotAction(sm1, emptyState, "ServeTea", serve, "Serve");
            AddOneShotAction(sm1, emptyState, "PetCat", pet, "Pet");
            AddOneShotAction(sm1, emptyState, "ForagePick", forage, "Forage");
            AddOneShotAction(sm1, emptyState, "EmoteWave", emote, "Emote");

            EditorUtility.SetDirty(ac);
        }

        private static void BuildCustomerController(
            AnimationClip idle, AnimationClip walk, AnimationClip run,
            AnimationClip sitDrink, AnimationClip win, AnimationClip lose)
        {
            string path = $"{ControllersDir}/Customer_GrandAnimator.controller";
            AnimatorController ac = CreateOrResetController(path);
            AddStandardParams(ac);
            ac.AddParameter("feel", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idle ?? walk;
            sm.defaultState = idleState;

            BlendTree locoTree;
            AnimatorState locoState = ac.CreateBlendTreeInController("Locomotion", out locoTree, 0);
            locoTree.blendType = BlendTreeType.Simple1D;
            locoTree.blendParameter = "Speed";
            locoTree.useAutomaticThresholds = false;
            locoTree.AddChild(idle ?? walk, 0f);
            locoTree.AddChild(walk, 1.8f);
            locoTree.AddChild(run ?? walk, 3.8f);

            AddBoolTransition(idleState, locoState, "IsMoving", true, 0.14f);
            AddBoolTransition(locoState, idleState, "IsMoving", false, 0.16f);

            AnimatorState sitState = sm.AddState("SitDrink");
            sitState.motion = sitDrink ?? idle;
            AddBoolTransition(idleState, sitState, "IsSitting", true, 0.18f);
            AddBoolTransition(locoState, sitState, "IsSitting", true, 0.18f);
            AddBoolTransition(sitState, idleState, "IsSitting", false, 0.18f);

            if (win != null)
            {
                AnimatorState winState = sm.AddState("Happy_Win");
                winState.motion = win;
                var anyToWin = sm.AddAnyStateTransition(winState);
                anyToWin.AddCondition(AnimatorConditionMode.If, 0f, "feel");
                anyToWin.AddCondition(AnimatorConditionMode.Greater, -0.01f, "FeelScore");
                anyToWin.hasExitTime = false;
                anyToWin.canTransitionToSelf = false;
                anyToWin.duration = 0.12f;

                var toIdle = winState.AddTransition(idleState);
                toIdle.hasExitTime = true;
                toIdle.exitTime = 0.90f;
                toIdle.duration = 0.15f;
            }
            if (lose != null)
            {
                AnimatorState loseState = sm.AddState("Impatient_Lose");
                loseState.motion = lose;
                var anyToLose = sm.AddAnyStateTransition(loseState);
                anyToLose.AddCondition(AnimatorConditionMode.If, 0f, "feel");
                anyToLose.AddCondition(AnimatorConditionMode.Less, -0.01f, "FeelScore");
                anyToLose.hasExitTime = false;
                anyToLose.canTransitionToSelf = false;
                anyToLose.duration = 0.12f;

                var toIdle = loseState.AddTransition(idleState);
                toIdle.hasExitTime = true;
                toIdle.exitTime = 0.90f;
                toIdle.duration = 0.15f;
            }

            EditorUtility.SetDirty(ac);
        }

        private static AnimatorController BuildCatController()
        {
            AnimationClip idle = LoadClip($"{CatAnimDir}/02_Idle_Cat_Copy.anim");
            AnimationClip walk = LoadClip($"{CatAnimDir}/03_Walk_Cat_Copy.anim");
            AnimationClip run = LoadClip($"{CatAnimDir}/04_Run_Cat_Copy.anim");
            AnimationClip jump = LoadClip($"{CatAnimDir}/05_Jump_Cat_Copy.anim");
            AnimationClip greet = LoadClip($"{CatAnimDir}/06_Greeting_Cat_Copy.anim");
            AnimationClip eat = LoadClip($"{CatAnimDir}/07_Eat_Cat_Copy.anim");
            AnimationClip sleep1 = LoadClip($"{CatAnimDir}/08_Sleep01_Cat_Copy.anim");
            AnimationClip sleep2 = LoadClip($"{CatAnimDir}/09_Sleep02_Cat_Copy.anim");
            AnimationClip sleep3 = LoadClip($"{CatAnimDir}/10_Sleep03_Cat_Copy.anim");

            string path = $"{ControllersDir}/Cat_GrandAnimator.controller";
            AnimatorController ac = CreateOrResetController(path);
            AddStandardParams(ac);

            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            // Giữ đúng tên state gốc LittleCat để CatAI/CatStaffAI CrossFade hoạt động 100%
            AnimatorState idleState = sm.AddState("02_Idle_Cat_Copy");
            idleState.motion = idle;
            sm.defaultState = idleState;

            BlendTree locoTree;
            AnimatorState locoState = ac.CreateBlendTreeInController("Locomotion", out locoTree, 0);
            locoTree.blendType = BlendTreeType.Simple1D;
            locoTree.blendParameter = "Speed";
            locoTree.useAutomaticThresholds = false;
            if (idle != null) locoTree.AddChild(idle, 0f);
            if (walk != null) locoTree.AddChild(walk, 1.2f);
            if (run != null) locoTree.AddChild(run, 3.2f);

            AddBoolTransition(idleState, locoState, "IsMoving", true, 0.12f);
            AddBoolTransition(locoState, idleState, "IsMoving", false, 0.15f);

            AddNamedCatState(sm, idleState, locoState, "03_Walk_Cat_Copy", walk, null, false, false);
            AddNamedCatState(sm, idleState, locoState, "04_Run_Cat_Copy", run, null, false, false);
            AddNamedCatState(sm, idleState, locoState, "05_Jump_Cat_Copy", jump, "Jump", true, false);
            AddNamedCatState(sm, idleState, locoState, "06_Greeting_Cat_Copy", greet, "Greet", true, false);
            AddNamedCatState(sm, idleState, locoState, "07_Eat_Cat_Copy", eat, "Eat", true, false);
            AddNamedCatState(sm, idleState, locoState, "08_Sleep01_Cat_Copy", sleep1, null, false, true);
            AddNamedCatState(sm, idleState, locoState, "09_Sleep02_Cat_Copy", sleep2, null, false, true);
            AddNamedCatState(sm, idleState, locoState, "10_Sleep03_Cat_Copy", sleep3, null, false, true);

            EditorUtility.SetDirty(ac);
            return ac;
        }

        private static void BindCatGrandAnimatorToDefaultPrefab(AnimatorController catAc)
        {
            if (catAc == null) return;
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultCatPrefabPath);
            if (prefabAsset == null) return;

            GameObject root = PrefabUtility.LoadPrefabContents(DefaultCatPrefabPath);
            if (root == null) return;

            try
            {
                Animator anim = root.GetComponentInChildren<Animator>(true);
                if (anim != null && anim.runtimeAnimatorController != catAc)
                {
                    anim.runtimeAnimatorController = catAc;
                    PrefabUtility.SaveAsPrefabAsset(root, DefaultCatPrefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AddNamedCatState(
            AnimatorStateMachine sm,
            AnimatorState idleState,
            AnimatorState locoState,
            string stateName,
            AnimationClip clip,
            string triggerName,
            bool autoReturnToIdle,
            bool isSleepState)
        {
            if (clip == null) return;
            AnimatorState st = sm.AddState(stateName);
            st.motion = clip;
            if (!string.IsNullOrEmpty(triggerName))
            {
                var t = sm.AddAnyStateTransition(st);
                t.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
                t.duration = Mathf.Clamp(clip.length * 0.1f, 0.1f, clip.length * 0.5f);
                t.hasExitTime = false;
                t.canTransitionToSelf = false;
            }

            if (autoReturnToIdle)
            {
                var ret = st.AddTransition(idleState);
                ret.hasExitTime = true;
                ret.exitTime = 0.90f;
                ret.duration = 0.14f;
                AddBoolTransition(st, locoState, "IsMoving", true, 0.12f);
            }

            if (isSleepState)
            {
                AddBoolTransition(st, idleState, "IsSleeping", false, 0.18f);
                AddBoolTransition(st, locoState, "IsMoving", true, 0.14f);
            }
        }

        private static void AddOneShotAction(AnimatorStateMachine sm, AnimatorState emptyState, string name, AnimationClip clip, string triggerName)
        {
            AnimatorState st = sm.AddState(name);
            st.motion = clip;
            float blend = clip != null ? Mathf.Clamp(clip.length * 0.1f, 0.1f, clip.length * 0.5f) : 0.12f;

            var enter = emptyState.AddTransition(st);
            enter.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
            enter.hasExitTime = false;
            enter.duration = blend;
            enter.interruptionSource = TransitionInterruptionSource.Source;
            enter.orderedInterruption = true;

            var exit = st.AddTransition(emptyState);
            exit.hasExitTime = true;
            exit.exitTime = 0.92f;
            exit.duration = blend;
        }

        private static void AddBoolTransition(AnimatorState from, AnimatorState to, string param, bool value, float duration)
        {
            var tr = from.AddTransition(to);
            tr.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
            tr.hasExitTime = false;
            tr.duration = duration;
            tr.interruptionSource = TransitionInterruptionSource.Source;
            tr.orderedInterruption = true;
        }

        private static void AddStandardParams(AnimatorController ac)
        {
            ac.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);
            ac.AddParameter("MotionSpeed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Serve", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Pet", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Forage", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Emote", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("EmoteIndex", AnimatorControllerParameterType.Int);
            ac.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("IsSitting", AnimatorControllerParameterType.Bool);
            ac.AddParameter("FeelScore", AnimatorControllerParameterType.Float);
            ac.AddParameter("Greet", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Eat", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("IsSleeping", AnimatorControllerParameterType.Bool);
            ac.AddParameter("SleepVariant", AnimatorControllerParameterType.Int);
        }

        private static AnimatorController CreateOrResetController(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            return AnimatorController.CreateAnimatorControllerAtPath(path);
        }

        private static AvatarMask BuildUpperBodyMask()
        {
            string maskPath = $"{ClipsDir}/UpperBody_ActionMask.mask";
            AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, maskPath);
            }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                AvatarMaskBodyPart part = (AvatarMaskBodyPart)i;
                bool active = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head
                    || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                    || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;
                mask.SetHumanoidBodyPartActive(part, active);
            }
            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static AnimationClip BuildProceduralClip(string clipName, float duration, bool loop, float bobHeight, float swayDeg, float leanDeg)
        {
            string path = $"{ClipsDir}/{clipName}.anim";
            AnimationClip clip = new AnimationClip { name = clipName, frameRate = 30f };
            AnimationCurve posY = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(duration * 0.5f, bobHeight),
                new Keyframe(duration, 0f));
            AnimationCurve rotZ = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(duration * 0.25f, swayDeg),
                new Keyframe(duration * 0.75f, -swayDeg),
                new Keyframe(duration, 0f));
            AnimationCurve rotX = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(duration * 0.5f, leanDeg),
                new Keyframe(duration, 0f));

            clip.SetCurve("", typeof(Transform), "localPosition.y", posY);
            clip.SetCurve("", typeof(Transform), "localEulerAngles.z", rotZ);
            clip.SetCurve("", typeof(Transform), "localEulerAngles.x", rotX);

            SerializedObject so = new SerializedObject(clip);
            SerializedProperty settings = so.FindProperty("m_AnimationClipSettings");
            if (settings != null)
            {
                SerializedProperty loopProp = settings.FindPropertyRelative("m_LoopTime");
                if (loopProp != null) loopProp.boolValue = loop;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static AnimationClip LoadClip(string path) => AssetDatabase.LoadAssetAtPath<AnimationClip>(path);

        private static AnimationClip LoadFbxClip(string fbxPath)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            if (subAssets == null) return null;
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            return null;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            int slash = folderPath.LastIndexOf('/');
            string parent = folderPath.Substring(0, slash);
            string child = folderPath.Substring(slash + 1);
            AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
