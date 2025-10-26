# AutoBlockService

AutoBlockService 是一个基于 **.NET 8 Worker Service** 的 Windows 服务，实时监控 Windows Security 日志中的远程桌面登录失败事件（EventID 4625），自动封锁来自高危用户名的频繁攻击 IP，并支持白名单、阈值配置和过期封锁自动清理。


## 功能

1. **实时监听登录失败事件（EventID 4625）**  
   - 自动获取事件中的用户名和来源 IP。
2. **高危用户名防护**  
   - 支持自定义高危用户名列表（如 `Administrator`, `Guest`, `root`,`admin`, `test`, `user`, `support`）。
3. **失败次数阈值**  
   - 达到指定失败次数后才封锁 IP，防止误封。
4. **白名单支持**  
   - 内网管理 IP 或指定 IP 不会被封锁。
5. **自动封锁 IP**  
   - 使用 Windows 防火墙阻止高危 IP。
6. **自动清理过期封锁**  
   - 封锁的 IP 会在配置时间后自动解除。
7. **日志记录**  
   - 每次封锁、解除封锁和错误信息都会写入日志文件。
8. **后台运行**  
   - 作为 Windows 服务开机自启，无需控制台。

 

## 配置（appsettings.json）

```json
{
  "AutoBlockService": {
    "LogFilePath": "C:\\SecurityBlockLog.txt",
    "HighRiskUsers": [ "Administrator", "admin", "root" ],
    "WhiteListIPs": [ "192.168.1.1", "10.0.0.1" ],
    "FailThreshold": 3,
    "BlockDurationMinutes": 600,
    "CleanIntervalMinutes": 10
  }
}
```

## 配置说明

| 属性                   | 类型           | 说明                | 默认值                     |
| -------------------- | ------------ | ----------------- | ----------------------- |
| LogFilePath          | string       | 日志文件路径            | C:\SecurityBlockLog.txt |
| HighRiskUsers        | List<string> | 高危用户名列表           | 空列表                     |
| WhiteListIPs         | List<string> | 白名单 IP，不会被封锁      | 空列表                     |
| FailThreshold        | int          | 登录失败次数达到该值才封锁 IP  | 3                       |
| BlockDurationMinutes | int          | 封锁 IP 的时长（分钟）     | 60                      |
| CleanIntervalMinutes | int          | 清理过期封锁 IP 的周期（分钟） | 10                      |


## 安装与运行
1. **发布项目**  
  ```bash
  dotnet publish -c Release -o C:\AutoBlockService
  ```
2. **安装 Windows 服务**  
  ```bash
  sc create AutoBlockService binPath= "C:\AutoBlockService\AutoBlockService.exe" start= auto
  sc description AutoBlockService "自动监控高危用户名登录失败事件并封锁 IP"
  ```
3. **启动服务**  
  ```bash
 sc start AutoBlockService
  ```
4. **停止服务**  
  ```bash
 sc stop AutoBlockService
  ```
5. **卸载服务**  
  ```bash
sc delete AutoBlockService
  ```
⚠️ 注意：服务需要以 管理员权限 运行，以便修改防火墙规则。

## 日志说明

默认写入 C:\SecurityBlockLog.txt。

日志包含以下信息：
- 封锁的 IP、用户名
- 解除封锁的 IP
- 错误信息和状态

示例：
``` yaml    
2025-10-26 22:00:00 | Blocked Administrator login from IP: 192.168.1.100
2025-10-26 23:00:00 | Removed expired block for IP: 192.168.1.100
```
 
##   扩展功能

可通过 appsettings.json 动态修改：
- 高危用户名
- 白名单 IP
- 阈值和封锁时间
    1. 可将日志同步到 Windows 事件查看器。
    2. 支持将封锁策略扩展到特定端口或协议。

##  开发环境
- .NET 8
- Windows 10/11 或 Windows Server 2016+
- 必须以管理员权限运行