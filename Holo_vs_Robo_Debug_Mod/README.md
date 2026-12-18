# Holo vs Robo Debug Mod — prototype 0.1.0

A reversible BepInEx 5 plugin prototype for the Unity Mono build of Holo vs Robo. It adds an in-game debug panel opened with F1 and uses reflection to call methods already present in the game's Assembly-CSharp.dll.

## Included in this prototype

- Progression: calls the game's existing LevelMenu.UnlockAll() routine. The inspected method iterates actual level buttons, updates level completion data, and adds each level's configured tower reward to the unlocked-tower list. The plugin then calls MainManager.SaveFile().
- Money: add 1,000 or 10,000 using MainManager.AddCash(int), then save.
- Counters: set/create or reset a named counter with MainManager.SetCounter(string, int) and ResetCounter(string), then save.
- Battle: pause/resume, toggle fast-forward, clear enemies, and retry the current level.
- Status: show game state, money, and unlocked tower count when their managers are active.

This first version deliberately does not call MainManager.UnlockTower(TowerName) in a loop. The inspected method also starts a scene transition, so repeatedly calling it would be unsafe. The prototype uses the game's bulk campaign unlock routine instead.

## Safety notes

1. Back up your save before using progression, money, or counter actions. Those buttons deliberately save changes.
2. Actions that require a manager are only available while the relevant game screen or battle is active. If a manager is not initialized, the plugin reports an error instead of guessing.
3. The plugin does not patch or replace Holo vs Robo.exe, UnityPlayer.dll, or Assembly-CSharp.dll.
4. Remove BepInEx/plugins/HoloVsRoboDebug.dll to disable this mod. uninstall.bat removes only that plugin DLL.
5. This is a source prototype. The game has not yet been run with the plugin, so in-game behavior still needs testing.

## BepInEx requirement

The supplied game files indicate a Unity Mono managed build (MonoBleedingEdge and Assembly-CSharp.dll). This project targets BepInEx 5.4.23.6. BepInEx's v5 release page lists this as the latest v5 release on December 19, 2026. Its KeyboardShortcut hotkey support handles games using Unity's newer Input System.

Download the official Windows package matching the game's executable architecture:

- BepInEx 5.4.23.6 Windows x64: https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip
- BepInEx 5.4.23.6 Windows x86: https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x86_5.4.23.6.zip
- Official releases: https://github.com/BepInEx/BepInEx/releases

Run the architecture detector with the full executable path, for example: `powershell -ExecutionPolicy Bypass -File .\detect_game_architecture.ps1 -GameExe "D:\Games\Holo vs Robo\Holo vs Robo.exe"`. It reports whether to use the x86 or x64 package. Extract the matching BepInEx package into the game root, next to Holo vs Robo.exe, then launch the game once so BepInEx creates its folders.

## Build and install locally

Requirements:
- Windows
- .NET 8 SDK
- BepInEx 5 installed in the game root

Run build.bat, enter the folder containing Holo vs Robo.exe, and the script will build the plugin against that installation's BepInEx and Unity assemblies and copy the DLL to BepInEx/plugins.

## GitHub Actions build

The repository workflow .github/workflows/build-holo-debug.yml builds the plugin on Windows using the supplied Managed.rar and BepInEx 5.4.23.6 x64 reference package. The compiled plugin is published as a workflow artifact named HoloVsRoboDebug-Package.

The CI compile uses x64 BepInEx reference assemblies; the plugin itself targets AnyCPU. The BepInEx runtime installation on the user's machine must still match the game's own executable architecture.

## Install the compiled package

Extract HoloVsRoboDebug-Package.zip into the game root. It contains:

    BepInEx/
      plugins/
        HoloVsRoboDebug.dll

Launch the game and press F1. BepInEx logs are written to BepInEx/LogOutput.txt.