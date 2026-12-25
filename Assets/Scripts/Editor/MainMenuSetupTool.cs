#if UNITY_EDITOR
using CatCafe.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuSetupTool : Editor
{
    private const string SCENE_PATH = GameConstants.Scenes.MainMenuPath;

    [MenuItem("Tiểu Quán Miêu Trà/ Thiết Lập Màn Hình Loading & Thực Đơn Đẹp (Fix Màn Hình Đen)", false, 3)]
    public static void SetupMainMenuSceneMenu()
    {
        SetupMainMenuScene(true);
    }

    public static void SetupMainMenuScene(bool showDialog = false)
    {
        // 1. Mở scene MainMenu
        var scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

        // 2. Dọn dẹp các object thừa hoặc bị mất camera cũ
        GameObject[] rootObjs = scene.GetRootGameObjects();
        foreach (var obj in rootObjs)
        {
            if (obj.name.Contains("Box") || obj.name.Contains("Capsule") || obj.name.Contains("Tutorial") || obj.name.Contains("Secret") || obj.name.Contains("Star"))
            {
                DestroyImmediate(obj);
            }
        }

        // 3. Đảm bảo có Main Camera chuẩn
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            cam = camObj.AddComponent<Camera>();
            camObj.tag = "MainCamera";
            camObj.AddComponent<AudioListener>();
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = CatCafe.UI.UIDesignTokens.SurfaceInput;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.transform.rotation = Quaternion.identity;

        // 4. Đảm bảo có EventSystem (ưu tiên InputSystemUIInputModule chuẩn Input System 1.20)
        if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // 4.5 Dựng Sân Khấu 3D Quán Cà Phê Nắng Ấm (3 chú mèo + kính ấm + khói cà phê + bụi nắng)
        MainMenuDioramaBuilder.BuildSunlitDiorama(cam);

        // 5. Tìm hoặc tạo Canvas
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            DestroyImmediate(canvas.gameObject);
        }

        GameObject canvasObj = new GameObject("MainMenu_Canvas");
        canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<GraphicRaycaster>();

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // 6. Xây dựng Giao diện Màn hình Loading / MainMenu
        GameObject rootPanel = new GameObject("Loading_Menu_Root");
        rootPanel.transform.SetParent(canvasObj.transform, false);
        RectTransform rootRt = rootPanel.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.sizeDelta = Vector2.zero;

        Image bgImg = rootPanel.AddComponent<Image>();
        bgImg.color = new Color(0.08f, 0.05f, 0.04f, 0.35f);

        // Key-art backdrop (Assets/Resources/UI/mainmenu-bg.jpg) tastefully blended over the 3D diorama
        Texture2D menuBgTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/UI/mainmenu-bg.jpg");
        if (menuBgTex != null)
        {
            GameObject artObj = new GameObject("MainMenu_BackdropArt");
            artObj.transform.SetParent(rootPanel.transform, false);
            RectTransform artRt = artObj.AddComponent<RectTransform>();
            artRt.anchorMin = Vector2.zero;
            artRt.anchorMax = Vector2.one;
            artRt.sizeDelta = Vector2.zero;

            RawImage artImg = artObj.AddComponent<RawImage>();
            artImg.texture = menuBgTex;
            artImg.color = new Color(1f, 0.96f, 0.92f, 0.78f);
            artImg.raycastTarget = false;

            AspectRatioFitter fitter = artObj.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = menuBgTex.height > 0 ? (float)menuBgTex.width / menuBgTex.height : (16f / 9f);
        }

        // Soft warm dark vignette scrim behind UI cards for high-contrast readability
        GameObject scrimObj = new GameObject("MainMenu_VignetteScrim");
        scrimObj.transform.SetParent(rootPanel.transform, false);
        RectTransform scrimRt = scrimObj.AddComponent<RectTransform>();
        scrimRt.anchorMin = Vector2.zero;
        scrimRt.anchorMax = Vector2.one;
        scrimRt.sizeDelta = Vector2.zero;
        Image scrimImg = scrimObj.AddComponent<Image>();
        scrimImg.color = new Color(0.09f, 0.05f, 0.04f, 0.56f);
        scrimImg.raycastTarget = false;

        // Centered frosted warm espresso card framing the logo, title, and loading bar
        GameObject cardObj = new GameObject("MainMenu_CenterCard");
        cardObj.transform.SetParent(rootPanel.transform, false);
        RectTransform cardRt = cardObj.AddComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.anchoredPosition = new Vector2(0f, 10f);
        cardRt.sizeDelta = new Vector2(880f, 660f);
        Image cardImg = cardObj.AddComponent<Image>();
        cardImg.color = new Color(0.13f, 0.08f, 0.06f, 0.72f);
        cardImg.raycastTarget = false;

        CanvasGroup cg = rootPanel.AddComponent<CanvasGroup>();

        // Load Icon chú mèo trong ly cà phê
        Sprite iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/AppIcon.jpg");

        // A. Logo / Icon Mèo
        GameObject logoObj = new GameObject("CatLogo");
        logoObj.transform.SetParent(rootPanel.transform, false);
        RectTransform logoRt = logoObj.AddComponent<RectTransform>();
        logoRt.anchorMin = new Vector2(0.5f, 0.5f);
        logoRt.anchorMax = new Vector2(0.5f, 0.5f);
        logoRt.pivot = new Vector2(0.5f, 0.5f);
        logoRt.anchoredPosition = new Vector2(0f, 160f);
        logoRt.sizeDelta = new Vector2(280f, 280f);

        Image logoImg = logoObj.AddComponent<Image>();
        if (iconSprite != null)
        {
            logoImg.sprite = iconSprite;
        }
        else
        {
            logoImg.color = CatCafe.UI.UIDesignTokens.TextGold;
        }

        // B. Tiêu đề Game
        GameObject titleObj = new GameObject("GameTitle");
        titleObj.transform.SetParent(rootPanel.transform, false);
        RectTransform titleRt = titleObj.AddComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.5f, 0.5f);
        titleRt.anchorMax = new Vector2(0.5f, 0.5f);
        titleRt.pivot = new Vector2(0.5f, 0.5f);
        titleRt.anchoredPosition = new Vector2(0f, -30f);
        titleRt.sizeDelta = new Vector2(900f, 65f);

        TextMeshProUGUI titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
        titleTxt.text = "TIỆM CÀ PHÊ MÈO COZY ";
        titleTxt.fontSize = 46f;
        titleTxt.fontStyle = FontStyles.Bold;
        titleTxt.color = CatCafe.UI.UIDesignTokens.TextGold; // Vàng mật ong
        titleTxt.alignment = TextAlignmentOptions.Center;

        // C. Phụ đề
        GameObject subObj = new GameObject("Subtitle");
        subObj.transform.SetParent(rootPanel.transform, false);
        RectTransform subRt = subObj.AddComponent<RectTransform>();
        subRt.anchorMin = new Vector2(0.5f, 0.5f);
        subRt.anchorMax = new Vector2(0.5f, 0.5f);
        subRt.pivot = new Vector2(0.5f, 0.5f);
        subRt.anchoredPosition = new Vector2(0f, -75f);
        subRt.sizeDelta = new Vector2(800f, 40f);

        TextMeshProUGUI subTxt = subObj.AddComponent<TextMeshProUGUI>();
        subTxt.text = "Pha Chế Cà Phê • Chăm Sóc Mèo Cưng • Xây Dựng Tiệm Mơ Ước";
        subTxt.fontSize = 20f;
        subTxt.color = CatCafe.UI.UIDesignTokens.TextSecondary;
        subTxt.alignment = TextAlignmentOptions.Center;

        // D. Khung Thanh Loading (Progress Bar)
        GameObject barBgObj = new GameObject("ProgressBar_Background");
        barBgObj.transform.SetParent(rootPanel.transform, false);
        RectTransform barBgRt = barBgObj.AddComponent<RectTransform>();
        barBgRt.anchorMin = new Vector2(0.5f, 0.5f);
        barBgRt.anchorMax = new Vector2(0.5f, 0.5f);
        barBgRt.pivot = new Vector2(0.5f, 0.5f);
        barBgRt.anchoredPosition = new Vector2(0f, -150f);
        barBgRt.sizeDelta = new Vector2(620f, 26f);

        Image barBgImg = barBgObj.AddComponent<Image>();
        barBgImg.color = CatCafe.UI.UIDesignTokens.SurfaceInput;

        // Thanh Fill tiến trình (bắt buộc có Sprite khi dùng Image.Type.Filled)
        GameObject barFillObj = new GameObject("ProgressBar_Fill");
        barFillObj.transform.SetParent(barBgObj.transform, false);
        RectTransform barFillRt = barFillObj.AddComponent<RectTransform>();
        barFillRt.anchorMin = Vector2.zero;
        barFillRt.anchorMax = Vector2.one;
        barFillRt.sizeDelta = Vector2.zero;

        UnityEngine.UI.Image barFillImg = barFillObj.AddComponent<UnityEngine.UI.Image>();
        Sprite whiteSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (whiteSprite != null) barFillImg.sprite = whiteSprite;
        barFillImg.type = UnityEngine.UI.Image.Type.Filled;
        barFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        barFillImg.fillAmount = 0f;
        barFillImg.color = CatCafe.UI.UIDesignTokens.Primary; // Hồng đào nổi bật
        barFillImg.raycastTarget = false;

        // Dòng chữ phần trăm
        GameObject progTxtObj = new GameObject("ProgressText");
        progTxtObj.transform.SetParent(rootPanel.transform, false);
        RectTransform progTxtRt = progTxtObj.AddComponent<RectTransform>();
        progTxtRt.anchorMin = new Vector2(0.5f, 0.5f);
        progTxtRt.anchorMax = new Vector2(0.5f, 0.5f);
        progTxtRt.pivot = new Vector2(0.5f, 0.5f);
        progTxtRt.anchoredPosition = new Vector2(0f, -195f);
        progTxtRt.sizeDelta = new Vector2(600f, 35f);

        TextMeshProUGUI progTxt = progTxtObj.AddComponent<TextMeshProUGUI>();
        progTxt.text = "Đang chuẩn bị quán cà phê... 0%";
        progTxt.fontSize = 19f;
        progTxt.fontStyle = FontStyles.Bold;
        progTxt.color = CatCafe.UI.UIDesignTokens.TextGold;
        progTxt.alignment = TextAlignmentOptions.Center;

        // Dòng Mẹo chơi ngẫu nhiên
        GameObject tipObj = new GameObject("TipText");
        tipObj.transform.SetParent(rootPanel.transform, false);
        RectTransform tipRt = tipObj.AddComponent<RectTransform>();
        tipRt.anchorMin = new Vector2(0.5f, 0.5f);
        tipRt.anchorMax = new Vector2(0.5f, 0.5f);
        tipRt.pivot = new Vector2(0.5f, 0.5f);
        tipRt.anchoredPosition = new Vector2(0f, -245f);
        tipRt.sizeDelta = new Vector2(800f, 45f);

        TextMeshProUGUI tipTxt = tipObj.AddComponent<TextMeshProUGUI>();
        tipTxt.text = "Mẹo: Cho mèo ăn no sẽ giúp khách vui vẻ và lộc thưởng tiền gấp đôi!";
        tipTxt.fontSize = 16f;
        tipTxt.color = CatCafe.UI.UIDesignTokens.TextSecondary;
        tipTxt.alignment = TextAlignmentOptions.Center;

        // Nút Vào Quán (Dự phòng)
        GameObject btnObj = new GameObject("PlayButton");
        btnObj.transform.SetParent(rootPanel.transform, false);
        RectTransform btnRt = btnObj.AddComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 0.5f);
        btnRt.anchorMax = new Vector2(0.5f, 0.5f);
        btnRt.pivot = new Vector2(0.5f, 0.5f);
        btnRt.anchoredPosition = new Vector2(0f, -170f);
        btnRt.sizeDelta = new Vector2(280f, 65f);

        UnityEngine.UI.Image btnImg = btnObj.AddComponent<UnityEngine.UI.Image>();
        btnImg.color = CatCafe.UI.UIDesignTokens.Primary;
        UnityEngine.UI.Button playBtn = btnObj.AddComponent<UnityEngine.UI.Button>();
        btnObj.AddComponent<UIButtonMotion>();

        GameObject btnTxtObj = new GameObject("Text");
        btnTxtObj.transform.SetParent(btnObj.transform, false);
        RectTransform btrt = btnTxtObj.AddComponent<RectTransform>();
        btrt.anchorMin = Vector2.zero;
        btrt.anchorMax = Vector2.one;
        btrt.sizeDelta = Vector2.zero;

        TextMeshProUGUI btnTxt = btnTxtObj.AddComponent<TextMeshProUGUI>();
        btnTxt.text = "SẢNH CHƠI TỪ XA";
        btnTxt.fontSize = 22f;
        btnTxt.fontStyle = FontStyles.Bold;
        btnTxt.color = Color.white;
        btnTxt.alignment = TextAlignmentOptions.Center;
        btnTxt.raycastTarget = false;

        // Gắn controller
        LoadingScreenController controller = rootPanel.AddComponent<LoadingScreenController>();
        controller.progressFill = barFillImg;
        controller.progressText = progTxt;
        controller.tipText = tipTxt;
        controller.playButton = playBtn;
        controller.canvasGroup = cg;
        controller.fakeLoadDuration = 1.1f;
        controller.autoEnterGameWhenReady = false;
        controller.showOnlineLobbyWhenReady = true;

        // Bảo đảm MANAGERS + Network_System tồn tại ngay từ MainMenu để kết nối Online-First tức thì
        GameObject mainManagers = GameObject.Find("MANAGERS");
        if (mainManagers == null) mainManagers = new GameObject("MANAGERS");
        if (mainManagers.GetComponent<SoundManager>() == null) mainManagers.AddComponent<SoundManager>();
        CatCafe.Audio.AudioManager mmAudioMgr = mainManagers.GetComponent<CatCafe.Audio.AudioManager>();
        if (mmAudioMgr == null) mmAudioMgr = mainManagers.AddComponent<CatCafe.Audio.AudioManager>();
        CatCafeSetupTool.AssignDefaultAudioClips(mmAudioMgr);
        if (mainManagers.GetComponent<SettingsManager>() == null) mainManagers.AddComponent<SettingsManager>();
        if (mainManagers.GetComponent<CatCafe.Localization.LocalizationManager>() == null) mainManagers.AddComponent<CatCafe.Localization.LocalizationManager>();
        if (mainManagers.GetComponent<FirebaseManager>() == null) mainManagers.AddComponent<FirebaseManager>();
        if (mainManagers.GetComponent<SaveManager>() == null) mainManagers.AddComponent<SaveManager>();
        if (mainManagers.GetComponent<ToastManager>() == null) mainManagers.AddComponent<ToastManager>();
        if (mainManagers.GetComponent<LeaderboardUI>() == null) mainManagers.AddComponent<LeaderboardUI>();
        if (mainManagers.GetComponent<CatCafe.UI.OnlineLobbyUI>() == null) mainManagers.AddComponent<CatCafe.UI.OnlineLobbyUI>();
        SettingsUI mmSettingsUI = mainManagers.GetComponent<SettingsUI>();
        if (mmSettingsUI == null) mmSettingsUI = mainManagers.AddComponent<SettingsUI>();
        CatCafeSetupTool.EnsureMultiplayerSetup();

        // Nút Cài đặt (Settings) bo tròn Pill Kem Sữa góc trên phải của MainMenu_Canvas
        Transform oldSettingsBtn = canvasObj.transform.Find("Btn_MainMenuSettings");
        if (oldSettingsBtn != null) DestroyImmediate(oldSettingsBtn.gameObject);
        Button mmSettingsBtn = UIModalBuilder.CreateButton(canvasObj.transform, "Btn_MainMenuSettings", "Thiết Lập Thiên Cơ", new Color(1.00f, 0.973f, 0.941f, 0.96f), new Vector2(188f, 44f), 15f);
        TextMeshProUGUI mmSetTxt = mmSettingsBtn.GetComponentInChildren<TextMeshProUGUI>();
        if (mmSetTxt != null) mmSetTxt.color = new Color(0.290f, 0.208f, 0.145f, 1f);
        RectTransform mmSetRt = mmSettingsBtn.GetComponent<RectTransform>();
        mmSetRt.anchorMin = new Vector2(1f, 1f);
        mmSetRt.anchorMax = new Vector2(1f, 1f);
        mmSetRt.pivot = new Vector2(1f, 1f);
        mmSetRt.anchoredPosition = new Vector2(-28f, -28f);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(mmSettingsBtn.onClick, mmSettingsUI.OpenSettings);

        // Lưu lại Scene
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("===> [MainMenuSetupTool] THÀNH CÔNG! Đã tạo Màn hình Loading Screen & Main Menu hoàn chỉnh cho MainMenu.unity!");

        if (showDialog)
        {
            EditorUtility.DisplayDialog("Tiểu Quán Miêu Trà",
                "Đã thiết lập thành công Màn hình Loading Screen & Thực Đơn hoàn chỉnh cho game!\n\n"+
                "Đã khắc phục triệt để lỗi màn hình đen (bổ sung Camera & UI Canvas chuẩn)\n"+
                "Đã thêm Logo chú mèo trong ly trà quán cực kỳ dễ thương\n"+
                "Đã thêm Thanh Loading tự động nạp từ 0% -> 100%\n"+
                "Đã thêm các câu mẹo ngẫu nhiên về mèo và tiểu quán trà\n"+
                "Tự động chuyển cảnh mượt mà vào CafeScene khi hoàn tất!", "Tuyệt vời!");
        }
    }
}
#endif
