namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Diagnostics;
    using System.IO;
    using SyslogLogging;
    using Armada.Core;
    using Armada.Core.ApiSurface;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using Armada.Server.WebSocket;

    /// <summary>
    /// Checks that a captain's runtime can reach its model before work is assigned: CLI runtimes, API endpoints and
    /// Mux hosts. Split from AgentLifecycleHandler (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class AgentModelValidator
    {
        #region Private-Members

        private readonly string _Header = "[AgentModelValidator] ";
        private readonly AgentLifecycleHandler _Handler;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal AgentModelValidator(AgentLifecycleHandler admiral)
        {
            _Handler = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Validate that the captain's configured model can be launched by its runtime.
        /// Returns null if validation succeeds, otherwise an error message.
        /// </summary>
        /// <param name="captain">Captain to validate.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null if valid, otherwise an error message.</returns>
        public async Task<string?> ValidateCaptainModelAsync(Captain captain, CancellationToken token = default)
        {
            CaptainModelValidationFailure? failure = await ValidateCaptainModelDetailedAsync(captain, token).ConfigureAwait(false);
            return failure?.Message;
        }

        /// <summary>
        /// Validate that the captain's configured model can be launched by its runtime, returning a typed failure
        /// (machine-readable reason plus message) or null when valid.
        /// </summary>
        /// <param name="captain">Captain to validate.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null if valid, otherwise the failure.</returns>
        public Task<CaptainModelValidationFailure?> ValidateCaptainModelDetailedAsync(Captain captain, CancellationToken token = default)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (captain.Runtime == AgentRuntimeEnum.ApiEndpoint)
                return ValidateApiEndpointCaptainAsync(captain, token);
            if (captain.Runtime == AgentRuntimeEnum.Mux)
                return ValidateMuxCaptainAsync(captain, token);
            return ValidateModelDetailedCoreAsync(captain.Runtime, captain.Model, captain, token);
        }

        /// <summary>
        /// Validate an API-endpoint captain: it must reference an existing, enabled, Inference-kind model
        /// endpoint. Returns null when valid, otherwise a human-readable error.
        /// </summary>
        /// <param name="captain">Captain to validate.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="forMission">Require tool execution for mission bootstrap; plain-chat validation remains permissive.</param>
        /// <returns>Null when valid, otherwise an error message.</returns>
        internal async Task<CaptainModelValidationFailure?> ValidateApiEndpointCaptainAsync(Captain captain, CancellationToken token = default, bool forMission = false)
        {
            if (String.IsNullOrEmpty(captain.ModelEndpointId))
                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.EndpointRequired, "An API-endpoint captain must reference an inference model endpoint. Choose one under Configuration > Endpoints.");

            ModelEndpoint? endpoint = await _Handler.Database.ModelEndpoints.ReadAsync(captain.ModelEndpointId, token).ConfigureAwait(false);
            if (endpoint == null)
                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.EndpointNotFound, "The referenced model endpoint (" + captain.ModelEndpointId + ") does not exist.");
            if (endpoint.Kind != ModelEndpointKindEnum.Inference)
                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.EndpointNotInference, "The referenced model endpoint '" + endpoint.Name + "' is an " + endpoint.Kind + " endpoint; an API-endpoint captain requires an Inference endpoint.");
            if (!endpoint.Enabled)
                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.EndpointDisabled, "The referenced model endpoint '" + endpoint.Name + "' is disabled. Enable it or choose another.");

            if (forMission && (!endpoint.InferenceOptions.ToolsEnabled || endpoint.InferenceOptions.AllowedTools?.Count == 0))
                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.EndpointNotToolEnabled,
                    "This API endpoint cannot run an Armada mission because tool calls are disabled or its allowed-tool list is empty. "
                    + "Missions need tools to read local instructions and perform their assigned work. In Configuration > Endpoints, "
                    + "enable tool calls and allow the tools needed by the mission (or leave the allowlist unrestricted), then restart the mission. "
                    + "Plain Ask Armada chats may keep tools disabled.");

            return null;
        }

        /// <summary>
        /// Validate that the given runtime can start with the requested model.
        /// Returns null if validation succeeds, otherwise an error message.
        /// </summary>
        /// <param name="runtimeType">Runtime to validate.</param>
        /// <param name="model">Model to validate.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null if valid, otherwise an error message.</returns>
        public async Task<string?> ValidateModelAsync(AgentRuntimeEnum runtimeType, string? model, CancellationToken token = default)
        {
            CaptainModelValidationFailure? failure = await ValidateModelDetailedAsync(runtimeType, model, token).ConfigureAwait(false);
            return failure?.Message;
        }

        /// <summary>
        /// Validate that the given runtime can start with the requested model, returning a typed failure or null.
        /// </summary>
        /// <param name="runtimeType">Runtime to validate.</param>
        /// <param name="model">Model to validate.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null if valid, otherwise the failure.</returns>
        public Task<CaptainModelValidationFailure?> ValidateModelDetailedAsync(AgentRuntimeEnum runtimeType, string? model, CancellationToken token = default)
        {
            return ValidateModelDetailedCoreAsync(runtimeType, model, null, token);
        }

        internal async Task<CaptainModelValidationFailure?> ValidateModelDetailedCoreAsync(AgentRuntimeEnum runtimeType, string? model, Captain? captain, CancellationToken token)
        {
            if (String.IsNullOrEmpty(model))
                return null;

            string validationDirectory = Path.Combine(Path.GetTempPath(), "armada-model-validation-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(validationDirectory);

            Armada.Runtimes.Interfaces.IAgentRuntime runtime;
            bool remoteValidation = false;
            try
            {
                if (captain == null)
                {
                    runtime = _Handler.HostProcessExecutor.CreateRuntime(runtimeType);
                }
                else
                {
                    CaptainLaunchRouter router = new CaptainLaunchRouter(_Handler.Settings, _Handler.RuntimeFactory, _Handler.HarborConnections, _Handler.EndpointResolver, _Handler.Logging);
                    CaptainLaunchTarget target = await router.SelectAsync(new CaptainLaunchContext(captain, "model validation")
                    {
                        TenantId = captain.TenantId,
                        UserId = captain.UserId,
                        AllowScratchWorkingDirectory = true
                    }, token).ConfigureAwait(false);
                    runtime = target.Runtime;
                    remoteValidation = target.IsRemote;
                }
            }
            catch (OperationCanceledException)
            {
                try { Directory.Delete(validationDirectory, true); } catch { }
                throw;
            }
            catch (Exception ex)
            {
                try { Directory.Delete(validationDirectory, true); } catch { }
                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.RuntimeUnavailable, "Unable to create runtime " + runtimeType + " for model validation: " + ex.Message);
            }

            object outputLock = new object();
            System.Text.StringBuilder output = new System.Text.StringBuilder();
            TaskCompletionSource<int?> exitSource = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
            runtime.OnOutputReceived += (processId, line) =>
            {
                lock (outputLock)
                {
                    if (output.Length < 4096)
                    {
                        output.AppendLine(line);
                    }
                }
            };
            runtime.OnProcessExited += (processId, exitCode) => exitSource.TrySetResult(exitCode);

            int? processId = null;

            try
            {
                if (!remoteValidation)
                    await InitializeValidationWorkspaceAsync(runtimeType, validationDirectory, token).ConfigureAwait(false);

                await Armada.Runtimes.Logins.RuntimeLoginBinding.BindAsync(runtime, captain, _Handler.RuntimeFactory.LoginResolver, token).ConfigureAwait(false);
                processId = await runtime.StartAsync(
                    remoteValidation ? String.Empty : validationDirectory,
                    "Respond with the single word OK.",
                    model: model,
                    captain: captain,
                    token: token).ConfigureAwait(false);

                Task completedTask = await Task.WhenAny(
                    exitSource.Task,
                    Task.Delay(_Handler.ModelValidationTimeout, token)).ConfigureAwait(false);

                if (completedTask == exitSource.Task)
                {
                    int? exitCode = await exitSource.Task.ConfigureAwait(false);
                    if (!exitCode.HasValue || exitCode.Value == 0)
                    {
                        return null;
                    }

                    string? details;
                    lock (outputLock)
                    {
                        details = ExtractModelValidationError(output.ToString());
                    }

                    if (!String.IsNullOrEmpty(details))
                    {
                        return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.ModelRejected, "Model '" + model + "' failed validation for runtime " + runtimeType + ": " + details);
                    }

                    return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.ModelRejected, "Model '" + model + "' failed validation for runtime " + runtimeType + " with exit code " + exitCode.Value + ".");
                }

                token.ThrowIfCancellationRequested();

                string? timeoutDetails;
                lock (outputLock)
                {
                    timeoutDetails = ExtractModelValidationError(output.ToString());
                }

                string timeoutMessage =
                    "Model '" + model + "' failed validation for runtime " + runtimeType +
                    ": validation timed out after " + _Handler.ModelValidationTimeout.TotalSeconds.ToString("0") + " seconds.";

                if (!String.IsNullOrEmpty(timeoutDetails))
                {
                    timeoutMessage += " " + timeoutDetails;
                }

                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.TimedOut, timeoutMessage);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (CaptainLaunchRouter.TryDescribeFailure(ex, out string launchError, out _))
                    return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.RuntimeUnavailable, launchError);
                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.ModelRejected, "Model '" + model + "' failed validation for runtime " + runtimeType + ": " + ex.Message);
            }
            finally
            {
                if (processId.HasValue)
                {
                    try
                    {
                        await runtime.StopAsync(processId.Value, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch { }
                }

                try { Directory.Delete(validationDirectory, true); } catch { }
            }
        }

        internal async Task<CaptainModelValidationFailure?> ValidateMuxCaptainAsync(Captain captain, CancellationToken token)
        {
            MuxCaptainOptions? options;
            try
            {
                options = CaptainRuntimeOptions.GetMuxOptions(captain);
            }
            catch (Exception ex)
            {
                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.InvalidRuntimeOptions, "Mux runtime options are invalid JSON: " + ex.Message);
            }

            RemovedNotice? removed = RemovedMuxConfigDirectory.Refusal(captain);
            if (removed != null) return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.InvalidRuntimeOptions, removed.ToMessage());

            if (options == null)
            {
                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.NamedEndpointRequired, "Mux captains require runtime options containing at least a named endpoint.");
            }

            if (String.IsNullOrWhiteSpace(options.Endpoint))
            {
                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.NamedEndpointRequired, "Mux captains require a named endpoint.");
            }

            // Mux runs next to the Harbor that will run this captain, so probe that mux, not one on the Admiral host.
            MuxHost host = await _Handler.MuxHosts.ResolveAsync(captain.TenantId, captain.UserId, null, captain, token).ConfigureAwait(false);
            if (host.Executor == null)
            {
                // Saving a captain must not require the developer's machine to be online; the launch checks again.
                _Handler.Logging.Warn(_Header + "skipping mux validation for captain " + captain.Id + ": " + host.Error);
                return null;
            }

            try
            {
                string? loginDirectory = await MuxProbeDirectory.ResolveAsync(_Handler.Database, captain, host.IsRemote, token).ConfigureAwait(false);
                MuxProbeResult probe = await new MuxCliService(_Handler.Logging, host.Executor).ProbeAsync(captain, host.WorkingDirectory, loginDirectory, token).ConfigureAwait(false);
                if (!MuxCliService.SupportsContractVersion(probe.ContractVersion))
                {
                    return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.UnsupportedContractVersion, "Mux returned structured output contract version " + probe.ContractVersion +
                        ", but Armada supports versions " + MuxCliService.MinimumContractVersion + " to " + MuxCliService.MaximumContractVersion + ".");
                }

                if (!probe.Success)
                {
                    string error = !String.IsNullOrWhiteSpace(probe.ErrorMessage)
                        ? probe.ErrorMessage
                        : "Mux probe failed with error code " + (String.IsNullOrWhiteSpace(probe.ErrorCode) ? "unknown" : probe.ErrorCode) + ".";
                    return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.EndpointProbeFailed, "Mux endpoint '" + options.Endpoint + "' failed validation" + MuxHostSuffix(host) + ": " + error);
                }

                if (!probe.ToolsEnabled || probe.EffectiveToolCount <= 0)
                {
                    return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.EndpointNotToolEnabled, "Mux endpoint '" + options.Endpoint + "' is not tool-enabled for Armada missions.");
                }

                return null;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return CaptainModelValidationFailure.Create(CaptainModelValidationFailureEnum.EndpointProbeFailed, "Mux endpoint '" + options.Endpoint + "' failed validation" + MuxHostSuffix(host) + ": " + ex.Message);
            }
        }

        internal static string MuxHostSuffix(MuxHost host)
        {
            return host.IsRemote ? " on Harbor " + host.HarborId : " on the Admiral host";
        }

        internal static string? ExtractModelValidationError(string output)
        {
            if (String.IsNullOrWhiteSpace(output))
                return null;

            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (String.IsNullOrEmpty(line))
                    continue;

                if (line.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("invalid", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("unknown", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("unavailable", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    line.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return line;
                }
            }

            return lines[lines.Length - 1].Trim();
        }

        internal static async Task InitializeValidationWorkspaceAsync(AgentRuntimeEnum runtimeType, string workingDirectory, CancellationToken token)
        {
            if (runtimeType != AgentRuntimeEnum.Codex)
                return;

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "git",
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            startInfo.ArgumentList.Add("init");
            startInfo.ArgumentList.Add("--quiet");
            Armada.Core.Services.GitProcessEnvironment.Apply(startInfo);

            using (Process process = new Process { StartInfo = startInfo })
            {
                if (!process.Start())
                    throw new InvalidOperationException("Failed to initialize temporary validation repository.");

                await process.WaitForExitAsync(token).ConfigureAwait(false);
                if (process.ExitCode == 0)
                    return;

                string stderr = await process.StandardError.ReadToEndAsync().ConfigureAwait(false);
                string stdout = await process.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
                string details = !String.IsNullOrWhiteSpace(stderr) ? stderr.Trim() : stdout.Trim();
                if (String.IsNullOrWhiteSpace(details))
                    details = "git init exited with code " + process.ExitCode + ".";

                throw new InvalidOperationException("Failed to initialize temporary validation repository: " + details);
            }
        }

        #endregion
    }
}
