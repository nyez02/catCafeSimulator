using CatCafe.Core;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class UIThemePalette
{
    public string themeName = "Trà Quán Ấm Áp";
    public Color panelBackgroundColor = new Color(0.98f, 0.94f, 0.88f, 0.95f); // Kem ấm
    public Color primaryAccentColor = new Color(0.95f, 0.55f, 0.25f, 1f);      // Cam đào
    public Color buttonNormalColor = new Color(0.92f, 0.65f, 0.35f, 1f);       // Nâu mật ong
    public Color textHeaderColor = new Color(0.35f, 0.22f, 0.15f, 1f);         // Nâu cà phê đậm
    public Color textBodyColor = new Color(0.25f, 0.25f, 0.25f, 1f);
}

public class UIThemeManager : PersistentSingleton<UIThemeManager>
{

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState() => Instance = null;

    [Header("Available Themes")]
    public List<UIThemePalette> themes = new List<UIThemePalette>();
    public int currentThemeIndex = 0;

    public event Action<UIThemePalette> OnThemeChanged;

    private const string PREF_THEME_INDEX = GameConstants.Prefs.UiThemeIndex;

    protected override void OnSingletonAwake()
    {
        InitializeDefaultThemes();
        int savedIdx = PlayerPrefs.GetInt(PREF_THEME_INDEX, 0);
        currentThemeIndex = Mathf.Clamp(savedIdx, 0, Mathf.Max(0, themes.Count - 1));
    }

    private void InitializeDefaultThemes()
    {
        if (themes.Count == 0)
        {
            // 0. Warm Cream (Kem Sữa #FFF8F0 - Nâu Espresso #3D291C - Xanh Matcha #4E9A74)
            themes.Add(new UIThemePalette
            {
                themeName = "Trà Quán Ấm Áp (Kem Sữa & Lục Trà)",
                panelBackgroundColor = new Color(0.996f, 0.969f, 0.933f, 0.96f),
                primaryAccentColor = new Color(0.306f, 0.604f, 0.455f, 1f),
                buttonNormalColor = new Color(0.902f, 0.541f, 0.224f, 1f),
                textHeaderColor = new Color(0.239f, 0.161f, 0.110f, 1f),
                textBodyColor = new Color(0.349f, 0.259f, 0.200f, 1f)
            });

            // 1. Cozy Espresso (Nâu Đậm Đặc Trưng — tương phản rõ với Theme 0)
            themes.Add(new UIThemePalette
            {
                themeName = "Hắc Phê Cổ Điển (Đặc Trưng)",
                panelBackgroundColor = CatCafe.UI.UIDesignTokens.Surface,
                primaryAccentColor = CatCafe.UI.UIDesignTokens.Primary,
                buttonNormalColor = CatCafe.UI.UIDesignTokens.Secondary,
                textHeaderColor = CatCafe.UI.UIDesignTokens.TextGold,
                textBodyColor = CatCafe.UI.UIDesignTokens.TextPrimary
            });

            // 2. Lofi Midnight (Đêm Lofi: Tím huyền ảo, êm dịu mắt)
            themes.Add(new UIThemePalette
            {
                themeName = "Dạ Nguyệt Tĩnh Mịch (Đêm Huyền Ảo)",
                panelBackgroundColor = new Color(0.12f, 0.11f, 0.18f, 0.95f),
                primaryAccentColor = new Color(0.72f, 0.45f, 0.95f, 1f),
                buttonNormalColor = new Color(0.45f, 0.35f, 0.75f, 1f),
                textHeaderColor = new Color(0.92f, 0.88f, 1f, 1f),
                textBodyColor = new Color(0.88f, 0.88f, 0.94f, 1f)
            });

            // 3. Pastel Sakura (Hoa Anh Đào: Hồng phấn ngọt ngào)
            themes.Add(new UIThemePalette
            {
                themeName = "Anh Đào Phấn Sắc (Hoa Anh Đào)",
                panelBackgroundColor = new Color(0.99f, 0.92f, 0.95f, 0.96f),
                primaryAccentColor = new Color(0.92f, 0.42f, 0.60f, 1f),
                buttonNormalColor = new Color(0.86f, 0.48f, 0.65f, 1f),
                textHeaderColor = new Color(0.42f, 0.14f, 0.25f, 1f),
                textBodyColor = new Color(0.36f, 0.18f, 0.24f, 1f)
            });
        }
    }

    public UIThemePalette GetCurrentTheme()
    {
        if (themes.Count == 0) InitializeDefaultThemes();
        int idx = Mathf.Clamp(currentThemeIndex, 0, themes.Count - 1);
        return themes[idx];
    }

    public void SetTheme(int index)
    {
        if (index < 0 || index >= themes.Count) return;
        currentThemeIndex = index;
        PlayerPrefs.SetInt(PREF_THEME_INDEX, currentThemeIndex);
        PlayerPrefs.Save();

        OnThemeChanged?.Invoke(GetCurrentTheme());
        Debug.Log($"[UIThemeManager] Đã chuyển đổi theme giao diện sang: {themes[index].themeName}");
    }

    public void CycleNextTheme()
    {
        int next = (currentThemeIndex + 1) % themes.Count;
        SetTheme(next);

        if (UIManager.Instance != null)
        {
            Camera cam = Camera.main;
            Vector3 pos = cam != null ? cam.transform.position + cam.transform.forward * 2f : Vector3.zero;
            UIManager.Instance.ShowFloatingText($"Giao Diện: {GetCurrentTheme().themeName}!", pos, Color.cyan);
        }
    }
}
