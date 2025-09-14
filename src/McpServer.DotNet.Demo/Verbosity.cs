using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;

namespace McpServer.DotNet.Demo
{
    public enum VerbosityLevel
    {
        Minimal,   // Only key info (Session, OS, Timezone, etc.)
        Normal,    // A reasonable default
        Verbose    // Everything (network, env vars, memory, etc.)
    }
}