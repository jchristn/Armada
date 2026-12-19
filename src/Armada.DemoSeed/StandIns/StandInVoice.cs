namespace Armada.DemoSeed.StandIns
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;

    /// <summary>
    /// Writes what a stand-in says and does in the output format of the CLI it stands in for.
    /// </summary>
    public sealed class StandInVoice
    {
        private readonly string _Harness;
        private readonly bool _Structured;
        private readonly bool _Partial;
        private readonly string? _FinalFile;
        private readonly List<string> _Said = new List<string>();
        private int _Steps = 0;

        /// <summary>
        /// Create the voice.
        /// </summary>
        /// <param name="harness">CLI.</param>
        /// <param name="args">Arguments of the launch, which choose the format.</param>
        public StandInVoice(string harness, string[] args)
        {
            ArgumentNullException.ThrowIfNull(args);
            _Harness = harness ?? throw new ArgumentNullException(nameof(harness));
            _Structured = harness is "mux" or "agy" || args.Contains("--json") || args.Contains("stream-json");
            _Partial = args.Contains("--include-partial-messages");
            int final = Array.IndexOf(args, "--output-last-message");
            _FinalFile = final >= 0 && final + 1 < args.Length ? args[final + 1] : null;
        }

        /// <summary>
        /// Start.
        /// </summary>
        public void Begin()
        {
            if (!_Structured) return;
            switch (_Harness)
            {
                case "claude": Write(new { type = "system", subtype = "init", session_id = Guid.NewGuid().ToString(), model = "stand-in" }); break;
                case "codex": Write(new { type = "thread.started", thread_id = Guid.NewGuid().ToString() }); Write(new { type = "turn.started" }); break;
                case "mux": Write(new { contractVersion = 2, eventType = "run_started", model = "stand-in" }); break;
                default: Write(new { @event = "init", init = new { } }); break;
            }
        }

        /// <summary>
        /// Say something. All of it together is the final message.
        /// </summary>
        /// <param name="text">Text.</param>
        public void Say(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            string part = _Said.Count == 0 ? text : "\n" + text;
            _Said.Add(text);
            if (!_Structured)
            {
                Console.WriteLine(text);
                return;
            }

            switch (_Harness)
            {
                case "claude":
                    if (_Partial) Write(new { type = "stream_event", @event = new { type = "content_block_delta", index = 0, delta = new { type = "text_delta", text = part } } });
                    Write(new { type = "assistant", message = new { role = "assistant", content = new object[] { new { type = "text", text } } } });
                    break;
                case "codex": Write(new { type = "item.completed", item = new { id = "item_" + (++_Steps), type = "agent_message", text } }); break;
                case "mux": Write(new { contractVersion = 2, eventType = "assistant_text", text = part }); break;
                default: Write(new { @event = "step_update", step_update = new { step_index = 1, state = "ACTIVE", step_type = "agent_response", text_delta = part } }); break;
            }
        }

        /// <summary>
        /// Show a tool call that was made.
        /// </summary>
        /// <param name="tool">Tool.</param>
        /// <param name="arguments">Arguments as JSON.</param>
        /// <param name="answer">Answer.</param>
        /// <param name="ok">Whether it succeeded.</param>
        public void Called(string tool, string arguments, string answer, bool ok)
        {
            if (!_Structured) return;
            string id = "call_" + (++_Steps);
            switch (_Harness)
            {
                case "claude":
                    JsonNode? input = JsonNode.Parse(arguments);
                    if (_Partial) Write(new { type = "stream_event", @event = new { type = "content_block_start", index = 1, content_block = new { type = "tool_use", id, name = "mcp__armada__" + tool, input } } });
                    Write(new { type = "assistant", message = new { role = "assistant", content = new object[] { new { type = "tool_use", id, name = "mcp__armada__" + tool, input } } } });
                    Write(new { type = "user", message = new { role = "user", content = new object[] { new { type = "tool_result", tool_use_id = id, content = answer, is_error = !ok } } } });
                    break;
                case "codex":
                    Write(new { type = "item.started", item = new { id, type = "mcp_tool_call", server = "armada", tool, status = "in_progress" } });
                    Write(new { type = "item.completed", item = new { id, type = "mcp_tool_call", server = "armada", tool, status = ok ? "completed" : "failed" } });
                    break;
                case "mux":
                    Write(new { contractVersion = 2, eventType = "tool_call_proposed", toolCall = new { id, name = tool, arguments } });
                    Write(new { contractVersion = 2, eventType = "tool_call_completed", toolCallId = id, toolName = tool, elapsedMs = 40, result = new { toolCallId = id, success = ok, content = answer } });
                    break;
                default: break;
            }
        }

        /// <summary>
        /// Finish: write the final message and the usage.
        /// </summary>
        public void End()
        {
            string final = String.Join("\n", _Said);
            if (_FinalFile != null) File.WriteAllText(_FinalFile, final);
            if (!_Structured) return;
            switch (_Harness)
            {
                case "claude":
                    Write(new { type = "result", subtype = "success", is_error = false, duration_ms = 2400, total_cost_usd = 0.0, usage = new { input_tokens = 0, cache_read_input_tokens = 0, cache_creation_input_tokens = 0, output_tokens = 0 }, result = final });
                    break;
                case "codex": Write(new { type = "turn.completed", usage = new { input_tokens = 0, cached_input_tokens = 0, output_tokens = 0 } }); break;
                case "mux": Write(new { contractVersion = 2, eventType = "run_completed", status = "completed", usage = new { inputTokens = 0, outputTokens = 0, totalTokens = 0 } }); break;
                default: Write(new { @event = "result", result = new { status = "SUCCESS", response = final, num_turns = 1 } }); break;
            }
        }

        private static void Write(object line)
        {
            Console.WriteLine(JsonSerializer.Serialize(line));
        }
    }
}
