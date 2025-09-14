using System;
using System.IO;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace McpServer.DotNet.Demo
{
    class Program
    {
        private static bool Verbose = true;
        private static bool UseUtcTime = false;  // Default to local time
        private static bool ShowSystemInfo = false;
        private static VerbosityLevel SystemVerbosity = VerbosityLevel.Normal;  // Default to Normal
        private static StreamWriter? FileLogWriter;

        static void Main(string[] args)
        {
            // Parse command line arguments
            if (args.Length > 0)
            {
                // Enable verbose mode if passed
                Verbose = Array.Exists(args, a => a.Equals("--verbose", StringComparison.OrdinalIgnoreCase));

                // Enable UTC timestamps if passed
                UseUtcTime = Array.Exists(args, a => a.Equals("--utc", StringComparison.OrdinalIgnoreCase));

                // Show system info on console if passed
                ShowSystemInfo = Array.Exists(args, a => a.Equals("--show-system", StringComparison.OrdinalIgnoreCase));

                // Set system verbosity level
                if (Array.Exists(args, a => a.Equals("--system-minimal", StringComparison.OrdinalIgnoreCase)))
                {
                    SystemVerbosity = VerbosityLevel.Minimal;
                }
                else if (Array.Exists(args, a => a.Equals("--system-verbose", StringComparison.OrdinalIgnoreCase)))
                {
                    SystemVerbosity = VerbosityLevel.Verbose;
                }
                // Default to Normal if no system verbosity specified
            }

            // Setup rolling log file with unique session ID
            var logDir = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(logDir);

            // Create unique log file for each connection
            var sessionId = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            var logFilePath = Path.Combine(logDir, $"mcp-{sessionId}.log");

            FileLogWriter = new StreamWriter(new FileStream(logFilePath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
            {
                AutoFlush = true
            };

            // Determine if system info should be shown on console
            bool showSystemInfoOnConsole = ShowSystemInfo || Environment.UserInteractive;

            // Log system information to separate file (and optionally console)
            SystemLogger.LogSystemInfo(sessionId, logFilePath, UseUtcTime, SystemVerbosity, showSystemInfoOnConsole);

            // Log MCP server startup in main log
            if (Verbose)
            {
                Log("MCP SERVER STARTED");
                Log($"Session ID: {sessionId}");
                Log($"Timestamp Mode: {(UseUtcTime ? "UTC" : "Local")}");
                Log($"System Verbosity: {SystemVerbosity}");
                Log($"System Info Display: {(showSystemInfoOnConsole ? "Console + File" : "File Only")}");
                Log("Waiting for JSON-RPC requests on stdin...");
            }

            FileLogWriter.Flush();

            string? line;
            while ((line = Console.ReadLine()) != null)
            {
                try
                {
                    if (Verbose)
                    {
                        Log($"Received: {line}");
                        FileLogWriter.Flush();
                    }

                    JObject request = JObject.Parse(line);
                    HandleRequest(request);
                    FileLogWriter.Flush();
                }
                catch (Exception ex)
                {
                    Log($"Error: {ex.Message}");
                    Log($"Raw input: {line}");
                    FileLogWriter.Flush();
                }
            }

            Log("MCP server session ended");
            FileLogWriter.Flush();
            FileLogWriter?.Close();
        }

        private static void HandleRequest(JObject request)
        {
            var id = request["id"];
            var method = request["method"]?.ToString();
            JObject response;

            Log($"Handling method: {method} (ID: {id})");
            FileLogWriter.Flush();

            switch (method)
            {
                case "initialize":
                    Log("Received initialize request");
                    response = BuildResponse(id, new JObject
                    {
                        ["protocolVersion"] = "2025-06-18",
                        ["capabilities"] = new JObject
                        {
                            ["tools"] = new JObject()
                        },
                        ["serverInfo"] = new JObject
                        {
                            ["name"] = "McpServer.DotNet.Demo",
                            ["version"] = "1.0.0"
                        }
                    });
                    break;

                case "notifications/initialized":
                    Log("Received initialized notification");
                    // This is a notification, no response needed
                    return;

                case "tools/list":
                    Log("Listing available tools");
                    response = BuildResponse(id, new JObject
                    {
                        ["tools"] = new JArray
                        {
                            new JObject
                            {
                                ["name"] = "createTask",
                                ["description"] = "Create a task with a title",
                                ["inputSchema"] = new JObject
                                {
                                    ["type"] = "object",
                                    ["properties"] = new JObject
                                    {
                                        ["title"] = new JObject { ["type"] = "string" }
                                    },
                                    ["required"] = new JArray { "title" }
                                }
                            }
                        }
                    });
                    break;

                case "prompts/list":
                    Log("Listing prompts (empty)");
                    response = BuildResponse(id, new JObject
                    {
                        ["prompts"] = new JArray()
                    });
                    break;

                case "resources/list":
                    Log("Listing resources (empty)");
                    response = BuildResponse(id, new JObject
                    {
                        ["resources"] = new JArray()
                    });
                    break;

                case "tools/call":
                    string toolName = request["params"]?["name"]?.ToString() ?? "unknown";
                    Log($"Tool call: {toolName}");

                    if (toolName == "createTask")
                    {
                        var title = request["params"]?["arguments"]?["title"]?.ToString();
                        Log($"Creating task with title: {title}");
                        response = BuildResponse(id, new JObject
                        {
                            ["content"] = new JArray
                            {
                                new JObject
                                {
                                    ["type"] = "text",
                                    ["text"] = $"✅ Task created: {title}"
                                }
                            }
                        });
                    }
                    else
                    {
                        Log($"Unknown tool requested: {toolName}");
                        response = BuildError(id, $"Unknown tool: {toolName}");
                    }
                    break;

                case "shutdown":
                    Log("Shutting down MCP server");
                    response = BuildResponse(id, new JObject());
                    var shutdownJson = JsonConvert.SerializeObject(response);
                    Console.WriteLine(shutdownJson);
                    Log($"Sent shutdown response: {shutdownJson}");
                    FileLogWriter.Flush();
                    Environment.Exit(0);
                    return;

                default:
                    Log($"Unknown method requested: {method}");
                    response = BuildError(id, $"Unknown method: {method}");
                    break;
            }

            var responseJson = JsonConvert.SerializeObject(response);
            Console.WriteLine(responseJson);
            Log($"Sent response: {responseJson}");
            FileLogWriter.Flush();
        }

        private static JObject BuildResponse(JToken? id, JObject result) =>
            new JObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id,
                ["result"] = result
            };

        private static JObject BuildError(JToken? id, string message) =>
            new JObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id,
                ["error"] = new JObject
                {
                    ["code"] = -32601,
                    ["message"] = message
                }
            };

        private static void Log(string message)
        {
            if (!Verbose) return;

            var currentTime = UseUtcTime ? DateTime.UtcNow : DateTime.Now;
            var timeFormat = UseUtcTime ? "HH:mm:ss.fff UTC" : "HH:mm:ss.fff";
            var timestamp = $"[{currentTime.ToString(timeFormat)}] {message}";

            // stderr
            Console.Error.WriteLine(timestamp);

            // rolling file
            FileLogWriter?.WriteLine(timestamp);
        }
    }
}