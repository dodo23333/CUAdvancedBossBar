using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CUAdvancedBossBar;

internal sealed class BossBarHud
{
    private readonly int bottomMargin;
    private readonly int nameHeight;
    private readonly int nameGap;
    private readonly GameObject rootObject;
    private readonly RectTransform rootRect;
    private const float FrameFillStartPixel = 32f;

    private readonly RectTransform fillRoot;
    private readonly Image fill;
    private readonly Image frame;
    private readonly TextMeshProUGUI nameText;
    private readonly TextMeshProUGUI healthText;
    private BossBarSkin skin;
    private TMP_FontAsset gameFont;
    private float barScale = 1;

    internal bool IsDestroyed => rootObject == null;

    internal BossBarHud(int bottomMargin, int nameHeight, int nameGap)
    {
        this.bottomMargin = bottomMargin;
        this.nameHeight = nameHeight;
        this.nameGap = nameGap;

        rootObject = new GameObject("CU Advanced Boss Bar HUD", typeof(RectTransform));
        Object.DontDestroyOnLoad(rootObject);
        rootRect = rootObject.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0f);
        rootRect.anchorMax = new Vector2(0.5f, 0f);
        rootRect.pivot = new Vector2(0.5f, 0f);
        rootRect.sizeDelta = Vector2.zero;

        fillRoot = CreateRect("Fill", rootObject.transform);
        fillRoot.gameObject.AddComponent<RectMask2D>();
        fill = CreateImage("Fill Image", fillRoot.transform);
        frame = CreateImage("Frame", rootObject.transform);

        nameText = CreateHudText("Boss Name", rootObject.transform, 24f);
        RectTransform nameRect = nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0.5f, 1f);
        nameRect.anchorMax = new Vector2(0.5f, 1f);
        nameRect.pivot = new Vector2(0.5f, 0f);
        nameRect.anchoredPosition = new Vector2(0f, nameGap);
        nameRect.sizeDelta = new Vector2(0f, nameHeight);

        healthText = CreateHudText("Boss Health", rootObject.transform, 16f);
        RectTransform healthRect = healthText.rectTransform;
        healthRect.anchorMin = Vector2.zero;
        healthRect.anchorMax = Vector2.one;
        healthRect.offsetMin = Vector2.zero;
        healthRect.offsetMax = Vector2.zero;

        SetVisible(false);
    }

    internal void Update(
        BossBarSkin skin,
        float fillRatio,
        string bossName,
        string healthText,
        int offsetX,
        int offsetY,
        int nameFontSize,
        int healthFontSize,
        float bossBarScale
    )
    {
        SetVisible(true);
        AttachToGameCanvasBeforeRadialMenu();

        rootRect.anchoredPosition = new Vector2(offsetX, bottomMargin - offsetY);
        nameText.fontSize = nameFontSize;
        this.healthText.fontSize = healthFontSize;

        if (!ReferenceEquals(this.skin, skin) || barScale != bossBarScale)
        {
            this.skin = skin;
            barScale = bossBarScale;
            fill.sprite = skin.Fill;
            frame.sprite = skin.Frame;
            LayoutSprites();
        }

        TryApplyGameFont();
        LayoutFill(fillRatio);
        nameText.text = bossName;
        nameText.enabled = !string.IsNullOrEmpty(bossName);
        this.healthText.text = healthText;
        this.healthText.enabled = !string.IsNullOrEmpty(healthText);
    }

    internal void SetVisible(bool visible)
    {
        if (rootObject != null && rootObject.activeSelf != visible)
        {
            rootObject.SetActive(visible);
        }
    }

    internal void Destroy()
    {
        if (rootObject != null)
        {
            Object.Destroy(rootObject);
        }
    }

    private void LayoutSprites()
    {
        float barWidth = GetDisplayBarWidth();
        float barHeight = GetDisplayBarHeight();
        rootRect.sizeDelta = new Vector2(barWidth, barHeight);
        nameText.rectTransform.sizeDelta = new Vector2(barWidth, nameHeight);

        LayoutRect(frame.rectTransform, 0f, barWidth);
        LayoutFill(1f);
    }

    private void LayoutFill(float fillRatio)
    {
        float fillX = FrameFillStartPixel * barScale;
        float fullFillWidth = skin.Fill.rect.width * barScale;
        float fillWidth = fullFillWidth * Mathf.Clamp01(fillRatio);
        LayoutRect(fillRoot, fillX, fillWidth);
        LayoutRect(fill.rectTransform, 0f, fullFillWidth);
        fill.gameObject.SetActive(fillWidth > 0f && fullFillWidth > 0f);
    }

    private float GetDisplayBarWidth() => skin.Frame.rect.width * barScale;

    private float GetDisplayBarHeight() => skin.Frame.rect.height * barScale;

    private void LayoutRect(RectTransform rect, float x, float width)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(width, GetDisplayBarHeight());
    }

    private void AttachToGameCanvasBeforeRadialMenu()
    {
        PlayerCamera playerCamera = PlayerCamera.main;
        if (playerCamera == null || playerCamera.mainCanvas == null)
        {
            return;
        }

        Transform desiredParent = playerCamera.mainCanvas.transform;
        if (rootObject.transform.parent != desiredParent)
        {
            rootObject.transform.SetParent(desiredParent, false);
            rootObject.transform.localScale = Vector3.one;
        }

        Transform radialCanvasChild = FindDirectChildAncestor(
            desiredParent,
            playerCamera.radialMenu
        );
        if (radialCanvasChild != null)
        {
            rootObject.transform.SetSiblingIndex(radialCanvasChild.GetSiblingIndex());
        }
    }

    private static Transform FindDirectChildAncestor(Transform root, Transform descendant)
    {
        if (root == null || descendant == null)
        {
            return null;
        }

        Transform current = descendant;
        while (current.parent != null && current.parent != root)
        {
            current = current.parent;
        }

        return current.parent == root ? current : null;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject gameObject = new(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject.GetComponent<RectTransform>();
    }

    private static Image CreateImage(string name, Transform parent)
    {
        GameObject gameObject = new(name, typeof(RectTransform), typeof(Image));
        gameObject.transform.SetParent(parent, false);
        Image image = gameObject.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = false;
        return image;
    }

    private static TextMeshProUGUI CreateHudText(string name, Transform parent, float fontSize)
    {
        GameObject gameObject = new(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        gameObject.transform.SetParent(parent, false);
        gameObject.transform.localScale = Vector3.one;

        TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Normal;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;

        return text;
    }

    private void TryApplyGameFont()
    {
        if (gameFont != null)
        {
            return;
        }

        TMP_FontAsset resolvedFont = ResolveGameFont();
        if (resolvedFont == null)
        {
            return;
        }

        gameFont = resolvedFont;
        nameText.font = resolvedFont;
        healthText.font = resolvedFont;
    }

    private static TMP_FontAsset ResolveGameFont()
    {
        PlayerCamera playerCamera = PlayerCamera.main;
        if (playerCamera == null)
        {
            return null;
        }

        TextMeshProUGUI[] preferredTexts =
        {
            playerCamera.statusText,
            playerCamera.holdingText,
            playerCamera.radialText,
            playerCamera.consciousnessText,
            playerCamera.timescaleText,
        };

        foreach (TextMeshProUGUI text in preferredTexts)
        {
            if (text != null && text.font != null)
            {
                return text.font;
            }
        }

        return null;
    }
}
