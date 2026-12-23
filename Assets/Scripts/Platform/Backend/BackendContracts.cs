using System;

namespace CatCafe.Backend
{
    [Serializable]
    public class BackendConfigData
    {
        public string baseUrl = "http://127.0.0.1:8787";
        public bool enableRemoteBackend = false;
        public int timeoutSeconds = 6;
        public bool syncI18nOnStart = false;
    }

    [Serializable]
    public class BackendHealthResponse
    {
        public string status;
        public string service;
        public string[] locales;
        public int branches;
    }

    [Serializable]
    public class ServePayoutRequest
    {
        public float basePrice = 15f;
        public float baseTip = 0f;
        public int recipeStar = 1;
        public int pastryLevel = 1;
        public bool isVip;
        public bool isCriticSatisfied;
        public bool isNightGala;
        public bool isSynergyActive;
        public bool isHeatwavePenalty;
        public int vipStarMultiplier = 1;
    }

    [Serializable]
    public class ServePayoutResponse
    {
        public float totalMoney;
        public float effectiveTip;
        public int expGain;
    }

    [Serializable]
    public class GachaRollRequest
    {
        public int count = 1;
        public int currentGems;
        public bool useTickets;
        public int currentTickets;
        public int epicPity;
        public int mythicPity;
        public string[] ownedIds;
    }

    [Serializable]
    public class GachaRollItemDto
    {
        public string id;
        public string rarity;
        public string nameKey;
        public bool isDuplicate;
        public int shardsAwarded;
    }

    [Serializable]
    public class GachaRollResponse
    {
        public bool ok;
        public string code;
        public string error;
        public int count;
        public int newGems;
        public int newTickets;
        public int epicPity;
        public int mythicPity;
        public GachaRollItemDto[] results;
    }

    [Serializable]
    public class SaveVerifyResponse
    {
        public bool valid;
        public string reason;
        public string hash;
    }
}
