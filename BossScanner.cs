namespace CUAdvancedBossBar;

internal sealed class BossScanner
{
    private float nextScanTime;

    internal BossTarget CurrentBoss { get; private set; }

    internal void Tick(float minBossHealth, float maxBossDistance, float scanInterval)
    {
        if (
            CurrentBoss != null
            && !CurrentBoss.IsDestroyed
            && CurrentBoss.Refresh()
            && CurrentBoss.CurrentHealth > 0f
            && CurrentBoss.MaxHealth >= minBossHealth
            && CurrentBoss.IsWithinDistance(maxBossDistance)
        )
        {
            return;
        }

        if (UnityEngine.Time.unscaledTime < nextScanTime)
        {
            return;
        }

        nextScanTime = UnityEngine.Time.unscaledTime + scanInterval;
        CurrentBoss = BossRegistry.GetBestTarget(minBossHealth, maxBossDistance);
    }

    internal void ForceRefresh(float minBossHealth, float maxBossDistance)
    {
        CurrentBoss = BossRegistry.GetBestTarget(minBossHealth, maxBossDistance);
        nextScanTime = UnityEngine.Time.unscaledTime;
    }
}
