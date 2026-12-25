@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 (
    echo Install the .NET 10 SDK with: winget install Microsoft.DotNet.SDK.10
    exit /b 1
)
dotnet run --project "%~dp00xVOID.csproj" -- %*
exit /b %errorlevel%
