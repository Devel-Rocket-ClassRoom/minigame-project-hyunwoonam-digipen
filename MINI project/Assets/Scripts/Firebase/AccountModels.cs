using System;

/// <summary>
/// users/{uid} 에 저장되는 사용자 프로필.
/// </summary>
[Serializable]
public class UserAccount
{
    /// <summary>로그인 이메일.</summary>
    public string email;

    /// <summary>닉네임(중복 허용).</summary>
    public string nickname;

    /// <summary>계정 프로필 생성 시각(ISO 8601).</summary>
    public string createdAt;

    /// <summary>마지막 로그인 시각(ISO 8601).</summary>
    public string lastLoginAt;

    /// <summary>역직렬화용 기본 생성자.</summary>
    public UserAccount()
    {
    }

    /// <summary>신규 가입 시 사용하는 생성자.</summary>
    public UserAccount(string email, string nickname, string nowIso)
    {
        this.email = email;
        this.nickname = nickname;
        this.createdAt = nowIso;
        this.lastLoginAt = nowIso;
    }
}

/// <summary>
/// playRecords/{uid} 에 저장되는 개인 최고 기록.
/// </summary>
[Serializable]
public class PlayRecord
{
    /// <summary>도달한 최고 층.</summary>
    public int highestFloor;

    /// <summary>최고 층이 갱신된 시각(ISO 8601).</summary>
    public string updatedAt;

    /// <summary>역직렬화용 기본 생성자.</summary>
    public PlayRecord()
    {
    }

    /// <summary>값 생성자.</summary>
    public PlayRecord(int highestFloor, string updatedAtIso)
    {
        this.highestFloor = highestFloor;
        this.updatedAt = updatedAtIso;
    }
}
