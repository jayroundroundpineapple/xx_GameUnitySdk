using UnityEngine;

/// <summary>
/// 安卓日志工具（发布版本自动剔除日志）
/// </summary>
public static class AndroidLog
{
    // 日志开关：仅在开发模式启用（编辑器或Development Build）
    private static bool IsLogEnabled = 
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        true;
#else
        false;
#endif

    // 安卓原生Log类的引用（仅在开发模式初始化）
    private static AndroidJavaClass androidLogClass;

    static AndroidLog()
    {
        if (IsLogEnabled && Application.platform == RuntimePlatform.Android)
        {
            try
            {
                androidLogClass = new AndroidJavaClass("android.util.Log");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"初始化安卓日志工具失败: {e.Message}");
            }
        }
    }

    /// <summary>
    /// 输出Debug级别日志（发布版本自动剔除）
    /// </summary>
    [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void D(string tag, string message)
    {
        if (!IsLogEnabled) return;

        if (Application.platform != RuntimePlatform.Android || androidLogClass == null)
        {
            Debug.Log($"[{tag}] {message}");
            return;
        }

        try
        {
            androidLogClass.CallStatic<int>("d", tag, message);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"安卓日志输出失败 (Tag: {tag}): {e.Message}");
        }
    }

    /// <summary>
    /// 输出Error级别日志（发布版本自动剔除）
    /// </summary>
    [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void E(string tag, string message)
    {
        if (!IsLogEnabled) return;

        if (Application.platform != RuntimePlatform.Android || androidLogClass == null)
        {
            Debug.LogError($"[{tag}] {message}");
            return;
        }

        try
        {
            androidLogClass.CallStatic<int>("e", tag, message);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"安卓日志输出失败 (Tag: {tag}): {e.Message}");
        }
    }

    /// <summary>
    /// 输出Info级别日志（发布版本自动剔除）
    /// </summary>
    [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void I(string tag, string message)
    {
        if (!IsLogEnabled) return;

        if (Application.platform != RuntimePlatform.Android || androidLogClass == null)
        {
            Debug.Log($"[{tag}] {message}");
            return;
        }

        androidLogClass.CallStatic<int>("i", tag, message);
    }

    /// <summary>
    /// 输出Warning级别日志（发布版本自动剔除）
    /// </summary>
    [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void W(string tag, string message)
    {
        if (!IsLogEnabled) return;

        if (Application.platform != RuntimePlatform.Android || androidLogClass == null)
        {
            Debug.LogWarning($"[{tag}] {message}");
            return;
        }

        androidLogClass.CallStatic<int>("w", tag, message);
    }
}
