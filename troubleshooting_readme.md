# MCP Server Troubleshooting Guide

This guide covers common issues encountered when developing and deploying .NET MCP servers with Claude Desktop.

## 🚨 Common Issues

### 1. MCP Server Not Connecting to Claude Desktop

**Symptoms:**
- `Tool 'yourTool' not found` error in Claude Desktop
- No log files being created
- Server appears to start but doesn't respond

**Solutions:**

#### Check Configuration File Location
Ensure `claude_desktop_config.json` is in the correct location:
```
✅ Correct: C:\Users\{username}\AppData\Roaming\Claude\claude_desktop_config.json
❌ Wrong:   C:\Users\{username}\AppData\Local\Claude\claude_desktop_config.json
```

#### Use Absolute Paths
Environment variables like `%LOCALAPPDATA%` may not expand properly:
```json
// ❌ May not work
"command": "%LOCALAPPDATA%\\ReflexLibs\\McpServer.DotNet.Demo\\McpServer.DotNet.Demo.exe"

// ✅ Always works  
"command": "C:\\Users\\username\\AppData\\Local\\ReflexLibs\\McpServer.DotNet.Demo\\McpServer.DotNet.Demo.exe"
```

#### Complete Claude Desktop Restart
- Close Claude Desktop completely (check system tray)
- Kill any remaining processes in Task Manager
- Wait 5 seconds
- Relaunch Claude Desktop

### 2. Empty or Missing Log Files

**Symptoms:**
- Log files are created but remain empty
- Logs directory exists but no files
- Application seems to run but produces no output

**Root Cause:** File stream buffering and locking issues.

**Solution:** Implement immediate flushing after every write:

```csharp
// ✅ Working approach
private static void Log(string message)
{
    var timestamp = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
    Console.Error.WriteLine(timestamp);
    FileLogWriter?.WriteLine(timestamp);
    FileLogWriter?.Flush();  // Critical: Flush after every write
}
```

**Alternative:** Use `File.AppendAllText()` for guaranteed writes:
```csharp
File.AppendAllText(logFilePath, timestamp + Environment.NewLine);
```

### 3. MCP Protocol Method Name Mismatches

**Symptoms:**
- Server receives `initialize` but never gets tool list requests  
- Logs show "Unknown method: tools/list" errors
- Claude Desktop connects but doesn't show available tools

**Root Cause:** MCP protocol evolution - method names have changed.

**Solution:** Use current MCP protocol method names:

```csharp
switch (method)
{
    case "initialize":                    // ✅ Correct
    case "notifications/initialized":     // ✅ New: Handle notification
    case "tools/list":                   // ✅ Correct (not "listTools")
    case "tools/call":                   // ✅ Correct (not "callTool")  
    case "prompts/list":                 // ✅ Required (return empty array)
    case "resources/list":               // ✅ Required (return empty array)
}
```

**Key Changes:**
- `listTools` → `tools/list`
- `callTool` → `tools/call`
- Must handle `notifications/initialized` (no response needed)
- Must respond to `prompts/list` and `resources/list` (even if empty)

### 4. Incorrect Initialize Response Format

**Symptoms:**
- Server responds to `initialize` but Claude Desktop stops communication
- No subsequent `tools/list` requests
- Handshake appears to fail silently

**Root Cause:** Missing required fields in initialize response.

**Solution:** Include all required MCP protocol fields:

```csharp
// ❌ Incomplete response
response = BuildResponse(id, new JObject
{
    ["serverInfo"] = new JObject
    {
        ["name"] = "McpServer.DotNet.Demo",
        ["version"] = "1.0.0"
    }
});

// ✅ Complete response
response = BuildResponse(id, new JObject
{
    ["protocolVersion"] = "2025-06-18",  // Required
    ["capabilities"] = new JObject       // Required
    {
        ["tools"] = new JObject()
    },
    ["serverInfo"] = new JObject         // Required
    {
        ["name"] = "McpServer.DotNet.Demo",
        ["version"] = "1.0.0"  
    }
});
```

### 5. Tool Response Format Issues

**Symptoms:**
- Tool executes but Claude Desktop shows formatting errors
- Response appears in logs but not rendered properly

**Root Cause:** Incorrect content format in tool responses.

**Solution:** Use proper content block format:

```csharp
// ❌ Old format
response = BuildResponse(id, new JObject
{
    ["content"] = "✅ Task created: Title"
});

// ✅ Current format
response = BuildResponse(id, new JObject
{
    ["content"] = new JArray
    {
        new JObject
        {
            ["type"] = "text",
            ["text"] = "✅ Task created: Title"
        }
    }
});
```

### 6. File Locking During Development

**Symptoms:**
- Cannot rebuild/republish while testing
- "File is in use" errors during deployment
- Log files become inaccessible

**Solutions:**

#### Use Proper File Sharing:
```csharp
new StreamWriter(new FileStream(logFilePath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
```

#### Stop All Instances Before Rebuild:
```bash
# Kill any running instances
taskkill /f /im McpServer.DotNet.Demo.exe
# Then rebuild
dotnet publish -c Release ...
```

## 🔧 Debugging Tools

### 1. Manual Server Testing
Test your MCP server directly:
```cmd
"C:\Users\username\AppData\Local\ReflexLibs\McpServer.DotNet.Demo\McpServer.DotNet.Demo.exe" --verbose
```

Send manual JSON-RPC requests:
```cmd
echo {"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}} | "path\to\server.exe" --verbose
```

### 2. Log Analysis
Check for this successful handshake sequence:
```
[timestamp] MCP server starting in verbose mode...
[timestamp] Received: {"method":"initialize",...}
[timestamp] Sent response: {"protocolVersion":"2025-06-18",...}  
[timestamp] Received: {"method":"notifications/initialized",...}
[timestamp] Received: {"method":"tools/list",...}
[timestamp] Listing available tools
[timestamp] Sent response: {"tools":[...],...}
```

### 3. Claude Desktop Diagnostics
- Check Claude Desktop version compatibility
- Look for Claude Desktop error logs (if available)
- Test with minimal configuration first

## ✅ Best Practices Checklist

- [ ] Use absolute paths in `claude_desktop_config.json`
- [ ] Implement comprehensive logging with immediate flushing  
- [ ] Handle all required MCP protocol methods
- [ ] Include proper `protocolVersion` and `capabilities` in initialize
- [ ] Use current method names (`tools/list`, `tools/call`, etc.)
- [ ] Return empty arrays for unsupported features (`prompts/list`, `resources/list`)
- [ ] Test manually before deploying
- [ ] Restart Claude Desktop completely after changes
- [ ] Use unique log file names per session
- [ ] Implement proper error handling and responses

## 📞 Still Having Issues?

1. **Enable verbose logging** on both server and client side
2. **Compare logs** against working examples in this repository
3. **Test step-by-step** - start with basic initialize/tools/list handshake
4. **Check MCP specification** for protocol updates
5. **Verify Claude Desktop version** compatibility

Remember: Most issues stem from protocol format mismatches or incomplete handshakes. The logs will show exactly where communication breaks down.