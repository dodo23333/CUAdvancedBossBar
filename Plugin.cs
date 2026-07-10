using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx;
using CUCoreLib.Registries;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CUAdvancedBossBar;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("net.cucorelib", BepInDependency.DependencyFlags.HardDependency)]
public sealed class Plugin : BaseUnityPlugin
{
    private const float BossScanInterval = 0.5f;
    private const int DefaultBottomMargin = 96;
    private const int NameHeight = 28;
    private const int NameGap = 6;

    private readonly List<BossBarSkin> bossBarSkins = new();
    private readonly BossScanner bossScanner = new();
    private BossBarHud hud;
    private GameObject runtimeDriverObject;
    private BossRuntimeDriver runtimeDriver;
    private bool applicationQuitting;
    private int lastRegistryFrame = -1;
    private int lastHudFrame = -1;

    internal static Plugin Instance { get; private set; }

    private static ModSettings Settings => ModSettings.Instance;

    private void Awake()
    {
        Instance = this;

        BossHooks.Install(Logger);
        EnsureRuntimeDriver();

        LoadBossBarSkins();
        ModSettings.RegisterOptions(bossBarSkins);

        Logger.LogInfo(
            $"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded with {bossBarSkins.Count} boss bar skin(s)."
        );
    }

    private void Update()
    {
        RunRegistryFrame();
    }

    private void LateUpdate()
    {
        RunHudFrame();
    }

    internal void RunFrameFromNativeHook(string source)
    {
        RunRegistryFrame();
        RunHudFrame();
    }

    internal void AttachRuntimeDriverToHost(GameObject host, string source)
    {
        if (host == null)
        {
            return;
        }

        BossRuntimeDriver driver = host.GetComponent<BossRuntimeDriver>();
        if (driver == null)
        {
            driver = host.AddComponent<BossRuntimeDriver>();
        }

        driver.Initialize(this);
        driver.enabled = true;
    }

    private void RunRegistryFrame()
    {
        int frame = Time.frameCount;
        if (lastRegistryFrame == frame)
        {
            return;
        }

        lastRegistryFrame = frame;
        bossScanner.Tick(Settings.MinBossHealth, Settings.MaxBossDistance, BossScanInterval);
    }

    private void RunHudFrame()
    {
        int frame = Time.frameCount;
        if (lastHudFrame == frame)
        {
            return;
        }

        lastHudFrame = frame;
        UpdateBossBarHud();
    }

    private void OnApplicationQuit()
    {
        applicationQuitting = true;
    }

    // BepInEx/Unity may destroy the plugin without co-op mod.
    // So I have to do these below:
    // If there is a better way to do that. Feel free to tell me.
    private void OnDestroy()
    {
        if (!applicationQuitting)
        {
            Logger.LogWarning("Plugin.OnDestroy ignored because the application is not quitting.");
            return;
        }

        BossHooks.Uninstall();
        hud?.Destroy();
        hud = null;

        if (runtimeDriverObject != null)
        {
            Destroy(runtimeDriverObject);
            runtimeDriverObject = null;
            runtimeDriver = null;
        }
        else if (runtimeDriver != null)
        {
            Destroy(runtimeDriver);
            runtimeDriver = null;
        }

        if (ReferenceEquals(Instance, this))
        {
            Instance = null;
        }
    }

    private void EnsureRuntimeDriver()
    {
        if (runtimeDriver != null)
        {
            runtimeDriver.Initialize(this);
            runtimeDriver.enabled = true;
            return;
        }

        runtimeDriverObject = new GameObject("CU Advanced Boss Bar Runtime Driver");
        Object.DontDestroyOnLoad(runtimeDriverObject);
        runtimeDriverObject.SetActive(true);

        runtimeDriver = runtimeDriverObject.AddComponent<BossRuntimeDriver>();
        runtimeDriver.Initialize(this);
        runtimeDriver.enabled = true;
    }

    private void LoadBossBarSkins()
    {
        bossBarSkins.Clear();
        bossBarSkins.AddRange(BossBarSkinLoader.Load(this, Logger));
    }

    private BossBarSkin GetSelectedSkin()
    {
        if (bossBarSkins.Count == 0)
        {
            return null;
        }

        BossBarSkin skin = bossBarSkins.Find(value =>
            string.Equals(value.Id, Settings.SelectedBossBarId, StringComparison.OrdinalIgnoreCase)
        );
        if (skin != null)
        {
            return skin;
        }

        int index = Mathf.Clamp(Settings.SelectedBossBarIndex, 0, bossBarSkins.Count - 1);
        return bossBarSkins[index];
    }

    /// <summary>
    /// Generate Boss Name by player settings, a typical name is {BossName}({Percentage})
    /// </summary>
    private static string BuildBossName(BossTarget boss, float healthRatio)
    {
        if (!Settings.ShowName && !Settings.ShowPercentHealth)
        {
            return string.Empty;
        }

        string name = Settings.ShowName ? boss.DisplayName : string.Empty;

        if (Settings.ShowPercentHealth)
        {
            string percent =
                Mathf.RoundToInt(healthRatio * 100f).ToString(CultureInfo.InvariantCulture) + "%";
            return string.IsNullOrEmpty(name) ? percent : $"{name} ({percent})";
        }

        return name;
    }

    private void UpdateBossBarHud()
    {
        bossScanner.ForceRefresh(Settings.MinBossHealth, Settings.MaxBossDistance);

        BossTarget boss = bossScanner.CurrentBoss;
        if (
            boss == null
            || boss.CurrentHealth <= 0f
            || boss.MaxHealth < Settings.MinBossHealth
            || !boss.IsWithinDistance(Settings.MaxBossDistance)
        )
        {
            hud?.SetVisible(false);
            return;
        }

        BossBarSkin skin = GetSelectedSkin();
        if (skin == null)
        {
            hud?.SetVisible(false);
            return;
        }

        EnsureHud();

        float ratio = Mathf.Clamp01(boss.CurrentHealth / boss.MaxHealth);
        string healthText = Settings.ShowIntegerHealth
            ? string.Format(
                CultureInfo.InvariantCulture,
                "{0}/{1}",
                Mathf.CeilToInt(boss.CurrentHealth),
                Mathf.CeilToInt(boss.MaxHealth)
            )
            : string.Empty;

        hud.Update(
            skin,
            ratio,
            BuildBossName(boss, ratio),
            healthText,
            Settings.OffsetX,
            Settings.OffsetY,
            Settings.NameFontSize,
            Settings.HealthFontSize,
            Settings.BossBarScale
        );
    }

    private void EnsureHud()
    {
        if (hud == null || hud.IsDestroyed)
        {
            hud = new BossBarHud(DefaultBottomMargin, NameHeight, NameGap);
        }
    }
}

internal sealed class BossRuntimeDriver : MonoBehaviour
{
    private Plugin plugin;

    internal void Initialize(Plugin value)
    {
        plugin = value;
    }

    private void Update()
    {
        if (!ReferenceEquals(plugin, null))
        {
            plugin.RunFrameFromNativeHook("BossRuntimeDriver.Update");
        }
    }

    private void LateUpdate()
    {
        if (!ReferenceEquals(plugin, null))
        {
            plugin.RunFrameFromNativeHook("BossRuntimeDriver.LateUpdate");
        }
    }
}
