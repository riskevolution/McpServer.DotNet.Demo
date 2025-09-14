using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;

namespace McpServer.DotNet.Demo
{
    public static class SystemLogger
    {
        public static void LogSystemInfo(
            string sessionId,
            string baseLogPath,
            bool useUtcTime,
            VerbosityLevel verbosity = VerbosityLevel.Normal,
            bool showOnConsole = false)
        {
            var systemLogPath = baseLogPath.Replace(".log", "-system.log");

            using var systemLogWriter = new StreamWriter(new FileStream(systemLogPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
            {
                AutoFlush = true
            };

            var separator = new string('=', 80);

            // Header
            WriteSystemLog(systemLogWriter, separator, showOnConsole);
            WriteSystemLog(systemLogWriter, "MCP SERVER STARTUP - SYSTEM INFORMATION", showOnConsole);
            WriteSystemLog(systemLogWriter, separator, showOnConsole);

            // Session Information (always shown)
            WriteSystemLog(systemLogWriter, $"Session ID: {sessionId}", showOnConsole);
            WriteSystemLog(systemLogWriter, $"Main Log File: {baseLogPath}", showOnConsole);
            WriteSystemLog(systemLogWriter, $"System Log File: {systemLogPath}", showOnConsole);
            WriteSystemLog(systemLogWriter, $"Timestamp Mode: {(useUtcTime ? "UTC" : "Local")}", showOnConsole);
            WriteSystemLog(systemLogWriter, $"Verbosity Level: {verbosity}", showOnConsole);
            WriteSystemLog(systemLogWriter, "", showOnConsole);

            // System Info (always)
            WriteSystemLog(systemLogWriter, "SYSTEM INFORMATION:", showOnConsole);
            WriteSystemLog(systemLogWriter, $"Machine Name: {Environment.MachineName}", showOnConsole);
            WriteSystemLog(systemLogWriter, $"User Name: {Environment.UserName}", showOnConsole);
            WriteSystemLog(systemLogWriter, $"OS Version: {Environment.OSVersion}", showOnConsole);
            WriteSystemLog(systemLogWriter, $".NET Version: {Environment.Version}", showOnConsole);
            WriteSystemLog(systemLogWriter, $"Processor Count: {Environment.ProcessorCount}", showOnConsole);
            WriteSystemLog(systemLogWriter, "", showOnConsole);

            // Normal and above → Timezone + App
            if (verbosity >= VerbosityLevel.Normal)
            {
                WriteSystemLog(systemLogWriter, "TIMEZONE INFORMATION:", showOnConsole);
                var tz = TimeZoneInfo.Local;
                WriteSystemLog(systemLogWriter, $"Local Timezone: {tz.DisplayName}", showOnConsole);
                WriteSystemLog(systemLogWriter, $"Timezone ID: {tz.Id}", showOnConsole);
                WriteSystemLog(systemLogWriter, $"UTC Offset: {tz.GetUtcOffset(DateTime.Now)}", showOnConsole);
                WriteSystemLog(systemLogWriter, $"Daylight Saving: {tz.IsDaylightSavingTime(DateTime.Now)}", showOnConsole);
                WriteSystemLog(systemLogWriter, "", showOnConsole);

                WriteSystemLog(systemLogWriter, "APPLICATION INFORMATION:", showOnConsole);
                WriteSystemLog(systemLogWriter, $"Base Directory: {AppContext.BaseDirectory}", showOnConsole);
                WriteSystemLog(systemLogWriter, $"Working Directory: {Environment.CurrentDirectory}", showOnConsole);
                WriteSystemLog(systemLogWriter, $"Process ID: {Environment.ProcessId}", showOnConsole);
                WriteSystemLog(systemLogWriter, $"Is 64-bit Process: {Environment.Is64BitProcess}", showOnConsole);
                WriteSystemLog(systemLogWriter, $"Command Line: {Environment.CommandLine}", showOnConsole);
                WriteSystemLog(systemLogWriter, "", showOnConsole);
            }

            // Verbose only → Network, memory, env vars
            if (verbosity == VerbosityLevel.Verbose)
            {
                WriteSystemLog(systemLogWriter, "NETWORK INFORMATION:", showOnConsole);
                try
                {
                    var hostName = Dns.GetHostName();
                    var hostAddresses = Dns.GetHostAddresses(hostName);

                    WriteSystemLog(systemLogWriter, $"Host Name: {hostName}", showOnConsole);
                    WriteSystemLog(systemLogWriter, $"FQDN: {GetFullyQualifiedDomainName()}", showOnConsole);
                    WriteSystemLog(systemLogWriter, "IP Addresses:", showOnConsole);

                    foreach (var ip in hostAddresses)
                    {
                        if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        {
                            WriteSystemLog(systemLogWriter, $"  - {ip} (IPv4)", showOnConsole);
                        }
                        else if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
                        {
                            WriteSystemLog(systemLogWriter, $"  - {ip} (IPv6)", showOnConsole);
                        }
                    }

                    // Network interfaces
                    WriteSystemLog(systemLogWriter, "Network Interfaces:", showOnConsole);
                    var interfaces = NetworkInterface.GetAllNetworkInterfaces();
                    foreach (var ni in interfaces)
                    {
                        if (ni.OperationalStatus == OperationalStatus.Up &&
                            ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                        {
                            WriteSystemLog(systemLogWriter, $"  - {ni.Name} ({ni.NetworkInterfaceType}, {ni.Speed / 1000000} Mbps)", showOnConsole);
                        }
                    }
                }
                catch (Exception ex)
                {
                    WriteSystemLog(systemLogWriter, $"Network error: {ex.Message}", showOnConsole);
                }
                WriteSystemLog(systemLogWriter, "", showOnConsole);

                WriteSystemLog(systemLogWriter, "MEMORY INFORMATION:", showOnConsole);
                WriteSystemLog(systemLogWriter, $"Working Set: {Environment.WorkingSet / (1024 * 1024)} MB", showOnConsole);
                WriteSystemLog(systemLogWriter, $"System Page Size: {Environment.SystemPageSize} bytes", showOnConsole);
                WriteSystemLog(systemLogWriter, "", showOnConsole);

                WriteSystemLog(systemLogWriter, "ENVIRONMENT VARIABLES:", showOnConsole);
                WriteSystemLog(systemLogWriter, $"COMPUTERNAME: {Environment.GetEnvironmentVariable("COMPUTERNAME")}", showOnConsole);
                WriteSystemLog(systemLogWriter, $"USERDOMAIN: {Environment.GetEnvironmentVariable("USERDOMAIN")}", showOnConsole);
                WriteSystemLog(systemLogWriter, $"PROCESSOR_ARCHITECTURE: {Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE")}", showOnConsole);
                WriteSystemLog(systemLogWriter, $"TEMP: {Environment.GetEnvironmentVariable("TEMP")}", showOnConsole);
                WriteSystemLog(systemLogWriter, $"PATH: {Environment.GetEnvironmentVariable("PATH")?.Substring(0, Math.Min(100, Environment.GetEnvironmentVariable("PATH")?.Length ?? 0))}...", showOnConsole);
                WriteSystemLog(systemLogWriter, "", showOnConsole);
            }

            // Always include current time
            WriteSystemLog(systemLogWriter, "TIME INFORMATION:", showOnConsole);
            var now = DateTime.Now;
            var utcNow = DateTime.UtcNow;
            WriteSystemLog(systemLogWriter, $"Local Time: {now:yyyy-MM-dd HH:mm:ss.fff zzz}", showOnConsole);
            WriteSystemLog(systemLogWriter, $"UTC Time: {utcNow:yyyy-MM-dd HH:mm:ss.fff} UTC", showOnConsole);
            WriteSystemLog(systemLogWriter, $"Ticks: {DateTime.Now.Ticks}", showOnConsole);
            WriteSystemLog(systemLogWriter, "", showOnConsole);

            WriteSystemLog(systemLogWriter, separator, showOnConsole);
            WriteSystemLog(systemLogWriter, "MCP SERVER READY - System information logged", showOnConsole);
            WriteSystemLog(systemLogWriter, $"Monitor main log: {baseLogPath}", showOnConsole);
            WriteSystemLog(systemLogWriter, separator, showOnConsole);
        }

        private static void WriteSystemLog(StreamWriter writer, string message, bool showOnConsole = false)
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var logLine = $"[{timestamp}] {message}";

            // Always write to file
            writer.WriteLine(logLine);
            writer.Flush();

            // Conditionally write to console
            if (showOnConsole)
            {
                var oldColor = Console.ForegroundColor;
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine(logLine);
                Console.ForegroundColor = oldColor;
            }
        }

        private static string GetFullyQualifiedDomainName()
        {
            try
            {
                return Dns.GetHostEntry(Dns.GetHostName()).HostName;
            }
            catch
            {
                return "Unable to determine FQDN";
            }
        }
    }
}