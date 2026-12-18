@echo off
rem ============================================================================
rem  urls.bat - print the URLs of Armada running in minikube, the hosts-file
rem  line they need, and the Harbor and mobile app settings.
rem
rem  Usage:   urls.bat
rem  Environment: MINIKUBE_PROFILE (armada)
rem ============================================================================
setlocal
if "%MINIKUBE_PROFILE%"=="" (set "PROFILE=armada") else (set "PROFILE=%MINIKUBE_PROFILE%")
set "IP=<minikube ip>"
for /f "delims=" %%I in ('minikube -p %PROFILE% ip 2^>nul') do set "IP=%%I"

echo Hosts file (C:\Windows\System32\drivers\etc\hosts) line:
echo   %IP% admiral.armada.test mcp.armada.test dashboard.armada.test proxy.armada.test portal.armada.test
echo   With the docker driver the node IP is not reachable: run "minikube -p %PROFILE% tunnel"
echo   in another terminal and use 127.0.0.1 instead.
echo.
echo Admiral (REST, dashboard)  http://admiral.armada.test/dashboard
echo Admiral MCP                http://mcp.armada.test/mcp
echo Standalone dashboard       http://dashboard.armada.test/dashboard/
echo Onboarding portal          http://portal.armada.test/
echo Proxy                      http://proxy.armada.test/
echo.
echo Harbor on this machine:
echo   ServerLinkUrl  ws://admiral.armada.test/v1.0/harbor/connect
echo   AccessKey      from: armada token create --kind harbor --harbor HARBOR_ID
echo.
echo Without ingress, forward the ports instead (then use 127.0.0.1:7890 and 127.0.0.1:7891):
echo   kubectl --context %PROFILE% -n armada port-forward svc/armada-admiral 7890:7890 7891:7891
echo Mobile app on a phone on the same network: add --address 0.0.0.0 to that command and use
echo   http://^<this machine's LAN address^>:7890 as the server URL.
