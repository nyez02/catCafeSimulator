using System;
using System.Collections;
using System.Text;
using CatCafe.Core;
using CatCafe.Localization;
using UnityEngine;
using UnityEngine.Networking;

namespace CatCafe.Backend
{
    /// <summary>
    /// Thin HTTP client kết nối Unity (UI/Presentation) tới module Backend (backend/ - heavy business logic).
    /// Luôn fallback an toàn về chế độ cục bộ khi offline hoặc khi enableRemoteBackend = false.
    /// </summary>
    public class BackendApiClient : PersistentSingleton<BackendApiClient>
    {
        public const string CONFIG_RESOURCE_PATH = "backend-config";

        [SerializeField] private BackendConfigData config = new BackendConfigData();

        public BackendConfigData Config => config;
        public bool IsRemoteEnabled => config != null && config.enableRemoteBackend && !string.IsNullOrWhiteSpace(config.baseUrl);
        public bool IsBackendReachable { get; private set; }

        public event Action<bool> OnBackendStatusChanged;

        protected override void OnSingletonAwake()
        {
            LoadConfig();
        }

        private void Start()
        {
            if (IsRemoteEnabled && config.syncI18nOnStart && LocalizationManager.Instance != null)
            {
                SyncI18nFromBackend(LocalizationManager.Instance.CurrentLanguage, null);
            }
        }

        public void LoadConfig()
        {
            TextAsset asset = Resources.Load<TextAsset>(CONFIG_RESOURCE_PATH);
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                try
                {
                    BackendConfigData parsed = JsonUtility.FromJson<BackendConfigData>(asset.text);
                    if (parsed != null) config = parsed;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[BackendApiClient] Lỗi đọc {CONFIG_RESOURCE_PATH}.json: {ex.Message}");
                }
            }
        }

        public void CheckHealth(Action<BackendHealthResponse> onSuccess, Action<string> onError = null)
            => StartCoroutine(GetJsonRoutine("/health", onSuccess, onError));

        public void SyncI18nFromBackend(string locale, Action<bool> onComplete = null)
        {
            if (!IsRemoteEnabled)
            {
                onComplete?.Invoke(false);
                return;
            }
            string path = $"/api/i18n/{UnityWebRequest.EscapeURL(locale)}";
            StartCoroutine(GetRawRoutine(path, rawJson =>
            {
                int loaded = LocalizationManager.Instance != null
                    ? LocalizationManager.Instance.LoadFromRemoteI18nextJson(locale, rawJson, switchActive: true)
                    : 0;
                onComplete?.Invoke(loaded > 0);
            }, _ => onComplete?.Invoke(false)));
        }

        public void RequestServePayout(ServePayoutRequest req, Action<ServePayoutResponse> onSuccess, Action<string> onError = null)
            => PostJson("/api/economy/serve", req, onSuccess, onError);

        public void RequestGachaRoll(GachaRollRequest req, Action<GachaRollResponse> onSuccess, Action<string> onError = null)
            => PostJson("/api/gacha/roll", req, onSuccess, onError);

        public void RequestVerifySaveJson(string saveJson, Action<SaveVerifyResponse> onSuccess, Action<string> onError = null)
        {
            if (!IsRemoteEnabled)
            {
                onError?.Invoke("REMOTE_BACKEND_DISABLED");
                return;
            }
            StartCoroutine(PostRawRoutine("/api/save/verify", saveJson, raw =>
            {
                try { onSuccess?.Invoke(JsonUtility.FromJson<SaveVerifyResponse>(raw)); }
                catch (Exception ex) { onError?.Invoke($"INVALID_RESPONSE: {ex.Message}"); }
            }, onError));
        }

        private void PostJson<TReq, TRes>(string path, TReq payload, Action<TRes> onSuccess, Action<string> onError)
        {
            if (!IsRemoteEnabled)
            {
                onError?.Invoke("REMOTE_BACKEND_DISABLED");
                return;
            }
            string json = JsonUtility.ToJson(payload);
            StartCoroutine(PostRawRoutine(path, json, raw =>
            {
                try { onSuccess?.Invoke(JsonUtility.FromJson<TRes>(raw)); }
                catch (Exception ex) { onError?.Invoke($"INVALID_RESPONSE: {ex.Message}"); }
            }, onError));
        }

        private IEnumerator GetJsonRoutine<TRes>(string path, Action<TRes> onSuccess, Action<string> onError)
        {
            yield return GetRawRoutine(path, raw =>
            {
                try { onSuccess?.Invoke(JsonUtility.FromJson<TRes>(raw)); }
                catch (Exception ex) { onError?.Invoke($"INVALID_RESPONSE: {ex.Message}"); }
            }, onError);
        }

        private IEnumerator GetRawRoutine(string path, Action<string> onSuccess, Action<string> onError)
        {
            if (!IsRemoteEnabled)
            {
                onError?.Invoke("REMOTE_BACKEND_DISABLED");
                yield break;
            }
            string url = BuildUrl(path);
            using var req = UnityWebRequest.Get(url);
            req.timeout = Mathf.Max(2, config.timeoutSeconds);
            yield return req.SendWebRequest();
            HandleResponse(req, url, onSuccess, onError);
        }

        private IEnumerator PostRawRoutine(string path, string jsonBody, Action<string> onSuccess, Action<string> onError)
        {
            string url = BuildUrl(path);
            byte[] bytes = Encoding.UTF8.GetBytes(jsonBody ?? "{}");
            using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            req.uploadHandler = new UploadHandlerRaw(bytes);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = Mathf.Max(2, config.timeoutSeconds);
            yield return req.SendWebRequest();
            HandleResponse(req, url, onSuccess, onError);
        }

        private void HandleResponse(UnityWebRequest req, string url, Action<string> onSuccess, Action<string> onError)
        {
            bool ok = req.result == UnityWebRequest.Result.Success;
            if (ok != IsBackendReachable)
            {
                IsBackendReachable = ok;
                OnBackendStatusChanged?.Invoke(ok);
            }
            if (ok)
            {
                onSuccess?.Invoke(req.downloadHandler.text);
                return;
            }
            onError?.Invoke($"HTTP {req.responseCode} ({url}): {req.error}");
        }

        private string BuildUrl(string path) => config.baseUrl.TrimEnd('/') + path;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => Instance = null;
    }
}
