using System;
using System.Collections.Generic;
using System.Text;
using AppsFlyerSDK;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Diagnostics;

namespace SDKManager
{
    /// <summary>
    /// 
    /// 归因管理器
    /// 处理AppsFlyer相关功能和归因回调
    /// </summary>
    public class AttributionManager : MonoBehaviour, IAppsFlyerConversionData
    {
        public string AdMedia { get; set; }          // 广告大渠道
        public string AdChannel { get; set; }        // 广告渠道（广告计划）
        public string MediaUnionSite { get; set; }   // 广告版位unionsite
        public string FirstChannel { get; set; }     // 初始渠道号
        public bool IsMatched { get; set; }        // 是否归因成功
        public string AfStatus { get; set; }         // AF归因结果
        public string AdPlanId { get; set; }         // 计划id
        public string CreativeId { get; set; }       // 创意id
        public string KeywordId { get; set; }        // 关键词id
        public string Country { get; set; } // 国家
        public string AfSiteId { get; set; } // AF子渠道ID
        public string mAfUID { get; set; } //AF UserID
        public string campaign { get; set; }  //Af推广活动标识
        public static AttributionManager Instance { get; private set; }

        private Dictionary<string, string> _afInfo; //神策映射计划id和创意id
        private long _firstLaunchTimestamp; //首次启动时间戳
        private bool _isAttributionCompleted = false;
        private const long _daySeconds = 24 * 60 * 60 * 1000;
        internal event Action<bool> OnAttributionCompleted;

        private SDKConfig _config;
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                InitFirstLaunchTime();
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        /// <summary>
        /// 初始化首次启动时间（通过字符串形式存储long类型，兼容PlayerPrefs）
        /// </summary>
        private void InitFirstLaunchTime()
        {
            const string firstLaunchKey = "FirstLaunchTimestamp";

            // 检查是否已有首次启动时间记录
            if (!PlayerPrefs.HasKey(firstLaunchKey))
            {
                // 首次启动：记录当前UTC时间戳（毫秒），转换为字符串存储
                _firstLaunchTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                PlayerPrefs.SetString(firstLaunchKey, _firstLaunchTimestamp.ToString());
                PlayerPrefs.Save();
            }
            else
            {
                string storedValue = PlayerPrefs.GetString(firstLaunchKey);
                if (long.TryParse(storedValue, out long parsedValue))
                {
                    _firstLaunchTimestamp = parsedValue;
                }
                else
                {
                    AndroidLog.E("AF归因日志","首次启动时间戳解析失败，重新记录");
                    _firstLaunchTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    PlayerPrefs.SetString(firstLaunchKey, _firstLaunchTimestamp.ToString());
                    PlayerPrefs.Save();
                }
            }
        }
        /**检查是否有效上报时期**/
        private bool isWithin24Hours()
        {
            long currentTimeStamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            long elapsedSeconds = currentTimeStamp - _firstLaunchTimestamp;
            return elapsedSeconds <= _daySeconds;
        }
        /// <summary>
        /// 初始化归因管理器
        /// </summary>
        public void Initialize(SDKConfig config)
        {
            _config = config;
            InitializeAppsFlyer();
        }

        /// <summary>
        /// 初始化AppsFlyer SDK
        /// </summary>
        private void InitializeAppsFlyer()
        {
            if (!string.IsNullOrEmpty(_config.appsFlyerDevKey) && !string.IsNullOrEmpty(_config.appsFlyerAppId))
            {
                AppsFlyer.initSDK(_config.appsFlyerDevKey, _config.appsFlyerAppId, this);
                AppsFlyer.startSDK();
                // IsMatched = true;
                mAfUID = AppsFlyer.getAppsFlyerId();
                AndroidLog.D("AF归因日志",$"AppsFlyer SDK初始化成功\nAppsFlyer:mAfUID:{mAfUID}");
            }
            else
            {
                AndroidLog.E("AF归因日志","AppsFlyerDevKey or App ID is not set in configuration");
            }
        }

        #region 广告次数曝光上报AF
        public void TrackAdImpression(CPAdType adType, double revenue = 0)
        {
            var properties = new Dictionary<string, string> //每个都传空就好了
            {
                { "null", "null" },
            };
            //每次广告展示都上报
            SendEventToAf("ad_impression", properties);
            //插屏和激励特殊处理上报
            if (adType == CPAdType.AD_TYPE_INTERSTITIAL || adType == CPAdType.AD_TYPE_REWARD)
            {
                int totalCount = GetAdTotalCount();
                //广告曝光上报AF处理
                HandleSpecificImpressionEvents(totalCount);
            }
            // 上报AF收益事件
            var revenueProps = new Dictionary<string, string>
                {
                    { "af_revenue", revenue.ToString() },
                    { "af_currency", "USD" }
                };
            SendEventToAf("af_ad_revenue_custom", revenueProps);

        }
        #endregion
        #region 统计和增加插屏和激励总次数
        private int
        GetAdTotalCount()
        {
            const string totalCountKey = "Total_Inter_Reward";
            int totalCount = PlayerPrefs.GetInt(totalCountKey, 0);
            totalCount++;
            PlayerPrefs.SetInt(totalCountKey, totalCount);
            PlayerPrefs.Save();
            return totalCount;
        }
        #endregion
        /// <summary>
        /// 获取并更新当前广告类型的曝光次数（需求更新）已弃用
        /// </summary>
        private int GetAndIncrementImpressionCount(CPAdType adType)
        {
            string countKey = adType switch
            {
                CPAdType.AD_TYPE_OPEN => "ImpressionCount_Open",
                CPAdType.AD_TYPE_INTERSTITIAL => "ImpressionCount_Interstitial",
                CPAdType.AD_TYPE_REWARD => "ImpressionCount_Reward",
                _ => throw new ArgumentOutOfRangeException(nameof(adType), adType, null) //_ =>类似 switch中的default
            };

            int count = PlayerPrefs.GetInt(countKey, 0);
            count++;
            PlayerPrefs.SetInt(countKey, count);
            PlayerPrefs.Save();
            return count;
        }
        /// <summary>
        /// 上报归因匹配（userRematch）到后台（需等待userInit完成）
        /// </summary>
        public void ReportUserRematch()
        {
            if (!_isAttributionCompleted) return;
            Debug.Log("同玩后台归因上报:mAfUID_" + mAfUID + "___AfSiteId:" + AfSiteId + "___campaign:" + campaign + "__country:" + Country);
            var props = new Dictionary<string, string>
            {
                {"afId", mAfUID ?? string.Empty},
                {"af_siteid", AfSiteId ?? string.Empty},
                {"campaign", campaign ?? string.Empty},
                {"country", LocaleUtils.GetSystemLanguageCode() ?? string.Empty}
            };
            AdReporter.Instance.Report(props, "sdtn/", "gybutn");
        }
        #region 
        /// <summary>
        /// 处理特定次数的曝光事件上报 
        /// </summary>
        private void HandleSpecificImpressionEvents(int totalCount)
        {
            var targetCounts = new List<int> { 1, 3, 5, 7, 10 };
            if (targetCounts.Contains(totalCount))
            {
                Dictionary<string, string> properties = new Dictionary<string, string>();
                properties.Add("null", "null");
                string eventName = $"impression_{totalCount}";
                SendEventToAf(eventName, properties);
            }
        }
        #endregion 
        /// <summary>
        /// 发送事件到AppsFlyer
        /// </summary>
        public void SendEventToAf(String eventName, Dictionary<string, string> properties)
        {
            if (!isWithin24Hours())
            {
                AndroidLog.D("AF归因日志",$"超过24小时，停止上报事件: {eventName}");
                return;
            }
            try
            {
                AppsFlyer.sendEvent(eventName, properties);
                AndroidLog.D("AF归因日志",$"AppsFlyer上报: {eventName}, {properties}");
            }
            catch (Exception e)
            {
                AndroidLog.E("AF归因日志",$"Failed to send AppsFlyer event: {e.Message}");
            }
        }

        #region IAppsFlyerConversionData 接口实现
        public void onConversionDataSuccess(string conversionData)
        {
            _isAttributionCompleted = true;
            AndroidLog.D("AF归因日志","af回调返__" + conversionData);
            try
            {
                Dictionary<string, object> conversionDataDictionary = AppsFlyer.CallbackStringToDictionary(conversionData);
                AdPlanId = GetInfo(conversionDataDictionary, "af_adset_id"); // 广告计划ID
                CreativeId = GetInfo(conversionDataDictionary, "af_ad_id");  // 广告创意ID
                Country = LocaleUtils.GetSystemLanguageCode();
                AfSiteId = GetInfo(conversionDataDictionary, "af_siteid");
                AfStatus = GetInfo(conversionDataDictionary, "af_status"); //归因结果
                // 检查是否是自然量用户
                bool isOrganic = true;
                if (conversionDataDictionary.TryGetValue("af_status", out object status))
                {
                    isOrganic = status.ToString().Equals("Organic", StringComparison.OrdinalIgnoreCase);
                }
                if (conversionDataDictionary.ContainsKey("campaign"))
                {
                    campaign = conversionDataDictionary["campaign"].ToString();
                }
                // 触发归因完成回调
                OnAttributionCompleted?.Invoke(isOrganic);
                AndroidLog.D("AF归因日志",$"归因完成\n是否为自然量用户: {isOrganic}");
                AnalyticsManager.Instance.UpdateAttributionProperties();
            }
            catch (Exception e)
            {
                AndroidLog.E("AF归因日志",$"Error conversionData: {e.Message}");
                OnAttributionCompleted?.Invoke(true); // 默认视为自然量
            }
        }

        public void onConversionDataFail(string error)
        {
            Debug.LogError("进入onConversionDataFail，归因失败：" + error);
            AppsFlyer.AFLog("onConversionDataFail", error);
            Debug.LogError($"归因失败: {error}");
            OnAttributionCompleted?.Invoke(true); // 失败时默认视为自然量
        }
        /// <summary>
        /// 安全获取AF字段值
        /// </summary>
        private string GetInfo(Dictionary<string, object> conversionData, string infoKey)
        {
            // 检查字典是否包含指定键，且值为字符串类型
            if (conversionData.TryGetValue(infoKey, out var value) && value is string stringValue)
            {
                return stringValue;
            }
            return "";
        }

        public void onAppOpenAttribution(string attributionData)
        {
            Debug.Log("af_onAppOpenAttribution回调" + attributionData);
            AppsFlyer.AFLog("onAppOpenAttribution: This method was replaced by UDL. This is a fake call.", attributionData);
        }

        public void onAppOpenAttributionFailure(string error)
        {
            Debug.LogError("onAppOpenAttributionFailure" + error);
            AppsFlyer.AFLog("onAppOpenAttributionFailure: This method was replaced by UDL. This is a fake call.", error);
        }
        #endregion
    }
}
