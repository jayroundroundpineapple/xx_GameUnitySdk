/// <summary>
/// 广告类型枚举
/// </summary>
public enum CPAdType
{
    AD_TYPE_OPEN = 11,               // 开屏广告
    AD_TYPE_INTERSTITIAL = 12,       // 插屏广告
    AD_TYPE_REWARD = 13              // 激励视频广告
}
/// <summary>
/// 后台打点广告类型枚举
/// </summary>
public enum TWAdType
{
    AD_TYPE_OPEN = 10,               // 开屏广告
    AD_TYPE_INTERSTITIAL = 13,       // 插屏广告
    AD_TYPE_REWARD = 14              // 激励视频广告
}
/// <summary>
/// 广告事件枚举
/// </summary>
public enum CPAdEvent
{
    Loaded = 1,                      // 广告加载完成
    Displayed = 2,                   // 广告展示完成
    Hidden = 3,                      // 广告隐藏
    Clicked = 4,                     // 广告被点击
    LoadFailed = 5,                  // 广告加载失败
    DisplayFailed = 6,               // 广告展示失败
    Rewarded = 7,                    // 广告激励回调（激励视频）
    LoadTimeout = 8,                 // 广告加载超时
    InitNotCompleted = 9,            // 广告初始化未完成
    Loading = 10,                     // 广告加载中
    OnAdRevenue = 11,                  // 广告收益事件
    OnAdOverTime = 12                   //超时状态 -- 超过5秒就不弹了 
}