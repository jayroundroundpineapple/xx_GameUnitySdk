using System;
using System.Collections.Generic;
using System.Globalization;
using SensorsAnalytics;
using UnityEngine;
namespace SDKManager
{
    /// <summary>
    /// 埋点管理器
    /// 处理神策SDK相关功能
    /// </summary>
    public class AnalyticsManager : MonoBehaviour
    {
        private const string AGGREGATION_PLATFORM_MAX = "5";
        public static AnalyticsManager Instance { get; private set; }
        private string _firstVisitTimeUtc0;// 新用户首次访问时间，上报时间戳，手动换算成0时区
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
        /// 初始化埋点管理器
        /// </summary>
        public void Initialize()
        {
            string IdentifyId = SDKManager.Instance.sdkConfig.appKey + "#" + SystemInfo.deviceUniqueIdentifier;
            AndroidLog.D("神策日志", "神策自定义IdentifyId:" + IdentifyId);
            SensorsDataAPI.Identify(IdentifyId);
            var superProperties = new Dictionary<string, object>
        {
            {"xc_jcapaId", SDKManager.Instance?.sdkConfig.appKey}, 
        };
            AndroidLog.D("神策日志", $"公共属性:{superProperties}");
            AndroidLog.D("神策日志", $"111APPKEY:{SDKManager.Instance?.sdkConfig.appKey}");
            SensorsDataAPI.RegisterSuperProperties(superProperties);
            // 设置基础用户属性
            SetBaseUserProperties();
            Debug.Log("Analytics Manager initialized");
        }

        /// <summary>
        /// 初始化首次访问时间(0时区)
        /// </summary>
        private void InitializeFirstVisitTime()
        {
            // 尝试从PlayerPrefs获取
            if (!PlayerPrefs.HasKey("xc_onceTimeVisit"))
            {
                // 计算当前UTC时间（0时区）
                DateTime utcNow = DateTime.UtcNow;
                _firstVisitTimeUtc0 = utcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                AndroidLog.D("AF归因日志", "首次启动0时区" + _firstVisitTimeUtc0);
                PlayerPrefs.SetString("xc_onceTimeVisit", _firstVisitTimeUtc0);
                PlayerPrefs.Save();
            }
            else
            {
                _firstVisitTimeUtc0 = PlayerPrefs.GetString("xc_onceTimeVisit");
            }
        }
        /// <summary>
        /// 设置基础用户属性
        /// </summary>
        private void SetBaseUserProperties()
        {
            try
            {
                var properties = new Dictionary<string, object>
                {
                    // 首次访问时间（0时区）
                    { "xc_onceTimeVisit", _firstVisitTimeUtc0 },
                    
                    // 同玩SDK版本
                    { "xc_ddtWork", SDKManager.Instance?.sdkConfig?.sdkVersion ?? "1.0" },
                    
                    // 用户ID
                    { "xc_jcakeptId", SystemInfo.deviceUniqueIdentifier ?? SystemInfo.deviceUniqueIdentifier },
                    
                    // 设备语言
                    { "xc_tongue", Application.systemLanguage.ToString() },

                    //app_id
                    { "xc_jcapaId", SDKManager.Instance?.sdkConfig.appKey },
                };
                // 设置用户属性
                SensorsDataAPI.ProfileSet(properties);
            }
            catch (Exception ex)
            {
                Debug.LogError($"设置用户属性失败:{ex.Message}");
            }
        }
        /// <summary>
        /// 为所有事件添加基础属性
        /// </summary>
        private void AddBaseEventProperties(Dictionary<string, object> properties)
        {
            if (!properties.ContainsKey("xc_jcakeptId"))
                properties["xc_jcakeptId"] = SystemInfo.deviceUniqueIdentifier;
            if (!properties.ContainsKey("xc_jcapaId"))
                properties["xc_jcapaId"] = SDKManager.Instance?.sdkConfig.appKey;
            if (!properties.ContainsKey("xc_ddtWork"))
                properties["xc_ddtWork"] = SDKManager.Instance?.sdkConfig?.sdkVersion ?? "1.0.0";
        }
        /// <summary>
        /// 神策打点自定义事件s
        /// </summary>
        /// <param name="eventName">事件名称</param>
        /// <param name="properties">事件属性</param>
        public void TrackEvent(string eventName, Dictionary<string, object> properties)
        {
            try
            {
                if (properties == null)
                {
                    properties = new Dictionary<string, object>();
                }
                AddBaseEventProperties(properties);
                AndroidLog.D("神策日志", $"神策打点属性：{eventName}\n值:{GetPropertiesString(properties)}");
                SensorsDataAPI.Track(eventName, properties);
            }
            catch (Exception ex)
            {
                AndroidLog.D("神策日志", $"Failed to track event {eventName}: {ex.Message}");
            }
        }
        /// <summary>
        /// 更新归因相关的用户属性
        /// </summary>
        public void UpdateAttributionProperties()
        {
            try
            {
                var attributionManager = AttributionManager.Instance;
                if (attributionManager == null) return;
                // 收集所有需要上报的用户属性
                var userProperties = new Dictionary<string, object>
                {
                    // 后台初始化接口返回的用户属性
                    { "xc_mediaSource", attributionManager.AdMedia ?? string.Empty },
                    { "xc_channelSource", attributionManager.AdChannel ?? string.Empty },
                    { "xc_mediaSiter", attributionManager.MediaUnionSite ?? string.Empty },
                    { "xc_onceCHannel", attributionManager.FirstChannel ?? string.Empty },
                    { "xc_bool_fit", attributionManager.IsMatched },
                    
                    // AF归因返回的用户属性
                    { "xc_afment", attributionManager.AfStatus ?? string.Empty },
                    { "xc_schemeId", attributionManager.AdPlanId ?? string.Empty },       // 从afSiteId解析的ad_plan_id
                    { "xc_originalityId", attributionManager.CreativeId ?? string.Empty },   // 从afSiteId解析的creative_id
                    { "xc_cruxId", attributionManager.KeywordId ?? string.Empty },
                    { "country", attributionManager.Country ?? string.Empty },
                    
                    // 新老用户状态（24小时内）
                    { "xc_consumerAttr", IsWithin24Hours() }
                };
                if (userProperties.Count > 0)
                {
                    SensorsDataAPI.ProfileSet(userProperties);
                    AndroidLog.D("AF归因日志", $"归因用户属性已更新（ProfileSet）\n{GetPropertiesString(userProperties)}");
                }
            }
            catch (Exception ex)
            {
                AndroidLog.E("AF归因日志", $"Failed attribution properties: {ex.Message}");
            }
        }
        /// <summary>
        /// 将属性字典转换为字符串，方便日志输出
        /// </summary>
        private string GetPropertiesString(Dictionary<string, object> properties)
        {
            string result = "{";
            foreach (var kvp in properties)
            {
                result += $"{kvp.Key}: {kvp.Value}, ";
            }
            if (result.Length > 1)
                result = result.Substring(0, result.Length - 2);
            result += "}";
            return result;
        }
        /// <summary>
        /// 判断是否是24小时内的新用户
        /// </summary>
        private bool IsWithin24Hours()
        {
            if (string.IsNullOrEmpty(_firstVisitTimeUtc0))
                return false;

            if (DateTime.TryParse(_firstVisitTimeUtc0, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTime firstVisit))
            {
                TimeSpan span = DateTime.UtcNow - firstVisit;
                return span.TotalHours <= 24;
            }
            return false;
        }
    }
}
