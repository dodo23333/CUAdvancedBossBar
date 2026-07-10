using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using CUCoreLib.Helpers;
using UnityEngine;

namespace CUAdvancedBossBar;

internal static class BossBarSkinLoader
{
    private const string AssetCachePrefix = "cuadvancedbossbar.bossbar";
    private const string BossBarImagesFolder = "HealthBars";

    internal static List<BossBarSkin> Load(BaseUnityPlugin plugin, ManualLogSource logger)
    {
        Dictionary<string, BossBarBuilder> builders = new(StringComparer.OrdinalIgnoreCase);
        string pluginDirectory = Path.GetDirectoryName(plugin.Info.Location) ?? Paths.PluginPath;
        string imagesDirectory = Path.Combine(pluginDirectory, BossBarImagesFolder);

        if (!Directory.Exists(imagesDirectory))
        {
            logger.LogWarning($"Boss bar image folder was not found: {imagesDirectory}");
            return new List<BossBarSkin>();
        }

        foreach (
            string imagePath in Directory.GetFiles(
                imagesDirectory,
                "*.png",
                SearchOption.TopDirectoryOnly
            )
        )
        {
            string relativePath = BossBarImagesFolder + "/" + Path.GetFileName(imagePath);
            if (!TryParseBossBarFile(relativePath, out string skinId, out BossBarPart part))
            {
                continue;
            }

            if (!builders.TryGetValue(skinId, out BossBarBuilder builder))
            {
                builder = new BossBarBuilder(skinId);
                builders.Add(skinId, builder);
            }

            try
            {
                Sprite sprite = AssetLoader.LoadSpriteFromPluginFolder(plugin, relativePath);
                if (sprite == null)
                {
                    logger.LogWarning(
                        $"CUCoreLib returned null while loading boss bar sprite '{relativePath}'."
                    );
                    continue;
                }

                string cacheId =
                    $"{AssetCachePrefix}.{skinId.ToLowerInvariant()}.{part.ToString().ToLowerInvariant()}";
                AssetLoader.CacheSprite(cacheId, sprite);
                builder.SetPart(part, sprite);
            }
            catch (Exception ex)
            {
                logger.LogWarning($"Failed to load boss bar sprite '{relativePath}': {ex.Message}");
            }
        }

        List<BossBarSkin> skins = new();
        foreach (
            BossBarBuilder builder in builders.Values.OrderBy(
                builder => builder.Id,
                StringComparer.OrdinalIgnoreCase
            )
        )
        {
            BossBarSkin skin = builder.BuildOrNull();
            if (skin == null)
            {
                logger.LogWarning(
                    $"Boss bar skin '{builder.Id}' is incomplete. Required parts: Frame and Fill."
                );
                continue;
            }

            skins.Add(skin);
        }

        return skins;
    }

    private static bool TryParseBossBarFile(
        string filePath,
        out string skinId,
        out BossBarPart part
    )
    {
        skinId = string.Empty;
        part = BossBarPart.Frame;

        string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(filePath);

        return TryExtractPart(
                fileNameWithoutExtension,
                "_Frame",
                BossBarPart.Frame,
                out skinId,
                out part
            )
            || TryExtractPart(
                fileNameWithoutExtension,
                "_Fill",
                BossBarPart.Fill,
                out skinId,
                out part
            );
    }

    private static bool TryExtractPart(
        string fileNameWithoutExtension,
        string suffix,
        BossBarPart matchedPart,
        out string skinId,
        out BossBarPart part
    )
    {
        skinId = string.Empty;
        part = BossBarPart.Frame;

        if (!fileNameWithoutExtension.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        skinId = fileNameWithoutExtension
            .Substring(0, fileNameWithoutExtension.Length - suffix.Length)
            .TrimEnd('_', '-', ' ');
        if (string.IsNullOrWhiteSpace(skinId))
        {
            return false;
        }

        part = matchedPart;
        return true;
    }
}
