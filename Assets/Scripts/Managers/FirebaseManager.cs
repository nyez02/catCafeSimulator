using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
#if !UNITY_WEBGL || UNITY_EDITOR
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;
#endif

[System.Serializable]
public class LeaderboardEntry
{
    public string userId;
    public string playerName;
    public int cafeLevel;
    public float totalMoney;
    public int catCount;
    public long timestamp;
}

public class FirebaseManager : MonoBehaviour
{
    public static FirebaseManager Instance { get; private set; }

    [Header("Firebase Status")]
    public bool isInitialized = false;
    public bool IsNativeSdkInitialized { get; private set; } = false;
    public bool isAuthenticated = false;
    public string currentUserId = "offline_user";
    public string playerName = "Sen Mèo Mẫu Mực";

    [Header("WebGL / REST Fallback Config")]
    [Tooltip("Tùy chọn URL Firebase Realtime Database (vd: https://your-project-default-rtdb.firebaseio.com) để bật Cloud Save & BXH qua HTTPS REST trên cả WebGL.")]
    public string realtimeDatabaseUrl = "";
    public string webApiKey = "";

    [System.Serializable]
    private class FirebaseWebConfig
    {
        public string databaseURL;
        public string apiKey;
    }

    [System.Serializable]
    private class RestAnonAuthResponse
    {
        public string idToken;
        public string localId;
    }

    private string restIdToken = "";
    private bool restAuthAttempted = false;

    public bool IsRestConfigured => !string.IsNullOrEmpty(GetNormalizedRestUrl());

    // References
#if !UNITY_WEBGL || UNITY_EDITOR
    private FirebaseAuth auth;
    private FirebaseUser currentUser;
    private DatabaseReference dbRef;
#endif

    // Events
    public event Action<bool> OnFirebaseStateChanged;
    public event Action<bool> OnCloudSyncStatusChanged;

    private const string PREF_PLAYER_NAME = "CatCafe_PlayerName";
    private const string PREF_CACHED_UID = "CatCafe_CachedUID";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Nạp tên người chơi đã lưu hoặc tên mặc định
        playerName = PlayerPrefs.GetString(PREF_PLAYER_NAME, "Chủ Quán Mèo " + UnityEngine.Random.Range(100, 999));
        currentUserId = PlayerPrefs.GetString(PREF_CACHED_UID, "cafe_guest_" + Guid.NewGuid().ToString().Substring(0, 8));

        InitializeFirebase();
    }

    private string GetNormalizedRestUrl()
    {
        string raw = !string.IsNullOrWhiteSpace(realtimeDatabaseUrl)
            ? realtimeDatabaseUrl
            : PlayerPrefs.GetString("CatCafe_FirebaseDbUrl", "");

        if (string.IsNullOrWhiteSpace(raw) || string.IsNullOrWhiteSpace(webApiKey))
        {
            TextAsset cfg = Resources.Load<TextAsset>("firebase-web-config");
            if (cfg != null && !string.IsNullOrWhiteSpace(cfg.text))
            {
                try
                {
                    FirebaseWebConfig parsed = JsonUtility.FromJson<FirebaseWebConfig>(cfg.text);
                    if (parsed != null)
                    {
                        if (string.IsNullOrWhiteSpace(raw) && !string.IsNullOrWhiteSpace(parsed.databaseURL))
                            raw = parsed.databaseURL;
                        if (string.IsNullOrWhiteSpace(webApiKey) && !string.IsNullOrWhiteSpace(parsed.apiKey))
                            webApiKey = parsed.apiKey.Trim();
                    }
                }
                catch { }
            }
        }

        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        return raw.Trim().TrimEnd('/');
    }

    private string AppendRestAuthQuery(string url)
    {
        if (string.IsNullOrEmpty(restIdToken)) return url;
        string sep = url.Contains("?") ? "&" : "?";
        return $"{url}{sep}auth={UnityWebRequest.EscapeURL(restIdToken)}";
    }

    private IEnumerator EnsureRestAuthTokenRoutine()
    {
        if (!string.IsNullOrEmpty(restIdToken) || restAuthAttempted) yield break;
        GetNormalizedRestUrl(); // Nạp webApiKey từ Resources nếu chưa đọc
        if (string.IsNullOrWhiteSpace(webApiKey)) yield break;

        restAuthAttempted = true;
        string authUrl = $"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={UnityWebRequest.EscapeURL(webApiKey)}";
        byte[] payload = Encoding.UTF8.GetBytes("{\"returnSecureToken\":true}");
        using var req = new UnityWebRequest(authUrl, UnityWebRequest.kHttpVerbPOST);
        req.uploadHandler = new UploadHandlerRaw(payload);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.timeout = 10;
        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrWhiteSpace(req.downloadHandler.text))
        {
            try
            {
                var resp = JsonUtility.FromJson<RestAnonAuthResponse>(req.downloadHandler.text);
                if (resp != null && !string.IsNullOrEmpty(resp.idToken))
                {
                    restIdToken = resp.idToken;
                    if (!string.IsNullOrEmpty(resp.localId))
                    {
                        currentUserId = resp.localId;
                        PlayerPrefs.SetString(PREF_CACHED_UID, currentUserId);
                        PlayerPrefs.Save();
                    }
                    isAuthenticated = true;
                }
            }
            catch { }
        }
    }

    public void InitializeFirebase()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (IsRestConfigured)
        {
            isInitialized = true;
            isAuthenticated = true;
            Debug.Log("[FirebaseManager] WebGL kích hoạt chế độ Online REST Cloud Sync.");
            OnFirebaseStateChanged?.Invoke(true);
            return;
        }
        Debug.Log("[FirebaseManager] WebGL build sử dụng chế độ Offline/Local an toàn.");
        isInitialized = false;
        OnFirebaseStateChanged?.Invoke(false);
#else
        if (!HasFirebaseConfigFile())
        {
            if (IsRestConfigured)
            {
                isInitialized = true;
                isAuthenticated = true;
                Debug.Log("[FirebaseManager] Kích hoạt chế độ Online REST Cloud Sync.");
                OnFirebaseStateChanged?.Invoke(true);
                return;
            }
            Debug.Log("[FirebaseManager] Chưa cấu hình google-services.json -> Kích hoạt chế độ Offline/Local an toàn.");
            isInitialized = false;
            OnFirebaseStateChanged?.Invoke(false);
            return;
        }

        try
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                try
                {
                    if (task.IsCompleted && !task.IsFaulted && !task.IsCanceled && task.Result == DependencyStatus.Available)
                    {
                        auth = FirebaseAuth.DefaultInstance;
                        dbRef = FirebaseDatabase.DefaultInstance.RootReference;
                        IsNativeSdkInitialized = true;
                        isInitialized = true;

                        Debug.Log("[FirebaseManager] Firebase SDK Khởi tạo thành công!");
                        AuthenticateUser();
                    }
                    else
                    {
                        string reason = (task.IsFaulted && task.Exception != null) ? task.Exception.Message : "Dependency unavailable";
                        Debug.LogWarning($"[FirebaseManager] Chuyển sang chế độ Local/Offline ({reason}).");
                        isInitialized = false;
                        OnFirebaseStateChanged?.Invoke(false);
                    }
                }
                catch (Exception innerEx)
                {
                    Debug.LogWarning($"[FirebaseManager] Fallback Local/Offline: {innerEx.Message}");
                    isInitialized = false;
                    OnFirebaseStateChanged?.Invoke(false);
                }
            });
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[FirebaseManager] Lỗi khởi tạo Firebase (Có thể thiếu config mạng): {ex.Message}. Sử dụng lưu cục bộ an toàn.");
            isInitialized = false;
            OnFirebaseStateChanged?.Invoke(false);
        }
#endif
    }

    private static bool HasFirebaseConfigFile()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return true; // Android dùng google-services.json đóng gói trong APK
#elif UNITY_IOS && !UNITY_EDITOR
        return true; // iOS dùng GoogleService-Info.plist đóng gói trong app
#else
        string sa = Application.streamingAssetsPath;
        if (!string.IsNullOrEmpty(sa))
        {
            if (System.IO.File.Exists(System.IO.Path.Combine(sa, "google-services-desktop.json"))) return true;
            if (System.IO.File.Exists(System.IO.Path.Combine(sa, "google-services.json"))) return true;
        }
        return false;
#endif
    }

#if !UNITY_WEBGL || UNITY_EDITOR
    private void AuthenticateUser()
    {
        if (auth == null) return;

        currentUser = auth.CurrentUser;
        if (currentUser != null)
        {
            currentUserId = currentUser.UserId;
            PlayerPrefs.SetString(PREF_CACHED_UID, currentUserId);
            PlayerPrefs.Save();
            isAuthenticated = true;
            Debug.Log($"[FirebaseManager] Đã đăng nhập tự động với UID: {currentUserId}");
            OnFirebaseStateChanged?.Invoke(true);
        }
        else
        {
            // Tự động xác thực ẩn danh để người chơi có UID riêng biệt không trùng lặp
            auth.SignInAnonymouslyAsync().ContinueWithOnMainThread(authTask =>
            {
                if (authTask.IsCompleted && !authTask.IsFaulted && !authTask.IsCanceled && authTask.Result != null)
                {
                    currentUser = authTask.Result.User;
                    currentUserId = currentUser.UserId;
                    PlayerPrefs.SetString(PREF_CACHED_UID, currentUserId);
                    PlayerPrefs.Save();
                    isAuthenticated = true;
                    Debug.Log($"[FirebaseManager] Xác thực ẩn danh thành công! UID: {currentUserId}");
                    OnFirebaseStateChanged?.Invoke(true);
                }
                else
                {
                    Debug.LogWarning("[FirebaseManager] Xác thực ẩn danh thất bại hoặc đang offline. Sử dụng UID cục bộ.");
                    isAuthenticated = false;
                    OnFirebaseStateChanged?.Invoke(false);
                }
            });
        }
    }
#endif

    public void SetPlayerName(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName)) return;
        playerName = newName.Trim();
        PlayerPrefs.SetString(PREF_PLAYER_NAME, playerName);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Đồng bộ dữ liệu lên Firebase Realtime Database
    /// </summary>
    public void SaveSaveDataToCloud(string json, Action<bool> callback = null)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (IsRestConfigured)
        {
            StartCoroutine(RestPutRoutine($"{GetNormalizedRestUrl()}/users/{UnityWebRequest.EscapeURL(currentUserId)}/saveData.json", json, ok =>
            {
                OnCloudSyncStatusChanged?.Invoke(ok);
                callback?.Invoke(ok);
            }));
            return;
        }
        callback?.Invoke(false);
#else
        if (dbRef == null)
        {
            if (IsRestConfigured)
            {
                StartCoroutine(RestPutRoutine($"{GetNormalizedRestUrl()}/users/{UnityWebRequest.EscapeURL(currentUserId)}/saveData.json", json, ok =>
                {
                    OnCloudSyncStatusChanged?.Invoke(ok);
                    callback?.Invoke(ok);
                }));
                return;
            }
            callback?.Invoke(false);
            return;
        }

        string uid = currentUserId;
        dbRef.Child("users").Child(uid).Child("saveData").SetRawJsonValueAsync(json).ContinueWithOnMainThread(task =>
        {
            bool success = task.IsCompleted && !task.IsFaulted;
            if (success)
            {
                Debug.Log("[FirebaseManager] Đã lưu thành công dữ liệu lên Cloud!");
                OnCloudSyncStatusChanged?.Invoke(true);
            }
            else
            {
                Debug.LogWarning("[FirebaseManager] Lưu Cloud thất bại: " + task.Exception?.Message);
                OnCloudSyncStatusChanged?.Invoke(false);
            }
            callback?.Invoke(success);
        });
#endif
    }

    /// <summary>
    /// Tải dữ liệu lưu game từ Firebase Realtime Database
    /// </summary>
    public void LoadSaveDataFromCloud(Action<string> onComplete)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (IsRestConfigured)
        {
            StartCoroutine(RestGetRoutine($"{GetNormalizedRestUrl()}/users/{UnityWebRequest.EscapeURL(currentUserId)}/saveData.json", body =>
            {
                onComplete?.Invoke(string.IsNullOrWhiteSpace(body) || body.Trim() == "null" ? null : body);
            }));
            return;
        }
        onComplete?.Invoke(null);
#else
        if (dbRef == null)
        {
            if (IsRestConfigured)
            {
                StartCoroutine(RestGetRoutine($"{GetNormalizedRestUrl()}/users/{UnityWebRequest.EscapeURL(currentUserId)}/saveData.json", body =>
                {
                    onComplete?.Invoke(string.IsNullOrWhiteSpace(body) || body.Trim() == "null" ? null : body);
                }));
                return;
            }
            onComplete?.Invoke(null);
            return;
        }

        string uid = currentUserId;
        dbRef.Child("users").Child(uid).Child("saveData").GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCompleted && !task.IsFaulted && task.Result.Exists)
            {
                string json = task.Result.GetRawJsonValue();
                onComplete?.Invoke(json);
            }
            else
            {
                onComplete?.Invoke(null);
            }
        });
#endif
    }

    /// <summary>
    /// Cập nhật điểm số lên Bảng Xếp Hạng Toàn Cầu
    /// </summary>
    public void SubmitScoreToLeaderboard(int cafeLevel, float currentMoney, int catCount)
    {
        var entry = new LeaderboardEntry
        {
            userId = currentUserId,
            playerName = playerName,
            cafeLevel = cafeLevel,
            totalMoney = Mathf.Round(currentMoney),
            catCount = catCount,
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };

        string json = JsonUtility.ToJson(entry);
#if UNITY_WEBGL && !UNITY_EDITOR
        if (IsRestConfigured)
        {
            StartCoroutine(RestPutRoutine($"{GetNormalizedRestUrl()}/leaderboard/{UnityWebRequest.EscapeURL(currentUserId)}.json", json, null));
        }
#else
        if (dbRef == null)
        {
            if (IsRestConfigured)
            {
                StartCoroutine(RestPutRoutine($"{GetNormalizedRestUrl()}/leaderboard/{UnityWebRequest.EscapeURL(currentUserId)}.json", json, null));
            }
            return;
        }

        dbRef.Child("leaderboard").Child(currentUserId).SetRawJsonValueAsync(json).ContinueWithOnMainThread(task =>
        {
            if (task.IsCompleted && !task.IsFaulted)
            {
                Debug.Log("[FirebaseManager] Đã cập nhật Bảng Xếp Hạng thành công!");
            }
        });
#endif
    }

    /// <summary>
    /// Lấy danh sách Top người chơi từ Bảng Xếp Hạng Toàn Cầu
    /// </summary>
    public void FetchLeaderboard(int topLimit, Action<List<LeaderboardEntry>> onLoaded)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (IsRestConfigured)
        {
            StartCoroutine(RestGetRoutine($"{GetNormalizedRestUrl()}/leaderboard.json", body =>
            {
                onLoaded?.Invoke(ParseLeaderboardMapJson(body, topLimit));
            }));
            return;
        }
        onLoaded?.Invoke(new List<LeaderboardEntry>());
#else
        if (dbRef == null)
        {
            if (IsRestConfigured)
            {
                StartCoroutine(RestGetRoutine($"{GetNormalizedRestUrl()}/leaderboard.json", body =>
                {
                    onLoaded?.Invoke(ParseLeaderboardMapJson(body, topLimit));
                }));
                return;
            }
            onLoaded?.Invoke(new List<LeaderboardEntry>());
            return;
        }

        dbRef.Child("leaderboard").OrderByChild("cafeLevel").LimitToLast(topLimit).GetValueAsync().ContinueWithOnMainThread(task =>
        {
            List<LeaderboardEntry> list = new List<LeaderboardEntry>();
            if (task.IsCompleted && !task.IsFaulted && task.Result.Exists)
            {
                foreach (var child in task.Result.Children)
                {
                    try
                    {
                        string json = child.GetRawJsonValue();
                        LeaderboardEntry entry = JsonUtility.FromJson<LeaderboardEntry>(json);
                        if (entry != null)
                        {
                            list.Add(entry);
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[FirebaseManager] Lỗi phân tích entry leaderboard: " + ex.Message);
                    }
                }
                SortLeaderboardDescending(list);
            }
            onLoaded?.Invoke(list);
        });
#endif
    }

    private static void SortLeaderboardDescending(List<LeaderboardEntry> list)
    {
        list.Sort((a, b) =>
        {
            int comp = b.cafeLevel.CompareTo(a.cafeLevel);
            return comp != 0 ? comp : b.totalMoney.CompareTo(a.totalMoney);
        });
    }

    private IEnumerator RestPutRoutine(string url, string jsonBody, Action<bool> onDone)
    {
        yield return EnsureRestAuthTokenRoutine();
        byte[] payload = Encoding.UTF8.GetBytes(jsonBody ?? "{}");
        using var req = new UnityWebRequest(AppendRestAuthQuery(url), UnityWebRequest.kHttpVerbPUT);
        req.uploadHandler = new UploadHandlerRaw(payload);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.timeout = 10;
        yield return req.SendWebRequest();
        bool ok = req.result == UnityWebRequest.Result.Success;
        onDone?.Invoke(ok);
    }

    private IEnumerator RestGetRoutine(string url, Action<string> onDone)
    {
        yield return EnsureRestAuthTokenRoutine();
        using var req = UnityWebRequest.Get(AppendRestAuthQuery(url));
        req.timeout = 10;
        yield return req.SendWebRequest();
        onDone?.Invoke(req.result == UnityWebRequest.Result.Success ? req.downloadHandler.text : null);
    }

    public bool CanUseCloudRest => IsRestConfigured;

    public void RestPutJson(string relativePath, string jsonBody, Action<bool> onDone = null)
    {
        if (!IsRestConfigured || string.IsNullOrWhiteSpace(relativePath))
        {
            onDone?.Invoke(false);
            return;
        }
        string cleanPath = relativePath.TrimStart('/');
        if (!cleanPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) cleanPath += ".json";
        StartCoroutine(RestPutRoutine($"{GetNormalizedRestUrl()}/{cleanPath}", jsonBody, onDone));
    }

    public void RestGetJson(string relativePath, Action<string> onDone)
    {
        if (!IsRestConfigured || string.IsNullOrWhiteSpace(relativePath))
        {
            onDone?.Invoke(null);
            return;
        }
        string cleanPath = relativePath.TrimStart('/');
        if (!cleanPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) cleanPath += ".json";
        StartCoroutine(RestGetRoutine($"{GetNormalizedRestUrl()}/{cleanPath}", onDone));
    }

    public static List<T> ParseJsonMapItems<T>(string rawJson, int limit = 0) where T : class
    {
        var list = new List<T>();
        if (string.IsNullOrWhiteSpace(rawJson) || rawJson.Trim() == "null") return list;

        int depth = 0;
        bool inString = false;
        bool escaped = false;
        int objStart = -1;

        for (int i = 0; i < rawJson.Length; i++)
        {
            char c = rawJson[i];
            if (escaped) { escaped = false; continue; }
            if (c == '\\' && inString) { escaped = true; continue; }
            if (c == '"') { inString = !inString; continue; }
            if (inString) continue;

            if (c == '{')
            {
                depth++;
                if (depth == 2) objStart = i;
            }
            else if (c == '}')
            {
                if (depth == 2 && objStart >= 0)
                {
                    string entryJson = rawJson.Substring(objStart, i - objStart + 1);
                    try
                    {
                        T item = JsonUtility.FromJson<T>(entryJson);
                        if (item != null) list.Add(item);
                    }
                    catch { }
                    objStart = -1;
                }
                depth--;
            }
        }

        if (limit > 0 && list.Count > limit)
        {
            list.RemoveRange(list.Count - limit, list.Count - limit);
        }
        return list;
    }

    public static List<LeaderboardEntry> ParseLeaderboardMapJson(string rawJson, int topLimit)
    {
        var list = ParseJsonMapItems<LeaderboardEntry>(rawJson, 0);
        list.RemoveAll(e => e == null || string.IsNullOrEmpty(e.playerName));
        SortLeaderboardDescending(list);
        if (topLimit > 0 && list.Count > topLimit)
        {
            list.RemoveRange(topLimit, list.Count - topLimit);
        }
        return list;
    }
}
