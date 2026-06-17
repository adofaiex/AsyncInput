using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityModManagerNet;
using AsyncInput.Platform;

namespace AsyncInput
{
    public static partial class Main
    {
        internal static UnityModManager.ModEntry ModEntry;
        internal static IInputProvider Provider;
        private static Harmony _harmony;
        private static bool _modEnabled;
        private static bool _hookActive;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            ModEntry = modEntry;
            modEntry.OnToggle = OnToggle;
            _modEnabled = modEntry.Active;

            try
            {
                _asyncInputMgrType = Type.GetType("AsyncInputManager, Assembly-CSharp");
                if (_asyncInputMgrType == null)
                {
                    ModEntry.Logger.Error("AsyncInputManager not found");
                    return false;
                }
                ModEntry.Logger.Log($"Found AsyncInputManager: {_asyncInputMgrType.FullName}");

                CacheReflection();
                _harmony = new Harmony(modEntry.Info.Id);
                if (_modEnabled)
                    ApplyPatches();

                ModEntry.Logger.Log("AsyncInput loaded.");
            }
            catch (Exception ex)
            {
                ModEntry.Logger.Error($"Failed to load: {ex.Message}");
                return false;
            }

            return true;
        }

        private static void ApplyPatches()
        {
            var isActiveProp = _asyncInputMgrType.GetProperty("isActive",
                BindingFlags.Static | BindingFlags.Public);
            ModEntry.Logger.Log($"isActive getter: {isActiveProp?.GetGetMethod()?.Name}");
            _harmony.Patch(isActiveProp.GetGetMethod(),
                prefix: new HarmonyMethod(typeof(Main), nameof(IsActivePrefix)));

            var startHook = _asyncInputMgrType.GetMethod("StartHook",
                BindingFlags.Static | BindingFlags.NonPublic);
            ModEntry.Logger.Log($"StartHook: {startHook?.Name}");
            _harmony.Patch(startHook,
                prefix: new HarmonyMethod(typeof(Main), nameof(StartHookPrefix)));

            var stopHook = _asyncInputMgrType.GetMethod("StopHook",
                BindingFlags.Static | BindingFlags.NonPublic);
            ModEntry.Logger.Log($"StopHook: {stopHook?.Name}");
            _harmony.Patch(stopHook,
                prefix: new HarmonyMethod(typeof(Main), nameof(StopHookPrefix)));
        }

        static bool IsActivePrefix(ref bool __result)
        {
            if (!_modEnabled)
                return true;
            __result = _hookActive;
            return false;
        }

        static bool StartHookPrefix()
        {
            if (!_modEnabled)
                return true;
            ModEntry.Logger.Log("StartHookPrefix called");
            _hookActive = true;

            StartProvider();
            return false;
        }

        static bool StopHookPrefix()
        {
            if (!_modEnabled)
                return true;
            ModEntry.Logger.Log("StopHookPrefix called");
            _hookActive = false;

            StopProvider();
            return false;
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            if (value)
            {
                _harmony?.UnpatchAll(modEntry.Info.Id);
                ApplyPatches();
                _modEnabled = true;
            }
            else
            {
                _modEnabled = false;
                _hookActive = false;
                StopProvider();
                _harmony?.UnpatchAll(modEntry.Info.Id);
            }
            return true;
        }

        internal static void StartProvider()
        {
            if (Provider != null && Provider.IsRunning)
                return;

            if (_buf == IntPtr.Zero)
                _buf = Marshal.AllocHGlobal(_skyHookSize);
            if (_keyQueueInstance == null)
                _keyQueueInstance = _keyQueueField.GetValue(null);
            _startSW = Stopwatch.GetTimestamp();
            _startTicks = DateTime.Now.Ticks;

            Provider = CreateProvider();
            Provider.OnKeyEvent += OnKeyEvent;
            Provider.Start();

            ModEntry.Logger.Log($"Input provider started: {Provider.Name}");
        }

        internal static void StopProvider()
        {
            if (Provider == null)
                return;

            Provider.OnKeyEvent -= OnKeyEvent;
            Provider.Stop();
            Provider.Dispose();
            Provider = null;

            if (_buf != IntPtr.Zero)
                Marshal.FreeHGlobal(_buf);
            _buf = IntPtr.Zero;

            ModEntry.Logger.Log("Input provider stopped");
        }

        private static IInputProvider CreateProvider()
        {
            switch (UnityEngine.Application.platform)
            {
                case UnityEngine.RuntimePlatform.WindowsPlayer:
                case UnityEngine.RuntimePlatform.WindowsEditor:
                    return new WindowsInputProvider();
                case UnityEngine.RuntimePlatform.LinuxPlayer:
                case UnityEngine.RuntimePlatform.LinuxEditor:
                    return new LinuxInputProvider();
                case UnityEngine.RuntimePlatform.OSXPlayer:
                case UnityEngine.RuntimePlatform.OSXEditor:
                    return new MacInputProvider();
                default:
                    ModEntry.Logger.Warning(
                        $"Unsupported platform: {UnityEngine.Application.platform}");
                    return new WindowsInputProvider();
            }
        }
    }
}
