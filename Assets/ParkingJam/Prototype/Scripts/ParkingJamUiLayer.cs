using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UIElements;
using AtlasPopulationMode = UnityEngine.TextCore.Text.AtlasPopulationMode;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;
using Object = UnityEngine.Object;
using ToolkitImage = UnityEngine.UIElements.Image;

internal sealed class ParkingJamUiLayer : IDisposable
{
    private readonly GameObject host;
    private readonly PanelSettings panelSettings;
    private readonly PanelTextSettings textSettings;
    private readonly FontAsset distanceFieldFont;
    private readonly VisualElement root;
    private readonly FontDefinition fontDefinition;
    private readonly List<VisualElement> elements = new List<VisualElement>();
    private RenderTexture renderTarget;
    private Vector2Int screenSize;
    private int cursor;
    private bool disposed;

    public ParkingJamUiLayer(Transform parent, Font font)
    {
        panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
        panelSettings.name = "Clear The Lot screen panel";
        panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
        panelSettings.scale = 1f;
        panelSettings.sortingOrder = 100;
        panelSettings.themeStyleSheet =
            Resources.Load<ThemeStyleSheet>("ParkingJam/UI/ParkingJamRuntimeTheme");

        if (font != null)
        {
            distanceFieldFont = FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA,
                1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (distanceFieldFont != null)
            {
                distanceFieldFont.name = "Clear The Lot Vietnamese SDF";
                if (distanceFieldFont.atlasTexture != null)
                {
                    distanceFieldFont.atlasTexture.filterMode = FilterMode.Bilinear;
                }
            }
        }

        fontDefinition = distanceFieldFont != null ? FontDefinition.FromSDFFont(distanceFieldFont)
            : font != null ? FontDefinition.FromFont(font) : default;
        textSettings = ScriptableObject.CreateInstance<PanelTextSettings>();
        panelSettings.textSettings = textSettings;

        host = new GameObject("Giao diện Clear The Lot");
        host.SetActive(false);
        host.transform.SetParent(parent, false);
        UIDocument document = host.AddComponent<UIDocument>();
        document.panelSettings = panelSettings;
        host.SetActive(true);

        root = document.rootVisualElement;
        root.pickingMode = PickingMode.Ignore;
        root.focusable = false;
        root.style.flexGrow = 1f;
    }

    public void Begin(int width, int height)
    {
        Vector2Int size = new Vector2Int(width, height);
        if (size != screenSize)
        {
            screenSize = size;
            ConfigureRenderTarget(size);
        }

        cursor = 0;
    }

    private void ConfigureRenderTarget(Vector2Int size)
    {
        ReleaseRenderTarget();
        if (size.x <= 0 || size.y <= 0)
        {
            return;
        }

        // Small screens benefit most from a second sample per axis. Keep the
        // extra render target bounded and use the native panel on larger screens.
        const float pixelBudget = 3145728f;
        float maxByMemory = Mathf.Sqrt(pixelBudget / ((float)size.x * size.y));
        float maxByDevice = SystemInfo.maxTextureSize / (float)Mathf.Max(size.x, size.y);
        float scale = Mathf.Min(2f, Mathf.Min(maxByMemory, maxByDevice));
        if (scale < 1.25f)
        {
            return;
        }

        var target = new RenderTexture(Mathf.CeilToInt(size.x * scale),
            Mathf.CeilToInt(size.y * scale), 24, RenderTextureFormat.ARGB32)
        {
            name = "Smooth UI render target",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        if (!target.Create())
        {
            Object.Destroy(target);
            return;
        }

        renderTarget = target;
        panelSettings.scale = scale;
        panelSettings.targetTexture = renderTarget;
        panelSettings.clearColor = true;
        panelSettings.colorClearValue = Color.clear;
        panelSettings.clearDepthStencil = true;
    }

    private void ReleaseRenderTarget()
    {
        panelSettings.targetTexture = null;
        panelSettings.scale = 1f;
        panelSettings.clearColor = false;
        if (renderTarget != null)
        {
            renderTarget.Release();
            Object.Destroy(renderTarget);
            renderTarget = null;
        }
    }

    public void Composite()
    {
        if (renderTarget != null)
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                renderTarget, ScaleMode.StretchToFill, true);
        }
    }

    public void End()
    {
        // Unused entries are a suffix of the preceding frame's paint list.
        for (int i = cursor; i < elements.Count; i++)
        {
            elements[i].style.display = DisplayStyle.None;
        }
    }

    public void Box(Rect pixels, Color fill, float radius)
    {
        VisualElement box = Next<VisualElement>(pixels);
        box.style.backgroundColor = fill;
        box.style.borderTopLeftRadius = radius;
        box.style.borderTopRightRadius = radius;
        box.style.borderBottomLeftRadius = radius;
        box.style.borderBottomRightRadius = radius;
    }

    public void Text(Rect pixels, string label, float size, Color color, FontStyle fontStyle,
        TextAnchor alignment, bool wrap)
    {
        TextElement text = Next<TextElement>(pixels);
        text.enableRichText = false;
        text.emojiFallbackSupport = false;
        text.style.unityFontDefinition = fontDefinition;
        text.style.fontSize = size;
        text.style.unityFontStyleAndWeight = fontStyle;
        text.style.unityTextAlign = alignment;
        text.style.color = color;
        text.style.whiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap;
        text.style.overflow = Overflow.Hidden;
        text.style.textOverflow = TextOverflow.Clip;
        text.text = label;
    }

    public void Image(Rect pixels, Texture2D texture, Color tint, float angleDegrees = 0f, Rect? uv = null)
    {
        ToolkitImage image = Next<ToolkitImage>(pixels);
        image.image = texture;
        Rect region = uv ?? new Rect(0f, 0f, 1f, 1f);
        if (image.uv != region)
        {
            image.uv = region;
            // Changing UVs on a pooled Image does not invalidate its cached mesh.
            image.MarkDirtyRepaint();
        }
        image.scaleMode = ScaleMode.StretchToFill;
        image.tintColor = tint;
        image.style.rotate = new Rotate(Angle.Degrees(angleDegrees));
    }

    private sealed class BackdropElement : VisualElement { }

    public void Backdrop(Rect pixels, Texture2D texture)
    {
        var element = Next<BackdropElement>(pixels);
        element.style.backgroundImage = Background.FromTexture2D(texture);
        int slice = Mathf.RoundToInt(texture.width * 0.32f);
        element.style.unitySliceLeft = slice;
        element.style.unitySliceRight = slice;
        element.style.unitySliceTop = slice;
        element.style.unitySliceBottom = slice;
        element.style.unitySliceScale = Mathf.Min(pixels.width, pixels.height) / texture.width;
    }

    public void HintTapFocus(Rect screen, Rect face, float reveal, float contact)
    {
        Next<ParkingJamHintFocus>(screen).SetTap(face, reveal, contact);
    }

    public void HintRouteFocus(Rect screen, Vector2 start, Vector2 end, Vector2 bay, int cells,
        float cellSize, float progress, float arrival)
    {
        Next<ParkingJamHintFocus>(screen).SetRoute(start, end, bay, cells, cellSize, progress, arrival);
    }

    public void MapRoad(Rect pixels, bool horizontal, float nodeSize)
    {
        Next<ParkingJamMapRoad>(pixels).SetLayout(horizontal, nodeSize);
    }
    public void Icon(Rect pixels, ToyIcon icon)
    {
        Next<ToyUiIcon>(pixels).SetIcon(icon);
    }

    private T Next<T>(Rect pixels) where T : VisualElement, new()
    {
        T element;
        if (cursor < elements.Count && elements[cursor].GetType() == typeof(T))
        {
            element = (T)elements[cursor];
        }
        else
        {
            element = new T
            {
                pickingMode = PickingMode.Ignore,
                focusable = false
            };
            element.style.position = Position.Absolute;
            element.style.paddingLeft = 0f;
            element.style.paddingRight = 0f;
            element.style.paddingTop = 0f;
            element.style.paddingBottom = 0f;
            element.style.marginLeft = 0f;
            element.style.marginRight = 0f;
            element.style.marginTop = 0f;
            element.style.marginBottom = 0f;
            if (element is ToolkitImage)
            {
                element.usageHints = UsageHints.DynamicTransform;
                element.style.transformOrigin = new TransformOrigin(Length.Percent(50f), Length.Percent(50f));
            }

            // Keep the same sibling order as the draw calls, including the popup shade.
            if (cursor < elements.Count)
            {
                elements[cursor].RemoveFromHierarchy();
                elements[cursor] = element;
                root.Insert(cursor, element);
            }
            else
            {
                elements.Add(element);
                root.Add(element);
            }
        }

        cursor++;
        element.style.display = DisplayStyle.Flex;
        element.style.left = pixels.x;
        element.style.top = pixels.y;
        element.style.width = Mathf.Max(0f, pixels.width);
        element.style.height = Mathf.Max(0f, pixels.height);
        return element;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;

        root.Clear();
        elements.Clear();
        if (host != null)
        {
            host.SetActive(false);
            Object.Destroy(host);
        }
        ReleaseRenderTarget();
        if (distanceFieldFont != null)
        {
            Texture2D[] atlases = distanceFieldFont.atlasTextures;
            if (atlases != null)
            {
                foreach (Texture2D atlas in atlases)
                {
                    Object.Destroy(atlas);
                }
            }
            Object.Destroy(distanceFieldFont.material);
            Object.Destroy(distanceFieldFont);
        }
        Object.Destroy(textSettings);
        Object.Destroy(panelSettings);
    }
}
