using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace CatCafe.Tests
{
    public class I18nAndBackendEditModeTests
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
        public void I18nServiceSupportsI18nextPluralNamedInterpolationAndFallback()
        {
            Type svcType = FindType("CatCafe.Localization.I18n.I18nService");
            Assert.IsNotNull(svcType, "I18nService type should exist.");

            object svc = Activator.CreateInstance(svcType);
            svcType.GetProperty("DefaultLocale").SetValue(svc, "vi");

            MethodInfo loadI18next = svcType.GetMethod("LoadI18nextJson");
            int viCount = (int)loadI18next.Invoke(svc, new object[]
            {
                "vi",
                @"{""locale"":""vi"",""format"":""i18next-v4-flat"",""translation"":{""greeting"":""Chào {{name}}!"",""only_vi"":""Chỉ có tiếng Việt""}}"
            });
            int enCount = (int)loadI18next.Invoke(svc, new object[]
            {
                "en",
                @"{""locale"":""en"",""format"":""i18next-v4-flat"",""translation"":{""greeting"":""Hello {{name}}!"",""cats_one"":""{{count}} cat"",""cats_other"":""{{count}} cats""}}"
            });

            Assert.AreEqual(2, viCount);
            Assert.AreEqual(3, enCount);

            svcType.GetMethod("SetLocale").Invoke(svc, new object[] { "en-US", false });
            var vars = new Dictionary<string, object> { ["name"] = "Miu" };
            Assert.AreEqual("Hello Miu!", (string)svcType.GetMethod("TranslateNamed").Invoke(svc, new object[] { "greeting", vars, null }));
            Assert.AreEqual("1 cat", (string)svcType.GetMethod("TranslatePlural").Invoke(svc, new object[] { "cats", 1d, null, null }));
            Assert.AreEqual("4 cats", (string)svcType.GetMethod("TranslatePlural").Invoke(svc, new object[] { "cats", 4d, null, null }));
            Assert.AreEqual("Chỉ có tiếng Việt", (string)svcType.GetMethod("Translate").Invoke(svc, new object[] { "only_vi", null }));
        }

        [Test]
        public void EmbeddedViAndEnLocalizationTablesHaveFullParity()
        {
            TextAsset vi = Resources.Load<TextAsset>("Localization/vi");
            TextAsset en = Resources.Load<TextAsset>("Localization/en");
            Assert.IsNotNull(vi, "Resources/Localization/vi.json missing");
            Assert.IsNotNull(en, "Resources/Localization/en.json missing");

            Type svcType = FindType("CatCafe.Localization.I18n.I18nService");
            object svc = Activator.CreateInstance(svcType);
            MethodInfo loadLegacy = svcType.GetMethod("LoadLegacyEntriesJson");
            MethodInfo countFn = svcType.GetMethod("GetEntryCount");

            loadLegacy.Invoke(svc, new object[] { "vi", vi.text });
            loadLegacy.Invoke(svc, new object[] { "en", en.text });

            int viCnt = (int)countFn.Invoke(svc, new object[] { "vi" });
            int enCnt = (int)countFn.Invoke(svc, new object[] { "en" });
            Assert.GreaterOrEqual(viCnt, 317);
            Assert.AreEqual(viCnt, enCnt);
        }

        [Test]
        public void LocalizedTextBindI18nUpdatesImmediatelyOnLocaleChange()
        {
            Type mgrType = FindType("CatCafe.Localization.LocalizationManager");
            Type extType = FindType("CatCafe.Localization.I18nBindingExtensions");
            Assert.IsNotNull(mgrType, "LocalizationManager should exist.");
            Assert.IsNotNull(extType, "I18nBindingExtensions should exist.");

            GameObject mgrGo = new GameObject("TempLocMgr");
            GameObject txtGo = new GameObject("TempTxt", typeof(RectTransform), typeof(TextMeshProUGUI));
            try
            {
                Component mgr = mgrGo.AddComponent(mgrType);
                mgrType.BaseType.BaseType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.SetValue(null, mgr);
                MethodInfo initFn = mgrType.GetMethod("OnSingletonAwake", BindingFlags.Instance | BindingFlags.NonPublic);
                initFn?.Invoke(mgr, null);

                TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
                object lt = extType.GetMethod("BindI18n").Invoke(null, new object[] { tmp, "guide.title", "", "" });
                Assert.IsNotNull(lt);

                mgrType.GetMethod("SetLanguage").Invoke(mgr, new object[] { "vi" });
                lt.GetType().GetMethod("Refresh").Invoke(lt, null);
                string viVal = tmp.text;

                mgrType.GetMethod("SetLanguage").Invoke(mgr, new object[] { "en" });
                lt.GetType().GetMethod("Refresh").Invoke(lt, null);
                string enVal = tmp.text;

                Assert.IsNotEmpty(viVal);
                Assert.IsNotEmpty(enVal);
                Assert.AreNotEqual("guide.title", viVal);
                Assert.AreNotEqual(viVal, enVal);
            }
            finally
            {
                MethodInfo resetFn = mgrType.GetMethod("ResetStaticState", BindingFlags.Static | BindingFlags.NonPublic);
                resetFn?.Invoke(null, null);
                UnityEngine.Object.DestroyImmediate(txtGo);
                UnityEngine.Object.DestroyImmediate(mgrGo);
            }
        }

        [Test]
        public void BackendConfigExistsAndDefaultsToSafeOfflineFallback()
        {
            Type clientType = FindType("CatCafe.Backend.BackendApiClient");
            Type cfgType = FindType("CatCafe.Backend.BackendConfigData");
            Type reqType = FindType("CatCafe.Backend.ServePayoutRequest");
            Type resType = FindType("CatCafe.Backend.ServePayoutResponse");
            Assert.IsNotNull(clientType, "BackendApiClient should exist.");
            Assert.IsNotNull(cfgType, "BackendConfigData should exist.");

            TextAsset cfg = Resources.Load<TextAsset>("backend-config");
            Assert.IsNotNull(cfg, "Resources/backend-config.json missing");

            object parsed = JsonUtility.FromJson(cfg.text, cfgType);
            Assert.IsNotNull(parsed);
            Assert.IsFalse(string.IsNullOrWhiteSpace((string)cfgType.GetField("baseUrl").GetValue(parsed)));
            Assert.Greater((int)cfgType.GetField("timeoutSeconds").GetValue(parsed), 0);

            GameObject go = new GameObject("TempBeClient");
            try
            {
                Component client = go.AddComponent(clientType);
                clientType.GetMethod("LoadConfig").Invoke(client, null);
                bool enabled = (bool)clientType.GetProperty("IsRemoteEnabled").GetValue(client);
                Assert.IsFalse(enabled, "Default config should stay safe offline for tests/CI unless opted in.");

                string capturedErr = null;
                Action<string> onErr = e => capturedErr = e;
                MethodInfo reqMethod = clientType.GetMethod("RequestServePayout");
                object reqObj = Activator.CreateInstance(reqType);
                Type okDelType = typeof(Action<>).MakeGenericType(resType);
                Delegate okDel = Delegate.CreateDelegate(okDelType, typeof(I18nAndBackendEditModeTests).GetMethod(nameof(NoOpServe), BindingFlags.NonPublic | BindingFlags.Static));
                reqMethod.Invoke(client, new object[] { reqObj, okDel, onErr });
                Assert.AreEqual("REMOTE_BACKEND_DISABLED", capturedErr);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void NoOpServe(object _) { }
    }
}
