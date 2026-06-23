using System;
using System.Collections.Generic;

using Cysharp.Threading.Tasks;
using Firebase.Database;
using UnityEngine;

/// <summary>
/// Firebase Realtime Database 범용 접근 래퍼. 모든 메서드는 실패 시 예외 대신 결과 타입을 돌려준다.
/// </summary>
public sealed class RealtimeDbService
{
    private readonly FirebaseDatabase database;
    private readonly bool verbose;

    /// <summary>
    /// 생성자. FirebaseInitializer 가 초기화 완료 후 호출한다.
    /// </summary>
    public RealtimeDbService(FirebaseDatabase database, bool verbose)
    {
        this.database = database;
        this.verbose = verbose;
    }

    /// <summary>루트 참조.</summary>
    public DatabaseReference Root => database.RootReference;

    /// <summary>경로 참조를 얻는다(슬래시 구분 다단계 경로 허용).</summary>
    public DatabaseReference Reference(string path)
    {
        return database.GetReference(path);
    }

    /// <summary>객체를 JSON 으로 직렬화해 경로에 통째로 저장한다.</summary>
    public async UniTask<FirebaseResult> SetJsonAsync<T>(string path, T value)
    {
        try
        {
            string json = JsonUtility.ToJson(value);
            await Reference(path).SetRawJsonValueAsync(json);
            Log($"SetJson 성공: {path}");
            return FirebaseResult.Ok();
        }
        catch (Exception ex)
        {
            LogError($"SetJson 실패({path}): {ex.Message}");
            return FirebaseResult.Fail(ex.Message);
        }
    }

    /// <summary>경로의 값을 객체로 역직렬화해 읽는다. 없으면 Value 는 default 이고 Success 는 true.</summary>
    public async UniTask<FirebaseResult<T>> GetJsonAsync<T>(string path)
    {
        try
        {
            DataSnapshot snapshot = await Reference(path).GetValueAsync();
            if (!snapshot.Exists)
            {
                return FirebaseResult<T>.Ok(default);
            }

            T value = JsonUtility.FromJson<T>(snapshot.GetRawJsonValue());
            Log($"GetJson 성공: {path}");
            return FirebaseResult<T>.Ok(value);
        }
        catch (Exception ex)
        {
            LogError($"GetJson 실패({path}): {ex.Message}");
            return FirebaseResult<T>.Fail(ex.Message);
        }
    }

    /// <summary>경로에 단일 값을 저장한다(int/long/string/bool 등).</summary>
    public async UniTask<FirebaseResult> SetValueAsync(string path, object value)
    {
        try
        {
            await Reference(path).SetValueAsync(value);
            Log($"SetValue 성공: {path}");
            return FirebaseResult.Ok();
        }
        catch (Exception ex)
        {
            LogError($"SetValue 실패({path}): {ex.Message}");
            return FirebaseResult.Fail(ex.Message);
        }
    }

    /// <summary>경로의 원시 스냅샷을 읽는다.</summary>
    public async UniTask<FirebaseResult<DataSnapshot>> GetSnapshotAsync(string path)
    {
        try
        {
            DataSnapshot snapshot = await Reference(path).GetValueAsync();
            return FirebaseResult<DataSnapshot>.Ok(snapshot);
        }
        catch (Exception ex)
        {
            LogError($"GetSnapshot 실패({path}): {ex.Message}");
            return FirebaseResult<DataSnapshot>.Fail(ex.Message);
        }
    }

    /// <summary>경로의 자식 필드들을 부분 갱신한다(다른 필드는 보존).</summary>
    public async UniTask<FirebaseResult> UpdateChildrenAsync(string path, Dictionary<string, object> fields)
    {
        try
        {
            await Reference(path).UpdateChildrenAsync(fields);
            Log($"UpdateChildren 성공: {path}");
            return FirebaseResult.Ok();
        }
        catch (Exception ex)
        {
            LogError($"UpdateChildren 실패({path}): {ex.Message}");
            return FirebaseResult.Fail(ex.Message);
        }
    }

    /// <summary>경로 아래에 Push(자동 키)로 객체를 추가한다. 성공 시 생성된 키를 돌려준다.</summary>
    public async UniTask<FirebaseResult<string>> PushJsonAsync<T>(string path, T value)
    {
        try
        {
            DatabaseReference pushed = Reference(path).Push();
            string json = JsonUtility.ToJson(value);
            await pushed.SetRawJsonValueAsync(json);
            Log($"PushJson 성공: {path}/{pushed.Key}");
            return FirebaseResult<string>.Ok(pushed.Key);
        }
        catch (Exception ex)
        {
            LogError($"PushJson 실패({path}): {ex.Message}");
            return FirebaseResult<string>.Fail(ex.Message);
        }
    }

    /// <summary>경로를 삭제한다.</summary>
    public async UniTask<FirebaseResult> DeleteAsync(string path)
    {
        try
        {
            await Reference(path).RemoveValueAsync();
            Log($"Delete 성공: {path}");
            return FirebaseResult.Ok();
        }
        catch (Exception ex)
        {
            LogError($"Delete 실패({path}): {ex.Message}");
            return FirebaseResult.Fail(ex.Message);
        }
    }

    /// <summary>경로 존재 여부를 확인한다.</summary>
    public async UniTask<FirebaseResult<bool>> ExistsAsync(string path)
    {
        try
        {
            DataSnapshot snapshot = await Reference(path).GetValueAsync();
            return FirebaseResult<bool>.Ok(snapshot.Exists);
        }
        catch (Exception ex)
        {
            LogError($"Exists 실패({path}): {ex.Message}");
            return FirebaseResult<bool>.Fail(ex.Message);
        }
    }

    /// <summary>
    /// 자식 키 기준으로 정렬해 상위 limit 개를 객체 리스트로 읽는다.
    /// (RTDB OrderByChild + LimitToLast 는 오름차순 끝쪽을 주므로, 큰 값 우선으로 뒤집어 반환한다.)
    /// </summary>
    public async UniTask<FirebaseResult<List<T>>> GetListByChildAsync<T>(string path, string orderByChild, int limit, bool descending = true)
    {
        try
        {
            Query query = Reference(path).OrderByChild(orderByChild).LimitToLast(limit);
            DataSnapshot snapshot = await query.GetValueAsync();

            List<T> list = new List<T>();
            if (snapshot.Exists)
            {
                foreach (DataSnapshot child in snapshot.Children)
                {
                    list.Add(JsonUtility.FromJson<T>(child.GetRawJsonValue()));
                }

                if (descending)
                {
                    list.Reverse();
                }
            }

            Log($"GetListByChild 성공: {path} ({list.Count}건)");
            return FirebaseResult<List<T>>.Ok(list);
        }
        catch (Exception ex)
        {
            LogError($"GetListByChild 실패({path}): {ex.Message}");
            return FirebaseResult<List<T>>.Fail(ex.Message);
        }
    }

    /// <summary>
    /// 경로 값 변경을 실시간으로 구독한다. 콜백은 메인 스레드에서 호출된다.
    /// 반환된 핸들을 RemoveListener 에 넘겨 해제한다.
    /// </summary>
    public DbListenerHandle ListenValue(string path, Action<DataSnapshot> onChanged, Action<string> onError = null)
    {
        DatabaseReference reference = Reference(path);
        EventHandler<ValueChangedEventArgs> handler = (sender, args) =>
        {
            DispatchValueChanged(args, onChanged, onError).Forget();
        };
        reference.ValueChanged += handler;
        return new DbListenerHandle(reference, handler);
    }

    /// <summary>ListenValue 로 등록한 리스너를 해제한다.</summary>
    public void RemoveListener(DbListenerHandle handle)
    {
        if (handle != null && handle.IsValid)
        {
            handle.Reference.ValueChanged -= handle.Handler;
            handle.Invalidate();
        }
    }

    private async UniTaskVoid DispatchValueChanged(ValueChangedEventArgs args, Action<DataSnapshot> onChanged, Action<string> onError)
    {
        await UniTask.SwitchToMainThread();

        if (args.DatabaseError != null)
        {
            LogError($"리스너 오류: {args.DatabaseError.Message}");
            onError?.Invoke(args.DatabaseError.Message);
            return;
        }

        onChanged?.Invoke(args.Snapshot);
    }

    private void Log(string message)
    {
        if (verbose)
        {
            Debug.Log($"[Db] {message}");
        }
    }

    private void LogError(string message)
    {
        Debug.LogError($"[Db] {message}");
    }
}

/// <summary>
/// 실시간 리스너 해제용 핸들. RealtimeDbService.ListenValue 가 반환한다.
/// </summary>
public sealed class DbListenerHandle
{
    /// <summary>구독 대상 참조.</summary>
    public DatabaseReference Reference { get; private set; }

    /// <summary>등록된 핸들러.</summary>
    public EventHandler<ValueChangedEventArgs> Handler { get; private set; }

    /// <summary>아직 유효한(해제되지 않은) 핸들인지 여부.</summary>
    public bool IsValid => Reference != null && Handler != null;

    /// <summary>핸들을 만든다.</summary>
    public DbListenerHandle(DatabaseReference reference, EventHandler<ValueChangedEventArgs> handler)
    {
        Reference = reference;
        Handler = handler;
    }

    /// <summary>핸들을 무효화한다.</summary>
    public void Invalidate()
    {
        Reference = null;
        Handler = null;
    }
}
