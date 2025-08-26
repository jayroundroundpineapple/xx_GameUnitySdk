using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using SDKManager;
using AppsFlyerSDK;
using Newtonsoft.Json;

namespace SDKManager
{
    /// <summary>
    /// tw后台打点上报管理器
    /// </summary>
    public class AdReporter : MonoBehaviour
    {
        public static AdReporter Instance { get; private set; }
        private const string AUTH_HEADER = "Basic YUNhc3VhbDpUc0gqOColbQ==";
        private const string SERVICE_NAME = "sdtn/";
        private const string REPORT_PATH = "intNow";
        private const int MAX_RETRY_COUNT = 3;
        private string _reportUrl = "https://fxcasual.com/prerefer/";

        private bool _overMaxRetried = false; //是否超过初始化重试最大次数
        private readonly long[] RETRY_DELAYS = { 5000, 10000, 30000 };
        public string InitResponseData { get; private set; }
        private Queue<ReportTask> _pendingReports = new Queue<ReportTask>();  //后台上报异步队列
        private bool _isTwUserInitCompleted = false;
        private int _currentInitRound = 1;
        private struct ReportTask
        {
            public Dictionary<string, string> businessParams;
            public string serviceName;
            public string path;
            public int currentRound; // 当前任务的重试轮次，默认1
        }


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
        /// 初始化接口（专用）
        /// 仅发送公共参数到 share1/userInit
        /// </summary>
        public void InitReport()
        {
            StartCoroutine(InitReportCoroutine(0,_currentInitRound));
        }

        /// <summary>
        /// 同玩初始化接口协程
        /// </summary>
        private IEnumerator InitReportCoroutine(int retryCount, int currentRound)
        {
            var initParams = BuildInitParams();
            string jsonData = JsonConvert.SerializeObject(initParams);
            string url = $"{_reportUrl}{SERVICE_NAME}{REPORT_PATH}";
            AndroidLog.D("tw上报日志",$"发送初始化请求[第{currentRound}轮尝试] [第{retryCount + 1}次尝试]\n请求URL: {url}\n初始化请求json__{jsonData}");
            using (UnityWebRequest webRequest = new UnityWebRequest(url, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
                webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
                webRequest.downloadHandler = new DownloadHandlerBuffer();
                webRequest.SetRequestHeader("Content-Type", "application/json");
                webRequest.SetRequestHeader("Authorization", AUTH_HEADER);
                webRequest.timeout = 8;
                yield return webRequest.SendWebRequest();
                AndroidLog.D("tw上报日志",$"初始化请求结果: {webRequest.result}\n初始化响应内容: {webRequest.downloadHandler.text}");
                if (webRequest.result == UnityWebRequest.Result.Success)
                {
                    _isTwUserInitCompleted = true; //后台初始化接口完成
                    InitResponseData = webRequest.downloadHandler.text; // 缓存响应
                    ParseAndUpdateAttributionData(InitResponseData);
                    //app启动上报
                    var properties = new Dictionary<string, string>();
                    properties.Add("jcThing", "skip_step_go");//加载场景游戏启动上报
                    Report(properties);
                    //处理等待中的上报任务
                    while (_pendingReports.Count > 0)
                    {
                        var task = _pendingReports.Dequeue();
                        StartCoroutine(TwReportCoroutine(
                            task.businessParams,
                            task.serviceName,
                            task.path,
                            0,
                            task.currentRound
                        ));
                    }
                     _currentInitRound = 1;
                }
                else
                {
                    AndroidLog.E("tw上报日志",$"初始化请求失败: {webRequest.error}\n[第{currentRound}轮] 已重试{retryCount}次");
                    if (retryCount < MAX_RETRY_COUNT)
                    {
                        _currentInitRound = currentRound + 1;
                        long delay = RETRY_DELAYS[retryCount];
                        AndroidLog.E("tw上报日志", $"将进入第{_currentInitRound}轮初始化重试，{delay}秒后开始...");
                        yield return new WaitForSecondsRealtime(delay / 1000f);
                        StartCoroutine(InitReportCoroutine(0, _currentInitRound));
                    }
                    else
                    {
                        AndroidLog.E("tw上报日志", "初始化请求超过最大重试次数");
                        _overMaxRetried = true;
                        _currentInitRound = 1;
                    }
                }
            }
        }
        /// <summary>
        /// 公共参数
        /// </summary>
        private Dictionary<string, object> BuildInitParams()
        {
            SDKConfig sdkConfig = SDKManager.Instance?.sdkConfig;
            _reportUrl = sdkConfig.baseUrl;
            AttributionManager attributionManager = AttributionManager.Instance;
            // 解析appVersion为int
            int appVersionInt = 0;
            string appVersionStr = Application.version ?? "0";
            string[] versionParts = appVersionStr.Split('.');
            if (versionParts.Length > 0 && int.TryParse(versionParts[0], out int parsedVersion))
            {
                appVersionInt = parsedVersion;
            }

            // 仅包含指定的公共参数，不添加任何业务参数
            Dictionary<string, object> resultDict = new Dictionary<string, object>
    {
        {"jcHedId", sdkConfig.appKey ?? "YEVAEJVD80258843"},
        {"jcAsrodId", SystemInfo.deviceUniqueIdentifier ?? string.Empty},
        {"jcHedUId", SystemInfo.deviceUniqueIdentifier ?? string.Empty},
        {"jcHedwarpTitle", Application.identifier ?? string.Empty},
        {"jcSysttern", SystemInfo.operatingSystem ?? string.Empty},
        {"jcHonenow", SystemInfo.deviceName ?? string.Empty},
        {"jcHonePattern", SystemInfo.deviceModel ?? string.Empty},
        {"jcxxCtry", attributionManager.Country ?? string.Empty},
        {"jcHedusion", appVersionInt},
        {"jcHedVerTitle", Application.version ?? string.Empty},
        {"jcdksHedf", 1},
        {"jcOjjc", "android"},
        {"afID", AppsFlyer.getAppsFlyerId() ?? string.Empty},
        {"unionsite", attributionManager?.AfSiteId ?? string.Empty}
    };
            System.Text.StringBuilder logBuilder = new System.Text.StringBuilder();
            logBuilder.AppendLine("字典中的所有键值对：");
            foreach (var pair in resultDict)
            {
                string valueStr = pair.Value?.ToString() ?? "null";
                logBuilder.AppendLine($"公共参数: {pair.Key}: {valueStr}");
            }
            AndroidLog.D("tw上报日志",$"初始化公共参数所有键值对：{logBuilder.ToString()}");
            return resultDict;
        }
        /// <summary>
        /// 同玩后台上报打点（主入口）
        /// </summary>
        /// <param name="businessParams">业务参数（b1、b2等，键名直接用"jc_q1"、"jc_q2"）</param>
        public void Report(Dictionary<string, string> businessParams, string serviceName = "sdtn/", string path = "priny")
        {
            _pendingReports.Enqueue(new ReportTask
            {
                businessParams = businessParams,
                serviceName = serviceName,
                path = path,
                currentRound = 1
            });
            if (!_isTwUserInitCompleted)//还没完成先放入队列
            {
                if (_overMaxRetried) //超过重试次数强制调用初始化
                {
                    AndroidLog.E("tw上报日志","超过重试次数强制调用初始化");
                    _overMaxRetried = false;
                    StartCoroutine(InitReportCoroutine(0,_currentInitRound));
                }
                return;
            }
            StartCoroutine(ProcessPendingReports());
        }
        // 批量处理队列任务的协程
        private IEnumerator ProcessPendingReports()
        {
            while (_pendingReports.Count > 0)
            {
                var task = _pendingReports.Dequeue();
                yield return StartCoroutine(TwReportCoroutine(
                    task.businessParams,
                    task.serviceName,
                    task.path,
                    0,
                    task.currentRound
                ));
            }
        }
        private void ParseAndUpdateAttributionData(string responseData)
        {
            try
            {
                var attributionManager = AttributionManager.Instance;
                var initResponse = JsonConvert.DeserializeObject<Dictionary<string, object>>(responseData);
                if (attributionManager == null)
                {
                    AndroidLog.E("tw上报日志","归因类不存在");
                    return;
                }
                // 从响应中提取并设置归因数据
                if (initResponse.TryGetValue("jcycPallet", out var adMedia))
                    attributionManager.AdMedia = adMedia.ToString();
                if (initResponse.TryGetValue("jcycCanal", out var jcycCanal))
                    attributionManager.AdChannel = jcycCanal.ToString();

                if (initResponse.TryGetValue("jcUnSion", out var mediaUnionSite))
                    attributionManager.MediaUnionSite = mediaUnionSite.ToString();

                if (initResponse.TryGetValue("jcxxRoute", out var firstChannel))
                    attributionManager.FirstChannel = firstChannel.ToString();

                if (initResponse.TryGetValue("jcIsFitting", out var adIsMatched)
                 && bool.TryParse(adIsMatched.ToString(), out bool isMatched))
                {
                    attributionManager.IsMatched = isMatched;
                }
                
                // 更新神策用户属性
                AnalyticsManager.Instance.UpdateAttributionProperties();
                AndroidLog.D("tw上报日志","成功解析并更新归因数据");
            }
            catch (Exception e)
            {
                AndroidLog.E("tw上报日志",$"解析后台响应数据失败: {e.Message}");
            }

        }

        /// <summary>
        /// 协程处理同玩上报（打点和归因）
        /// </summary>
        private IEnumerator TwReportCoroutine(Dictionary<string, string> businessParams, string serviceName, string path, int retryCount,int currentRound)
        {
            // 构建完整参数（合并公共参数和业务参数）
            var fullParams = BuildFullParams(businessParams);
            string jsonData = JsonConvert.SerializeObject(fullParams);
            string url = $"{_reportUrl}{serviceName}{path}";
            AndroidLog.D("tw上报日志",$"发送请求[第{currentRound}轮]--[第{retryCount + 1}次尝试] ===\n请求URL: {url}\n请求体JSON: {jsonData}");
            using (UnityWebRequest webRequest = new UnityWebRequest(url, "POST"))
            {
                // 设置请求体
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
                webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
                webRequest.downloadHandler = new DownloadHandlerBuffer();
                webRequest.SetRequestHeader("Content-Type", "application/json");
                webRequest.SetRequestHeader("Authorization", AUTH_HEADER);
                webRequest.timeout = 8;
                // 发送请求
                yield return webRequest.SendWebRequest();
                // 处理响应
                if (webRequest.result == UnityWebRequest.Result.Success)
                {
                    AndroidLog.D("tw上报日志",$"请求结果: {webRequest.result}\n归因响应内容: {webRequest.downloadHandler.text}"); // 成功/失败状态
                }
                else
                {
                    AndroidLog.E("tw上报日志",$"tw上报日志失败错误: {webRequest.error}\n重试次数: {retryCount}");
                    // 重试逻辑
                    if (retryCount < MAX_RETRY_COUNT)
                    {
                        long delay = RETRY_DELAYS[retryCount];
                        AndroidLog.E("tw上报日志",$"将在 {delay}ms 后重试...");
                        yield return new WaitForSecondsRealtime(delay / 1000f);
                        StartCoroutine(TwReportCoroutine(businessParams, serviceName, path, retryCount + 1,currentRound));
                    }
                    else
                    {
                        AndroidLog.E("tw上报日志",$"超过最大重试次数:{retryCount}");
                    }
                }
            }
        }


        /// <summary>
        /// 构建完整参数（公共参数 + 业务参数）
        /// </summary>
        private Dictionary<string, object> BuildFullParams(Dictionary<string, string> businessParams)
        {
            SDKConfig sdkConfig = SDKManager.Instance?.sdkConfig; // 从SDKManager获取配置
            AttributionManager attributionManager = AttributionManager.Instance; // 归因管理器（AF数据）
            int appVersionInt = 0;
            string appVersionStr = Application.version ?? "0";
            string[] versionParts = appVersionStr.Split('.');
            if (versionParts.Length > 0 && int.TryParse(versionParts[0], out int parsedVersion))
            {
                appVersionInt = parsedVersion; // 取第一个部分作为int版本
            }
            var commonParams = new Dictionary<string, object>
        {
            // 设备信息
            {"jcHedId",sdkConfig.appKey ?? "YEVAEJVD80258843"}, // appID
            {"jcAsrodId", SystemInfo.deviceUniqueIdentifier ?? string.Empty}, // 设备唯一标识
            {"jcHedUId", SystemInfo.deviceUniqueIdentifier ?? string.Empty}, //userID跟androidID一样
            { "jcHedwarpTitle", Application.identifier ?? string.Empty}, // 应用包名
            {"jcSysttern", SystemInfo.operatingSystem ?? string.Empty}, // 系统版本
            {"jcHonenow", SystemInfo.deviceName ?? string.Empty}, // 设备型号
            {"jcHonePattern", SystemInfo.deviceModel ?? string.Empty}, //  设备
            { "jcxxCtry", attributionManager.Country ?? string.Empty}, // 国家
            {"jcHedusion", appVersionInt}, // 应用版本
            { "jcHedVerTitle", Application.version ?? string.Empty}, // 应用版本名
            {"jcdksHedf", 1}, // sdk版本号自定义
            {"jcOjjc", "android"}, // 系统
            {"jcxxRoute", AdManager.Instance._channel ?? string.Empty}, // 渠道
            // 事件ID（核心参数）
            {"afID", AppsFlyer.getAppsFlyerId() ?? string.Empty}, // afKey
            { "unionsite",attributionManager?.AfSiteId ?? string.Empty}, //no
            { "jcEquipId",SystemInfo.deviceUniqueIdentifier ?? string.Empty},
        };
            if (businessParams != null)
            {
                System.Text.StringBuilder logBuilder = new System.Text.StringBuilder();
                logBuilder.AppendLine("归因/广告打点KeyValue:");
                foreach (var pair in businessParams)
                {
                    commonParams[pair.Key] = pair.Value;
                    logBuilder.AppendLine($"归因/广告打点:{pair.Key}::{pair.Value}");
                }
                AndroidLog.D("tw上报日志",$"后台广告-归因打点公共参数：{logBuilder.ToString()}");
            }
            return commonParams;
        }

        /// <summary>
        /// 获取国家
        /// </summary>
        private string GetCountry()
        {
            return LocaleUtils.GetSystemLanguageCode();
        }


        /// <summary>
        /// JSON序列化包装类（解决Dictionary直接序列化问题）
        /// </summary>
        /// 
        [Serializable]
        private class Wrapper
        {
            public Dictionary<string, string> data;

            public Wrapper(Dictionary<string, string> data)
            {
                this.data = data;
            }
        }
    }
}
