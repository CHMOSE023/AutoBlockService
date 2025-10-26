using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Xml;

namespace AutoBlockService
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly AutoBlockConfig _config;

        public Worker(ILogger<Worker> logger, IOptions<AutoBlockConfig> options)
        {
            _logger = logger;
            _config = options.Value;
        }

        private EventLogWatcher watcher;

        // IP 失败次数
        private Dictionary<string, int> failCountByIP = new Dictionary<string, int>();

        // 已封锁 IP 与封锁时间
        private Dictionary<string, DateTime> blockedIPs = new Dictionary<string, DateTime>();

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // 启动清理任务
            _ = Task.Run(() => CleanBlockedIPsLoop(stoppingToken), stoppingToken);

            // 配置 EventLogWatcher
            string queryString = "*[System[Provider[@Name='Microsoft-Windows-Security-Auditing'] and EventID=4625]]";
            EventLogQuery query = new EventLogQuery("Security", PathType.LogName, queryString);
            watcher = new EventLogWatcher(query);
            watcher.EventRecordWritten += Watcher_EventRecordWritten;
            watcher.Enabled = true;

            _logger.LogInformation("AutoBlockService started.");

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    await Task.Delay(1000, stoppingToken);
                }
            }
            catch (TaskCanceledException) { }

            watcher.Enabled = false;
            watcher.Dispose();
            _logger.LogInformation("AutoBlockService stopped.");
        }

        private void Watcher_EventRecordWritten(object sender, EventRecordWrittenEventArgs e)
        {
            if (e.EventRecord == null) return;

            try
            {
                string xml = e.EventRecord.ToXml();
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);

                XmlNamespaceManager nsMgr = new XmlNamespaceManager(doc.NameTable);
                nsMgr.AddNamespace("e", "http://schemas.microsoft.com/win/2004/08/events/event");

                string username = doc.SelectSingleNode("//e:Data[@Name='TargetUserName']", nsMgr)?.InnerText;
                string ip = doc.SelectSingleNode("//e:Data[@Name='IpAddress']", nsMgr)?.InnerText;

                if (string.IsNullOrEmpty(ip) || ip == "-" || ip == "127.0.0.1") return;
                if (_config.WhiteListIPs.Contains(ip)) return;

                //高危用户名判断 
                if (_config.HighRiskUsers.Any(u => string.Equals(u, username, StringComparison.OrdinalIgnoreCase)))
                {
                    if (!failCountByIP.ContainsKey(ip)) failCountByIP[ip] = 0;
                    failCountByIP[ip]++;

                    if (failCountByIP[ip] >= _config.FailThreshold && !blockedIPs.ContainsKey(ip))
                    {
                        BlockIP(ip);
                        blockedIPs[ip] = DateTime.Now;
                        failCountByIP[ip] = 0;

                        _logger.LogInformation($"Blocked {username} login from IP: {ip}");
                        File.AppendAllText(_config.LogFilePath,
                            $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | Blocked {username} login from IP: {ip}{Environment.NewLine}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing event");
            }
        }

        private void BlockIP(string ip)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("netsh",
                    $"advfirewall firewall add rule name=\"Block_{ip}\" dir=in action=block remoteip={ip}")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                using Process proc = Process.Start(psi)!;
                proc.WaitForExit();
                if (proc.ExitCode != 0)
                {
                    _logger.LogWarning($"Failed to block IP {ip}, exit code: {proc.ExitCode}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to block IP {ip}");
            }
        }

        // 循环清理过期封锁 IP
        private async Task CleanBlockedIPsLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var now = DateTime.Now;
                    var expired = blockedIPs.Where(kv => (now - kv.Value).TotalMinutes >= _config.BlockDurationMinutes)
                                            .Select(kv => kv.Key)
                                            .ToList();

                    foreach (var ip in expired)
                    {
                        RemoveIPBlock(ip);
                        blockedIPs.Remove(ip);
                        _logger.LogInformation($"Removed expired block for IP: {ip}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error cleaning blocked IPs");
                }

                await Task.Delay(TimeSpan.FromMinutes(_config.CleanIntervalMinutes), token);
            }
        }

        private void RemoveIPBlock(string ip)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("netsh",
                    $"advfirewall firewall delete rule name=\"Block_{ip}\" remoteip={ip}")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                using Process proc = Process.Start(psi)!;
                proc.WaitForExit();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to remove IP block for {ip}");
            }
        }
    }
}
