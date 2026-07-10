using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace CUAdvancedBossBar;

/// <summary>
/// Registry of animal entities touched by the game's lifecycle.
/// Scanned according to max health threshold, current health, and distance to the player.
/// </summary>
internal static class BossRegistry
{
    private static readonly Dictionary<int, BossTarget> Targets = new();
    private static readonly List<int> StaleTargetIds = new();
    private static readonly FieldInfo SpiderMaxHealthField = typeof(SpiderHandler).GetField(
        "maxHealth",
        BindingFlags.Instance | BindingFlags.NonPublic
    );

    private static ManualLogSource logger;

    internal static int Count => Targets.Count;

    internal static void SetLogger(ManualLogSource pluginLogger)
    {
        logger = pluginLogger;
    }

    internal static void Clear()
    {
        Targets.Clear();
        StaleTargetIds.Clear();
    }

    internal static bool Contains(BuildingEntity building)
    {
        return building != null && Targets.ContainsKey(building.GetInstanceID());
    }

    internal static void RegisterFromComponent(Component component, string source)
    {
        if (component == null)
        {
            return;
        }

        Register(component.GetComponent<BuildingEntity>(), source);
    }

    internal static void RegisterFromSpider(SpiderHandler spider, string source)
    {
        if (spider == null)
        {
            return;
        }

        Register(spider.GetComponent<BuildingEntity>(), source);
    }

    internal static void Register(BuildingEntity building, string source)
    {
        if (!IsCandidate(building))
        {
            return;
        }

        float observedMaxHealth = ResolveObservedMaxHealth(building);
        if (observedMaxHealth <= 0f)
        {
            return;
        }

        EnsureDestroyTracker(building);

        int id = building.GetInstanceID();
        if (Targets.TryGetValue(id, out BossTarget existing))
        {
            existing.Refresh();
            existing.PromoteMaxHealth(observedMaxHealth);
            return;
        }

        BossTarget target = new(building, ResolveDisplayName(building), observedMaxHealth);
        Targets[id] = target;

        if (target.MaxHealth >= 1000f)
        {
            logger?.LogInfo(
                $"Registered boss candidate from {source}: {target.DisplayName}, hp={target.CurrentHealth}/{target.MaxHealth}, id={building.id}, go={building.gameObject.name}."
            );
        }
    }

    internal static void UnregisterFromComponent(Component component, string source)
    {
        if (component == null)
        {
            return;
        }

        Unregister(component.GetComponent<BuildingEntity>(), source);
    }

    internal static void UnregisterIfDead(BuildingEntity building, string source)
    {
        if (building != null && building.health < 0.5f)
        {
            Unregister(building, source);
        }
    }

    internal static void Unregister(BuildingEntity building, string source)
    {
        if (building == null)
        {
            return;
        }

        int id = building.GetInstanceID();
        if (!Targets.TryGetValue(id, out BossTarget target))
        {
            return;
        }

        Targets.Remove(id);
        if (target.MaxHealth >= 1000f)
        {
            logger?.LogInfo(
                $"Unregistered boss candidate from {source}: {target.DisplayName}, id={building.id}, go={building.gameObject?.name}."
            );
        }
    }

    internal static BossTarget GetBestTarget(float minBossHealth, float maxBossDistance)
    {
        CleanupInvalidTargets();

        BossTarget best = null;
        float bestDistanceSqr = float.MaxValue;

        foreach (BossTarget target in Targets.Values)
        {
            if (target == null || target.IsDestroyed)
            {
                continue;
            }

            if (!target.Refresh())
            {
                StaleTargetIds.Add(target.InstanceId);
                continue;
            }

            if (target.CurrentHealth <= 0f || target.MaxHealth < minBossHealth)
            {
                continue;
            }

            if (!target.TryGetPlayerDistanceSqr(maxBossDistance, out float distanceSqr))
            {
                continue;
            }

            if (distanceSqr >= bestDistanceSqr)
            {
                continue;
            }

            bestDistanceSqr = distanceSqr;
            best = target;
        }

        RemoveStaleTargets();
        return best;
    }

    private static bool IsCandidate(BuildingEntity building)
    {
        return building != null
            && building.gameObject != null
            && building.gameObject.activeInHierarchy
            && building.animal
            && building.health > 0f;
    }

    private static float ResolveObservedMaxHealth(BuildingEntity building)
    {
        if (TryGetSpiderMaxHealth(building, out float spiderMaxHealth) && spiderMaxHealth > 0f)
        {
            return spiderMaxHealth;
        }

        // Generic fallback
        // for future animal entities that do not expose SpiderHandler.maxHealth.
        return Mathf.Max(0f, building.health);
    }

    private static bool TryGetSpiderMaxHealth(BuildingEntity building, out float maxHealth)
    {
        maxHealth = 0f;
        if (building == null || !building.TryGetComponent(out SpiderHandler spider))
        {
            return false;
        }

        if (SpiderMaxHealthField?.GetValue(spider) is float spiderMaxHealth)
        {
            maxHealth = spiderMaxHealth;
            return true;
        }

        return false;
    }

    private static string ResolveDisplayName(BuildingEntity building)
    {
        if (!string.IsNullOrWhiteSpace(building.fullName))
        {
            return building.fullName;
        }

        if (!string.IsNullOrWhiteSpace(building.id))
        {
            try
            {
                string localized = Locale.GetBuilding(building.id);
                if (!string.IsNullOrWhiteSpace(localized))
                {
                    return localized;
                }
            }
            catch
            {
                // Fall through to id/game object name.
            }

            return building.id;
        }

        return building.gameObject != null ? building.gameObject.name : "Boss";
    }

    private static void EnsureDestroyTracker(BuildingEntity building)
    {
        if (building == null || building.gameObject == null)
        {
            return;
        }

        BossRegistryTracker tracker = building.GetComponent<BossRegistryTracker>();
        if (tracker == null)
        {
            tracker = building.gameObject.AddComponent<BossRegistryTracker>();
        }

        tracker.Bind(building);
    }

    private static void CleanupInvalidTargets()
    {
        StaleTargetIds.Clear();
        foreach (KeyValuePair<int, BossTarget> pair in Targets)
        {
            BossTarget target = pair.Value;
            if (target == null || target.IsDestroyed)
            {
                StaleTargetIds.Add(pair.Key);
            }
        }

        RemoveStaleTargets();
    }

    private static void RemoveStaleTargets()
    {
        if (StaleTargetIds.Count == 0)
        {
            return;
        }

        foreach (int id in StaleTargetIds)
        {
            Targets.Remove(id);
        }

        StaleTargetIds.Clear();
    }
}

internal sealed class BossRegistryTracker : MonoBehaviour
{
    private BuildingEntity building;

    internal void Bind(BuildingEntity value)
    {
        building = value;
    }

    private void OnDestroy()
    {
        BossRegistry.Unregister(building, "BossRegistryTracker.OnDestroy");
    }
}
