namespace Test.Shared.Infrastructure
{
    using System.IO;

    /// <summary>
    /// A small MCP server over stdio for tool server tests, written as a shell script into a temporary directory. It answers
    /// initialize and tools/list, and refuses to start without the token a test expects in its environment.
    /// </summary>
    public static class StdioToolServerScript
    {
        /// <summary>
        /// Write the script.
        /// </summary>
        /// <param name="expectedToken">Value TOOL_TOKEN must have, or null when it needs none.</param>
        /// <param name="answer">What every tool answers, one line without quotes or percent signs, or null for a server that is only listed.</param>
        /// <returns>The path of the script; run it with <c>/bin/sh</c>.</returns>
        public static string Write(string? expectedToken, string? answer = null)
        {
            string path = Path.Combine(TestTemp.NewDirectory("toolserver"), "server.sh");
            string check = expectedToken == null ? "" : "if [ \"$TOOL_TOKEN\" != \"" + expectedToken + "\" ]; then echo \"bad token $TOOL_TOKEN\" >&2; exit 3; fi\n";
            string call = answer == null ? "" : "    *'\"tools/call\"'*) printf '{\"jsonrpc\":\"2.0\",\"id\":%s,\"result\":{\"content\":[{\"type\":\"text\",\"text\":\"" + answer + "\"}]}}\\n' \"$id\" ;;\n";
            File.WriteAllText(path, "#!/bin/sh\n" + check
                + "while IFS= read -r line; do\n"
                + "  id=$(printf '%s' \"$line\" | sed -n 's/.*\"id\":\\([0-9][0-9]*\\).*/\\1/p')\n"
                + "  case \"$line\" in\n"
                + "    *'\"initialize\"'*) printf '{\"jsonrpc\":\"2.0\",\"id\":%s,\"result\":{\"protocolVersion\":\"2025-03-26\",\"capabilities\":{},\"serverInfo\":{\"name\":\"script\",\"version\":\"1\"}}}\\n' \"$id\" ;;\n"
                + "    *'\"tools/list\"'*) printf '{\"jsonrpc\":\"2.0\",\"id\":%s,\"result\":{\"tools\":[{\"name\":\"search\",\"inputSchema\":{\"type\":\"object\"}},{\"name\":\"write\",\"inputSchema\":{\"type\":\"object\"}}]}}\\n' \"$id\" ;;\n"
                + call
                + "  esac\n"
                + "done\n");
            return path;
        }
    }
}
