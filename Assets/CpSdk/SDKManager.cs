using UnityEngine;
using System;
using System.Collections.Generic;
using System.Collections;

namespace SDKManager
{
    /// <summary>
    /// SDK总管理器
    /// 提供统一的初始化入口和对外接口
    /// </summary>
    public class SDKManager : MonoBehaviour
    {
        public static SDKManager Instance { get; private set; }

        public bool IsInitialized { get; private set; } = false;
        [SerializeField] public SDKConfig sdkConfig;

        private Action<bool> _attributionCallback;
        private bool _initCallbackInvoked = false;
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                EnsureManagerInstances();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        private void EnsureManagerInstance<T>() where T : MonoBehaviour
        {
            if (FindObjectOfType<T>() == null)
            {
                GameObject managerObj = new GameObject(typeof(T).Name);
                managerObj.AddComponent<T>();
                DontDestroyOnLoad(managerObj);
            }
        }
        /// <summary>
        /// 确保所有管理器实例存在
        /// </summary>
        private void EnsureManagerInstances()
        {
            EnsureManagerInstance<AdManager>();
            EnsureManagerInstance<AttributionManager>();
            EnsureManagerInstance<AnalyticsManager>();
            EnsureManagerInstance<MTGRevenueManager>();
            EnsureManagerInstance<AdReporter>();
        }
        #region 初始化接口
         /// <summary>
        /// <param name="initCallback">初始化结果回调（true=成功，false=失败）</param>
        /// <param name="attributionCallback">归因结果回调（true=买量用户，false=自然量用户）</param>
        public void Init(Action<bool> initCallback, Action<bool> attributionCallback = null)
        {
            // 避免重复初始化
            if (IsInitialized || _initCallbackInvoked)
            {
                initCallback?.Invoke(IsInitialized);
                return;
            }
            // 归因回调异步返回
            _attributionCallback = attributionCallback;
            try
            {
                if (sdkConfig == null)
                {
                    Debug.LogError("SDK配置为空，初始化失败");
                    InvokeInitCallback(initCallback, false);
                    return;
                }
                LocaleUtils.setConfig(sdkConfig);
                AnalyticsManager.Instance.Initialize();
                //同玩后台初始化
                AdReporter.Instance.InitReport(); 
                // 注册归因完成事件（“是否买量用户”）
                AttributionManager.Instance.OnAttributionCompleted -= OnAttributionCompleted;
                AttributionManager.Instance.OnAttributionCompleted += OnAttributionCompleted;
                AndroidLog.D("tw上报日志","注册归因事件完成");
                // 初始化各模块（异步过程）
                AdManager.Instance.Initialize(sdkConfig);
                AttributionManager.Instance.Initialize(sdkConfig);
                // 等待广告SDK初始化完成
                StartCoroutine(WaitForAdSdkInit(initCallback));
            }
            catch (Exception e)
            {
                Debug.LogError($"初始化异常：{e.Message}");
                InvokeInitCallback(initCallback, false);
            }
        }
        #endregion
        /// <summary>
        /// 等待广告SDK初始化完成（最多等待15秒超时）
        /// </summary>
        private IEnumerator WaitForAdSdkInit(Action<bool> initCallback)
        {
            float timeout = 15f; // 超时时间
            float elapsed = 0f;
            while (elapsed < timeout)
            {
                if (AdManager.Instance.IsInitialized)
                {
                    // max广告SDK初始化完成，视为整体初始化成功 返回回调给CP
                    IsInitialized = true;
                    InvokeInitCallback(initCallback, true);
                    AdManager.Instance.LoadAppOpenAd("初始化预加载");
                    AdManager.Instance.LoadInterstitialAd("初始化预加载");
                    AdManager.Instance.LoadRewardedAd("初始化预加载");
                    var properties = new Dictionary<string, string>();//cp主动加载上报
                    properties.Add("jcThing","faster_dream");
                    properties.Add("jc_q2",LocaleUtils.GetCpAdTypeValue(CPAdType.AD_TYPE_OPEN));
                    AdReporter.Instance.Report(properties);
                    var properties1 = new Dictionary<string, string>();
                    properties.Add("jcThing","faster_dream");
                    properties.Add("jc_q2",LocaleUtils.GetCpAdTypeValue(CPAdType.AD_TYPE_INTERSTITIAL));
                    AdReporter.Instance.Report(properties1);
                    var properties2 = new Dictionary<string, string>();
                    properties.Add("jcThing","faster_dream");
                    properties.Add("jc_q2",LocaleUtils.GetCpAdTypeValue(CPAdType.AD_TYPE_REWARD));
                    AdReporter.Instance.Report(properties2);
                    yield break;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
            // 超时未完成初始化
            Debug.LogError("广告SDK初始化超时");
            InvokeInitCallback(initCallback, false);
        }
        /// <summary>
        /// 触发初始化回调（确保只触发一次）
        /// </summary>
        private void InvokeInitCallback(Action<bool> callback, bool success)
        {
            if (!_initCallbackInvoked)
            {
                _initCallbackInvoked = true;
                callback?.Invoke(success);
            }
        }
        /// <summary>
        /// 归因完成时触发（转换为“是否买量用户”）
        /// </summary>
        private void OnAttributionCompleted(bool isOrganic)
        {
            bool isPaidUser = !isOrganic;
            _attributionCallback?.Invoke(isPaidUser);
            //归因成功用更新用户属性
            AnalyticsManager.Instance.UpdateAttributionProperties();
            //归因回调上报同玩后台
            AttributionManager.Instance.ReportUserRematch();
        }
        #region 取消广告接口
        /// <summary>
        /// 取消广告展示
        /// </summary>
        /// <param name="adType">广告类型</param>
        public void cancelAdShow(CPAdType adType)
        {   
            if (!AdManager.Instance.IsInitialized)
            {
                AndroidLog.E("max日志", "广告Sdk未初始化");
                return;
            }
            AdManager.Instance.CancelAdShow(adType);
        }
        #endregion


        #region 统一广告接口
        /// <summary>
        /// 加载广告（无回调）
        /// </summary>
        /// <param name="adType">广告类型</param>
        public void LoadAD(CPAdType adType)
        {
            // 检查广告初始化状态
            if (!AdManager.Instance.IsInitialized)
            {
                AndroidLog.E("max日志", "广告初始化未完成，加载请求被忽略");
                return;
            }

            switch (adType)
            {
                case CPAdType.AD_TYPE_OPEN:
                    AdManager.Instance.LoadAppOpenAd();
                    break;
                case CPAdType.AD_TYPE_INTERSTITIAL:
                    AdManager.Instance.LoadInterstitialAd();
                    break;
                case CPAdType.AD_TYPE_REWARD:
                    AdManager.Instance.LoadRewardedAd();
                    break;
                default:
                    AndroidLog.E("max日志", $"不支持的广告类型：{adType}");
                    break;
            }
        }

        /// <summary>
        /// 检查广告是否准备就绪（对外接口）
        /// <param name="adType">广告类型</param>
        public bool IsAdReady(CPAdType adType)
        {
            return AdManager.Instance.IsAdReady(adType);
        }
        /// <summary>
        /// 显示广告
        /// <param name="adType">广告类型</param>
        /// <param name="callback">事件回调（广告类型，事件类型）</param>
        public void ShowAD(CPAdType adType, Action<CPAdType, CPAdEvent> callback,string placement="")
        {
            var properties = new Dictionary<string, string>();//cp主动展示上报
            properties.Add("jcThing","slowbrew");
            properties.Add("jc_q2",LocaleUtils.GetCpAdTypeValue(adType));
            properties.Add("jc_q4",placement);
            AdReporter.Instance.Report(properties);
            // 检查广告初始化状态
            if (!AdManager.Instance.IsInitialized)
            {   
                var properties1 = new Dictionary<string, string>();//cp主动展示失败上报
                properties1.Add("jcThing","softwhisper");
                properties1.Add("jc_q2",LocaleUtils.GetCpAdTypeValue(adType));
                AdReporter.Instance.Report(properties);
                callback?.Invoke(adType, CPAdEvent.InitNotCompleted);
                return;
            }

            switch (adType)
            {
                case CPAdType.AD_TYPE_OPEN:
                    AdManager.Instance.ShowAppOpenAd(callback,placement);
                    break;
                case CPAdType.AD_TYPE_INTERSTITIAL:
                    AdManager.Instance.ShowInterstitialAd(callback,placement);
                    break;
                case CPAdType.AD_TYPE_REWARD:
                    AdManager.Instance.ShowRewardedAd(callback,placement);
                    break;
                default:
                    AndroidLog.E("max日志",$"不支持的广告类型：{adType}");
                    callback?.Invoke(adType, CPAdEvent.DisplayFailed);
                    break;
            }
        }

        /// <summary>
        /// 显示AppLovin调试器
        /// </summary>
        public void ShowMediationDebugger()
        {
            AdManager.Instance.ShowMediationDebugger();
        }
        #endregion


        #region 神策埋点接口
        public void TrackEvent(string eventName, Dictionary<string, object> properties)
        {   
            AnalyticsManager.Instance.TrackEvent(eventName, properties);
        }
        #region AF埋点接口
        public void AFTrackseEvent(string eventName, Dictionary<string, string> properties)
        {
            AttributionManager.Instance.SendEventToAf(eventName, properties);
        }
        #endregion
        #endregion
    }
}