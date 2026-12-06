@echo off
setlocal
pushd "%~dp0" || exit /b 1
where dotnet >nul 2>nul
if errorlevel 1 (
    echo Install the .NET 10 SDK, then run this script again.
    popd
    pause
    exit /b 1
)
dotnet run --configuration Release --project "%~dp0server\Lostshard.Server.csproj" -- %*
set "result=%errorlevel%"
if not "%result%"=="0" pause
popd
exit /b %result%
