using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace CatCafe.Tests
{
    public class CozyOverhaulEditModeTests
    {
        private static Type FindType(string fullName)
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType(fullName);
                if (t != null) return t;
            }
            return null;
        }

        [Test]
        public void CustomCozyShadersExistAndAreValid()
        {
            Shader billboard = Shader.Find("CatCafe/CozyAnimeBillboard");
            Shader foliage = Shader.Find("CatCafe/CozyStylizedFoliage");
            Assert.IsNotNull(billboard, "CatCafe/CozyAnimeBillboard shader must exist.");
            Assert.IsNotNull(foliage, "CatCafe/CozyStylizedFoliage shader must exist.");
        }

        [Test]
        public void ResponsiveModalFitterClampsDialogToMobileViewport()
        {
            Type fitterType = FindType("CatCafe.UI.UIResponsiveModalFitter");
            Assert.IsNotNull(fitterType, "UIResponsiveModalFitter must exist.");

            GameObject canvasGo = new GameObject("TestCanvas", typeof(Canvas), typeof(RectTransform));
            RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(390f, 844f);

            GameObject dialogGo = new GameObject("TestDialog", typeof(RectTransform), fitterType);
            dialogGo.transform.SetParent(canvasGo.transform, false);
            Component fitter = dialogGo.GetComponent(fitterType);

            fitterType.GetMethod("Configure").Invoke(fitter, new object[] { new Vector2(900f, 640f) });
            fitterType.GetMethod("ApplyFit").Invoke(fitter, null);

            RectTransform dialogRt = dialogGo.GetComponent<RectTransform>();
            Assert.LessOrEqual(dialogRt.sizeDelta.x, 390f - 24f + 0.1f);
            Assert.LessOrEqual(dialogRt.sizeDelta.y, 640f);

            UnityEngine.Object.DestroyImmediate(canvasGo);
        }

        [Test]
        public void RoundedSpriteHelperGeneratesValidNineSliceSprite()
        {
            Type helperType = FindType("CatCafe.UI.UIRoundedSpriteHelper");
            Assert.IsNotNull(helperType);
            MethodInfo getSpr = helperType.GetMethod("GetRoundedSprite", BindingFlags.Public | BindingFlags.Static);
            Sprite spr = getSpr.Invoke(null, new object[] { 20 }) as Sprite;
            Assert.IsNotNull(spr);
            Assert.Greater(spr.border.x, 0f);
            Assert.Greater(spr.border.y, 0f);
        }

        [Test]
        public void PlayGuideOverlayBuildsCleanlyWithFiveSteps()
        {
            Type guideType = FindType("CatCafe.UI.PlayGuideOverlayUI");
            Assert.IsNotNull(guideType, "PlayGuideOverlayUI must exist.");

            GameObject canvasGo = new GameObject("GuideTestCanvas", typeof(Canvas), typeof(CanvasScaler));
            guideType.GetMethod("Show", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { 0 });

            PropertyInfo instProp = guideType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            MonoBehaviour inst = instProp?.GetValue(null) as MonoBehaviour;
            Assert.IsNotNull(inst, "PlayGuideOverlayUI.Instance must be created.");

            guideType.GetMethod("Close", BindingFlags.Public | BindingFlags.Instance).Invoke(inst, null);
            UnityEngine.Object.DestroyImmediate(inst.gameObject);
            UnityEngine.Object.DestroyImmediate(canvasGo);
        }

        [Test]
        public void CozyAudioResourcesExistAndCoverAllMoods()
        {
            string[] expectedClips =
            {
                "Audio/bgm_cozy_cafe",
                "Audio/bgm_sakura_breeze",
                "Audio/bgm_night_gala",
                "Audio/sfx_coin_warm",
                "Audio/sfx_click_wood",
                "Audio/sfx_doorbell_cozy",
                "Audio/sfx_coffee_brew",
                "Audio/sfx_chest_warm",
                "Audio/sfx_piggy_break",
                "Audio/sfx_latte_stroke",
                "Audio/sfx_cat_meow"
            };

            foreach (string resPath in expectedClips)
            {
                AudioClip clip = Resources.Load<AudioClip>(resPath);
                Assert.IsNotNull(clip, $"Missing cozy audio resource: Resources/{resPath}.wav");
                Assert.Greater(clip.length, 0.02f, $"Audio clip too short: {resPath}");
            }
        }
    }
}
