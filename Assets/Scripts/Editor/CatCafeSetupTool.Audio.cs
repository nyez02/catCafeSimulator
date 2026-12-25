#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public partial class CatCafeSetupTool
{
    /// <summary>
    /// Wires warm studio-balanced BGM and SFX AudioClips onto AudioManager in both MainMenu and CafeScene.
    /// </summary>
    public static void AssignDefaultAudioClips(CatCafe.Audio.AudioManager audioMgr)
    {
        if (audioMgr == null) return;

        audioMgr.defaultBgmClip = LoadClipOrKeep("Assets/Resources/Audio/bgm_cozy_cafe.wav", audioMgr.defaultBgmClip);
        audioMgr.sakuraBgmClip = LoadClipOrKeep("Assets/Resources/Audio/bgm_sakura_breeze.wav", audioMgr.sakuraBgmClip);
        audioMgr.nightGalaBgmClip = LoadClipOrKeep("Assets/Resources/Audio/bgm_night_gala.wav", audioMgr.nightGalaBgmClip);

        audioMgr.doorbellClip = LoadClipOrKeep("Assets/Resources/Audio/sfx_doorbell_cozy.wav", audioMgr.doorbellClip);
        audioMgr.coffeeMachineClip = LoadClipOrKeep("Assets/Resources/Audio/sfx_coffee_brew.wav", audioMgr.coffeeMachineClip);
        audioMgr.coinClip = LoadClipOrKeep("Assets/Resources/Audio/sfx_coin_warm.wav", audioMgr.coinClip);
        audioMgr.meowClip = LoadClipOrKeep("Assets/Resources/Audio/sfx_cat_meow.wav", audioMgr.meowClip);
        audioMgr.chestOpenClip = LoadClipOrKeep("Assets/Resources/Audio/sfx_chest_warm.wav", audioMgr.chestOpenClip);
        audioMgr.clickClip = LoadClipOrKeep("Assets/Resources/Audio/sfx_click_wood.wav", audioMgr.clickClip);
        EditorUtility.SetDirty(audioMgr);
    }

    private static AudioClip LoadClipOrKeep(string assetPath, AudioClip fallback)
    {
        AudioClip loaded = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        return loaded != null ? loaded : fallback;
    }
}
#endif
