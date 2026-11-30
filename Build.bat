@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>&1
if errorlevel 1 (
    echo ERROR: .NET SDK 10 is required to build RimWorld Debug Tools.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

dotnet --list-sdks | findstr /R "^10\." >nul
if errorlevel 1 (
    echo ERROR: .NET SDK 10 was not found.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

set "MOD_ROOT=%~dp0"
set "GAME_ROOT=%~dp0..\.."
if defined RIMWORLD_DIR set "GAME_ROOT=%RIMWORLD_DIR%"
if not exist "%GAME_ROOT%\Assembly-CSharp.dll" (
    echo ERROR: Could not find "%GAME_ROOT%\Assembly-CSharp.dll".
    echo Set GameRoot when invoking dotnet build if your game is installed elsewhere.
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

if not exist "%GAME_ROOT%\UnityStubs.dll" (
    echo ERROR: Could not find "%GAME_ROOT%\UnityStubs.dll".
    set "BUILD_EXIT_CODE=1"
    goto :finish
)

dotnet build "%~dp0Source\RimWorldDebugTools.csproj" --configuration Release --nologo /p:GameRoot="%GAME_ROOT%"
set "BUILD_EXIT_CODE=%ERRORLEVEL%"

if "%BUILD_EXIT_CODE%"=="0" (
    echo.
    echo Build succeeded: "%MOD_ROOT%1.7\Assemblies\RimWorldDebugTools.dll"
)

:finish
if not "%BUILD_EXIT_CODE%"=="0" echo Build failed with exit code %BUILD_EXIT_CODE%.
exit /b %BUILD_EXIT_CODE%
