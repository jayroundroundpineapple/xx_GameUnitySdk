using UnityEngine;

namespace SDKManager
{
    /// <summary>
    /// SDK配置参数类
    /// </summary>
    [CreateAssetMenu(fileName = "SDKConfig", menuName = "SDKManager/SDKConfig")]
    public class SDKConfig : ScriptableObject
    {
        public string appKey = "YEVAEJVD80258843";
        public string sdkVersion = "1.0.0";
        public string baseUrl = "https://fxcasual.com/prerefer/";
        [Header("Max Ads 双端配置")]
        [Tooltip("MaxAndroid-Key")]
        public string maxSdkKey = "F3P2oCEaealcb01ps21OBJVDnU2Cmx8ApK3i98xATZ7z0WQ5OIdkTuvmoB23bAOcDthJQBofIB4CkUKbSzh4yt";
        [Tooltip("MaxIOS-Key")]
        public string IOSmaxSdkKey = "1111";
        [Tooltip("安卓激励广告ID")]
        public string rewardAdUnitId = "d8c084741528cb54";
        [Tooltip("IOS激励广告ID")]
        public string IOSRewardAdUnitId = "1111";
        [Tooltip("安卓开屏广告ID")]
        public string appOpenAdUnitId = "";
        [Tooltip("IOS开屏广告ID")]
        public string IOSAppOpenAdUnitId = "1111";
        [Tooltip("安卓插屏广告ID")]
        public string interstitialAdUnitId = "bbec598a367a8e20";
        [Tooltip("IOS插屏广告ID")]
        public string IOSInterstitialAdUnitId = "1111";
        public string[] testDeviceIds = new string[] { "94c37467-ea7b-4d3a-a7c6-9c1c40ddef03" };

        [Header("AppsFlyer 双端配置")]
        [Tooltip("安卓AFKey")]
        public string appsFlyerDevKey = "9TkZKUZ6BEVks9s7cwaxoV";
        [Tooltip("IOS AFKey")]
        public string IOSAppsFlyerDevKey = "1111";
        [Tooltip("安卓AFID 包名")]
        public string appsFlyerAppId = "com.solitaire.classicgame.patience";
        [Tooltip("IOS AFID appstore的10位ID")]
        public string IOSAppsFlyerAppId = "com.solitaire.classicgame.patience";
        
    }
}
