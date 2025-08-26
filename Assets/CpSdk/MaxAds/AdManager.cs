using UnityEngine;
using static MaxSdkBase;
using System;
using System.Collections.Generic;
using System.Collections;

namespace SDKManager
{
    /// <summary>
    /// 广告管理器
    /// 负责管理所有广告的加载、展示和事件处理
    /// </summary>
    public class AdManager : MonoBehaviour
    {
        private string _currentOpenJcQ11;    //b11打点 一个广告循环作为一个流程
        private string _currentInterJcQ11;
        private string _currentRewardJcQ11;
        private string _currentOpenScenario;
        private string _currentInterstitialScenario;
        private string _currentRewardScenario;
        public string _channel; //广告渠道
        public static AdManager Instance { get; private set; }
        public bool IsInitialized { get; private set; } = false;   // 广告初始化状态
        private bool isOpenAdRequest = false; //点击广告展示标记
        private class AdRetryData
        {
            public CPAdType adType;
            public int retryCount;
            public Coroutine retryCoroutine;
        }
        private string _currentOpenPlacement;
        private string _currentInterstitialPlacement;
        private string _currentRewardPlacement;
        private Dictionary<CPAdType, AdRetryData> _retryData = new Dictionary<CPAdType, AdRetryData>();
        private SDKConfig _config;
        private Dictionary<CPAdType, Action<CPAdType, CPAdEvent>> _activeCallbacks =
        new Dictionary<CPAdType, Action<CPAdType, CPAdEvent>>();
        private Dictionary<CPAdType, bool> _isWaitingToShowAd = new Dictionary<CPAdType, bool>
        {
            // { CPAdType.AD_TYPE_INTERSTITIAL, false },
            { CPAdType.AD_TYPE_REWARD, false },
            { CPAdType.AD_TYPE_OPEN, false }          // 开屏广告不启用此逻辑
        };
        private Dictionary<CPAdType, bool> retryFlag = new Dictionary<CPAdType, bool>
        {
            { CPAdType.AD_TYPE_INTERSTITIAL, false },
            { CPAdType.AD_TYPE_REWARD, false },
            { CPAdType.AD_TYPE_OPEN, false }         
        };
        private const string AGGREGATION_PLATFORM_MAX = "5";
        private Coroutine _openAdTimeoutCoroutine;
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (!UnityMainThreadDispatcher.IsInitialized())
                {
                    var dispatch = UnityMainThreadDispatcher.Instance();
                    if (dispatch == null)
                    {
                        AndroidLog.D("max日志", "UnityMainThreadDispatcher创建失败");
                    }
                    else
                    {
                        AndroidLog.D("max日志", "UnityMainThreadDispatcher创建成功");
                    }
                }
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 初始化广告管理器
        /// </summary>
        public void Initialize(SDKConfig config)
        {
            _config = config;

            // 设置测试设备
            // if (_config.testDeviceIds != null && _config.testDeviceIds.Length > 0)
            // {
            //     MaxSdk.SetTestDeviceAdvertisingIdentifiers(_config.testDeviceIds);
            // }

            // 初始化Max SDK
            string maxSdkKey = LocaleUtils.GetPlatformMaxSdkKey();
            MaxSdk.SetSdkKey(maxSdkKey);
            MaxSdkCallbacks.OnSdkInitializedEvent += OnSdkInitialized;
            MaxSdk.InitializeSdk();
            _retryData[CPAdType.AD_TYPE_OPEN] = new AdRetryData { adType = CPAdType.AD_TYPE_OPEN, retryCount = 0 };
            _retryData[CPAdType.AD_TYPE_INTERSTITIAL] = new AdRetryData { adType = CPAdType.AD_TYPE_INTERSTITIAL, retryCount = 0 };
            _retryData[CPAdType.AD_TYPE_REWARD] = new AdRetryData { adType = CPAdType.AD_TYPE_REWARD, retryCount = 0 };
        }

        /// <summary>
        /// SDK初始化完成回调
        /// </summary>
        private void OnSdkInitialized(SdkConfiguration sdkConfiguration)
        {
            AndroidLog.D("max日志", "max初始化完成" + sdkConfiguration);
            RegisterAdCallbacks();  //注册回调后才预加载
            IsInitialized = true;
        }
        // 注册回调的辅助方法
        private void UpdateRegisterCallback(CPAdType adType, Action<CPAdType, CPAdEvent> callback)
        {
            if (callback == null) return;

            // 清理相同类型的旧回调
            if (_activeCallbacks.ContainsKey(adType))
            {
                AndroidLog.D("max日志", $"覆盖{adType}类型的旧回调");
                _activeCallbacks.Remove(adType);
            }

            _activeCallbacks.Add(adType, callback);

            // 开屏广告的特殊处理
            if (adType == CPAdType.AD_TYPE_OPEN)
            {
                isOpenAdRequest = true;
            }
        }
        /// <summary>
        /// 注册广告回调事件
        /// </summary>
        private void RegisterAdCallbacks()
        {
            /** 插屏广告事件**/
            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += (adUnitId, adInfo) =>
            {
                _channel = adInfo.NetworkName;
                _isWaitingToShowAd.TryGetValue(CPAdType.AD_TYPE_INTERSTITIAL, out bool isWaiting2);
                AndroidLog.D("max日志", "是否正在重试等待isWaiting2" + isWaiting2);
                AndroidLog.D("max日志", "插屏广告加载成功adUnitId=" + adUnitId + ", adInfo=" + adInfo);
                loadedTrack(adUnitId, adInfo);
                TriggerCallback(CPAdType.AD_TYPE_INTERSTITIAL, CPAdEvent.Loaded);
                if (retryFlag[CPAdType.AD_TYPE_INTERSTITIAL])
                {
                    if (_isWaitingToShowAd.TryGetValue(CPAdType.AD_TYPE_INTERSTITIAL, out bool isWaiting))
                    {
                        if (!isWaiting)
                        {
                            AndroidLog.D("max日志", "插屏重试加载成功,但取消展示请求");
                            cancelShowTrack("INTER", adUnitId, adInfo, true);
                        }
                        else
                        {
                            AndroidLog.D("max日志", "插屏广告重试加载成功，自动展示广告");
                            if (MaxSdk.IsInterstitialReady(LocaleUtils.GetPlatformInterID()))
                            {
                                MaxSdk.ShowInterstitial(LocaleUtils.GetPlatformInterID());
                                _isWaitingToShowAd[CPAdType.AD_TYPE_INTERSTITIAL] = false;
                            }
                        }
                    }
                }
                CancelRetry(CPAdType.AD_TYPE_INTERSTITIAL);
                retryFlag[CPAdType.AD_TYPE_INTERSTITIAL] = false;
            };
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += (adUnitId, errorInfo) =>
            {      
                AndroidLog.D("max日志", "InterstitialLoadedFailed");
                LoadFailedTrack(adUnitId, errorInfo, "INTER");
                TriggerCallback(CPAdType.AD_TYPE_INTERSTITIAL, CPAdEvent.LoadFailed);
                HandleLoadFailed(CPAdType.AD_TYPE_INTERSTITIAL, adUnitId);
            };

            MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent += (adUnitId, adInfo) =>
            {
                AndroidLog.D("max日志", "max插屏回调OnAdDisplayed");
                // DisplayedTrack(adUnitId, adInfo, _currentInterstitialPlacement);
                TriggerCallback(CPAdType.AD_TYPE_INTERSTITIAL, CPAdEvent.Displayed);
            };
            MaxSdkCallbacks.Interstitial.OnAdClickedEvent += (adUnitId, adInfo) =>
            {
                AndroidLog.D("max日志", "max插屏回调Clicked");
                ClickedTrack(adUnitId, adInfo, _currentInterstitialPlacement);
                TriggerCallback(CPAdType.AD_TYPE_INTERSTITIAL, CPAdEvent.Clicked);
            };
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += (adUnitId, adInfo) =>
            {
                AndroidLog.D("max日志", "max插屏回调Hidden");
                TriggerCallback(CPAdType.AD_TYPE_INTERSTITIAL, CPAdEvent.Hidden);
                var prop = GetAdTrackingParams("cup_steam_go", adInfo, _currentInterstitialPlacement);
                AdReporter.Instance.Report(prop);
                _currentInterJcQ11 = null;
                LoadInterstitialAd("播放后预加载");
            };
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += (adUnitId, errorInfo, adInfo) =>
            {
                DisplayFailedTrack(adUnitId, errorInfo, adInfo);
                TriggerCallback(CPAdType.AD_TYPE_INTERSTITIAL, CPAdEvent.DisplayFailed);
            };
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += (adUnitId, adInfo) =>
           {
               AndroidLog.D("max日志", "max插屏回调nAdRevenuePaid");
               DisplayedTrack(adUnitId, adInfo, _currentInterstitialPlacement);
               TriggerCallback(CPAdType.AD_TYPE_INTERSTITIAL, CPAdEvent.OnAdRevenue);
               MTGRevenueManager.Instance.OnInterstitialAdRevenuePaidEvent(adUnitId, adInfo);
           };

            /** 激励视频广告事件**/
            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += (adUnitId, adInfo) =>
            {
                AndroidLog.D("max日志", "max激励回调LoadedEvent");
                _channel = adInfo.NetworkName;
                TriggerCallback(CPAdType.AD_TYPE_REWARD, CPAdEvent.Loaded);
                loadedTrack(adUnitId, adInfo, _currentRewardPlacement);
                if (retryFlag[CPAdType.AD_TYPE_REWARD])
                {
                    if (_isWaitingToShowAd.TryGetValue(CPAdType.AD_TYPE_REWARD, out bool isWaiting))
                    {
                        if (!isWaiting)
                        {
                            AndroidLog.D("max日志", "激励重试加载成功,但取消展示请求");
                            cancelShowTrack("REWARDED", adUnitId, adInfo, true);
                        }
                        else
                        {
                            if (MaxSdk.IsRewardedAdReady(LocaleUtils.GetPlatformRewardID()))
                            {
                                AndroidLog.D("max日志", "激励广告重试加载成功，自动展示广告");
                                MaxSdk.ShowRewardedAd(LocaleUtils.GetPlatformRewardID());
                                _isWaitingToShowAd[CPAdType.AD_TYPE_REWARD] = false;
                            }
                        }
                    }
                }
                retryFlag[CPAdType.AD_TYPE_REWARD] = false;
                CancelRetry(CPAdType.AD_TYPE_REWARD);
            };
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += (adUnitId, errorInfo) =>
            {
                AndroidLog.D("max日志", "rewardLoadedFailed");
                LoadFailedTrack(adUnitId, errorInfo, "REWARDED", _currentRewardPlacement);
                TriggerCallback(CPAdType.AD_TYPE_REWARD, CPAdEvent.LoadFailed);
                HandleLoadFailed(CPAdType.AD_TYPE_REWARD, adUnitId);
            };
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += (adUnitId, adInfo) =>
            {
                AndroidLog.D("max日志", "max激励回调OnAdDisplayedEvent");
                // DisplayedTrack(adUnitId, adInfo, _currentRewardPlacement);
                TriggerCallback(CPAdType.AD_TYPE_REWARD, CPAdEvent.Displayed);
            };
            MaxSdkCallbacks.Rewarded.OnAdClickedEvent += (adUnitId, adInfo) =>
            {
                AndroidLog.D("max日志", "max激励回调OnAdClickedEvent");
                ClickedTrack(adUnitId, adInfo, _currentRewardPlacement);
                TriggerCallback(CPAdType.AD_TYPE_REWARD, CPAdEvent.Clicked);
            };
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += (adUnitId, adInfo) =>
            {
                AndroidLog.D("max日志", "max激励回调OnAdHiddenEvent");
                TriggerCallback(CPAdType.AD_TYPE_REWARD, CPAdEvent.Hidden);
                var prop = GetAdTrackingParams("cup_steam_go", adInfo, _currentRewardPlacement);
                AdReporter.Instance.Report(prop);
                _currentRewardJcQ11 = null;
                LoadRewardedAd("播放后预加载");
            };
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += (adUnitId, errorInfo, adInfo) =>
            {
                DisplayFailedTrack(adUnitId, errorInfo, adInfo);
                TriggerCallback(CPAdType.AD_TYPE_REWARD, CPAdEvent.DisplayFailed);
            };
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += (adUnitId, reward, adInfo) =>
            {
                AndroidLog.D("max日志", "max激励回调OnAdReceivedRewardEvent");
                TriggerCallback(CPAdType.AD_TYPE_REWARD, CPAdEvent.Rewarded);
                var prop = GetAdTrackingParams("recw_rewardedRp", adInfo, _currentRewardPlacement);
                AdReporter.Instance.Report(prop);
            };
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += (adUnitId, adInfo) =>
            {
                AndroidLog.D("max日志", "max激励回调OnAdRevenuePaidEvent");
                DisplayedTrack(adUnitId, adInfo, _currentRewardPlacement);
                TriggerCallback(CPAdType.AD_TYPE_REWARD, CPAdEvent.OnAdRevenue);
                AndroidLog.D("max日志", $"激励视频广告收益回传: {adUnitId} -- {adInfo}");
                MTGRevenueManager.Instance.OnRewardedAdRevenuePaidEvent(adUnitId, adInfo);
            };


            /** 开屏广告事件**/
            MaxSdkCallbacks.AppOpen.OnAdLoadedEvent += (adUnitId, adInfo) =>
            {
                StopOpenAdTimeout();
                _channel = adInfo.NetworkName;
                loadedTrack(adUnitId, adInfo, _currentOpenPlacement);
                CancelRetry(CPAdType.AD_TYPE_OPEN);
                TriggerCallback(CPAdType.AD_TYPE_OPEN, CPAdEvent.Loaded);
                //10秒内加载展示
                if (isOpenAdRequest && HasActiveCallback(CPAdType.AD_TYPE_OPEN))
                {
                    if (MaxSdk.IsAppOpenAdReady(LocaleUtils.GetPlatformOpenID()))
                    {
                        MaxSdk.ShowAppOpenAd(LocaleUtils.GetPlatformOpenID());
                        isOpenAdRequest = false;
                    }
                }
            };
            MaxSdkCallbacks.AppOpen.OnAdLoadFailedEvent += (adUnitId, errorInfo) =>
            {
                LoadFailedTrack(adUnitId, errorInfo, "APPOPEN");
                TriggerCallback(CPAdType.AD_TYPE_OPEN, CPAdEvent.LoadFailed);
                HandleLoadFailed(CPAdType.AD_TYPE_OPEN, adUnitId);
            };
            MaxSdkCallbacks.AppOpen.OnAdDisplayedEvent += (adUnitId, adInfo) =>
            {
                // DisplayedTrack(adUnitId, adInfo, _currentOpenPlacement);
                TriggerCallback(CPAdType.AD_TYPE_OPEN, CPAdEvent.Displayed);
            };
            MaxSdkCallbacks.AppOpen.OnAdClickedEvent += (adUnitId, adInfo) =>
            {
                ClickedTrack(adUnitId, adInfo, _currentOpenPlacement);
                TriggerCallback(CPAdType.AD_TYPE_OPEN, CPAdEvent.Clicked);
            };
            MaxSdkCallbacks.AppOpen.OnAdHiddenEvent += (adUnitId, adInfo) =>
            {
                TriggerCallback(CPAdType.AD_TYPE_OPEN, CPAdEvent.Hidden);
                var prop = GetAdTrackingParams("cup_steam_go", adInfo, _currentOpenPlacement);
                AdReporter.Instance.Report(prop);
                _currentOpenJcQ11 = null;
                LoadAppOpenAd("播放后预加载");
            };
            MaxSdkCallbacks.AppOpen.OnAdDisplayFailedEvent += (adUnitId, errorInfo, adInfo) =>
            {
                DisplayFailedTrack(adUnitId, errorInfo, adInfo);
                TriggerCallback(CPAdType.AD_TYPE_OPEN, CPAdEvent.DisplayFailed);
                isOpenAdRequest = false;
            };
            MaxSdkCallbacks.AppOpen.OnAdRevenuePaidEvent += (adUnitId, adInfo) =>
            {
                DisplayedTrack(adUnitId, adInfo, _currentOpenPlacement);
                TriggerCallback(CPAdType.AD_TYPE_OPEN, CPAdEvent.OnAdRevenue);
                MTGRevenueManager.Instance.OnAppOpenAdRevenuePaidEvent(adUnitId, adInfo);
            };
        }
        // 统一触发回调的方法
        private void TriggerCallback(CPAdType adType, CPAdEvent adEvent)
        {
            UnityMainThreadDispatcher.Instance().EnqueueOrExecute(() =>
            {
                // 检查是否有该广告类型的回调
                if (_activeCallbacks.TryGetValue(adType, out var callback))
                {
                    try
                    {
                        callback?.Invoke(adType, adEvent);
                    }
                    catch (Exception ex)
                    {
                        AndroidLog.E("max日志", $"广告回调执行异常 (类型:{adType}, 事件:{adEvent}): {ex}");
                    }

                    // 广告流程结束后移除回调
                    if (IsFinalEvent(adEvent))
                    {
                        _activeCallbacks.Remove(adType);
                        AndroidLog.D("max日志", $"已移除{adType}广告回调");
                    }
                }
                else
                {
                    AndroidLog.D("max日志", $"没有找到{adType}广告的事件回调\n (事件:{adEvent})");
                }
            });
        }
        // 判断是否是广告流程结束事件
        private bool IsFinalEvent(CPAdEvent adEvent)
        {
            return adEvent == CPAdEvent.Hidden ||
                   adEvent == CPAdEvent.Rewarded ||
                   adEvent == CPAdEvent.LoadTimeout ||
                   adEvent == CPAdEvent.DisplayFailed;
        }

        // 指定广告类型是否有注册回调
        private bool HasActiveCallback(CPAdType adType)
        {
            return _activeCallbacks.ContainsKey(adType);
        }

        #region 开屏广告
        /// <summary>
        /// 加载开屏广告
        /// </summary>
        public void LoadAppOpenAd(string scene = null)
        {
            _currentOpenScenario = scene;
            AndroidLog.D("max日志", "Loading OpenAd... id=" + LocaleUtils.GetPlatformOpenID());
            {
                if (!string.IsNullOrEmpty(LocaleUtils.GetPlatformOpenID()))
                {
                    _currentOpenJcQ11 = LocaleUtils.Generate16BitRandomString();
                    AndroidLog.D("max日志", $"开屏广告流程开始，生成jc_q11: {_currentOpenJcQ11}");
                    var prop = GetAdTrackingLoad_FailedParams("warmingCow", LocaleUtils.GetPlatformOpenID(), "APPOPEN", _currentOpenJcQ11);
                    var prop1 = GetAdTrackingLoad_FailedParams("faster_dream", LocaleUtils.GetPlatformOpenID(), "APPOPEN", _currentOpenJcQ11);
                    AdReporter.Instance.Report(prop);
                    AdReporter.Instance.Report(prop1);
                    ReportAdRequest(CPAdType.AD_TYPE_OPEN, LocaleUtils.GetPlatformOpenID());
                    MaxSdk.LoadAppOpenAd(LocaleUtils.GetPlatformOpenID());
                }
                else
                {
                    AndroidLog.E("max日志", "App Open Ad Unit ID is not set in configuration");
                }
            }
        }

        /// <summary>
        /// 显示开屏广告（带回调参数）
        /// </summary>
        public void ShowAppOpenAd(Action<CPAdType, CPAdEvent> callback, string placement = "")
        {
            _currentOpenPlacement = placement;
            UpdateRegisterCallback(CPAdType.AD_TYPE_OPEN, callback);
            if (!string.IsNullOrEmpty(LocaleUtils.GetPlatformOpenID()) && MaxSdk.IsAppOpenAdReady(LocaleUtils.GetPlatformOpenID()))
            {
                isOpenAdRequest = false;
                MaxSdk.ShowAppOpenAd(LocaleUtils.GetPlatformOpenID());
                StopOpenAdTimeout();
                return;
            }
            //广告还没加载完成，启动超时计时
            AndroidLog.D("max日志", "开屏广告未就绪，开始加载超时计时");
            _openAdTimeoutCoroutine = StartCoroutine(OpenAdLoadTimeoutTimer());
        }
        #endregion

        //清除已有计时器
        private void StopOpenAdTimeout()
        {
            if (_openAdTimeoutCoroutine != null)
            {
                StopCoroutine(_openAdTimeoutCoroutine);
                _openAdTimeoutCoroutine = null;
            }
        }
        // 开屏广告加载超时10s
        private IEnumerator OpenAdLoadTimeoutTimer()
        {
            StopOpenAdTimeout();
            yield return new WaitForSeconds(10f);
            if (isOpenAdRequest)
            {
                AndroidLog.E("max日志", "开屏10秒内未加载成功,不再展示,返回超时事件回调");
                TriggerCallback(CPAdType.AD_TYPE_OPEN, CPAdEvent.LoadTimeout);
                isOpenAdRequest = false;
            }
            _openAdTimeoutCoroutine = null;
        }
        #region 插页广告
        /// <summary>
        /// 加载插页广告
        /// </summary>
        public void LoadInterstitialAd(string scene = null)
        {

            _currentInterstitialScenario = scene;
            if (!string.IsNullOrEmpty(LocaleUtils.GetPlatformInterID()))
            {
                _currentInterJcQ11 = LocaleUtils.Generate16BitRandomString();
                AndroidLog.D("max日志", $"插屏广告流程开始，生成jc_q11: {_currentInterJcQ11}");
                var prop = GetAdTrackingLoad_FailedParams("warmingCow", LocaleUtils.GetPlatformInterID(), "INTER", _currentInterJcQ11); //广告请求通用上报
                var prop1 = GetAdTrackingLoad_FailedParams("faster_dream", LocaleUtils.GetPlatformInterID(), "INTER", _currentInterJcQ11);  //调用max广告加载接口上报
                AdReporter.Instance.Report(prop);
                AdReporter.Instance.Report(prop1);
                ReportAdRequest(CPAdType.AD_TYPE_INTERSTITIAL, LocaleUtils.GetPlatformInterID());
                MaxSdk.LoadInterstitial(LocaleUtils.GetPlatformInterID());
            }
            else
            {
                AndroidLog.E("max日志", "Interstitial Ad Unit ID is not set in configuration");
            }
        }
        /// <summary>
        /// 显示插页广告（带回调参数）
        /// </summary>
        public void ShowInterstitialAd(Action<CPAdType, CPAdEvent> callback, string placement = "")
        {
            // _isWaitingToShowAd[CPAdType.AD_TYPE_INTERSTITIAL] = false;
            _currentInterstitialPlacement = placement;
            UpdateRegisterCallback(CPAdType.AD_TYPE_INTERSTITIAL, callback);
            if (!string.IsNullOrEmpty(LocaleUtils.GetPlatformInterID()) && MaxSdk.IsInterstitialReady(LocaleUtils.GetPlatformInterID()))
            {
                _isWaitingToShowAd[CPAdType.AD_TYPE_INTERSTITIAL] = false;
                MaxSdk.ShowInterstitial(LocaleUtils.GetPlatformInterID());
            }
            else
            {
                AndroidLog.D("max日志", "[关键] 插屏未就绪，设置等待标记为True");
                _isWaitingToShowAd[CPAdType.AD_TYPE_INTERSTITIAL] = true;  //标记等待中
                retryFlag[CPAdType.AD_TYPE_INTERSTITIAL] = true;
                AndroidLog.D("max日志", "插屏还没准备好,开启重试后自动展示标记");
                TriggerCallback(CPAdType.AD_TYPE_INTERSTITIAL, CPAdEvent.LoadFailed);
            }
        }
        #endregion

        #region 激励视频广告
        /// <summary>
        /// 加载激励视频广告
        /// </summary>
        public void LoadRewardedAd(string scene = null)
        {
            _currentRewardScenario = scene;
            if (!string.IsNullOrEmpty(LocaleUtils.GetPlatformRewardID()))
            {
                _currentRewardJcQ11 = LocaleUtils.Generate16BitRandomString();
                AndroidLog.D("max日志", $"激励广告流程开始，生成jc_q11: {_currentRewardJcQ11}");
                //通用广告请求
                var prop = GetAdTrackingLoad_FailedParams("warmingCow", LocaleUtils.GetPlatformRewardID(), "REWARDED", _currentRewardJcQ11);
                //cp主要调用上报
                var prop1 = GetAdTrackingLoad_FailedParams("faster_dream", LocaleUtils.GetPlatformRewardID(), "REWARDED", _currentRewardJcQ11);
                AdReporter.Instance.Report(prop);
                AdReporter.Instance.Report(prop1);
                ReportAdRequest(CPAdType.AD_TYPE_REWARD, LocaleUtils.GetPlatformRewardID());
                MaxSdk.LoadRewardedAd(LocaleUtils.GetPlatformRewardID());
            }
            else
            {
                AndroidLog.E("max日志", "Rewarded Ad Unit ID is not set in configuration");
            }
        }

        /// <summary>
        /// 显示激励视频广告（带回调参数）
        /// </summary>
        public void ShowRewardedAd(Action<CPAdType, CPAdEvent> callback, string placement = "")
        {
            _isWaitingToShowAd[CPAdType.AD_TYPE_REWARD] = false;
            UpdateRegisterCallback(CPAdType.AD_TYPE_REWARD, callback);
            _currentRewardPlacement = placement;
            if (!string.IsNullOrEmpty(LocaleUtils.GetPlatformRewardID()) && MaxSdk.IsRewardedAdReady(LocaleUtils.GetPlatformRewardID()))
            {
                MaxSdk.ShowRewardedAd(LocaleUtils.GetPlatformRewardID());
            }
            else
            {
                _isWaitingToShowAd[CPAdType.AD_TYPE_REWARD] = true;
                AndroidLog.D("max日志", "激励还没准备好,开启重试后自动展示标记");
                retryFlag[CPAdType.AD_TYPE_REWARD] = true;
                TriggerCallback(CPAdType.AD_TYPE_REWARD, CPAdEvent.LoadFailed);
            }
        }
        #endregion
        // 修改加载失败回调
        private void HandleLoadFailed(CPAdType adType, string adUnitId)
        {
            var retryData = _retryData[adType];
            retryData.retryCount++;
            if (retryData.retryCount == 2)
            {
                AndroidLog.D("max日志", $"第一次重试失败（{adType},触发加载超时打点（超时时间：5秒）");
                string adFormat = LocaleUtils.GetCpMaxAdValue(adType);
                float firstRetryTimeout = 5f;
                AdLoadTimeoutTrack(adFormat, adUnitId, firstRetryTimeout);
            }
            if (retryData.retryCount <= 3)
            {
                float delay = GetRetryDelay(retryData.retryCount);
                AndroidLog.E("max日志", $"{adType}广告加载失败，{delay}秒后重试 (尝试 #{retryData.retryCount})");
                // StartCoroutine(RetryLoadAd(adType, delay));
                if (retryData.retryCoroutine != null)
                {
                    StopCoroutine(retryData.retryCoroutine);
                }
                retryData.retryCoroutine = StartCoroutine(RetryLoadAd(adType, delay));
            }
            else
            {
                AndroidLog.E("max日志", $"广告加载失败超过最大重试次数 ({adType})\n 并且重置等待展示标记");
                if (_isWaitingToShowAd.ContainsKey(adType))
                {
                    _isWaitingToShowAd[adType] = false;
                }
                if (retryData.retryCoroutine != null)
                {
                    StopCoroutine(retryData.retryCoroutine);
                    retryData.retryCoroutine = null;
                }
                retryData.retryCount = 0; // 重置计数
            }
        }
        private void CancelRetry(CPAdType adType)
        {
            var retryData = _retryData[adType];
            if (retryData.retryCoroutine != null)
            {
                StopCoroutine(retryData.retryCoroutine);
                retryData.retryCoroutine = null;
            }
            retryData.retryCount = 0;
        }

        private float GetRetryDelay(int retryCount)
        {
            switch (retryCount)
            {
                case 1: return 5f;
                case 2: return 10f;
                case 3: return 30f;
                default: return 0f;
            }
        }
        private IEnumerator RetryLoadAd(CPAdType adType, float delay)
        {
            yield return new WaitForSeconds(delay);

            switch (adType)
            {
                case CPAdType.AD_TYPE_OPEN:
                    LoadAppOpenAd("失败后预加载");
                    break;
                case CPAdType.AD_TYPE_INTERSTITIAL:
                    LoadInterstitialAd("失败后预加载");
                    break;
                case CPAdType.AD_TYPE_REWARD:
                    LoadRewardedAd("失败后预加载");
                    break;
            }
        }
        #region 检查广告是否准备好
        /// <summary>
        /// 检查广告是否准备就绪，未加载则自动预加载 -- 增加重试 如果失败重新重试！
        /// </summary>
        /// <param name="adType">广告类型</param>
        public bool IsAdReady(CPAdType adType)
        {
            // 检查广告初始化状态
            if (!IsInitialized)
            {
                AndroidLog.E("max日志", "广告SDK未初始化完成，无法检查广告状态");
                return false;
            }

            bool isReady = false;
            switch (adType)
            {
                case CPAdType.AD_TYPE_OPEN:
                    isReady = !string.IsNullOrEmpty(LocaleUtils.GetPlatformOpenID()) && MaxSdk.IsAppOpenAdReady(LocaleUtils.GetPlatformOpenID());
                    if (!isReady)
                    {
                        CancelRetry(adType);
                        LoadAppOpenAd("失败后预加载");
                        AndroidLog.D("max日志", "isAdRead失败,重新触发重试");
                    }
                    break;

                case CPAdType.AD_TYPE_INTERSTITIAL:
                    isReady = !string.IsNullOrEmpty(LocaleUtils.GetPlatformInterID()) && MaxSdk.IsInterstitialReady(LocaleUtils.GetPlatformInterID());
                    if (!isReady)
                    {
                        CancelRetry(adType);
                        LoadInterstitialAd("失败后预加载");
                        AndroidLog.D("max日志", "isAdRead失败,重新触发重试");
                    }
                    break;

                case CPAdType.AD_TYPE_REWARD:
                    isReady = !string.IsNullOrEmpty(LocaleUtils.GetPlatformRewardID()) && MaxSdk.IsRewardedAdReady(LocaleUtils.GetPlatformRewardID());
                    if (!isReady)
                    {
                        CancelRetry(adType);
                        LoadRewardedAd("失败后预加载");
                        AndroidLog.D("max日志", "isAdRead失败,重新触发重试");
                    }
                    break;

                default:
                    AndroidLog.E("max日志", $"不支持的广告类型：{adType}");
                    isReady = false;
                    break;
            }
            return isReady;
        }
        #endregion

        #region 取消广告展示
        /// <summary>
        /// 取消当前广告的展示请求--取消后本次重试成功也不展示（开屏不适用）
        /// </summary>
        /// <param name="adType">广告类型（仅支持插屏/激励）</param>

        public void CancelAdShow(CPAdType adType)
        {
            AndroidLog.D("max日志", $"CancelAdShow");
            // 开屏不做处理
            if (adType == CPAdType.AD_TYPE_OPEN)
            {
                AndroidLog.E("max日志", $"不支持取消{adType}类型广告的展示");
                return;
            }
            cancelShowTrack(LocaleUtils.GetCpMaxAdValue(adType), LocaleUtils.GetAdIDFromFormat(adType), null, false);
            if (_isWaitingToShowAd.ContainsKey(adType))
            {
                AndroidLog.D("max日志", $"取消{adType}广告当前展示请求,清除等待标记");
                _isWaitingToShowAd[adType] = false;
            }
            else
            {
                AndroidLog.D("max日志", $"{adType}广告当前没有等待请求");
            }
            //移除当前广告回调
            if (_activeCallbacks.ContainsKey(adType))
            {
                AndroidLog.D("max日志", $"移除{adType}广告回调");
                _activeCallbacks.Remove(adType);
            }
        }
        #endregion
        /// <summary>
        /// 显示中介调试器
        /// </summary>
        public void ShowMediationDebugger()
        {
            MaxSdk.ShowMediationDebugger();
        }
        #region 加载成功打点
        private void loadedTrack(string adUnitId, AdInfo adInfo, string placement = "")
        {
            AndroidLog.D("max日志", "广告加载成功adUnitId=" + adUnitId + ",\n adInfo=" + adInfo);

            var properties = new Dictionary<string, object>
            {
                { "xc_loaded_result", "true" }, //加载成功
                { "xc_loaded_number", 1 }, //填充广告个数
                { "xc_InfoMktnet", adInfo.NetworkName }, //广告平台
                { "xc_PlacementName", adInfo.NetworkPlacement }, //广告位名称
                { "xc_CreativeType", adInfo.AdFormat }, //广告类型
                { "xc_PlacementId", adUnitId }, //广告ID
                { "xc_Market_ntwork_id", adInfo.CreativeIdentifier }, //广告源ID
                { "xc_ac_ecpm", adInfo.Revenue * 1000 }, //eCPM
            };
            AndroidLog.D("max日志", "jayloadTrack广告类型" + adInfo.AdFormat);
            switch (adInfo.AdFormat)  //预加载场景
            {
                case "INTER":
                    properties.Add("xc_PreviewView", _currentInterstitialScenario);
                    properties.Add("xc_onlyUn_id", _currentInterJcQ11);
                    break;
                case "REWARDED":
                    properties.Add("xc_PreviewView", _currentRewardScenario);
                    properties.Add("xc_onlyUn_id", _currentRewardJcQ11);
                    break;
                case "APPOPEN":
                    properties.Add("xc_PreviewView", _currentOpenScenario);
                    properties.Add("xc_onlyUn_id", _currentOpenJcQ11);
                    break;
                default:
                    AndroidLog.E("max日志", $"未知广告类型: {adInfo.AdFormat}");
                    break;
            }
            SDKManager.Instance.TrackEvent("xxPromoFill", properties);
            //同玩后台打点: （注意同玩后台广告打点 同玩后台初始化完成之后才可以打点）
            var prop = GetAdTrackingParams("time_spaceX", adInfo, placement);
            AdReporter.Instance.Report(prop);
        }
        #endregion
        #region 加载失败打点
        private void LoadFailedTrack(string adUnitId, ErrorInfo errorInfo, string adtype, string placement = "")
        {
            AndroidLog.D("max日志", "加载失败adUnitId=" + adUnitId + ", \n__errorInfo=" + errorInfo);
            var properties = new Dictionary<string, object>
            {
                { "xc_loaded_result", "false" }, //加载失败
                { "xc_InfoMktnet", $"{errorInfo.Code}#{errorInfo.Message}" },  //广告加载失败原因（adn） 
                {"xc_Info_pallet",$"{errorInfo.MediatedNetworkErrorCode}#{errorInfo.MediatedNetworkErrorMessage}" },//广告填充失败原因（聚合）
                { "xc_onlyUn_id", Getb11Report(adtype) }, //广告唯一标识
            };
            SDKManager.Instance.TrackEvent("xxPromoFill", properties);
            var prop = GetAdTrackingLoad_FailedParams("old_lettetBox", adUnitId, adtype, Getb11Report(adtype), placement);
            AdReporter.Instance.Report(prop);
        }
        #endregion

        #region 加载超时神策打点（事件：xxadOverTime）
        private void AdLoadTimeoutTrack(string adType, string adUnitId, float timeoutSeconds)
        {
            AndroidLog.D("max日志", $"广告加载超时打点：类型={adType}，单元ID={adUnitId}，超时时间={timeoutSeconds}秒");
            string scenario = GetScenario(adType);
            var properties = new Dictionary<string, object>
        {
            { "xc_CreativeType", adType }, // 广告类型
            { "xc_PlacementId", adUnitId ?? "" }, // 广告单元ID
            { "xc_onlyUn_id", Getb11Report(adType) }, // 广告唯一标识（b11）
            { "xc_PreviewView", scenario},
        };
            SDKManager.Instance.TrackEvent("xxPromOTime", properties);
        }
        #endregion

        #region 取消展示神策打点
        private void cancelShowTrack(string adtype, string adUnitId = "", AdInfo adInfo = null, bool isReady = false)
        {
            string status = isReady ? "1" : "0";
            string networkName = adInfo?.NetworkName ?? "";
            string adFormat = adInfo?.AdFormat ?? "";
            string networkPlacement = adInfo?.NetworkPlacement ?? "";
            string creativeId = adInfo?.CreativeIdentifier ?? "";
            double revenue = adInfo?.Revenue ?? 0;
            var properties = new Dictionary<string, object>
            {
                 { "xc_Market_ntwork", networkName ?? "" }, //广告平台
                 { "xc_CreativeType", adFormat ?? "" }, //广告类型
                 {"xc_PlacementName",networkPlacement ?? "" },//广告位名称
                 { "xc_PlacementId", adUnitId ?? "" }, //广告ID
                 { "xc_Market_ntwork_id", creativeId ?? "" }, //广告源ID
                 { "xc_ac_ecpm", revenue * 1000 }, //eCPM
                 { "xc_onlyUn_id", Getb11Report(adtype) }, //广告唯一标识
                 { "xx_ttStaus",status} //状态准备好传1,没准备好传0
            };
            SDKManager.Instance.TrackEvent("xxPromRefuse", properties);
            var properties1 = new Dictionary<string, string>();
            properties1.Add("jcThing", "cancel_dntj");
            AdReporter.Instance.Report(properties1);
        }
        #endregion

        #region 展示完成打点 -- 神策-tw
        private void DisplayedTrack(string adUnitId, AdInfo adInfo, string placement = "")
        {
            CPAdType adType = LocaleUtils.GetAdTypeFromFormat(adInfo.AdFormat);
            AttributionManager.Instance.TrackAdImpression(adType, adInfo.Revenue);
            AndroidLog.D("max日志", "广告展示成功adUnitId=" + adUnitId + ",\n adInfo=" + adInfo);
            var properties = new Dictionary<string, object>
            {
                { "xc_Market_ntwork", adInfo.NetworkName }, //广告平台
                { "xc_CreativeType", adInfo.AdFormat }, //广告类型
                {"xc_PlacementName",adInfo.NetworkPlacement },//广告位名称
                { "xc_PlacementId", adUnitId }, //广告ID
                { "xc_Market_ntwork_id", adInfo.CreativeIdentifier }, //广告源ID
                { "xc_ac_ecpm", adInfo.Revenue * 1000 }, //eCPM
                { "xcNowCampaignOrder", GetAndIncrementTodayAdOrder() }, //当天展示次数
                { "xcAlldayCampaignOrder", GetAndIncrementTotalAdOrder() }, //终身展示次数
                { "xc_onlyUn_id", Getb11Report(adInfo.AdFormat) }, //广告唯一标识
            };
            SDKManager.Instance.TrackEvent("xxViewImpression", properties);
            var prop = GetAdTrackingParams("jayzng", adInfo, placement);
            AdReporter.Instance.Report(prop);
        }
        #endregion
        #region 神策加载失败打点
        private void DisplayFailedTrack(string adUnitId, ErrorInfo errorInfo, AdInfo adInfo)
        {
            AndroidLog.E("max日志", $"广告展示失败: adUnitId:{adUnitId}\n{errorInfo}\nadinfo:{adInfo}");
            var properties = new Dictionary<string, object>
            {
                { "xcViewFail", "fail" }, //展示失败
                { "xcViewFail_net", $"{errorInfo.Code}#{errorInfo.Message}" }, //失败原因adn
                { "xcViewFail_pallet", $"{errorInfo.MediatedNetworkErrorCode}#{errorInfo.MediatedNetworkErrorMessage}" }, //失败原因（聚合）
                 { "xc_onlyUn_id", Getb11Report(adInfo.AdFormat) }, //广告唯一标识
            };
            SDKManager.Instance.TrackEvent("xxViewImpression", properties);
        }
        #endregion

        //广告点击神策-tw打点
        private void ClickedTrack(string adUnitId, AdInfo adInfo, string placement = "")
        {
            AndroidLog.D("max日志", "广告点击成功adUnitId=" + adUnitId + ", adInfo=" + adInfo);
            var properties = new Dictionary<string, object>
                {
                    { "xc_Market_ntwork", adInfo.NetworkName }, //广告平台
                    { "xc_CreativeType", adInfo.AdFormat }, //广告类型
                    {"xc_PlacementName",adInfo.NetworkPlacement },//广告位名称
                    { "xc_PlacementId", adUnitId }, //广告ID
                    { "xc_Market_ntwork_id", adInfo.CreativeIdentifier }, //广告源ID
                    { "xc_ac_ecpm", adInfo.Revenue * 1000 }, //eCPM
                    { "xc_onlyUn_id",Getb11Report(adInfo.AdFormat)} //广告唯一标识
                };
            SDKManager.Instance.TrackEvent("xxView_kik", properties);
            var prop = GetAdTrackingParams("clam_mindy", adInfo, placement);
            AdReporter.Instance.Report(prop);
        }
        #region 请求神策上报
        private void ReportAdRequest(CPAdType adType, string adUnitId)
        {
            var properties = new Dictionary<string, object>();

            // 通用字段：预加载场景、广告位ID、填充结果
            string scenario = "";
            string ad_type = "";
            string onlyUnId = "";
            switch (adType)
            {
                case CPAdType.AD_TYPE_OPEN:
                    scenario = _currentOpenScenario;
                    ad_type = "APPOPEN";
                    onlyUnId = _currentOpenJcQ11;
                    break;
                case CPAdType.AD_TYPE_INTERSTITIAL:
                    scenario = _currentInterstitialScenario;
                    ad_type = "INTER";
                    onlyUnId = _currentInterJcQ11;
                    break;
                case CPAdType.AD_TYPE_REWARD:
                    scenario = _currentRewardScenario;
                    ad_type = "REWARDED";
                    onlyUnId = _currentRewardJcQ11;
                    break;
            }
            properties.Add("xc_PreviewView", scenario);//加载场景
            properties.Add("xc_PlacementId", adUnitId); // 广告ID
            properties.Add("xc_CreativeType", ad_type); // 广告类型
            properties.Add("xc_onlyUn_id", onlyUnId); // 用于标识唯一广告
            // 上报神策事件
            SDKManager.Instance.TrackEvent("xxPromoRequest", properties);
        }
        #endregion

        private string Getb11Report(string adFormat)
        {
            switch (adFormat)
            {
                case "APPOPEN":
                    return _currentOpenJcQ11;
                case "INTER":
                    return _currentInterJcQ11;
                case "REWARDED":
                    return _currentRewardJcQ11;
                default:
                    return _currentRewardJcQ11;
            }
        }
        private string GetScenario(string adFormat)
        {
            switch (adFormat)
            {
                case "APPOPEN":
                    return _currentOpenScenario;
                case "INTER":
                    return _currentInterstitialScenario;
                case "REWARDED":
                    return _currentRewardScenario;
                default:
                    return "";
            }
        }
        /// <summary>
        /// 获取并递增终身广告展示次数（应用安装后累计）
        /// </summary>
        private int GetAndIncrementTotalAdOrder()
        {
            const string totalKey = "TotalAdOrder";
            int total = PlayerPrefs.GetInt(totalKey, 0); // 用int存储足够（最大20亿+，远超正常需求）
            total++;
            PlayerPrefs.SetInt(totalKey, (int)total);
            PlayerPrefs.Save();
            return total;
        }
        /// <summary>
        /// 获取并递增当天广告展示次数（每天重置）
        /// </summary>
        private long GetAndIncrementTodayAdOrder()
        {
            const string todayCountKey = "TodayAdOrder";
            const string lastDateKey = "LastAdDate";

            // 获取当前日期
            string currentDate = DateTime.Today.ToString("yyyy-MM-dd");
            // 获取最后一次统计的日期
            string lastDate = PlayerPrefs.GetString(lastDateKey, "");
            // 获取当前保存的当天次数
            int todayCount = PlayerPrefs.GetInt(todayCountKey, 0);

            // 如果跨天（最后日期≠当前日期），重置当天次数为1
            if (lastDate != currentDate)
            {
                todayCount = 1;
                PlayerPrefs.SetString(lastDateKey, currentDate); // 更新最后日期
            }
            // 同一天，次数+1
            else
            {
                todayCount++;
            }
            // 保存当天次数
            PlayerPrefs.SetInt(todayCountKey, todayCount);
            PlayerPrefs.Save();
            return todayCount;
        }
        public string GetTWAdTypeValue(string adFormat)
        {
            return adFormat switch
            {
                "APPOPEN" => "10",    // 开屏广告
                "INTER" => "13",      // 插屏广告
                "REWARDED" => "14",   // 激励视频广告
                _ => "0"             // 未知类型
                // _ => throw new ArgumentException("未知广告类型")          
            };
        }
        //tw后台打点参数
        public Dictionary<string, string> GetAdTrackingParams(string eventId, AdInfo adInfo, string placement = "")
        {
            string jcQ11 = string.Empty;
            switch (adInfo.AdFormat)
            {
                case "APPOPEN":
                    jcQ11 = _currentOpenJcQ11;
                    break;
                case "INTER":
                    jcQ11 = _currentInterJcQ11;
                    break;
                case "REWARDED":
                    jcQ11 = _currentRewardJcQ11;
                    break;
                default:
                    AndroidLog.E("max日志", $"未知广告类型{adInfo.AdFormat}，无法获取jc_q11");
                    jcQ11 = LocaleUtils.Generate16BitRandomString(); // 异常情况兜底
                    break;
            }
            return new Dictionary<string, string>
            {
                { "jcThing", eventId },
                { "jc_q1", (adInfo.NetworkName ?? "").ToUpper() }, // 广告源（如pangle/unity）
                { "jc_q2", GetTWAdTypeValue(adInfo.AdFormat) }, // 广告类型对应数值
                //上报b4广告展示placement
                { "jc_q4",placement},
                { "jc_q6", AGGREGATION_PLATFORM_MAX }, // 聚合平
                { "jc_q7", adInfo.AdUnitIdentifier ?? "" }, // 广告位ID
                {"jc_q8",adInfo.NetworkPlacement ?? ""}, //b8其他广告位id,没有先预留传空
                { "jc_q11",jcQ11},
                { "jc_q12",adInfo.AdUnitIdentifier ?? ""},
                { "jc_q18", (adInfo.Revenue * 1000).ToString() ?? ""} // eCPM（转换为分）
            };
        }
        /// <summary>
        /// 获取广告请求或者广告失败tw后台打点参数
        /// </summary>
        public Dictionary<string, string> GetAdTrackingLoad_FailedParams(string eventId, string adUnitId, string adtype, string b11 = "", string placement = "")
        {
            return new Dictionary<string, string>
            {
                { "jcThing", eventId },
                { "jc_q2",GetTWAdTypeValue(adtype)},
                { "jc_q4",placement},
                { "jc_q6", AGGREGATION_PLATFORM_MAX }, // 聚合平台（Max固定为5）
                { "jc_q7", adUnitId ?? "" }, // 广告位ID
                {"jc_q8",""}, //b8其他广告位id,没有先预留传空
                { "jc_q11",b11},
                { "jc_q12",adUnitId ?? ""} //广告场景 上传广告位id
            };
        }
    }
}
