namespace CatCafe.Data
{
    /// <summary>
    /// Tập trung toàn bộ khóa chuỗi hệ thống (Scene, Branch ID, Equipment ID, PlayerPrefs, Resources)
    /// vào một nơi duy nhất để tránh hardcode phân tán và dễ bảo trì.
    /// </summary>
    public static class GameConstants
    {
        public static class Scenes
        {
            public const string MainMenu = "MainMenu";
            public const string CafeScene = "CafeScene";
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
            public const string LocalizationFolder = "Localization";
            public const string FirebaseWebConfig = "firebase-web-config";
        }

        public static class Prefs
        {
            public const string PlayerName = "CatCafe_PlayerName";
            public const string CachedUid = "CatCafe_CachedUID";
            public const string Language = "CatCafe_LanguageCode";
            public const string FirebaseDbUrl = "CatCafe_FirebaseDbUrl";
        }

        public static class Network
        {
            public const string DefaultLanIp = "127.0.0.1";
            public const ushort DefaultPort = 7777;
            public const int MaxPlayers = 4;
            public const uint TickRate = 30;
        }
    }
}
