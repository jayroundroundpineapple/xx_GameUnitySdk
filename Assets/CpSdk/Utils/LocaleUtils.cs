using SDKManager;
using UnityEngine;

public class LocaleUtils : MonoBehaviour
{
    private const string CharSet = "ABCDEFGHJKMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";

    private static readonly System.Random _random = new System.Random();
    private static SDKConfig _config;


    public static void setConfig(SDKConfig config)
    {
        _config = config;
        Debug.Log("jayjayjaySDKConfig" + _config);
    }
    /// <summary>
    /// 生成16位随机字符串
    /// </summary>
    /// <returns>16位随机字符串</returns>
    public static string Generate16BitRandomString()
    {
        char[] result = new char[16];

        for (int i = 0; i < 16; i++)
        {
            int index = _random.Next(0, CharSet.Length);
            result[i] = CharSet[index];
        }
        return new string(result);
    }
    public static string GetSystemLanguageCode()
    {
        try
        {
            AndroidJavaClass localeClass = new AndroidJavaClass("java.util.Locale");
            AndroidJavaObject defaultLocale = localeClass.CallStatic<AndroidJavaObject>("getDefault");
            string language = defaultLocale.Call<string>("getLanguage");
            string country = defaultLocale.Call<string>("getCountry");
            if (!string.IsNullOrEmpty(language) && !string.IsNullOrEmpty(country))
            {
                return $"{language}-{country}";
            }
            else if (!string.IsNullOrEmpty(language))
            {
                return language;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("获取安卓Locale失败：" + e.Message);
        }
        return "en-US";
    }
    public static string GetCpAdTypeValue(CPAdType adType)
    {
        return adType switch
        {
            CPAdType.AD_TYPE_OPEN => "10",    // 开屏广告
            CPAdType.AD_TYPE_INTERSTITIAL => "13",      // 插屏广告
            CPAdType.AD_TYPE_REWARD => "14",   // 激励视频广告
            _ => "0"             // 未知类型
                                 // _ => throw new ArgumentException("未知广告类型")          
        };
    }
    public static string GetCpMaxAdValue(CPAdType adType)
    {
        return adType switch
        {
            CPAdType.AD_TYPE_OPEN => "APPOPEN",    // 开屏广告
            CPAdType.AD_TYPE_INTERSTITIAL => "INTER",      // 插屏广告
            CPAdType.AD_TYPE_REWARD => "REWARDED",   // 激励视频广告
            _ => "0"             // 未知类型
                                 // _ => throw new ArgumentException("未知广告类型")          
        };
    }
    public static CPAdType GetAdTypeFromFormat(string adFormat)
    {
        switch (adFormat)
        {
            case "APPOPEN":
                return CPAdType.AD_TYPE_OPEN;
            case "INTER":
                return CPAdType.AD_TYPE_INTERSTITIAL;
            case "REWARDED":
                return CPAdType.AD_TYPE_REWARD;
            default:
                return CPAdType.AD_TYPE_REWARD;
        }
    }
    public static string GetAdIDFromFormat(CPAdType adType)
    {
        switch (adType)
        {
            case CPAdType.AD_TYPE_OPEN:
                return _config.appOpenAdUnitId;
            case CPAdType.AD_TYPE_INTERSTITIAL:
                return _config.interstitialAdUnitId;
            case CPAdType.AD_TYPE_REWARD:
                return _config.rewardAdUnitId;
            default:
                return "0";
        }
    }
    public static string GetPlatformMaxSdkKey()
    {
#if UNITY_ANDROID || UNITY_EDITOR
        return _config.maxSdkKey;
#elif UNITY_IOS
            return _config.iOSMaxSdkKey;
#else
            return _config.maxSdkKey;
#endif
    }
    public static string GetPlatformOpenID()
    {
#if UNITY_ANDROID || UNITY_EDITOR
        return _config.appOpenAdUnitId;
#elif UNITY_IOS
            return _config.IOSAppOpenAdUnitId;
#else
            return _config.appOpenAdUnitId;
#endif
    }
    public static string GetPlatformInterID()
    {
#if UNITY_ANDROID || UNITY_EDITOR
        return _config.interstitialAdUnitId;
#elif UNITY_IOS
            return _config.IOSInterstitialAdUnitId;
#else
            return _config.interstitialAdUnitId;
#endif
    }
    public static string GetPlatformRewardID()
    {
        #if UNITY_ANDROID || UNITY_EDITOR
            return _config.rewardAdUnitId;
        #elif UNITY_IOS
            return _config.IOSRewardAdUnitId;
        #else
            return _config.rewardAdUnitId;
        #endif
    }

}