using System;
using System.Collections.Generic;
using UnityEngine;

namespace CUAdvancedBossBar;

internal enum BossBarPart
{
    Frame,
    Fill,
}

internal sealed class BossBarBuilder
{
    internal BossBarBuilder(string id)
    {
        Id = id;
    }

    internal string Id { get; }
    private Sprite Frame { get; set; }
    private Sprite Fill { get; set; }

    internal void SetPart(BossBarPart part, Sprite sprite)
    {
        switch (part)
        {
            case BossBarPart.Frame:
                Frame = sprite;
                break;
            case BossBarPart.Fill:
                Fill = sprite;
                break;
        }
    }

    internal BossBarSkin BuildOrNull()
    {
        if (Frame == null || Fill == null)
        {
            return null;
        }

        return new BossBarSkin(Id, ToDisplayName(Id), Frame, Fill);
    }

    private static string ToDisplayName(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return id;
        }

        List<char> chars = new(id.Length + 4);
        for (int i = 0; i < id.Length; i++)
        {
            char current = id[i];
            if (
                i > 0
                && char.IsUpper(current)
                && !char.IsWhiteSpace(id[i - 1])
                && !char.IsUpper(id[i - 1])
            )
            {
                chars.Add(' ');
            }

            chars.Add(current == '_' || current == '-' ? ' ' : current);
        }

        return new string(chars.ToArray()).Trim();
    }
}

internal sealed class BossBarSkin
{
    internal BossBarSkin(string id, string displayName, Sprite frame, Sprite fill)
    {
        Id = id;
        DisplayName = displayName;
        Frame = frame;
        Fill = fill;
    }

    internal string Id { get; }
    internal string DisplayName { get; }
    internal Sprite Frame { get; }
    internal Sprite Fill { get; }
}
