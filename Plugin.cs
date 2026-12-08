using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;

namespace OPLSkating;

public class Plugin : global::IPuckPlugin
{
    public const string ModName = "OPLSkating";
    public const string ModVersion = "1.1.1";
    public const string ModGuid = "gwa.puck.oplskating";
    public const uint ModVersionHash = 1041;
    public static SkatingConfig Settings { get; private set; } = new SkatingConfig();
    public static PhysicsSettings Physics => Settings.Physics;
    public static bool IsServerModded;
    public static bool IsEnabled { get; private set; }

    public static string CarveBind = "<Keyboard>/c";
    public static string LeftBind = "<Keyboard>/q";
    public static string RightBind = "<Keyboard>/e";
    public static readonly List<ButtonControl> CarveCtrls = new List<ButtonControl>();
    public static readonly List<ButtonControl> LeftCtrls = new List<ButtonControl>();
    public static readonly List<ButtonControl> RightCtrls = new List<ButtonControl>();
    private static string _cachedCarvePath;
    private static string _cachedLeftPath;
    private static string _cachedRightPath;

    private Harmony harmony;
    private GameObject runtimeObject;

    public bool OnEnable()
    {
        if (IsEnabled) return true;
        try
        {
            if (Harmony.HasAnyPatches("com.pak.puck.competitiveskating"))
                throw new InvalidOperationException("Disable the original Competitive Skating mod before enabling OPLSkating.");
            string gameRoot = Path.GetDirectoryName(Application.dataPath);
            string configPath = Path.Combine(gameRoot, "config", SkatingConfig.FileName);
            Settings = SkatingConfig.LoadOrCreate(configPath);
            GameCompatibility.Validate(Settings);
            Log("Loaded physics settings from " + configPath);
            harmony = new Harmony(ModGuid);
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            BodyContacts.Enable();

            if (!IsDedicatedServer())
            {
                LoadSettings();
                RefreshBindings();
                InputSystem.onDeviceChange += OnDeviceChange;
            }

            IsEnabled = true;
            IsServerModded = Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer;
            runtimeObject = new GameObject("OPLSkating_Runtime");
            runtimeObject.hideFlags = HideFlags.HideAndDontSave;
            UnityEngine.Object.DontDestroyOnLoad(runtimeObject);
            runtimeObject.AddComponent<ModSyncManager>();
            if (!IsDedicatedServer()) runtimeObject.AddComponent<UIBootstrapper>();
            Log("Enabled v" + ModVersion + " (Competitive Skating v1041 physics; current Puck API).");
            return true;
        }
        catch (Exception exception)
        {
            LogError("Failed to enable: " + exception);
            OnDisable();
            return false;
        }
    }

    public bool OnDisable()
    {
        IsEnabled = false;
        IsServerModded = false;
        try
        {
            if (!IsDedicatedServer()) InputSystem.onDeviceChange -= OnDeviceChange;
            if (runtimeObject != null)
            {
                runtimeObject.GetComponent<ModSyncManager>()?.Shutdown();
                UnityEngine.Object.Destroy(runtimeObject);
                runtimeObject = null;
            }
            harmony?.UnpatchSelf();
            foreach (PlayerInput input in UnityEngine.Object.FindObjectsByType<PlayerInput>())
            {
                if (input.IsOwner)
                {
                    input.LateralLeftInput.ClientValue = false;
                    input.LateralRightInput.ClientValue = false;
                }
                if (Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsServer)
                {
                    input.LateralLeftInput.ServerValue = false;
                    input.LateralRightInput.ServerValue = false;
                }
            }
            BodyContacts.Disable();
            PhysicsOverrides.RestoreAll();
            FixedUpdate_Patch.RhythmStates.Clear();
            Separation.Clear();
            CompSkatingUI.Shutdown();
            NativeRebindListener.Cancel();
            Log("Disabled.");
            return true;
        }
        catch (Exception exception)
        {
            LogError("Failed to disable: " + exception);
            return false;
        }
    }

    private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        _cachedCarvePath = null;
        _cachedLeftPath = null;
        _cachedRightPath = null;
        RefreshBindings();
    }

    private void LoadSettings()
    {
        CarveBind = PlayerPrefs.GetString("OPLSkating_CarveBind", PlayerPrefs.GetString("CompetitiveSkating_CarveBind", "<Keyboard>/c"));
        LeftBind = PlayerPrefs.GetString("OPLSkating_LeftBind", PlayerPrefs.GetString("CompetitiveSkating_LeftBind", "<Keyboard>/q"));
        RightBind = PlayerPrefs.GetString("OPLSkating_RightBind", PlayerPrefs.GetString("CompetitiveSkating_RightBind", "<Keyboard>/e"));
    }

    public static void RefreshBindings()
    {
        if (_cachedCarvePath != CarveBind)
        {
            ParseCombo(CarveBind, CarveCtrls);
            _cachedCarvePath = CarveBind;
        }
        if (_cachedLeftPath != LeftBind)
        {
            ParseCombo(LeftBind, LeftCtrls);
            _cachedLeftPath = LeftBind;
        }
        if (_cachedRightPath != RightBind)
        {
            ParseCombo(RightBind, RightCtrls);
            _cachedRightPath = RightBind;
        }
    }

    private static void ParseCombo(string bindString, List<ButtonControl> controlList)
    {
        controlList.Clear();
        if (string.IsNullOrEmpty(bindString))
        {
            return;
        }
        string[] array = bindString.Split(new string[1] { " + " }, StringSplitOptions.RemoveEmptyEntries);
        string[] array2 = array;
        foreach (string text in array2)
        {
            if (InputSystem.FindControl(text.Trim()) is ButtonControl item)
            {
                controlList.Add(item);
            }
        }
    }


    public static bool IsDedicatedServer()
    {
        return SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
    }

    public static void Log(string message) => Debug.Log("[" + ModName + "] " + message);
    public static void LogError(string message) => Debug.LogError("[" + ModName + "] " + message);
}
