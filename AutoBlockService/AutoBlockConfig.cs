/// <summary>
/// 配置 AutoBlock 服务的相关参数
/// </summary>
public class AutoBlockConfig
{
    /// <summary>
    /// 日志文件路径。服务运行时会将被阻止的 IP、错误和状态信息写入此文件。
    /// 默认值为 "C:\SecurityBlockLog.txt"
    /// </summary>
    public string LogFilePath { get; set; } = @"C:\SecurityBlockLog.txt";

    /// <summary>
    /// 高危用户名列表。服务会监控这些用户名的登录失败事件，
    /// 当达到 FailThreshold 次失败时，将自动阻止来源 IP。
    /// 默认为空列表，需要在 appsettings.json 中配置，如 ["Administrator", "admin", "root"]
    /// </summary>
    public List<string> HighRiskUsers { get; set; } = new List<string>();

    /// <summary>
    /// 白名单 IP 列表。服务不会阻止这些 IP 的登录尝试，
    /// 即使它们使用高危用户名或达到失败阈值。
    /// 默认为空列表，可在 appsettings.json 配置内部管理 IP。
    /// </summary>
    public List<string> WhiteListIPs { get; set; } = new List<string>();

    /// <summary>
    /// 阈值：某个 IP 登录失败次数达到此值时才会被阻止。
    /// 例如 FailThreshold = 3，表示连续三次失败才封锁。
    /// 默认值为 3
    /// </summary>
    public int FailThreshold { get; set; } = 3;

    /// <summary>
    /// 封锁时长（分钟）。被阻止的 IP 会在此时间后自动解除封锁。
    /// 默认值为 60 分钟
    /// </summary>
    public int BlockDurationMinutes { get; set; } = 60;

    /// <summary>
    /// 清理过期封锁 IP 的周期（分钟）。
    /// 服务会每隔 CleanIntervalMinutes 检查封锁列表，移除过期的 IP。
    /// 默认值为 10 分钟
    /// </summary>
    public int CleanIntervalMinutes { get; set; } = 10;
}
