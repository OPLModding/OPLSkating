using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace OPLSkating;

public class Plugin : global::IPuckPlugin
{
    public const string ModName = "OPLSkating";
    public const string ModVersion = "1.0.0";
    public const string ModGuid = "gwa.puck.oplskating";

    private static readonly Harmony HarmonyInstance = new Harmony(ModGuid);

    public bool OnEnable()
    {
        Log($"Enabling v{ModVersion}...");

        try
        {
            if (IsDedicatedServer())
            {
                Log("Environment: dedicated server.");
                Log("OPLSkating is designed to run on clients only.");
                return true;
            }

            Log("Environment: client.");
            PatchAllWithDiagnostics();
            LogAllPatchedMethods();
            Log("Enabled.");
            return true;
        }
        catch (Exception exception)
        {
            LogError($"Failed to enable: {exception}");
            return false;
        }
    }

    public bool OnDisable()
    {
        try
        {
            Log("Disabling...");
            HarmonyInstance.UnpatchSelf();
            Log("Disabled.");
            return true;
        }
        catch (Exception exception)
        {
            LogError($"Failed to disable: {exception}");
            return false;
        }
    }

    private static void PatchAllWithDiagnostics()
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        var patchTypes = assembly
            .GetTypes()
            .Where(type => type.GetCustomAttributes(typeof(HarmonyPatch), inherit: false).Any())
            .OrderBy(type => type.FullName, StringComparer.Ordinal);

        foreach (var patchType in patchTypes)
        {
            Log($"Patching class {patchType.FullName}...");

            try
            {
                HarmonyInstance.CreateClassProcessor(patchType).Patch();
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    "Failed while patching class " + patchType.FullName,
                    exception);
            }
        }
    }

    private static bool IsDedicatedServer()
    {
        return SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
    }

    private static void LogAllPatchedMethods()
    {
        string pluginId = HarmonyInstance.Id;

        var patchedMethods = HarmonyInstance
            .GetPatchedMethods()
            .Select(method => new { method, info = Harmony.GetPatchInfo(method) })
            .Where(entry =>
                entry.info.Prefixes.Any(patch => patch.owner == pluginId) ||
                entry.info.Postfixes.Any(patch => patch.owner == pluginId) ||
                entry.info.Transpilers.Any(patch => patch.owner == pluginId) ||
                entry.info.Finalizers.Any(patch => patch.owner == pluginId))
            .Select(entry => entry.method);

        foreach (var method in patchedMethods)
        {
            Log($"Patched: {method.DeclaringType?.FullName}.{method.Name}");
        }
    }

    public static void Log(string message)
    {
        Debug.Log($"[{ModName}] {message}");
    }

    public static void LogError(string message)
    {
        Debug.LogError($"[{ModName}] {message}");
    }
}
