using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;
using Newtonsoft.Json.Linq;
using System.Collections;

namespace SDKManager.Demo
{
    public class SDKDemo : MonoBehaviour
    {
        [Header("广告按钮")]
        public Button loadOpenBtn;
        public Button showOpenBtn;
        public Button loadRewardBtn;
        public Button showRewardBtn;
        public Button loadInterstitialBtn;
        public Button showInterstitialBtn;
        public Button cancelRewardBtn;
        public Button showDebuggerBtn;

        [Header("神策埋点")]
        public Button trackCustomEventBtn;

        [Header("AF埋点")]
        public Button trackPurchaseBtn;
        [Header("MTG收益回传")]
        public Button MTGRevenueBtn;
        [Header("tw后台上报")]
        public Button TwReportBtn;

        [Header("tw归因上报")]
        public Button TwAttuReportBtn;

        [Header("gdpr")]
        public Button gdprBtn;

        private bool _inInited = false;
        private JObject _cachedInitValue; //初始化数据
        private void Start()
        {
            // 绑定按钮事件
            BindButtonEvents();
            SDKManager.Instance.Init((isInit) =>
            {
                AndroidLog.D("max日志", $"SDK初始化结果: {isInit}");
                _inInited = true;
                // StartCoroutine(WaitForInitResponse());
                SDKManager.Instance.ShowAD(CPAdType.AD_TYPE_OPEN, (adType, adEvent) =>
                {
                    if (adEvent == CPAdEvent.Loaded)
                    {
                        AndroidLog.D("max日志", "开屏加载成功");
                    }
                    if (adEvent == CPAdEvent.LoadFailed)
                    {
                        AndroidLog.D("max日志", "开屏加载失败");
                    }
                    if (adEvent == CPAdEvent.LoadTimeout)
                    {
                        AndroidLog.D("max日志", "超过10秒,超时不再展示");
                    }
                }, "app启动开屏");
            });
        }
        /// <summary>
        /// 绑定按钮事件
        /// 
        /// 
        /// </summary>
        private void BindButtonEvents()
        {
            cancelRewardBtn?.onClick.AddListener(() =>
            {
                AndroidLog.D("max日志","取消展示激励");
                SDKManager.Instance.cancelAdShow(CPAdType.AD_TYPE_REWARD);
            });
            gdprBtn?.onClick.AddListener(() =>
            {
                showGdpr();
            });
            //归因上报
            TwAttuReportBtn?.onClick.AddListener(() =>
            {
                var businessParams = new Dictionary<string, string>
                        {
                            { "jcycTissueId","aaa"},
                            { "jcyfId","aaaa"},
                            { "jcycTissueTitle","aasassa"},
                            { "jcHedRtype","android" },
                            { "deviceId",SystemInfo.deviceUniqueIdentifier},
                            { "channel",_cachedInitValue["data"]?["channel"]?.ToString()},
                        };
                AdReporter.Instance.Report(businessParams, "share1/", "userRematch");
            });
            TwReportBtn?.onClick.AddListener(() =>//同玩后台打点上报
            {
                if (_inInited)
                {
                    var businessParams = new Dictionary<string, string>
                        {
                            { "eventId","cup_steam_go"},
                            { "jcHedRtype","android" },
                            { "deviceId",SystemInfo.deviceUniqueIdentifier},
                            { "channel",_cachedInitValue["data"]?["channel"]?.ToString()},
                            { "jc_q1", "test_x"},    // 对应表格中的b1参数
                            {"jc_q2", "test_x"},    // 对应表格中的b2参数
                            {"jc_q6", "test_x"},     // 对应表格中的b6参数
                            {"jc_q7", "test_x"}, // 对应表格中的b7参数
                            {"jc_q8", "test_x"}       // 对应表格中的b8参数
                        };
                    AdReporter.Instance.Report(businessParams, "share1/", "reportLog");
                }
                else
                {
                    Debug.Log("还未初始化完成");
                }
            });
            loadOpenBtn?.onClick.AddListener(() => SDKManager.Instance.LoadAD(CPAdType.AD_TYPE_OPEN));
            showOpenBtn?.onClick.AddListener(() =>
            {
                //调用后10秒内若加载完成就展示，否则不展示
                bool isReady = SDKManager.Instance.IsAdReady(CPAdType.AD_TYPE_OPEN);
                if (isReady)
                {
                    SDKManager.Instance.ShowAD(CPAdType.AD_TYPE_OPEN, (adType, adEvent) =>
                  {
                      AndroidLog.D("max日志", $"Open回调- Type: {adType}, Event: {adEvent}");
                      if (adEvent == CPAdEvent.Loaded)
                      {
                          AndroidLog.D("max日志", "Open广告加载完成");
                      }
                      if (adEvent == CPAdEvent.Hidden)
                      {
                          AndroidLog.D("max日志", "Open广告已隐藏");
                      }
                  });
                }
            });
            loadRewardBtn?.onClick.AddListener(() => SDKManager.Instance.LoadAD(CPAdType.AD_TYPE_REWARD));
            showRewardBtn?.onClick.AddListener(() =>
            {
                Debug.Log($"调用reward展示接口 -- ");
                    SDKManager.Instance.ShowAD(CPAdType.AD_TYPE_REWARD, (adType, adEvent) =>
                    {
                        AndroidLog.D("max日志", $"Rewarded回调- Type: {adType}, Event: {adEvent}");
                        if (adEvent == CPAdEvent.Loaded)
                        {
                            AndroidLog.D("max日志", "Rewarded广告加载完成");
                        }
                        if (adEvent == CPAdEvent.Hidden)
                        {
                            AndroidLog.D("max日志", "Rewarded广告已隐藏");
                        }
                        if (adEvent == CPAdEvent.Rewarded)
                        {
                            AndroidLog.D("max日志", "用户获得了奖励");
                        }
                    }, "场景xxx调用激励视频");
            });
            loadInterstitialBtn?.onClick.AddListener(() => SDKManager.Instance.LoadAD(CPAdType.AD_TYPE_INTERSTITIAL));
            showInterstitialBtn?.onClick.AddListener(() =>
            {
                bool isInterReady = SDKManager.Instance.IsAdReady(CPAdType.AD_TYPE_INTERSTITIAL);
                if (isInterReady)
                {
                    SDKManager.Instance.ShowAD(CPAdType.AD_TYPE_INTERSTITIAL, (adType, adEvent) =>
                    {
                        AndroidLog.D("max日志", $"Interstitial回调- Type: {adType}, Event: {adEvent}");
                        if (adEvent == CPAdEvent.Loaded)
                        {
                            AndroidLog.D("max日志", "Interstitial广告加载完成");
                        }
                        if (adEvent == CPAdEvent.Hidden)
                        {
                            AndroidLog.D("max日志", "Interstitial广告已隐藏");
                        }
                    }, "场景xxx调用插屏");
                }
            });

            showDebuggerBtn?.onClick.AddListener(SDKManager.Instance.ShowMediationDebugger);
            trackCustomEventBtn?.onClick.AddListener(TrackCustomEvent);
            trackPurchaseBtn?.onClick.AddListener(AFTrackPurchase);
        }
        private void showGdpr()
        {
            // 可选：强制重置用户同意状态（确保弹窗会显示，而非直接使用缓存的同意记录）
            MaxSdk.SetHasUserConsent(false); // 设为未同意，触发弹窗
            // 初始化 AppLovin SDK（此时会触发 GDPR 隐私弹窗）
            MaxSdk.InitializeSdk();
        }

        //神策打点1
        private void TrackCustomEvent()
        {
            var properties = new Dictionary<string, object>
            {
                { "xc_loaded_number", "test" },
                { "custom_string_d", "test" },
                { "custom_string_e", "test1" }
            };
            // Dictionary<string, object> properties1 = new Dictionary<string, object>();
            // properties.Add("custom_string_c", "orange");
            // properties.Add("custom_string_d", "apple");
            // properties.Add("custom_string_e", "banana");
            SDKManager.Instance.TrackEvent("sdkBehaviour", properties);
        }

        //归因上报
        private void AFTrackPurchase()
        {
            Dictionary<string, string> properties = new Dictionary<string, string>();
            properties.Add("testC", "test");
            SDKManager.Instance.AFTrackseEvent("ad_impression", properties);
        }
        private IEnumerator WaitForInitResponse()
        {
            // 等待初始化响应数据缓存完成（最多等10秒）
            float waitTime = 0;
            while (string.IsNullOrEmpty(AdReporter.Instance.InitResponseData) && waitTime < 10)
            {
                yield return new WaitForSeconds(0.5f);
                waitTime += 0.5f;
            }

            if (!string.IsNullOrEmpty(AdReporter.Instance.InitResponseData))
            {
                try
                {
                    // 解析初始化响应（假设响应格式为{"code":200,"data":{"token":"xxx","id":123}}）
                    JObject initJson = JObject.Parse(AdReporter.Instance.InitResponseData);
                    _cachedInitValue = initJson;
                    Debug.Log("初始化返回数据" + initJson);
                    // 提取需要的字段（示例：提取data.token，根据实际响应结构修改）
                    // _cachedInitValue = initJson["data"]?["token"]?.ToString() ?? "";
                    // _cachedInitValue = initJson["data"]?["token"]?.ToString() ?? "";

                    Debug.Log($"从初始化响应中提取到channel: {_cachedInitValue}");
                }
                catch (Exception e)
                {
                    Debug.LogError($"解析初始化响应失败: {e.Message}");
                }
            }
            else
            {
                Debug.LogWarning("初始化请求响应超时或为空，无法提取数据");
            }
        }

    }
}
