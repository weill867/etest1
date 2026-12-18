using System;
using System.Collections;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace HoloVsRoboDebug
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class HoloVsRoboDebugPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "weill867.holovsrobo.debug";
        public const string PluginName = "Holo vs Robo Debug Menu";
        public const string PluginVersion = "0.1.0";

        private ConfigEntry<KeyboardShortcut> _toggleKey;
        private bool _visible;
        private Rect _windowRect = new Rect(24f, 24f, 530f, 620f);
        private Vector2 _scrollPosition;
        private string _counterName = "";
        private string _counterValue = "0";
        private string _status = "Loaded. Press F1 to open the debug menu.";
        private string _gameState = "Unknown";
        private string _money = "Unknown";
        private string _towerCount = "Unknown";
        private float _nextRefreshTime;

        private static readonly BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private void Awake()
        {
            _toggleKey = Config.Bind(
                "General",
                "ToggleMenuKey",
                new KeyboardShortcut(KeyCode.F1),
                "Keyboard shortcut used to open or close the debug menu.");

            Logger.LogInfo(PluginName + " " + PluginVersion + " loaded. No game data is changed automatically.");
            RefreshRuntimeInfo();
        }

        private void Update()
        {
            try
            {
                if (_toggleKey != null && _toggleKey.Value.IsDown())
                    _visible = !_visible;
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Hotkey polling failed: " + ex.Message);
            }

            if (Time.unscaledTime >= _nextRefreshTime)
            {
                RefreshRuntimeInfo();
                _nextRefreshTime = Time.unscaledTime + 1.0f;
            }
        }

        private void OnGUI()
        {
            if (!_visible)
                return;

            _windowRect = GUI.Window(731942, _windowRect, DrawWindow, "Holo vs Robo - Debug Menu");
        }

        private void DrawWindow(int windowId)
        {
            GUILayout.BeginVertical();
            GUILayout.Label("F1: hide menu | Actions are manual; nothing runs automatically.");
            GUILayout.Space(4f);
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("Runtime: " + _gameState + "     Money: " + _money + "     Unlocked towers: " + _towerCount);
            GUILayout.Label("Status: " + _status);
            GUILayout.EndVertical();

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition, GUILayout.Height(465f));

            GUILayout.Label("PROGRESSION");
            DrawActionButton("Unlock all campaign levels and their level-reward towers", UnlockCampaignProgression, 36f);
            DrawActionButton("Save game now", SaveGame, 28f);
            GUILayout.Space(8f);

            GUILayout.Label("MONEY");
            GUILayout.BeginHorizontal();
            DrawActionButton("+1,000", delegate { AddCash(1000); }, 28f);
            DrawActionButton("+10,000", delegate { AddCash(10000); }, 28f);
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);

            GUILayout.Label("COUNTERS");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Name", GUILayout.Width(42f));
            _counterName = GUILayout.TextField(_counterName, GUILayout.Width(190f));
            GUILayout.Label("Value", GUILayout.Width(38f));
            _counterValue = GUILayout.TextField(_counterValue, GUILayout.Width(70f));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawActionButton("Set / create counter", SetCounter, 30f);
            DrawActionButton("Reset counter", ResetCounter, 30f);
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);

            GUILayout.Label("BATTLE CONTROLS (require an active battle)");
            GUILayout.BeginHorizontal();
            DrawActionButton("Pause / resume", TogglePause, 30f);
            DrawActionButton("Toggle fast-forward", ToggleFastForward, 30f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawActionButton("Clear all enemies", ClearAllEnemies, 30f);
            DrawActionButton("Retry current level", RetryCurrentLevel, 30f);
            GUILayout.EndHorizontal();

            GUILayout.EndScrollView();
            GUILayout.Space(4f);
            GUILayout.Label("Prototype: back up your save before progression or money actions.");
            GUILayout.EndVertical();

            GUI.DragWindow(new Rect(0f, 0f, 10000f, 24f));
        }

        private void DrawActionButton(string label, Action action, float height)
        {
            if (GUILayout.Button(label, GUILayout.Height(height)))
                RunAction(label, action);
        }

        private void RunAction(string label, Action action)
        {
            try
            {
                action();
                _status = label + ": completed";
                Logger.LogInfo(_status);
                RefreshRuntimeInfo();
            }
            catch (Exception ex)
            {
                Exception root = ex;
                while (root is TargetInvocationException && root.InnerException != null)
                    root = root.InnerException;

                _status = label + ": ERROR - " + root.Message;
                Logger.LogError(_status + "\n" + root);
            }
        }

        private void UnlockCampaignProgression()
        {
            // Verified in the supplied Assembly-CSharp.dll:
            // LevelMenu.UnlockAll() iterates actual level buttons, updates completion
            // data, and adds each level's configured tower reward.
            InvokeSingleton("LevelMenu", "UnlockAll", Type.EmptyTypes, new object[0]);
            SaveGame();
        }

        private void AddCash(int amount)
        {
            InvokeSingleton("MainManager", "AddCash", new[] { typeof(int) }, new object[] { amount });
            SaveGame();
        }

        private void SetCounter()
        {
            string key = (_counterName ?? "").Trim();
            int value;
            if (key.Length == 0)
                throw new InvalidOperationException("Enter a counter name first.");
            if (!Int32.TryParse(_counterValue, out value))
                throw new InvalidOperationException("Counter value must be a whole number.");

            InvokeSingleton("MainManager", "SetCounter", new[] { typeof(string), typeof(int) }, new object[] { key, value });
            SaveGame();
        }

        private void ResetCounter()
        {
            string key = (_counterName ?? "").Trim();
            if (key.Length == 0)
                throw new InvalidOperationException("Enter a counter name first.");

            InvokeSingleton("MainManager", "ResetCounter", new[] { typeof(string) }, new object[] { key });
            SaveGame();
        }

        private void TogglePause()
        {
            object controller = GetSingleton("GameController");
            FieldInfo stateField = controller.GetType().GetField("gameState", InstanceFlags);
            if (stateField == null)
                throw new MissingFieldException("GameController.gameState was not found.");

            object state = stateField.GetValue(controller);
            string stateName = state == null ? "" : state.ToString();
            string method = String.Equals(stateName, "Paused", StringComparison.OrdinalIgnoreCase)
                ? "UnPauseGame"
                : "PauseGame";

            InvokeOnObject(controller, "GameController", method, Type.EmptyTypes, new object[0]);
        }

        private void ToggleFastForward()
        {
            InvokeSingleton("GameController", "ToggleFastForward", Type.EmptyTypes, new object[0]);
        }

        private void ClearAllEnemies()
        {
            InvokeSingleton("GameController", "KillAllEnemies", Type.EmptyTypes, new object[0]);
        }

        private void RetryCurrentLevel()
        {
            InvokeSingleton("GameController", "RetryLevel", Type.EmptyTypes, new object[0]);
        }

        private void SaveGame()
        {
            InvokeSingleton("MainManager", "SaveFile", Type.EmptyTypes, new object[0]);
        }

        private void RefreshRuntimeInfo()
        {
            _gameState = ReadFieldText("GameController", "gameState", "Not in battle");
            _money = ReadFieldText("MainManager", "currentMoney", "Unavailable");
            _towerCount = ReadCollectionCount("MainManager", "currentUnlockedTowers");
        }

        private string ReadFieldText(string typeName, string fieldName, string fallback)
        {
            try
            {
                object instance = GetSingleton(typeName);
                FieldInfo field = instance.GetType().GetField(fieldName, InstanceFlags);
                if (field == null)
                    return fallback;
                object value = field.GetValue(instance);
                return value == null ? "null" : value.ToString();
            }
            catch
            {
                return fallback;
            }
        }

        private string ReadCollectionCount(string typeName, string fieldName)
        {
            try
            {
                object instance = GetSingleton(typeName);
                FieldInfo field = instance.GetType().GetField(fieldName, InstanceFlags);
                if (field == null)
                    return "Unavailable";
                ICollection collection = field.GetValue(instance) as ICollection;
                return collection == null ? "Unavailable" : collection.Count.ToString();
            }
            catch
            {
                return "Unavailable";
            }
        }

        private static Type FindGameType(string typeName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type found = assemblies[i].GetType(typeName, false);
                if (found != null)
                    return found;
            }
            throw new TypeLoadException("Could not find game type '" + typeName + "'. Is Assembly-CSharp.dll loaded?");
        }

        private static object GetSingleton(string typeName)
        {
            Type type = FindGameType(typeName);
            FieldInfo singletonField = type.GetField("instance", StaticFlags);
            if (singletonField == null)
                throw new MissingFieldException(typeName, "instance");

            object instance = singletonField.GetValue(null);
            if (instance == null)
                throw new InvalidOperationException(typeName + ".instance is not initialized yet. Open the relevant game screen first.");
            return instance;
        }

        private static void InvokeSingleton(string typeName, string methodName, Type[] parameterTypes, object[] arguments)
        {
            object instance = GetSingleton(typeName);
            InvokeOnObject(instance, typeName, methodName, parameterTypes, arguments);
        }

        private static void InvokeOnObject(object instance, string typeName, string methodName, Type[] parameterTypes, object[] arguments)
        {
            MethodInfo method = FindGameType(typeName).GetMethod(methodName, InstanceFlags, null, parameterTypes, null);
            if (method == null)
                throw new MissingMethodException(typeName, methodName);
            method.Invoke(instance, arguments);
        }
    }
}