using System;
using System.Collections.Generic;
using System.Linq;
using CUCoreLib.Data;
using CUCoreLib.Registries;
using UnityEngine;

namespace CUAdvancedBossBar;

internal sealed class ModSettings
{
    internal const string MinHealthKey = "CUAdvancedBossBar_MinBossHealth";
    internal const string MaxDistanceKey = "CUAdvancedBossBar_MaxBossDistance";
    internal const string ShowNameKey = "CUAdvancedBossBar_ShowName";
    internal const string ShowPercentKey = "CUAdvancedBossBar_ShowPercentHealth";
    internal const string ShowIntegerKey = "CUAdvancedBossBar_ShowIntegerHealth";
    internal const string NameFontSizeKey = "CUAdvancedBossBar_NameFontSize";
    internal const string HealthFontSizeKey = "CUAdvancedBossBar_HealthFontSize";
    internal const string BossBarScaleKey = "CUAdvancedBossBar_BossBarScale";
    internal const string OffsetXKey = "CUAdvancedBossBar_OffsetX";
    internal const string OffsetYKey = "CUAdvancedBossBar_OffsetY";
    internal const string SelectedBarIndexKey = "CUAdvancedBossBar_SelectedBarIndex";
    internal const string SelectedBarIdKey = "CUAdvancedBossBar_SelectedBarId";

    private const Setting.SettingCategory SettingsCategory = Setting.SettingCategory.Game;
    private const float DefaultMinBossHealth = 3000f;
    private const int DefaultMaxBossDistance = 96;
    private const int DefaultNameFontSize = 20;
    private const int DefaultHealthFontSize = 16;
    private const float DefaultBossBarScale = 2;

    internal static readonly ModSettings Instance = new();

    private ModSettings()
    {
        MinBossHealth = PlayerPrefs.GetFloat(MinHealthKey, DefaultMinBossHealth);
        MaxBossDistance = PlayerPrefs.GetInt(MaxDistanceKey, DefaultMaxBossDistance);
        ShowName = PlayerPrefs.GetInt(ShowNameKey, 1) == 1;
        ShowPercentHealth = PlayerPrefs.GetInt(ShowPercentKey, 1) == 1;
        ShowIntegerHealth = PlayerPrefs.GetInt(ShowIntegerKey, 1) == 1;
        NameFontSize = PlayerPrefs.GetInt(NameFontSizeKey, DefaultNameFontSize);
        HealthFontSize = PlayerPrefs.GetInt(HealthFontSizeKey, DefaultHealthFontSize);
        BossBarScale = PlayerPrefs.GetFloat(BossBarScaleKey, DefaultBossBarScale);
        OffsetX = PlayerPrefs.GetInt(OffsetXKey, 0);
        OffsetY = PlayerPrefs.GetInt(OffsetYKey, 0);
        SelectedBossBarIndex = PlayerPrefs.GetInt(SelectedBarIndexKey, 0);
        SelectedBossBarId = PlayerPrefs.GetString(SelectedBarIdKey, string.Empty);
    }

    internal float MinBossHealth { get; set; }
    internal int MaxBossDistance { get; set; }
    internal bool ShowName { get; set; }
    internal bool ShowPercentHealth { get; set; }
    internal bool ShowIntegerHealth { get; set; }
    internal int NameFontSize { get; set; }
    internal int HealthFontSize { get; set; }
    internal float BossBarScale { get; set; }
    internal int OffsetX { get; set; }
    internal int OffsetY { get; set; }
    internal int SelectedBossBarIndex { get; set; }
    internal string SelectedBossBarId { get; set; }

    internal static void RegisterOptions(IReadOnlyList<BossBarSkin> bossBarSkins)
    {
        Instance.Register(bossBarSkins);
    }

    private void Register(IReadOnlyList<BossBarSkin> bossBarSkins)
    {
        ModOptionsRegistry.Register(
            ModOptionDefinition.Int(
                "cuadvancedbossbar.boss.minhealth",
                "Boss minimum health",
                "Creatures with maximum health at or above this value are treated as bosses.",
                SettingsCategory,
                Mathf.RoundToInt(MinBossHealth),
                1,
                100000,
                value =>
                {
                    MinBossHealth = value;
                    PlayerPrefs.SetFloat(MinHealthKey, MinBossHealth);
                    PlayerPrefs.Save();
                }
            )
        );

        ModOptionsRegistry.Register(
            ModOptionDefinition.Int(
                "cuadvancedbossbar.boss.maxdistance",
                "Boss display distance",
                "Boss health bars are only shown while the boss is within this world distance from the player.",
                SettingsCategory,
                MaxBossDistance,
                1,
                1000,
                value =>
                {
                    MaxBossDistance = value;
                    PlayerPrefs.SetInt(MaxDistanceKey, MaxBossDistance);
                    PlayerPrefs.Save();
                }
            )
        );

        ModOptionsRegistry.Register(
            ModOptionDefinition.Bool(
                "cuadvancedbossbar.display.name",
                "Show boss name",
                "Displays the boss name above the health bar.",
                SettingsCategory,
                ShowName,
                value =>
                {
                    ShowName = value;
                    PlayerPrefs.SetInt(ShowNameKey, value ? 1 : 0);
                    PlayerPrefs.Save();
                }
            )
        );

        ModOptionsRegistry.Register(
            ModOptionDefinition.Bool(
                "cuadvancedbossbar.display.percenthealth",
                "Show boss health percent",
                "Appends the boss health percentage to the boss name line.",
                SettingsCategory,
                PlayerPrefs.GetInt(ShowPercentKey, 1) == 1,
                value =>
                {
                    ShowPercentHealth = value;
                    PlayerPrefs.SetInt(ShowPercentKey, value ? 1 : 0);
                    PlayerPrefs.Save();
                }
            )
        );

        ModOptionsRegistry.Register(
            ModOptionDefinition.Bool(
                "cuadvancedbossbar.display.integerhealth",
                "Show boss health numbers",
                "Displays current/max boss health in the middle of the bar.",
                SettingsCategory,
                PlayerPrefs.GetInt(ShowIntegerKey, 1) == 1,
                value =>
                {
                    ShowIntegerHealth = value;
                    PlayerPrefs.SetInt(ShowIntegerKey, value ? 1 : 0);
                    PlayerPrefs.Save();
                }
            )
        );

        ModOptionsRegistry.Register(
            ModOptionDefinition.Int(
                "cuadvancedbossbar.display.namefontsize",
                "Boss name font size",
                "Controls the font size used for the boss name and percentage text.",
                SettingsCategory,
                PlayerPrefs.GetInt(NameFontSizeKey, DefaultNameFontSize),
                8,
                64,
                value =>
                {
                    NameFontSize = value;
                    PlayerPrefs.SetInt(NameFontSizeKey, NameFontSize);
                    PlayerPrefs.Save();
                }
            )
        );

        ModOptionsRegistry.Register(
            ModOptionDefinition.Int(
                "cuadvancedbossbar.display.healthfontsize",
                "Boss health font size",
                "Controls the font size used for the current/max health text inside the bar.",
                SettingsCategory,
                PlayerPrefs.GetInt(HealthFontSizeKey, DefaultHealthFontSize),
                8,
                64,
                value =>
                {
                    HealthFontSize = value;
                    PlayerPrefs.SetInt(HealthFontSizeKey, HealthFontSize);
                    PlayerPrefs.Save();
                }
            )
        );

        ModOptionsRegistry.Register(
            ModOptionDefinition.Float(
                "cuadvancedbossbar.display.scale",
                "Boss bar scale",
                "Float pixel scale used to render the boss bar art. 1 keeps the source image size.",
                SettingsCategory,
                PlayerPrefs.GetFloat(BossBarScaleKey, DefaultBossBarScale),
                1,
                8,
                value =>
                {
                    BossBarScale = value;
                    PlayerPrefs.SetFloat(BossBarScaleKey, BossBarScale);
                    PlayerPrefs.Save();
                }
            )
        );

        ModOptionsRegistry.Register(
            ModOptionDefinition.Int(
                "cuadvancedbossbar.position.offsetx",
                "Boss bar X offset",
                "Horizontal boss bar offset in pixels. Positive values move it right.",
                SettingsCategory,
                PlayerPrefs.GetInt(OffsetXKey, 0),
                -2000,
                2000,
                value =>
                {
                    OffsetX = value;
                    PlayerPrefs.SetInt(OffsetXKey, value);
                    PlayerPrefs.Save();
                }
            )
        );

        ModOptionsRegistry.Register(
            ModOptionDefinition.Int(
                "cuadvancedbossbar.position.offsety",
                "Boss bar Y offset",
                "Vertical boss bar offset in pixels. Positive values move it down.",
                SettingsCategory,
                PlayerPrefs.GetInt(OffsetYKey, 0),
                -2000,
                2000,
                value =>
                {
                    OffsetY = value;
                    PlayerPrefs.SetInt(OffsetYKey, value);
                    PlayerPrefs.Save();
                }
            )
        );

        ModDropdownChoice[] choices = BuildBossBarChoices(bossBarSkins);
        int defaultIndex = GetSavedBossBarIndex(choices);
        SelectedBossBarIndex = defaultIndex;
        SelectedBossBarId = choices[SelectedBossBarIndex].Key;

        ModOptionsRegistry.Register(
            ModOptionDefinition.Dropdown(
                "cuadvancedbossbar.display.barskin",
                "Default boss bar",
                "Selects the boss bar skin used by default.",
                SettingsCategory,
                SelectedBossBarIndex,
                choices,
                value =>
                {
                    SelectedBossBarIndex = value;
                    SelectedBossBarId = choices[SelectedBossBarIndex].Key;
                    PlayerPrefs.SetInt(SelectedBarIndexKey, SelectedBossBarIndex);
                    PlayerPrefs.SetString(SelectedBarIdKey, SelectedBossBarId);
                    PlayerPrefs.Save();
                }
            )
        );
    }

    private static ModDropdownChoice[] BuildBossBarChoices(IReadOnlyList<BossBarSkin> bossBarSkins)
    {
        if (bossBarSkins.Count == 0)
        {
            return new[] { new ModDropdownChoice("none", "None") };
        }

        return bossBarSkins
            .Select(skin => new ModDropdownChoice(skin.Id, skin.DisplayName))
            .ToArray();
    }

    private static int GetSavedBossBarIndex(ModDropdownChoice[] choices)
    {
        string savedId = PlayerPrefs.GetString(SelectedBarIdKey, string.Empty);
        if (!string.IsNullOrEmpty(savedId))
        {
            for (int i = 0; i < choices.Length; i++)
            {
                if (string.Equals(choices[i].Key, savedId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }

        return Mathf.Clamp(PlayerPrefs.GetInt(SelectedBarIndexKey, 0), 0, choices.Length - 1);
    }
}
