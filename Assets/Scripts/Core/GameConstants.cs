using UnityEngine;

namespace CatCafe.Core
{
    /// <summary>
    /// Single Source of Truth for all technical string keys, scene names, tags, layers,
    /// PlayerPrefs keys, Resources paths, network defaults, and theme color hex codes.
    /// </summary>
    public static class GameConstants
    {
        public static class Scenes
        {
            public const string MainMenu = "MainMenu";
            public const string CafeScene = "CafeScene";
            public const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
            public const string CafeScenePath = "Assets/CafeScene.unity";
        }

        public static class Tags
        {
            public const string Untagged = "Untagged";
            public const string Player = "Player";
            public const string MainCamera = "MainCamera";
        }

        public static class Layers
        {
            public const string Default = "Default";
            public const string UI = "UI";
            public const string Environment = "Environment";
            public const string Player = "Player";
            public const string Cat = "Cat";
            public const string Customer = "Customer";

            public const int EnvironmentIndex = 8;
            public const int PlayerIndex = 9;
            public const int CatIndex = 10;
            public const int CustomerIndex = 11;
        }

        public static class Branches
        {
            public const string Vintage = "branch_1_vintage";
            public const string Sakura = "branch_2_sakura";
            public const string Beach = "branch_3_beach";
            public const string Royal = "branch_4_royal";
            public const string Penthouse = "branch_5_penthouse";
        }

        public static class Equipment
        {
            public const string EspressoMachine = "espresso_machine";
            public const string PastryCounter = "pastry_counter";
            public const string CoolingUnit = "cooling_unit";
        }

        public static class ResourcesPaths
        {
            public const string DesignTokens = "UI/design-tokens";
            public const string Wardrobe = "Data/wardrobe";
            public const string Recipes = "Data/recipes";
            public const string GameBalance = "Data/game-balance";
            public const string CutscenesData = "Data/cutscenes";
            public const string LocalizationFolder = "Localization";
            public const string FirebaseWebConfig = "firebase-web-config";

            public const string ConfigsFolder = "Configs";
            public const string EconomyConfig = "Configs/EconomyBalanceConfig";
            public const string BranchConfig = "Configs/BranchBalanceConfig";
            public const string ProgressionConfig = "Configs/ProgressionBalanceConfig";
        }

        public static class AssetPaths
        {
            public const string ConfigsAssetFolder = "Assets/Resources/Configs";
            public const string EconomyConfigAsset = "Assets/Resources/Configs/EconomyBalanceConfig.asset";
            public const string BranchConfigAsset = "Assets/Resources/Configs/BranchBalanceConfig.asset";
            public const string ProgressionConfigAsset = "Assets/Resources/Configs/ProgressionBalanceConfig.asset";
            public const string TmpSettingsAsset = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
            public const string DefaultCatPrefab = "Assets/ThirdParty/LittleFriends-CartoonAnimals-Lite/Prefabs/LittleCat_Idle.prefab";
            public const string NetPlayerPrefab = "Assets/Multiplayer/Net_CoopPlayer.prefab";
        }

        public static class Prefs
        {
            public const string PlayerName = "CatCafe_PlayerName";
            public const string CachedUid = "CatCafe_CachedUID";
            public const string Language = "CatCafe_LanguageCode";
            public const string FirebaseDbUrl = "CatCafe_FirebaseDbUrl";

            public const string AudioMaster = "Audio_MasterVolume";
            public const string AudioBgm = "Sound_BGM_Volume";
            public const string AudioSfx = "Sound_SFX_Volume";
            public const string AudioMasterMute = "Audio_MasterMute";
            public const string AudioBgmMute = "Audio_BgmMute";
            public const string AudioSfxMute = "Audio_SfxMute";

            public const string SoundBgmVol = "Sound_BGM_Volume";
            public const string SoundSfxVol = "Sound_SFX_Volume";
            public const string SettingsKeyPrefix = "CatCafe_Settings_";
            public const string SettingsQuality = "Settings_Quality";
            public const string SettingsTargetFps = "Settings_TargetFPS";

            public const string CurrentMapTheme = "CatCafe_SelectedMapTheme";
            public const string HiredStaff = "CatCafe_HiredStaffIds";
            public const string FriendCode = "CatCafe_MyFriendCode";
            public const string FriendsCache = "CatCafe_FriendsCache";
            public const string GiftsCache = "CatCafe_InboxGifts";
            public const string TutorialCompleted = "Tutorial_Completed";
            public const string UiThemeIndex = "CatCafe_UIThemeIndex";
            public const string IntroCutscenePlayed = "CatCafe_IntroCutscenePlayed";
            public const string BranchCutscenePrefix = "CatCafe_BranchCutscene_";
        }

        public static class Network
        {
            public const string DefaultLanIp = "127.0.0.1";
            public const ushort DefaultPort = 7777;
            public const int MaxPlayers = 4;
            public const uint TickRate = 30;
            public const float DefaultSnapshotHz = 10f;
            public const int DefaultMaxSyncedCats = 24;
            public const int DefaultMaxSyncedCustomers = 16;
            public const int DefaultMaxReconnectAttempts = 3;
            public const int DefaultReconnectBackoffMs = 1500;
        }

        public static class Colors
        {
            public const string PrimaryHex = "#C87D4B";
            public const string SecondaryHex = "#5C3D2E";
            public const string SurfaceHex = "#FFF8F0";
            public const string SuccessHex = "#4CAF50";
            public const string DangerHex = "#E53935";
            public const string WarningHex = "#FFB300";
            public const string InfoHex = "#29B6F6";
            public const string GemHex = "#64B5F6";
            public const string GoldHex = "#FFD54F";
            public const string TextDarkHex = "#3E2723";
            public const string TextLightHex = "#FFF8F0";
            public const string AdoptionGoldHex = "#FFD180";
            public const string AdoptionWarmHex = "#FF9E80";

            public static Color ParseHex(string hex, Color fallback)
            {
                return !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color c)
                    ? c
                    : fallback;
            }
        }

        public static class SceneObjects
        {
            public const string Player = "Player";
            public const string CafeCounter = "CafeCounter";
            public const string SpawnPoint = "SpawnPoint";
            public const string ExitPoint = "ExitPoint";
            public const string CatPlaygroundRoom = "CatPlaygroundRoom";
        }
    }
}
