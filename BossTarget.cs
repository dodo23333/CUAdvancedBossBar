using UnityEngine;

namespace CUAdvancedBossBar;

internal sealed class BossTarget
{
    private readonly BuildingEntity building;

    internal BossTarget(BuildingEntity building, string displayName, float maxHealth)
    {
        this.building = building;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? "Boss" : displayName;
        MaxHealth = Mathf.Max(0f, maxHealth);
        Refresh();
    }

    internal string DisplayName { get; }
    internal float CurrentHealth { get; private set; }
    internal float MaxHealth { get; private set; }
    internal bool IsDestroyed => building == null || building.gameObject == null;
    internal int InstanceId => building != null ? building.GetInstanceID() : 0;

    internal bool Refresh()
    {
        if (IsDestroyed || !building.gameObject.activeInHierarchy)
        {
            return false;
        }

        CurrentHealth = Mathf.Max(0f, building.health);
        if (CurrentHealth > MaxHealth)
        {
            MaxHealth = CurrentHealth;
        }

        return true;
    }

    internal void PromoteMaxHealth(float maxHealth)
    {
        if (maxHealth > MaxHealth)
        {
            MaxHealth = maxHealth;
        }

        if (CurrentHealth > MaxHealth)
        {
            MaxHealth = CurrentHealth;
        }
    }

    internal bool IsWithinDistance(float maxDistance)
    {
        return TryGetPlayerDistanceSqr(maxDistance, out _);
    }

    internal bool TryGetPlayerDistanceSqr(float maxDistance, out float distanceSqr)
    {
        distanceSqr = 0f;
        if (IsDestroyed || building.transform == null)
        {
            return false;
        }

        Body playerBody = PlayerCamera.main?.body;
        if (playerBody == null || playerBody.transform == null)
        {
            return false;
        }

        distanceSqr = (
            (Vector2)building.transform.position - (Vector2)playerBody.transform.position
        ).sqrMagnitude;

        return distanceSqr <= maxDistance * maxDistance;
    }
}
