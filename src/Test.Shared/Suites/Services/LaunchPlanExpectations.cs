namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What <see cref="LaunchPlanSuite"/> expects each launch to be handed, by case id. Change an entry only when a captain
    /// is meant to be launched with something else.
    /// </summary>
    internal static class LaunchPlanExpectations
    {
        #region Private-Members

        private static readonly Dictionary<string, string> _Expected = new Dictionary<string, string>
        {
            ["harbor_antigravity"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "Antigravity",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1"
                  },
                  "AutoApprove": true,
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": false,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": false,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build"
                }
                """,
            ["harbor_api_architect_timed"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "ApiEndpoint",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_MCP_TOOL_SCOPE": "get_handoff_artifact,search_memory,mission_status,update_vessel_context,voyage_status,armada_submit_plan",
                    "ARMADA_FIRST_RESPONSE_TIMEOUT_MS": "45000",
                    "ARMADA_SUBMIT_TOOL": "armada_submit_plan",
                    "ARMADA_SUBMIT_DUTY": "Plan"
                  },
                  "InferenceEndpoint": {
                    "Name": "launch-plan-endpoint",
                    "Provider": "OpenAICompatible",
                    "Kind": "Inference",
                    "BaseUrl": "http://localhost:1",
                    "Model": "endpoint-model",
                    "TimeoutMs": 120000,
                    "InferenceOptions": {
                      "ToolsEnabled": true,
                      "ReadOnlyTools": false,
                      "McpToolsEnabled": true,
                      "MaxIterations": 100,
                      "RequireHarbor": false,
                      "StreamingMode": "Off",
                      "Streaming": false
                    },
                    "Enabled": true,
                    "AuthType": "ProviderDefault",
                    "Headers": []
                  },
                  "AutoApprove": true,
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": false,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": false,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Architect",
                    "EmployeeName": "Architect",
                    "Duty": "Plan",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Architect",
                  "Duty": "Plan"
                }
                """,
            ["harbor_apiendpoint"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "ApiEndpoint",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1",
                    "ARMADA_MCP_TOOL_SCOPE": "get_handoff_artifact,search_memory,mission_status,update_vessel_context,armada_submit_result",
                    "ARMADA_SUBMIT_TOOL": "armada_submit_result",
                    "ARMADA_SUBMIT_DUTY": "Build"
                  },
                  "InferenceEndpoint": {
                    "Name": "launch-plan-endpoint",
                    "Provider": "OpenAICompatible",
                    "Kind": "Inference",
                    "BaseUrl": "http://localhost:1",
                    "Model": "endpoint-model",
                    "TimeoutMs": 120000,
                    "InferenceOptions": {
                      "ToolsEnabled": true,
                      "ReadOnlyTools": false,
                      "McpToolsEnabled": true,
                      "MaxIterations": 100,
                      "RequireHarbor": false,
                      "StreamingMode": "Off",
                      "Streaming": false
                    },
                    "Enabled": true,
                    "AuthType": "ProviderDefault",
                    "Headers": []
                  },
                  "AutoApprove": true,
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": false,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": false,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build"
                }
                """,
            ["harbor_approve_in_armada"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "ClaudeCode",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1"
                  },
                  "AutoApprove": false,
                  "RuntimeOptionsJson": "{\"autoApprove\":false}",
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "ApproveInArmada",
                  "PermissionPromptTimeoutSeconds": 600,
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": true,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": true,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build"
                }
                """,
            ["harbor_claudecode"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "ClaudeCode",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1"
                  },
                  "AutoApprove": true,
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": true,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": true,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build"
                }
                """,
            ["harbor_codex"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "Codex",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1"
                  },
                  "AutoApprove": true,
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": true,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": true,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build"
                }
                """,
            ["harbor_cursor"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "Cursor",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1"
                  },
                  "AutoApprove": true,
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": false,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": false,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build"
                }
                """,
            ["harbor_gemini"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "Gemini",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1"
                  },
                  "AutoApprove": true,
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": false,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": false,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build"
                }
                """,
            ["harbor_login"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "Codex",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1"
                  },
                  "AutoApprove": true,
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": true,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": true,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build",
                  "LoginId": "rlg_launch_plan",
                  "LoginMode": "ConfigDirectory",
                  "LoginConfigDirectory": "/srv/logins/launch-plan"
                }
                """,
            ["harbor_mux"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "Mux",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1"
                  },
                  "AutoApprove": true,
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": true,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": true,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build"
                }
                """,
            ["harbor_no_token"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "ClaudeCode",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1"
                  },
                  "AutoApprove": true,
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": true,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": true,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build"
                }
                """,
            ["harbor_opencode"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "OpenCode",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1"
                  },
                  "AutoApprove": true,
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": false,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": false,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build"
                }
                """,
            ["harbor_pi"] =
                """
                {
                  "JobId": "<job>",
                  "Runtime": "Pi",
                  "WorkingDirectory": "<root>/worktree",
                  "JobKind": "Mission",
                  "MissionId": "<mission>",
                  "CaptainId": "<captain>",
                  "Model": "captain-model",
                  "Prompt": "<prompt>",
                  "PromptViaStdin": true,
                  "Arguments": [],
                  "Environment": {
                    "ARMADA_REQUIRES_COMPLETION_LINE": "1"
                  },
                  "AutoApprove": true,
                  "McpSessionToken": "<token>",
                  "CliPermissionPolicy": "Bypass",
                  "ScratchWorkingDirectory": false,
                  "StreamJsonOutput": true,
                  "ShowThinking": false,
                  "ReturnFinalMessage": true,
                  "ReturnProviderErrors": true,
                  "StructuredProgress": true,
                  "Display": {
                    "MissionTitle": "Launch plan mission",
                    "VesselName": "launch-plan-vessel",
                    "VoyageId": "<voyage>",
                    "VoyageTitle": "Launch plan voyage",
                    "VoyagePosition": 1,
                    "VoyageMissionCount": 1,
                    "CaptainName": "launch-plan-captain",
                    "CaptainModel": "captain-model",
                    "Stage": "Worker",
                    "EmployeeName": "Worker",
                    "Duty": "Build",
                    "BranchName": "armada/launch-plan"
                  },
                  "EmployeeName": "Worker",
                  "Duty": "Build"
                }
                """,
            ["local_antigravity"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                """,
            ["local_api_architect_timed"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                captain.options: {"autoApprove":false}
                isolateLaunch: False
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_FIRST_RESPONSE_TIMEOUT_MS: 45000
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_TOOL_SCOPE: get_handoff_artifact,search_memory,mission_status,update_vessel_context,voyage_status,armada_submit_plan
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_SUBMIT_DUTY: Plan
                env.ARMADA_SUBMIT_TOOL: armada_submit_plan
                shellPolicy: ApproveInArmada
                permissionPrompt: True
                """,
            ["local_api_custom_employee"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: False
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_TOOL_SCOPE: get_handoff_artifact,search_memory,mission_status,update_vessel_context
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                shellPolicy: Bypass
                permissionPrompt: True
                """,
            ["local_api_isolated_no_token"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOOL_SCOPE: get_handoff_artifact,search_memory,mission_status,update_vessel_context,armada_submit_result
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                env.ARMADA_SUBMIT_DUTY: Build
                env.ARMADA_SUBMIT_TOOL: armada_submit_result
                shellPolicy: Bypass
                permissionPrompt: True
                """,
            ["local_apiendpoint"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: False
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_TOOL_SCOPE: get_handoff_artifact,search_memory,mission_status,update_vessel_context,armada_submit_result
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                env.ARMADA_SUBMIT_DUTY: Build
                env.ARMADA_SUBMIT_TOOL: armada_submit_result
                shellPolicy: Bypass
                permissionPrompt: True
                """,
            ["local_approve_in_armada"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                captain.options: {"autoApprove":false}
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                permissionPromptTool: mcp__armada__cli_permission_prompt
                permissionPromptTimeout: 600
                """,
            ["local_bypass"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                approvalMode: dangerous
                """,
            ["local_claudecode"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                """,
            ["local_codex"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                approvalMode: dangerous
                """,
            ["local_cursor"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                """,
            ["local_gemini"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                """,
            ["local_isolated"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: True
                mcpAllowWorkingDirectoryFiles: False
                """,
            ["local_isolated_no_token"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: True
                """,
            ["local_login"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                login: rlg_launch_plan
                """,
            ["local_mux"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                """,
            ["local_no_token"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: False
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: True
                """,
            ["local_opencode"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                """,
            ["local_pi"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                """,
            ["local_run_approval_timeout"] =
                """
                workingDirectory: <root>/worktree
                model: captain-model
                captain: <captain>
                captain.options: {"autoApprove":false}
                isolateLaunch: True
                mcpPort: 7891
                showThinking: False
                log: <root>/logs/missions/<mission>.log
                finalMessage: <root>/logs/final-messages/<mission>.txt
                env.ARMADA_MCP_TOKEN: <token>
                env.ARMADA_MCP_URL: http://localhost:7891/mcp
                env.ARMADA_REQUIRES_COMPLETION_LINE: 1
                structuredProgress: True
                mcpHost: localhost
                mcpSessionToken: <token>
                mcpTokenWithFullIsolation: False
                mcpAllowWorkingDirectoryFiles: False
                permissionPromptTool: mcp__armada__cli_permission_prompt
                permissionPromptTimeout: 45
                """
        };

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The expected launch of a case.
        /// </summary>
        /// <param name="caseId">Case id.</param>
        /// <returns>The expected text, with "\n" line endings.</returns>
        internal static string For(string caseId)
        {
            return _Expected[caseId].Replace("\r\n", "\n", StringComparison.Ordinal);
        }

        #endregion
    }
}
