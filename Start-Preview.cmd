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
dotnet build --configuration Release "%~dp0server\Lostshard.Server.csproj"
if errorlevel 1 (
    echo The game server could not be built.
    popd
    pause
    exit /b 1
)
set "LOSTSHARD_SOLO_SERVER=%~dp0server\bin\Release\net10.0\Lostshard.Server.exe"
dotnet run --configuration Release --project "%~dp0preview\Lostshard.Preview.csproj" -- %*
set "result=%errorlevel%"
if not "%result%"=="0" pause
popd
exit /b %result%
