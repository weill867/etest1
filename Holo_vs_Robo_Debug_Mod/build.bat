@echo off
setlocal
set "SCRIPT_DIR=%~dp0"
echo Holo vs Robo Debug Mod - local build and install
set /p "GAME_DIR=Enter the full game folder path (folder containing Holo vs Robo.exe): "
if not exist "%GAME_DIR%\Holo vs Robo.exe" (
  echo ERROR: Could not find "%GAME_DIR%\Holo vs Robo.exe".
  pause
  exit /b 1
)
set "BEP_DIR=%GAME_DIR%\BepInEx\core"
set "UNITY_DIR=%GAME_DIR%\Holo vs Robo_Data\Managed"
if not exist "%BEP_DIR%\BepInEx.dll" (
  echo ERROR: BepInEx is not installed. Install BepInEx 5 first, then run this again.
  pause
  exit /b 1
)
if not exist "%UNITY_DIR%\UnityEngine.CoreModule.dll" (
  echo ERROR: Could not find the game's Managed folder at:
  echo "%UNITY_DIR%"
  pause
  exit /b 1
)
where dotnet >nul 2>nul
if errorlevel 1 (
  echo ERROR: .NET 8 SDK is required to build this plugin.
  pause
  exit /b 1
)

dotnet build "%SCRIPT_DIR%HoloVsRoboDebug.csproj" --configuration Release -p:BepInExDir="%BEP_DIR%" -p:UnityManagedDir="%UNITY_DIR%"
if errorlevel 1 (
  echo Build failed. See the compiler errors above.
  pause
  exit /b 1
)

if not exist "%GAME_DIR%\BepInEx\plugins" mkdir "%GAME_DIR%\BepInEx\plugins"
copy /Y "%SCRIPT_DIR%bin\Release\netstandard2.0\HoloVsRoboDebug.dll" "%GAME_DIR%\BepInEx\plugins\HoloVsRoboDebug.dll" >nul
if errorlevel 1 (
  echo ERROR: Build succeeded but plugin copy failed.
  pause
  exit /b 1
)
echo.
echo Installed: "%GAME_DIR%\BepInEx\plugins\HoloVsRoboDebug.dll"
echo Launch the game and press F1 to open the menu.
pause