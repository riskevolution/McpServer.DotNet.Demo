# McpServer.DotNet.Demo

A demonstration MCP (Model Context Protocol) server built with .NET 8, showcasing how to create custom tools for Claude Desktop integration.

## 🎯 Overview

This console application implements a basic MCP server that provides task creation functionality to Claude Desktop. It serves as a foundation for building more complex MCP servers in .NET.

## ✨ Features

- **JSON-RPC 2.0 Communication**: Full MCP protocol implementation
- **Real-time Logging**: Comprehensive session-based logging system
- **Self-contained Deployment**: Single executable with embedded runtime
- **Claude Desktop Integration**: Seamless tool integration
- **Cross-session Debugging**: Unique log files for each connection

## 🛠️ Available Tools

### `createTask`
Creates a new task with a specified title.

**Usage in Claude Desktop:**
> "Create a task called 'Review quarterly reports'"

**Parameters:**
- `title` (string, required): The task title

**Response:**
```
✅ Task created: Review quarterly reports
```

## 🚀 Building and Deployment

### Prerequisites
- .NET 8.0 SDK
- Windows 10/11
- Claude Desktop

### Build Commands

#### Development Build
```bash
dotnet build
```

#### Production Deployment
```bash
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o "%LOCALAPPDATA%\ReflexLibs\McpServer.DotNet.Demo"
```

#### Using Publish Profile
```bash
dotnet publish -p PublishProfile=FolderProfile
```

### Deployment Location
The server deploys to:
```
C:\Users\{username}\AppData\Local\ReflexLibs\McpServer.DotNet.Demo\
├── McpServer.DotNet.Demo.exe    # Main executable
└── logs\                        # Auto-created logs directory
    ├── mcp-20250914-060332-229.log
    └── mcp-20250914-061245-456.log
```

## ⚙️ Configuration

### Claude Desktop Setup
Add to `C:\Users\{username}\AppData\Roaming\Claude\claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "dotnet-demo": {
      "command": "C:\\Users\\{username}\\AppData\\Local\\ReflexLibs\\McpServer.DotNet.Demo\\McpServer.DotNet.Demo.exe",
      "args": ["--verbose"]
    }
  }
}
```

### Command Line Arguments
- `--verbose`: Enable detailed logging (recommended)

### Environment Variables
- Uses `%LOCALAPPDATA%` for deployment path resolution
- Automatically creates required directories

## 📊 Logging System

### Log File Format
```
mcp-{YYYYMMDD-HHMMSS-fff}.log
```

**Example:** `mcp-20250914-060332-229.log`

### Log Content
Each log file contains:
- Server startup information
- Complete JSON-RPC communication
- Request/response pairs with timestamps  
- Error details and debugging information
- Session lifecycle events

### Sample Log Output
```log
[06:03:32.266] MCP server starting in verbose mode... (Session: 20250914-060332-229)
[06:03:32.360] Received: {"method":"initialize","params":{...},"jsonrpc":"2.0","id":0}
[06:03:32.366] Handling method: initialize (ID: 0)
[06:03:32.366] Received initialize request
[06:03:32.386] Sent response: {"jsonrpc":"2.0","id":0,"result":{...}}
[06:03:32.390] Received: {"method":"tools/list","params":{},"jsonrpc":"2.0","id":1}
[06:03:32.390] Handling method: tools/list (ID: 1)
[06:03:32.390] Listing available tools
```

## 🔧 Development

### Project Structure
```
McpServer.DotNet.Demo/
├── src/
│   └── Program.cs                           # Main application logic
├── Properties/
│   └── PublishProfiles/
│       └── FolderProfile.pubxml            # Deployment profile
├── McpServer.DotNet.Demo.csproj            # Project configuration
└── README.md                               # This file
```

### Key Classes and Methods

#### Main Program Flow
```csharp
static void Main(string[] args)
{
    // 1. Parse command line arguments
    // 2. Setup logging system  
    // 3. Start JSON-RPC message loop
    // 4. Handle graceful shutdown
}
```

#### Request Handling
```csharp
private static void HandleRequest(JObject request)
{
    // Route incoming JSON-RPC requests to appropriate handlers
    switch (method)
    {
        case "initialize":           // MCP handshake
        case "notifications/initialized": // Handshake completion
        case "tools/list":           // Return available tools
        case "tools/call":           // Execute tool requests
        case "prompts/list":         // Return available prompts (empty)
        case "resources/list":       // Return available resources (empty)
        case "shutdown":             // Graceful termination
    }
}
```

### Adding New Tools

1. **Update `tools/list` response:**
```csharp
case "tools/list":
    response = BuildResponse(id, new JObject
    {
        ["tools"] = new JArray
        {
            // Existing createTask tool
            new JObject { ... },
            
            // New tool
            new JObject
            {
                ["name"] = "newTool",
                ["description"] = "Description of new tool",
                ["inputSchema"] = new JObject
                {
                    ["type"] = "object",
                    ["properties"] = new JObject
                    {
                        ["param1"] = new JObject { ["type"] = "string" }
                    },
                    ["required"] = new JArray { "param1" }
                }
            }
        }
    });
    break;
```

2. **Add tool implementation in `tools/call`:**
```csharp
case "tools/call":
    string toolName = request["params"]?["name"]?.ToString() ?? "unknown";
    
    if (toolName == "newTool")
    {
        var param1 = request["params"]?["arguments"]?["param1"]?.ToString();
        // Implement tool logic here
        response = BuildResponse(id, new JObject
        {
            ["content"] = new JArray
            {
                new JObject
                {
                    ["type"] = "text", 
                    ["text"] = $"Result: {param1}"
                }
            }
        });
    }
    break;
```

## 🧪 Testing

### Manual Testing
```bash
# Start server manually
"C:\Users\username\AppData\Local\ReflexLibs\McpServer.DotNet.Demo\McpServer.DotNet.Demo.exe" --verbose

# Send test request (in another terminal)
echo {"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}} | "path\to\server.exe" --verbose
```

### Integration Testing
1. Deploy the server
2. Configure Claude Desktop  
3. Restart Claude Desktop
4. Test in conversation: "Create a task called 'Test task'"
5. Check logs for complete request/response cycle

## 🐛 Troubleshooting

### Common Issues

#### Server Not Connecting
- Check absolute paths in `claude_desktop_config.json`
- Verify Claude Desktop restart (close system tray icon)
- Confirm executable exists at specified path

#### Empty Log Files  
- Ensure proper file permissions
- Check disk space availability
- Verify logging initialization

#### Tool Not Available
- Check `tools/list` response format
- Verify proper MCP protocol handshake
- Review initialize response completeness

### Debug Commands
```bash
# Check if server executable exists
dir "%LOCALAPPDATA%\ReflexLibs\McpServer.DotNet.Demo\McpServer.DotNet.Demo.exe"

# Test server startup  
"%LOCALAPPDATA%\ReflexLibs\McpServer.DotNet.Demo\McpServer.DotNet.Demo.exe" --verbose

# Check latest logs
dir "%LOCALAPPDATA%\ReflexLibs\McpServer.DotNet.Demo\logs\" /o:d
```

## 📈 Performance

- **Startup Time**: ~100-200ms
- **Memory Usage**: ~15-30MB (self-contained)
- **File Size**: ~30-50MB (single executable)
- **Response Time**: <10ms for simple tools

## 🔮 Future Enhancements

- [ ] Persistent task storage (JSON/SQLite)
- [ ] Task status updates and completion tracking  
- [ ] Task prioritization and categorization
- [ ] Integration with external task management systems
- [ ] Configuration file support
- [ ] Multi-user task isolation
- [ ] Task scheduling and reminders

## 📄 Dependencies

### Runtime Dependencies (Embedded)
- .NET 8.0 Runtime
- Newtonsoft.Json 13.0.3

### Development Dependencies  
- .NET 8.0 SDK
- Visual Studio 2022 or VS Code

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Add comprehensive logging for new features
4. Test with Claude Desktop integration
5. Update this README with new tools/features
6. Submit a pull request

## 📋 License

MIT License - see LICENSE file for details.