using System;

/// <summary>
/// 시간 변환 유틸리티. Unix epoch(밀리초)와 ISO 8601 문자열을 함께 지원한다.
/// 모든 메서드는 static 이라 인스턴스 없이 호출한다.
/// </summary>
public static class TimeUtil
{
    /// <summary>현재 시각을 오프셋 포함 ISO 8601 문자열로 반환한다(예: 2026-06-23T18:00:00+09:00).</summary>
    public static string NowIso()
    {
        return DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:ssK");
    }

    /// <summary>현재 시각을 Unix epoch milliseconds(UTC 기준)로 반환한다.</summary>
    public static long NowUnixMillis()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    /// <summary>Unix epoch milliseconds 를 로컬 시간대의 DateTime 으로 변환한다.</summary>
    public static DateTime FromUnixMillis(long millis)
    {
        return DateTimeOffset.FromUnixTimeMilliseconds(millis).LocalDateTime;
    }

    /// <summary>Unix epoch milliseconds 를 "yyyy-MM-dd HH:mm:ss" 표시 문자열로 변환한다.</summary>
    public static string ToDateString(long millis)
    {
        return FromUnixMillis(millis).ToString("yyyy-MM-dd HH:mm:ss");
    }
}
