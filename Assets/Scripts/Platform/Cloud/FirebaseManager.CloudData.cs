using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
#if !UNITY_WEBGL || UNITY_EDITOR
using Firebase.Extensions;
#endif

[System.Serializable]
public class PublicCafeSnapshot
{
    public string userId;
    public string playerName = "Chu Quan Meo";
    public int cafeLevel = 1;
    public int unlockedTableCount = 2;
    public string currentBranchId = "branch_1_vintage";
    public List<string> ownedCatNames = new List<string>();
    public List<string> unlockedDecorations = new List<string>();
    public List<string> hiredStaffIds = new List<string>();
    public long updatedAtUnix;
}

public partial class FirebaseManager
{
    /// <summary>
    /// Xuất bản bản chụp công khai đã lọc bỏ dữ liệu nhạy cảm (tiền, ngọc, cài đặt, hash) lên public_cafes/{uid}
    /// để bạn bè ghé thăm mà không cần quyền đọc users/{uid}/saveData.
    /// </summary>
    public void PublishPublicCafeSnapshot(GameSaveData data)
    {
        if (data == null || string.IsNullOrWhiteSpace(currentUserId)) return;

        var snapshot = BuildPublicCafeSnapshot(data);
        string json = JsonUtility.ToJson(snapshot);

#if UNITY_WEBGL && !UNITY_EDITOR
        if (CanUseCloudRest)
        {
            StartCoroutine(RestPutRoutine($"{GetNormalizedRestUrl()}/public_cafes/{UnityWebRequest.EscapeURL(currentUserId)}.json", json, null));
        }
#else
        if (dbRef == null)
        {
            if (CanUseCloudRest)
            {
                StartCoroutine(RestPutRoutine($"{GetNormalizedRestUrl()}/public_cafes/{UnityWebRequest.EscapeURL(currentUserId)}.json", json, null));
            }
            return;
        }

        dbRef.Child("public_cafes").Child(currentUserId).SetRawJsonValueAsync(json).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted && task.Exception != null)
            {
                Debug.LogWarning("[FirebaseManager] Khong the cap nhat public_cafes snapshot: " + task.Exception.Message);
            }
        });
#endif
    }

    /// <summary>
    /// Đọc bản chụp công khai của bạn bè từ public_cafes/{friendUid} và chuyển sang GameSaveData an toàn chỉ phục vụ hiển thị.
    /// </summary>
    public void FetchPublicCafeSnapshot(string friendUid, Action<GameSaveData> onLoaded)
    {
        if (string.IsNullOrWhiteSpace(friendUid))
        {
            onLoaded?.Invoke(null);
            return;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        if (CanUseCloudRest)
        {
            StartCoroutine(RestGetRoutine($"{GetNormalizedRestUrl()}/public_cafes/{UnityWebRequest.EscapeURL(friendUid)}.json", body =>
            {
                onLoaded?.Invoke(ParsePublicCafeSnapshotToSaveData(body));
            }));
            return;
        }
        onLoaded?.Invoke(null);
#else
        if (dbRef == null)
        {
            if (CanUseCloudRest)
            {
                StartCoroutine(RestGetRoutine($"{GetNormalizedRestUrl()}/public_cafes/{UnityWebRequest.EscapeURL(friendUid)}.json", body =>
                {
                    onLoaded?.Invoke(ParsePublicCafeSnapshotToSaveData(body));
                }));
                return;
            }
            onLoaded?.Invoke(null);
            return;
        }

        dbRef.Child("public_cafes").Child(friendUid).GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCompleted && !task.IsFaulted && task.Result != null && task.Result.Exists)
            {
                onLoaded?.Invoke(ParsePublicCafeSnapshotToSaveData(task.Result.GetRawJsonValue()));
            }
            else
            {
                onLoaded?.Invoke(null);
            }
        });
#endif
    }

    private PublicCafeSnapshot BuildPublicCafeSnapshot(GameSaveData data)
    {
        return new PublicCafeSnapshot
        {
            userId = currentUserId,
            playerName = string.IsNullOrWhiteSpace(playerName) ? "Chu Quan Meo" : playerName.Trim(),
            cafeLevel = Mathf.Max(1, data.cafeLevel),
            unlockedTableCount = Mathf.Max(1, data.unlockedTableCount),
            currentBranchId = string.IsNullOrWhiteSpace(data.currentBranchId) ? "branch_1_vintage" : data.currentBranchId,
            ownedCatNames = data.ownedCatNames != null ? new List<string>(data.ownedCatNames) : new List<string>(),
            unlockedDecorations = data.unlockedDecorations != null ? new List<string>(data.unlockedDecorations) : new List<string>(),
            hiredStaffIds = data.hiredStaffIds != null ? new List<string>(data.hiredStaffIds) : new List<string>(),
            updatedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };
    }

    public static GameSaveData ParsePublicCafeSnapshotToSaveData(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson) || rawJson.Trim() == "null") return null;

        try
        {
            PublicCafeSnapshot snapshot = JsonUtility.FromJson<PublicCafeSnapshot>(rawJson);
            if (snapshot == null || string.IsNullOrWhiteSpace(snapshot.playerName)) return null;

            return new GameSaveData
            {
                cafeLevel = Mathf.Max(1, snapshot.cafeLevel),
                unlockedTableCount = Mathf.Max(1, snapshot.unlockedTableCount),
                currentBranchId = string.IsNullOrWhiteSpace(snapshot.currentBranchId) ? "branch_1_vintage" : snapshot.currentBranchId,
                ownedCatNames = snapshot.ownedCatNames != null ? new List<string>(snapshot.ownedCatNames) : new List<string>(),
                unlockedDecorations = snapshot.unlockedDecorations != null ? new List<string>(snapshot.unlockedDecorations) : new List<string>(),
                hiredStaffIds = snapshot.hiredStaffIds != null ? new List<string>(snapshot.hiredStaffIds) : new List<string>(),
                tutorialCompleted = true
            };
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[FirebaseManager] Loi phan tich public_cafes snapshot: " + ex.Message);
            return null;
        }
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
                Debug.Log("[FirebaseManager] Đã cập nhật Bảng Vàng Danh Tiếng thành công!");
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

    private float _restAuthBackoffUntil = -1f;
    private bool _loggedRestAuthBackoff = false;
    private bool IsRestInAuthBackoff => _restAuthBackoffUntil > 0f && Time.realtimeSinceStartup < _restAuthBackoffUntil;

    private void RecordRestAuthBackoffIfNeeded(UnityWebRequest req)
    {
        if (req == null) return;
        if (req.responseCode == 401 || req.responseCode == 403)
        {
            _restAuthBackoffUntil = Time.realtimeSinceStartup + 300f;
            if (!_loggedRestAuthBackoff)
            {
                _loggedRestAuthBackoff = true;
                Debug.Log("[FirebaseManager] Cloud RTDB yêu cầu xác thực (401/403) — tạm chuyển sang chế độ Cục Bộ an toàn trong 5 phút.");
            }
        }
    }

    private IEnumerator RestPutRoutine(string url, string jsonBody, Action<bool> onDone)
    {
        if (IsRestInAuthBackoff)
        {
            onDone?.Invoke(false);
            yield break;
        }
        yield return EnsureRestAuthTokenRoutine();
        byte[] payload = Encoding.UTF8.GetBytes(jsonBody ?? "{}");
        using var req = new UnityWebRequest(AppendRestAuthQuery(url), UnityWebRequest.kHttpVerbPUT);
        req.uploadHandler = new UploadHandlerRaw(payload);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.timeout = 10;
        yield return req.SendWebRequest();
        RecordRestAuthBackoffIfNeeded(req);
        bool ok = req.result == UnityWebRequest.Result.Success;
        onDone?.Invoke(ok);
    }

    private IEnumerator RestGetRoutine(string url, Action<string> onDone)
    {
        if (IsRestInAuthBackoff)
        {
            onDone?.Invoke(null);
            yield break;
        }
        yield return EnsureRestAuthTokenRoutine();
        using var req = UnityWebRequest.Get(AppendRestAuthQuery(url));
        req.timeout = 10;
        yield return req.SendWebRequest();
        RecordRestAuthBackoffIfNeeded(req);
        onDone?.Invoke(req.result == UnityWebRequest.Result.Success ? req.downloadHandler.text : null);
    }

    public bool CanUseCloudRest => IsRestConfigured && !IsRestInAuthBackoff;

    public void RestPutJson(string relativePath, string jsonBody, Action<bool> onDone = null)
    {
        if (!CanUseCloudRest || string.IsNullOrWhiteSpace(relativePath))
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
        if (!CanUseCloudRest || string.IsNullOrWhiteSpace(relativePath))
        {
            onDone?.Invoke(null);
            return;
        }
        string cleanPath = relativePath.TrimStart('/');
        if (!cleanPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) cleanPath += ".json";
        StartCoroutine(RestGetRoutine($"{GetNormalizedRestUrl()}/{cleanPath}", onDone));
    }

    public void RestDeleteJson(string relativePath, Action<bool> onDone = null)
    {
        if (!CanUseCloudRest || string.IsNullOrWhiteSpace(relativePath))
        {
            onDone?.Invoke(false);
            return;
        }
        string cleanPath = relativePath.TrimStart('/');
        if (!cleanPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) cleanPath += ".json";
        StartCoroutine(RestDeleteRoutine($"{GetNormalizedRestUrl()}/{cleanPath}", onDone));
    }

    private IEnumerator RestDeleteRoutine(string url, Action<bool> onDone)
    {
        if (IsRestInAuthBackoff)
        {
            onDone?.Invoke(false);
            yield break;
        }
        yield return EnsureRestAuthTokenRoutine();
        using var req = UnityWebRequest.Delete(AppendRestAuthQuery(url));
        req.timeout = 10;
        yield return req.SendWebRequest();
        RecordRestAuthBackoffIfNeeded(req);
        onDone?.Invoke(req.result == UnityWebRequest.Result.Success);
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
            list.RemoveRange(0, list.Count - limit);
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
