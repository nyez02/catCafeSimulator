using System;
using UnityEngine;

public enum TutorialStep
{
    NotStarted,
    BrewAtBar,             // Bước 1: Đến quầy pha chế & pha ly cà phê đầu tiên
    ServeCustomer,         // Bước 2: Phục vụ khách đang ngồi bàn
    FeedAndPetCat,         // Bước 3: Đổ đầy bát thức ăn & vuốt ve mèo
    BuyTableOrCat,         // Bước 4: Mở Shop mua thêm bàn hoặc mèo mới
    ExploreCoopAndQuests,  // Bước 5: Mở Bảng Nhiệm vụ / Co-op Online nhận quà khởi nghiệp
    Completed
}

/// <summary>
/// Hướng Dẫn Tân Thủ 5 Bước (FTUE):
/// - Tự động kích hoạt cho người chơi mới (kèm nút Bỏ Qua).
/// - Tương thích hoàn toàn với chế độ Solo lẫn mở phòng Co-op Online ngay từ đầu.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Header("State")]
    public TutorialStep currentStep = TutorialStep.NotStarted;
    public bool isTutorialActive = false;

    private bool step3BowlDone = false;
    private bool step3PetDone = false;

    public event Action<TutorialStep, string> OnTutorialStepChanged;
    public event Action OnTutorialFinished;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void StartTutorial()
    {
        if (currentStep == TutorialStep.Completed) return;
        step3BowlDone = false;
        step3PetDone = false;
        isTutorialActive = true;
        SetStep(TutorialStep.BrewAtBar);
    }

    public void SkipTutorial()
    {
        if (!isTutorialActive && currentStep == TutorialStep.Completed) return;
        isTutorialActive = false;
        currentStep = TutorialStep.Completed;
        OnTutorialStepChanged?.Invoke(currentStep, "");
        OnTutorialFinished?.Invoke();
        SaveManager.Instance?.SaveGame();
        ToastManager.Instance?.ShowToast("Đã bỏ qua hướng dẫn tân thủ. Chúc bạn kinh doanh phát đạt!", "🐾");
    }

    public void SetStep(TutorialStep step)
    {
        currentStep = step;
        string instruction = GetStepInstruction(step);

        OnTutorialStepChanged?.Invoke(currentStep, instruction);

        if (step == TutorialStep.Completed)
        {
            CompleteTutorial();
        }
    }

    public string GetStepInstruction(TutorialStep step)
    {
        switch (step)
        {
            case TutorialStep.BrewAtBar:
                return "Bước 1/5: Di chuyển đến quầy & bấm 'Phục Vụ Cafe' [E] để pha ly đầu tiên!";
            case TutorialStep.ServeCustomer:
                return "Bước 2/5: Tuyệt! Hãy phục vụ cà phê cho khách đang ngồi bàn!";
            case TutorialStep.FeedAndPetCat:
                string bTag = step3BowlDone ? "✔" : "chưa";
                string pTag = step3PetDone ? "✔" : "chưa";
                return $"Bước 3/5: Cho mèo ăn ({bTag}) & vuốt ve 1 bé mèo ({pTag})!";
            case TutorialStep.BuyTableOrCat:
                return "Bước 4/5: Mở Cửa Hàng [Tab] để mua thêm 1 bàn hoặc đón bé mèo mới!";
            case TutorialStep.ExploreCoopAndQuests:
                return "Bước 5/5: Mở Bảng Nhiệm Vụ [J] hoặc Phòng Co-op Online để nhận quà khởi nghiệp!";
            case TutorialStep.Completed:
                return "🎉 Hoàn tất Tân Thủ! Quán Cà Phê Mèo của bạn chính thức khởi hành!";
            default:
                return "";
        }
    }

    public void OnCoffeeBrewed()
    {
        if (!isTutorialActive) return;
        if (currentStep == TutorialStep.BrewAtBar)
        {
            SetStep(TutorialStep.ServeCustomer);
        }
    }

    public void OnCoffeeServed()
    {
        if (!isTutorialActive) return;
        if (currentStep == TutorialStep.BrewAtBar || currentStep == TutorialStep.ServeCustomer)
        {
            SetStep(TutorialStep.FeedAndPetCat);
        }
    }

    public void OnBowlRefilled()
    {
        if (!isTutorialActive || currentStep != TutorialStep.FeedAndPetCat) return;
        step3BowlDone = true;
        if (step3PetDone)
        {
            SetStep(TutorialStep.BuyTableOrCat);
        }
        else
        {
            SetStep(TutorialStep.FeedAndPetCat);
        }
    }

    public void OnCatPetted()
    {
        if (!isTutorialActive) return;
        if (currentStep == TutorialStep.FeedAndPetCat)
        {
            step3PetDone = true;
            if (step3BowlDone)
            {
                SetStep(TutorialStep.BuyTableOrCat);
            }
            else
            {
                SetStep(TutorialStep.FeedAndPetCat);
            }
        }
    }

    public void OnShopOpened()
    {
        // Mở shop vẫn giữ Bước 4 cho đến khi mua bàn/mèo, hoặc nếu tiền không đủ vẫn hướng dẫn mua
    }

    public void OnShopPurchasedExpansion()
    {
        if (!isTutorialActive) return;
        if (currentStep == TutorialStep.BuyTableOrCat)
        {
            SetStep(TutorialStep.ExploreCoopAndQuests);
        }
    }

    public void OnCoopOrQuestsOpened()
    {
        if (!isTutorialActive) return;
        if (currentStep == TutorialStep.ExploreCoopAndQuests)
        {
            SetStep(TutorialStep.Completed);
        }
    }

    private void CompleteTutorial()
    {
        isTutorialActive = false;

        MoneyManager.Instance?.AddMoney(80f);
        GameManager.Instance?.AddGems(15);
        SoundManager.Instance?.PlayUpgrade();

        UIManager.Instance?.ShowFloatingTextAtCamera("🎁 Quà Khởi Nghiệp Tân Thủ: +$80 & +15 🐾!", Color.green, 2.5f);
        ToastManager.Instance?.ShowToast("Hoàn tất Tân Thủ 5 bước! Nhận thưởng +$80 & +15 pawGems!", "🎉", new Color(0.22f, 0.72f, 0.45f));

        OnTutorialFinished?.Invoke();
        SaveManager.Instance?.SaveGame();
    }
}
