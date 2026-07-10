using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace CUAdvancedBossBar;

internal static class BossHooks
{
    private static Harmony harmony;
    private static ManualLogSource logger;
    private static int installedPatchCount;

    internal static void Install(ManualLogSource pluginLogger)
    {
        logger = pluginLogger;
        BossRegistry.SetLogger(pluginLogger);

        if (harmony != null)
        {
            return;
        }

        harmony = new Harmony(MyPluginInfo.PLUGIN_GUID + ".bossregistry");
        installedPatchCount = 0;

        PatchPostfix(typeof(BuildingEntity), "Start", nameof(BuildingEntity_Start_Postfix));
        PatchPrefix(typeof(BuildingEntity), "Update", nameof(BuildingEntity_Update_Prefix));
        PatchPrefix(typeof(BuildingEntity), "OnDestroy", nameof(BuildingEntity_OnDestroy_Prefix));

        PatchPostfix(typeof(SpiderHandler), "Start", nameof(SpiderHandler_Start_Postfix));
        PatchPrefix(typeof(SpiderHandler), "Update", nameof(SpiderHandler_Update_Prefix));
        PatchPostfix(typeof(SpiderHandler), "AnimalHit", nameof(SpiderHandler_AnimalHit_Postfix));
        PatchPrefix(typeof(SpiderHandler), "AnimalDeath", nameof(SpiderHandler_AnimalDeath_Prefix));
        PatchPrefix(
            typeof(SpiderHandler),
            "CheckForLimbDamage",
            nameof(SpiderHandler_CheckForLimbDamage_Prefix)
        );
        PatchPrefix(
            typeof(SpiderHandler),
            "PlayThreatMusic",
            nameof(SpiderHandler_PlayThreatMusic_Prefix)
        );

        PatchPostfix(typeof(PlayerCamera), "Update", nameof(PlayerCamera_Update_Postfix));
        PatchPostfix(typeof(PlayerCamera), "LateUpdate", nameof(PlayerCamera_LateUpdate_Postfix));
        PatchPostfix(typeof(Body), "Update", nameof(Body_Update_Postfix));

        logger?.LogInfo($"Boss registry hooks installed: {installedPatchCount} method patch(es).");
    }

    internal static void Uninstall()
    {
        if (harmony == null)
        {
            return;
        }

        harmony.UnpatchSelf();
        harmony = null;
        installedPatchCount = 0;
        BossRegistry.Clear();
    }

    private static void PatchPrefix(Type type, string methodName, string patchMethodName)
    {
        Patch(type, methodName, patchMethodName, prefix: true);
    }

    private static void PatchPostfix(Type type, string methodName, string patchMethodName)
    {
        Patch(type, methodName, patchMethodName, prefix: false);
    }

    private static void Patch(Type type, string methodName, string patchMethodName, bool prefix)
    {
        try
        {
            MethodInfo original = AccessTools.Method(type, methodName);
            if (original == null)
            {
                logger?.LogDebug(
                    $"Boss registry hook target not found: {type.FullName}.{methodName}"
                );
                return;
            }

            MethodInfo patch = AccessTools.Method(typeof(BossHooks), patchMethodName);
            if (patch == null)
            {
                logger?.LogWarning($"Boss registry patch method not found: {patchMethodName}");
                return;
            }

            if (prefix)
            {
                harmony.Patch(original, prefix: new HarmonyMethod(patch));
            }
            else
            {
                harmony.Patch(original, postfix: new HarmonyMethod(patch));
            }

            installedPatchCount++;
        }
        catch (Exception ex)
        {
            logger?.LogWarning(
                $"Failed to patch {type.FullName}.{methodName}: {ex.GetType().Name}: {ex.Message}"
            );
        }
    }

    private static void BuildingEntity_Start_Postfix(BuildingEntity __instance)
    {
        BossRegistry.Register(__instance, "BuildingEntity.Start");
    }

    private static void BuildingEntity_Update_Prefix(BuildingEntity __instance)
    {
        if (__instance == null)
        {
            return;
        }

        if (__instance.health < 0.5f)
        {
            BossRegistry.Unregister(__instance, "BuildingEntity.Update dead");
            return;
        }

        if (!BossRegistry.Contains(__instance))
        {
            BossRegistry.Register(__instance, "BuildingEntity.Update first touch");
        }
    }

    private static void BuildingEntity_OnDestroy_Prefix(BuildingEntity __instance)
    {
        BossRegistry.Unregister(__instance, "BuildingEntity.OnDestroy");
    }

    private static void SpiderHandler_Start_Postfix(SpiderHandler __instance)
    {
        BossRegistry.RegisterFromSpider(__instance, "SpiderHandler.Start");
    }

    private static void SpiderHandler_Update_Prefix(SpiderHandler __instance)
    {
        BossRegistry.RegisterFromSpider(__instance, "SpiderHandler.Update");
    }

    private static void SpiderHandler_AnimalHit_Postfix(SpiderHandler __instance)
    {
        BossRegistry.RegisterFromSpider(__instance, "SpiderHandler.AnimalHit");
    }

    private static void SpiderHandler_AnimalDeath_Prefix(SpiderHandler __instance)
    {
        BossRegistry.UnregisterFromComponent(__instance, "SpiderHandler.AnimalDeath");
    }

    private static void SpiderHandler_CheckForLimbDamage_Prefix(SpiderHandler __instance)
    {
        BossRegistry.RegisterFromSpider(__instance, "SpiderHandler.CheckForLimbDamage");
    }

    private static void SpiderHandler_PlayThreatMusic_Prefix(SpiderHandler __instance)
    {
        BossRegistry.RegisterFromSpider(__instance, "SpiderHandler.PlayThreatMusic");
    }

    private static void PlayerCamera_Update_Postfix(PlayerCamera __instance)
    {
        AttachToNativeHost(__instance, "PlayerCamera.Update");
        DrivePluginFrame("PlayerCamera.Update");
    }

    private static void PlayerCamera_LateUpdate_Postfix(PlayerCamera __instance)
    {
        AttachToNativeHost(__instance, "PlayerCamera.LateUpdate");
        DrivePluginFrame("PlayerCamera.LateUpdate");
    }

    private static void Body_Update_Postfix(Body __instance)
    {
        AttachToNativeHost(__instance, "Body.Update");
        DrivePluginFrame("Body.Update");
    }

    private static void AttachToNativeHost(Component component, string source)
    {
        if (component == null || component.gameObject == null)
        {
            return;
        }

        Plugin plugin = Plugin.Instance;
        if (ReferenceEquals(plugin, null))
        {
            return;
        }

        plugin.AttachRuntimeDriverToHost(component.gameObject, source);
    }

    private static void DrivePluginFrame(string source)
    {
        Plugin plugin = Plugin.Instance;
        if (ReferenceEquals(plugin, null))
        {
            return;
        }

        plugin.RunFrameFromNativeHook(source);
    }
}
