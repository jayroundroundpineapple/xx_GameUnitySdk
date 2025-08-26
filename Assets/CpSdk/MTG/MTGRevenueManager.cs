using System;
using AppsFlyerSDK;
using UnityEngine;
using static MaxSdkBase;

namespace SDKManager
{
    /// <summary>
    /// MTG收益回传管理器
    /// 处理MTG相关功能
    /// </summary>
    public class MTGRevenueManager : MonoBehaviour
    {
        public static MTGRevenueManager Instance { get; private set; }

        // private string _appsFlyerId;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 初始化MTG收益回传管理器
        /// </summary>
        public void Initialize()
        {
            // _appsFlyerId = AppsFlyer.getAppsFlyerId();

            //后台已经配置了Mintegral广告，请忽略此步骤。如果没有配置，需要在应用程序启动时手动初始化Mintegral SDK
            // const string mtgAppId = "";
            // const string mtgAppKey = "";
            // MBridgeSDKManager.initialize(mtgAppId, mtgAppKey);

            // 注册激励视频广告收益事件
            // MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += OnRewardedAdRevenuePaidEvent;
            // MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += OnInterstitialAdRevenuePaidEvent;
            // MaxSdkCallbacks.AppOpen.OnAdRevenuePaidEvent += OnAppOpenAdRevenuePaidEvent;
            // Debug.Log("MTG收益回传初始化成功");
        }
        #region 收益回传
        private void TrackMtgRevenue(string adUnitId, AdInfo adInfo)
        {
            try
            {
                AndroidLog.D("MTG日志",$"{adInfo.AdFormat}_\nMTG收益 {adUnitId}");
                var paramsEntity = new MBridgeRevenueParamsEntity(
                    MBridgeRevenueParamsEntity.ATTRIBUTION_PLATFORM_APPSFLYER,
                    // _appsFlyerId
                    AttributionManager.Instance.mAfUID
                );
                paramsEntity.SetMaxAdInfo(adInfo);
                MBridgeRevenueManager.Track(paramsEntity);
                AndroidLog.D("MTG日志",$"MTG收益回传Params： {paramsEntity}");
            }
            catch (Exception e)
            {
                AndroidLog.E("MTG日志",$"MTG revenue失败: {e.Message}");
            }
        }
        #endregion
        /// <summary>
        /// 激励视频广告收益事件回调
        /// </summary>
        public void OnRewardedAdRevenuePaidEvent(string adUnitId, AdInfo adInfo)
        {
            TrackMtgRevenue(adUnitId, adInfo);
        }
        /// <summary>
        /// 插屏广告收益事件回调
        /// </summary>
        public void OnInterstitialAdRevenuePaidEvent(string adUnitId, AdInfo adInfo)
        {
            TrackMtgRevenue(adUnitId, adInfo);
        }
        /// <summary>
        /// 开屏广告收益事件回调
        /// </summary>
        public void OnAppOpenAdRevenuePaidEvent(string adUnitId, AdInfo adInfo)
        {
            TrackMtgRevenue(adUnitId, adInfo);
        }
    }
}
