using System;
using System.Globalization;

/// <summary>
/// RTDB 에서 읽은 object 값을 기본 타입으로 안전하게 변환한다.
/// 변환 불가 시 예외 대신 fallback 값을 돌려준다.
/// </summary>
public static class FirebaseValue
{
    /// <summary>object 값을 int 로 변환한다. 변환 불가 시 fallback(기본 0).</summary>
    public static int ToInt(object value, int fallback = 0)
    {
        if (value == null)
        {
            return fallback;
        }

        switch (value)
        {
            case long l:
                return (int)l;
            case int i:
                return i;
            case double d:
                return (int)d;
            case float f:
                return (int)f;
            default:
                if (int.TryParse(value.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
                {
                    return parsed;
                }
                return fallback;
        }
    }

    /// <summary>object 값을 long 으로 변환한다. 변환 불가 시 fallback(기본 0).</summary>
    public static long ToLong(object value, long fallback = 0)
    {
        if (value == null)
        {
            return fallback;
        }

        switch (value)
        {
            case long l:
                return l;
            case int i:
                return i;
            case double d:
                return (long)d;
            default:
                if (long.TryParse(value.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed))
                {
                    return parsed;
                }
                return fallback;
        }
    }

    /// <summary>object 값을 string 으로 변환한다. null 이면 fallback(기본 빈 문자열).</summary>
    public static string ToStringValue(object value, string fallback = "")
    {
        if (value == null)
        {
            return fallback;
        }

        return value.ToString();
    }

    /// <summary>object 값을 bool 로 변환한다. 변환 불가 시 fallback(기본 false).</summary>
    public static bool ToBool(object value, bool fallback = false)
    {
        if (value == null)
        {
            return fallback;
        }

        switch (value)
        {
            case bool b:
                return b;
            case long l:
                return l != 0;
            case int i:
                return i != 0;
            default:
                if (bool.TryParse(value.ToString(), out bool parsed))
                {
                    return parsed;
                }
                return fallback;
        }
    }
}
