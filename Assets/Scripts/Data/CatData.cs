using UnityEngine;

[CreateAssetMenu(fileName = "NewCatData", menuName = "Cat Cafe/Cat Data")]
public class CatData : ScriptableObject
{
    public string catName;
    public string breed;
    public int purchaseCost;
    public CatCafe.Gacha.CatRarity rarity = CatCafe.Gacha.CatRarity.Common;

    [Header("Lore & Personality")]
    public string personality = "Hiền lành, thích phơi nắng";
    public string favoriteDrink = "Sữa Cà Phê Dấu Trảo";
    [TextArea(2, 4)]
    public string bio = "Linh miêu nhỏ luôn đón chào lữ khách bên khung cửa nắng sớm.";
    [TextArea(1, 2)]
    public string loreQuote = "Meo... Trà ấm rồi, mời ngồi nghỉ một lát nhé.";
    
    [Header("Base Stats")]
    public float maxHappiness = 100f;
    public float maxHunger = 100f;
    public float baseMovementSpeed = 2f;
    
    [Header("Visuals")]
    public GameObject catPrefab;
    public Sprite icon;
}
