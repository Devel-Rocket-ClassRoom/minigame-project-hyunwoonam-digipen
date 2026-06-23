/// <summary>
/// 값이 없는 비동기 작업의 결과(성공 여부 + 에러 메시지).
/// </summary>
public readonly struct FirebaseResult
{
    /// <summary>작업 성공 여부.</summary>
    public bool Success { get; }

    /// <summary>실패 시 사용자에게 보여줄 메시지. 성공이면 null.</summary>
    public string Error { get; }

    private FirebaseResult(bool success, string error)
    {
        Success = success;
        Error = error;
    }

    /// <summary>성공 결과를 만든다.</summary>
    public static FirebaseResult Ok()
    {
        return new FirebaseResult(true, null);
    }

    /// <summary>실패 결과를 만든다.</summary>
    public static FirebaseResult Fail(string error)
    {
        return new FirebaseResult(false, error);
    }
}

/// <summary>
/// 값을 동반하는 비동기 작업의 결과(성공 여부 + 값 + 에러 메시지).
/// </summary>
/// <typeparam name="T">반환 값 타입.</typeparam>
public readonly struct FirebaseResult<T>
{
    /// <summary>작업 성공 여부.</summary>
    public bool Success { get; }

    /// <summary>성공 시 반환 값. 실패면 default.</summary>
    public T Value { get; }

    /// <summary>실패 시 사용자에게 보여줄 메시지. 성공이면 null.</summary>
    public string Error { get; }

    private FirebaseResult(bool success, T value, string error)
    {
        Success = success;
        Value = value;
        Error = error;
    }

    /// <summary>성공 결과를 만든다.</summary>
    public static FirebaseResult<T> Ok(T value)
    {
        return new FirebaseResult<T>(true, value, null);
    }

    /// <summary>실패 결과를 만든다.</summary>
    public static FirebaseResult<T> Fail(string error)
    {
        return new FirebaseResult<T>(false, default, error);
    }
}
