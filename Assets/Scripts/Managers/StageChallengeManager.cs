using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatCafe.Branches
{
    public enum ChallengeObjectiveType
    {
        ServeCustomers,
        EarnTips,
        MaintainCatHappiness,
        NoAngryCustomers,
        ServeVIPOrRevenue
    }

    [Serializable]
    public class StageChallengeDefinition
    {
        public string challengeId;
        public string branchId;
        public int stageIndex; // 0..4
        public string title;
        public string description;
        public ChallengeObjectiveType objectiveType;
        public float target1Star;
        public float target2Star;
        public float target3Star;
        public int rewardPawGems;
        public bool grantsCatChest;
    }

    /// <summary>
    /// Hệ thống 25 Mốc Thử Thách 3 Sao (5 chi nhánh x 5 màn).
    /// Theo dõi tiến trình phục vụ khách, tiền tip, độ vui vẻ mèo, chuỗi không để khách giận, VIP/doanh thu,
    /// trao sao (1-3★), thưởng pawGems và Rương Mèo.
    /// </summary>
    public class StageChallengeManager : MonoBehaviour
    {
        public static StageChallengeManager Instance { get; private set; }

        [Header("25 Stage Challenges")]
        public List<StageChallengeDefinition> challenges = new List<StageChallengeDefinition>();

        [Header("Active Challenge Runtime")]
        public string activeBranchId = "branch_1_vintage";
        public int activeStageIndex = 0;

        public int customersServedCount = 0;
        public float tipsEarnedCount = 0f;
        public float happinessPeakScore = 0f;
        public int noAngryStreakCount = 0;
        public int angryCustomersCount = 0;
        public float vipAndRevenueScore = 0f;

        [Header("Cat Chests")]
        public int availableCatChests = 0;
        public int openedCatChests = 0;

        public event Action OnChallengesUpdated;
        public event Action<StageChallengeDefinition, int> OnStageStarImproved;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureDefault25Challenges();
        }

        public void EnsureDefault25Challenges()
        {
            if (challenges != null && challenges.Count >= 25) return;

            challenges = new List<StageChallengeDefinition>();

            string[] branchIds =
            {
                "branch_1_vintage",
                "branch_2_sakura",
                "branch_3_beach",
                "branch_4_royal",
                "branch_5_penthouse"
            };

            string[] branchShortNames =
            {
                "Đầu Ngõ",
                "Anh Đào",
                "Bãi Biển",
                "Hoàng Gia",
                "Penthouse"
            };

            for (int b = 0; b < branchIds.Length; b++)
            {
                int tier = b + 1;
                string bid = branchIds[b];
                string shortName = branchShortNames[b];

                // Màn 1: Phục vụ đủ số khách
                challenges.Add(new StageChallengeDefinition
                {
                    challengeId = $"{bid}_s1",
                    branchId = bid,
                    stageIndex = 0,
                    title = $"{shortName} 1: Đón Khách Tấp Nập",
                    description = $"Phục vụ thành công {3 * tier} / {5 * tier} / {7 * tier} lượt khách.",
                    objectiveType = ChallengeObjectiveType.ServeCustomers,
                    target1Star = 3f * tier,
                    target2Star = 5f * tier,
                    target3Star = 7f * tier,
                    rewardPawGems = 5 * tier,
                    grantsCatChest = false
                });

                // Màn 2: Đạt mốc tiền tip
                float tipBase = 30f * tier * tier;
                challenges.Add(new StageChallengeDefinition
                {
                    challengeId = $"{bid}_s2",
                    branchId = bid,
                    stageIndex = 1,
                    title = $"{shortName} 2: Mưa Tiền Tip Mèo",
                    description = $"Thu về ${tipBase:0} / ${tipBase * 2f:0} / ${tipBase * 3f:0} tiền tip từ khách hài lòng.",
                    objectiveType = ChallengeObjectiveType.EarnTips,
                    target1Star = tipBase,
                    target2Star = tipBase * 2f,
                    target3Star = tipBase * 3f,
                    rewardPawGems = 6 * tier,
                    grantsCatChest = false
                });

                // Màn 3: Duy trì độ vui vẻ mèo
                challenges.Add(new StageChallengeDefinition
                {
                    challengeId = $"{bid}_s3",
                    branchId = bid,
                    stageIndex = 2,
                    title = $"{shortName} 3: Thiên Đường Hạnh Phúc",
                    description = $"Giữ độ vui vẻ trung bình đàn mèo đạt 65% / 80% / 92% trong ca.",
                    objectiveType = ChallengeObjectiveType.MaintainCatHappiness,
                    target1Star = 65f,
                    target2Star = 80f,
                    target3Star = 92f,
                    rewardPawGems = 7 * tier,
                    grantsCatChest = true
                });

                // Màn 4: Hoàn thành không để khách tức giận
                challenges.Add(new StageChallengeDefinition
                {
                    challengeId = $"{bid}_s4",
                    branchId = bid,
                    stageIndex = 3,
                    title = $"{shortName} 4: Chuẩn 5 Sao Tận Tâm",
                    description = $"Phục vụ liên tiếp {3 + b * 2} / {5 + b * 2} / {7 + b * 2} khách mà không ai tức giận.",
                    objectiveType = ChallengeObjectiveType.NoAngryCustomers,
                    target1Star = 3f + b * 2f,
                    target2Star = 5f + b * 2f,
                    target3Star = 7f + b * 2f,
                    rewardPawGems = 8 * tier,
                    grantsCatChest = false
                });

                // Màn 5: Trùm chi nhánh — Doanh thu + VIP
                float bossTarget = 120f * tier * tier;
                challenges.Add(new StageChallengeDefinition
                {
                    challengeId = $"{bid}_s5",
                    branchId = bid,
                    stageIndex = 4,
                    title = $"{shortName} 5: Đại Tiệc VIP Chi Nhánh",
                    description = $"Đạt điểm VIP & Doanh thu {bossTarget:0} / {bossTarget * 1.8f:0} / {bossTarget * 2.6f:0}.",
                    objectiveType = ChallengeObjectiveType.ServeVIPOrRevenue,
                    target1Star = bossTarget,
                    target2Star = bossTarget * 1.8f,
                    target3Star = bossTarget * 2.6f,
                    rewardPawGems = 12 * tier,
                    grantsCatChest = true
                });
            }
        }

        public List<StageChallengeDefinition> GetChallengesForBranch(string branchId)
        {
            EnsureDefault25Challenges();
            return challenges.FindAll(c => c.branchId == branchId);
        }

        public StageChallengeDefinition GetChallenge(string branchId, int stageIndex)
        {
            EnsureDefault25Challenges();
            return challenges.Find(c => c.branchId == branchId && c.stageIndex == stageIndex);
        }

        public int GetStageStars(string branchId, int stageIndex)
        {
            if (BranchProgressionManager.Instance == null) return 0;
            var rec = BranchProgressionManager.Instance.GetProgress(branchId);
            if (rec == null || rec.stageStars == null || stageIndex < 0 || stageIndex >= rec.stageStars.Length) return 0;
            return Mathf.Clamp(rec.stageStars[stageIndex], 0, 3);
        }

        public bool StartChallenge(string branchId, int stageIndex)
        {
            if (BranchProgressionManager.Instance != null)
            {
                if (!BranchProgressionManager.Instance.SwitchBranch(branchId, true))
                {
                    return false;
                }
            }

            activeBranchId = branchId;
            activeStageIndex = Mathf.Clamp(stageIndex, 0, 4);
            ResetShiftCounters();

            StageChallengeDefinition def = GetChallenge(branchId, activeStageIndex);
            if (def != null)
            {
                ToastManager.Instance?.ShowToast($"Bắt đầu Thử Thách: {def.title}", "🎯", new Color(0.95f, 0.65f, 0.2f, 0.96f));
            }
            OnChallengesUpdated?.Invoke();
            return true;
        }

        public void ResetShiftCounters()
        {
            customersServedCount = 0;
            tipsEarnedCount = 0f;
            happinessPeakScore = SampleAverageCatHappiness();
            noAngryStreakCount = 0;
            angryCustomersCount = 0;
            vipAndRevenueScore = 0f;
        }

        public float SampleAverageCatHappiness()
        {
            if (CatManager.Instance == null) return 75f;
            var cats = CatManager.Instance.GetAllCats();
            if (cats == null || cats.Count == 0) return 75f;

            float total = 0f;
            int valid = 0;
            foreach (var c in cats)
            {
                if (c != null)
                {
                    total += c.happiness;
                    valid++;
                }
            }
            return valid > 0 ? total / valid : 75f;
        }

        public void RecordCustomerServed(float totalRevenue, float tipEarned, bool wasAngry, bool isVIP, int vipStarMultiplier = 1)
        {
            if (wasAngry)
            {
                angryCustomersCount++;
                noAngryStreakCount = 0;
            }
            else
            {
                customersServedCount++;
                noAngryStreakCount++;
                tipsEarnedCount += Mathf.Max(0f, tipEarned);
                vipAndRevenueScore += totalRevenue + (isVIP ? 100f * Mathf.Max(1, vipStarMultiplier) : 0f);
            }

            float avgHap = SampleAverageCatHappiness();
            if (avgHap > happinessPeakScore) happinessPeakScore = avgHap;

            EvaluateLiveBranchChallenges();
            OnChallengesUpdated?.Invoke();
        }

        public void EvaluateLiveBranchChallenges()
        {
            if (BranchProgressionManager.Instance == null) return;
            string bid = BranchProgressionManager.Instance.currentBranchId;
            var branchChallenges = GetChallengesForBranch(bid);

            foreach (var ch in branchChallenges)
            {
                float progressValue = GetCurrentMetricValue(ch.objectiveType);
                int earnedStars = EvaluateStarsForValue(ch, progressValue);
                if (earnedStars > 0)
                {
                    CommitStageStars(ch, earnedStars);
                }
            }
        }

        public void EvaluateEndOfShift(int shiftStars, float shiftRevenue)
        {
            vipAndRevenueScore = Mathf.Max(vipAndRevenueScore, shiftRevenue);
            EvaluateLiveBranchChallenges();
            SaveManager.Instance?.SaveGame();
        }

        public float GetCurrentMetricValue(ChallengeObjectiveType type)
        {
            switch (type)
            {
                case ChallengeObjectiveType.ServeCustomers:
                    return customersServedCount;
                case ChallengeObjectiveType.EarnTips:
                    return tipsEarnedCount;
                case ChallengeObjectiveType.MaintainCatHappiness:
                    return Mathf.Max(happinessPeakScore, SampleAverageCatHappiness());
                case ChallengeObjectiveType.NoAngryCustomers:
                    return noAngryStreakCount;
                case ChallengeObjectiveType.ServeVIPOrRevenue:
                    float shiftRev = LevelManager.Instance != null ? LevelManager.Instance.currentShiftRevenue : 0f;
                    return Mathf.Max(vipAndRevenueScore, shiftRev);
                default:
                    return 0f;
            }
        }

        public static int EvaluateStarsForValue(StageChallengeDefinition def, float value)
        {
            if (def == null) return 0;
            if (value >= def.target3Star) return 3;
            if (value >= def.target2Star) return 2;
            if (value >= def.target1Star) return 1;
            return 0;
        }

        private void CommitStageStars(StageChallengeDefinition def, int newStars)
        {
            if (BranchProgressionManager.Instance == null || def == null) return;
            var rec = BranchProgressionManager.Instance.GetProgress(def.branchId);
            if (rec == null || rec.stageStars == null || def.stageIndex < 0 || def.stageIndex >= rec.stageStars.Length) return;

            int oldStars = rec.stageStars[def.stageIndex];
            if (newStars > oldStars)
            {
                rec.stageStars[def.stageIndex] = newStars;
                int deltaStars = newStars - oldStars;
                int bonusGems = Mathf.Max(1, Mathf.RoundToInt(def.rewardPawGems * (deltaStars / 3f)));
                GameManager.Instance?.AddGems(bonusGems);

                if (oldStars == 0 && def.grantsCatChest)
                {
                    availableCatChests++;
                    ToastManager.Instance?.ShowToast($"Nhận 1 RƯƠNG MÈO từ {def.title}!", "🎁", new Color(0.95f, 0.72f, 0.2f, 0.96f));
                }

                OnStageStarImproved?.Invoke(def, newStars);
                UIManager.Instance?.ShowFloatingTextAtCamera($"⭐ +{deltaStars} Sao ({def.title}) | +{bonusGems} 🐾", Color.yellow, 2.5f);
                BranchProgressionManager.Instance.CheckAndUnlockEligibleBranches(true);
            }
        }

        public bool OpenCatChest()
        {
            if (availableCatChests <= 0)
            {
                ToastManager.Instance?.ShowToast("Chưa có Rương Mèo! Hãy đạt sao ở Màn 3 hoặc Màn 5 của mỗi Chi Nhánh.", "🎁");
                return false;
            }

            availableCatChests--;
            openedCatChests++;

            int gemBonus = UnityEngine.Random.Range(8, 16);
            float coinBonus = UnityEngine.Random.Range(120f, 240f);
            GameManager.Instance?.AddGems(gemBonus);
            MoneyManager.Instance?.AddMoney(coinBonus);

            // Tăng EXP sao cho toàn bộ mèo đang có
            if (CatManager.Instance != null)
            {
                foreach (var cat in CatManager.Instance.GetAllCats())
                {
                    if (cat != null)
                    {
                        cat.AddStarExp(35f);
                        cat.happiness = Mathf.Min(100f, cat.happiness + 20f);
                    }
                }
            }

            SoundManager.Instance?.PlayUpgrade();
            Camera cam = Camera.main;
            Vector3 vfxPos = cam != null ? cam.transform.position + cam.transform.forward * 2.5f : Vector3.zero;
            CatVFXManager.Instance?.SpawnConfettiCelebration(vfxPos);
            ToastManager.Instance?.ShowToast($"Mở Rương Mèo thành công! +${coinBonus:0} & +{gemBonus} pawGems +35 Star EXP!", "🎁", new Color(0.95f, 0.68f, 0.15f, 0.98f));

            OnChallengesUpdated?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }
    }
}
