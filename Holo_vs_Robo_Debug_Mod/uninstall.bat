@echo off
setlocal
set /p "GAME_DIR=Enter the full game folder path: "
if exist "%GAME_DIR%\BepInEx\plugins\HoloVsRoboDebug.dll" (
  del "%GAME_DIR%\BepInEx\plugins\HoloVsRoboDebug.dll"
  echo Removed HoloVsRoboDebug.dll. The original game files were not changed.
) else (
  echo Plugin DLL was not found in BepInEx\plugins.
)
pause