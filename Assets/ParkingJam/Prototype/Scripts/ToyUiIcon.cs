using UnityEngine;
using UnityEngine.UIElements;

internal enum ToyIcon
{
    Coin, Star, Hint, Lock, Flag, Restart, Shop, Back, Steps, Trophy, NoAds, Settings, Music, Speaker
}

internal sealed class ToyUiIcon : VisualElement
{
    private static readonly Color Ink = new Color32(51, 86, 84, 255);
    private static readonly Color Teal = new Color32(52, 161, 152, 255);
    private static readonly Color Mint = new Color32(159, 229, 199, 255);
    private static readonly Color Cream = new Color32(255, 246, 208, 255);
    private static readonly Color Brass = new Color32(154, 96, 45, 255);
    private static readonly Color Amber = new Color32(234, 158, 55, 255);
    private static readonly Color Gold = new Color32(255, 211, 91, 255);
    private static readonly Color Coral = new Color32(250, 139, 114, 255);
    private ToyIcon icon;

    public ToyUiIcon()
    {
        pickingMode = PickingMode.Ignore;
        generateVisualContent += Draw;
    }

    public void SetIcon(ToyIcon value)
    {
        if (icon != value)
        {
            icon = value;
            MarkDirtyRepaint();
        }
    }

    private void Draw(MeshGenerationContext context)
    {
        float scale = Mathf.Min(contentRect.width, contentRect.height) / 32f;
        if (scale <= 0f) return;
        var pen = new IconPen(context.painter2D, contentRect.center - Vector2.one * (16f * scale), scale);
        switch (icon)
        {
            case ToyIcon.Coin: Coin(pen); break;
            case ToyIcon.Star: Star(pen); break;
            case ToyIcon.Hint: Hint(pen); break;
            case ToyIcon.Lock: Lock(pen); break;
            case ToyIcon.Flag: Flag(pen); break;
            case ToyIcon.Restart: Restart(pen); break;
            case ToyIcon.Shop: Shop(pen); break;
            case ToyIcon.Back: Back(pen); break;
            case ToyIcon.Steps: Steps(pen); break;
            case ToyIcon.Trophy: Trophy(pen); break;
            case ToyIcon.NoAds: NoAds(pen); break;
            case ToyIcon.Settings: Settings(pen); break;
            case ToyIcon.Music: Music(pen); break;
            case ToyIcon.Speaker: Speaker(pen); break;
        }
    }

    private static void Settings(IconPen p)
    {
        const int teeth = 8;
        for (int i = 0; i < teeth; i++)
        {
            float angle = i * (2f * Mathf.PI / teeth);
            void GearPoint(float offset, float radius, bool start = false)
            {
                float x = 16f + Mathf.Cos(angle + offset) * radius;
                float y = 16f + Mathf.Sin(angle + offset) * radius;
                if (start) p.Start(x, y);
                else p.Line(x, y);
            }
            GearPoint(-0.34f, 10.4f, i == 0);
            GearPoint(-0.19f, 13.3f);
            GearPoint(0.19f, 13.3f);
            GearPoint(0.34f, 10.4f);
        }
        p.Finish(Teal, Ink, 1.6f);
        p.Disc(16f, 16f, 5.5f, Cream, Ink, 1.4f);
    }

    private static void Music(IconPen p)
    {
        p.Start(11f, 22f); p.Line(11f, 8f); p.Line(25f, 5f);
        p.Line(25f, 20f); p.Stroke(Ink, 3.5f);
        p.Start(11f, 12f); p.Line(25f, 9f); p.Stroke(Teal, 3f);
        p.Disc(8f, 23.5f, 4.4f, Mint, Ink, 1.5f);
        p.Disc(22f, 21f, 4.4f, Mint, Ink, 1.5f);
    }

    private static void Speaker(IconPen p)
    {
        p.Start(3.5f, 12f); p.Line(9f, 12f); p.Line(16.5f, 5.8f);
        p.Line(16.5f, 26.2f); p.Line(9f, 20f); p.Line(3.5f, 20f); p.Finish(Gold, Brass, 1.7f);
        p.Start(20.5f, 11.2f); p.Curve(25f, 16f, 20.5f, 20.8f); p.Stroke(Brass, 2.2f);
        p.Start(24.5f, 7.3f); p.Curve(33f, 16f, 24.5f, 24.7f); p.Stroke(Brass, 2.2f);
    }

    private static void NoAds(IconPen p)
    {
        p.Tile(3f, 6f, 26f, 20f, 3f, Mint, Ink, 1.6f);
        p.Start(13f, 11f); p.Line(21f, 16f); p.Line(13f, 21f); p.Finish(Cream, Ink, 1.2f);
        p.Start(5f, 27f); p.Line(27f, 5f); p.Stroke(Ink, 4.5f);
        p.Start(5f, 27f); p.Line(27f, 5f); p.Stroke(Coral, 2.7f);
    }

    private static void Coin(IconPen p)
    {
        p.Disc(16.3f, 17.2f, 13f, Amber, Brass, 1.4f);
        p.Disc(15.4f, 15.3f, 12f, Gold, Brass, 1.2f);
        p.Disc(15.4f, 15.3f, 8.9f, Amber, Cream, 1f);
        p.Start(15.5f, 8f);
        p.Line(18f, 13f); p.Line(23f, 15.5f); p.Line(18f, 18f);
        p.Line(15.5f, 23f); p.Line(13f, 18f); p.Line(8f, 15.5f); p.Line(13f, 13f);
        p.Finish(Cream, Brass, 0.75f);
        p.Start(6.8f, 10.5f); p.Curve(8.7f, 7f, 12.1f, 5.8f);
        p.Stroke(Cream, 1.4f);
    }

    private static void Star(IconPen p)
    {
        p.Start(16f, 2.5f);
        p.Curve(17.3f, 2.5f, 18f, 4.2f);
        p.Line(21f, 10.4f); p.Line(28f, 11.4f);
        p.Curve(31f, 11.8f, 28.9f, 14.1f); p.Line(23.6f, 19.3f); p.Line(24.7f, 26.4f);
        p.Curve(25.2f, 29.5f, 22.4f, 28.1f); p.Line(16f, 24.8f); p.Line(9.6f, 28.1f);
        p.Curve(6.8f, 29.5f, 7.3f, 26.4f); p.Line(8.4f, 19.3f); p.Line(3.1f, 14.1f);
        p.Curve(1f, 11.8f, 4f, 11.4f); p.Line(11f, 10.4f); p.Line(14f, 4.2f);
        p.Curve(14.7f, 2.5f, 16f, 2.5f);
        p.Finish(Gold, Brass, 1.45f);
        p.Start(7f, 13.5f); p.Line(12.5f, 12.7f); p.Line(15.7f, 6.5f); p.Stroke(Cream, 1.9f);
        p.Start(10f, 25.4f); p.Line(16f, 22.1f); p.Line(22.2f, 25.4f); p.Stroke(Amber, 1.6f);
    }

    private static void Hint(IconPen p)
    {
        p.Start(11.2f, 23f);
        p.Curve(11.3f, 20.6f, 8.8f, 18.1f); p.Curve(5.7f, 15.2f, 6.1f, 11.1f);
        p.Curve(7.1f, 3.8f, 16f, 3.7f); p.Curve(24.7f, 3.8f, 25.9f, 11.1f);
        p.Curve(26.3f, 15.2f, 23.2f, 18.1f); p.Curve(20.8f, 20.6f, 20.8f, 23f);
        p.Finish(Gold, Brass, 1.5f);
        p.Start(10f, 11.5f); p.Curve(11.1f, 7.7f, 15.3f, 7.3f); p.Stroke(Cream, 2.1f);
        p.Start(12.5f, 15.5f); p.Line(16f, 18.2f); p.Line(19.5f, 15.5f); p.Stroke(Brass, 1.5f);
        p.Start(16f, 18.2f); p.Line(16f, 23f); p.Stroke(Brass, 1.5f);
        p.Disc(16f, 26.7f, 3f, Ink);
        p.Tile(10.8f, 22.6f, 10.4f, 5f, 1.8f, Mint, Ink, 1.25f);
        p.Start(1.8f, 11.4f); p.Line(3.7f, 12f); p.Stroke(Amber, 2f);
        p.Start(28.3f, 12f); p.Line(30.2f, 11.4f); p.Stroke(Amber, 2f);
    }

    private static void Lock(IconPen p)
    {
        p.Start(9.2f, 16f); p.Line(9.2f, 10.4f);
        p.Curve(9.2f, 4.2f, 16f, 4.2f); p.Curve(22.8f, 4.2f, 22.8f, 10.4f); p.Line(22.8f, 16f);
        p.Stroke(Ink, 5.4f);
        p.Start(9.2f, 15.5f); p.Line(9.2f, 10.4f);
        p.Curve(9.2f, 4.2f, 16f, 4.2f); p.Curve(22.8f, 4.2f, 22.8f, 10.4f); p.Line(22.8f, 15.5f);
        p.Stroke(Mint, 2.4f);
        p.Tile(5.5f, 13.8f, 21f, 15f, 3.4f, Gold, Brass, 1.5f);
        p.Start(8.6f, 17f); p.Line(13.1f, 17f); p.Stroke(Cream, 1.7f);
        p.Disc(16f, 20.6f, 2.2f, Brass);
        p.Start(16f, 21.4f); p.Line(16f, 24.5f); p.Stroke(Brass, 2.3f);
    }

    private static void Flag(IconPen p)
    {
        p.Start(7f, 28.4f); p.Line(7f, 4.5f); p.Stroke(Ink, 3.4f);
        p.Start(7.6f, 5.3f); p.Line(26.4f, 5.3f); p.Line(26.4f, 19.4f); p.Line(7.6f, 19.4f);
        p.Finish(Cream, Ink, 1.5f);
        p.Tile(8.1f, 5.9f, 5.9f, 6.4f, 0f, Teal);
        p.Tile(14f, 12.3f, 5.9f, 6.5f, 0f, Ink);
        p.Tile(19.9f, 5.9f, 5.9f, 6.4f, 0f, Teal);
        p.Disc(7f, 3.7f, 2.3f, Gold, Brass, 0.9f);
    }

    private static void Restart(IconPen p)
    {
        p.Start(24.2f, 11.4f); p.Curve(20f, 3.2f, 12f, 7.1f);
        p.Curve(3.8f, 11.5f, 7.8f, 20.3f); p.Curve(12.7f, 29.2f, 22.3f, 23.2f);
        p.Stroke(Ink, 6.3f);
        p.Start(24.2f, 11.4f); p.Curve(20f, 3.2f, 12f, 7.1f);
        p.Curve(3.8f, 11.5f, 7.8f, 20.3f); p.Curve(12.7f, 29.2f, 22.3f, 23.2f);
        p.Stroke(Mint, 3.8f);
        p.Start(27.6f, 6.9f); p.Line(26.6f, 16.4f); p.Line(17.3f, 13.3f);
        p.Finish(Mint, Ink, 1.4f);
    }

    private static void Shop(IconPen p)
    {
        p.Tile(5.2f, 12.8f, 21.7f, 15.5f, 2.3f, Cream, Brass, 1.4f);
        p.Tile(8.2f, 18f, 6.2f, 6f, 1.1f, Mint, Ink, 1f);
        p.Tile(17.2f, 17.6f, 6.1f, 10.1f, 1.1f, Teal, Ink, 1f);
        p.Start(3.3f, 12.8f); p.Line(7.3f, 4.5f); p.Line(24.8f, 4.5f); p.Line(28.7f, 12.8f);
        p.Curve(29f, 16.8f, 25.5f, 16.8f); p.Curve(23.7f, 16.8f, 22.7f, 15f);
        p.Curve(20f, 18.1f, 17f, 15.3f); p.Curve(14.8f, 18f, 11.7f, 15.2f);
        p.Curve(8.7f, 18f, 6.5f, 15.6f); p.Curve(3.2f, 16.4f, 3.3f, 12.8f);
        p.Finish(Coral, Brass, 1.4f);
        p.Start(11f, 5.3f); p.Line(14f, 5.3f); p.Line(13.6f, 12.7f); p.Line(8.4f, 12.7f); p.Finish(Cream);
        p.Start(18f, 5.3f); p.Line(21f, 5.3f); p.Line(23.6f, 12.7f); p.Line(18.4f, 12.7f); p.Finish(Cream);
    }

    private static void Back(IconPen p)
    {
        p.Start(15.2f, 5.5f); p.Curve(16.9f, 4.9f, 16.9f, 7.2f); p.Line(16.9f, 11.6f);
        p.Line(26f, 11.6f); p.Curve(28f, 11.6f, 28f, 13.8f); p.Line(28f, 18.1f);
        p.Curve(28f, 20.4f, 26f, 20.4f); p.Line(16.9f, 20.4f); p.Line(16.9f, 25f);
        p.Curve(16.9f, 27.5f, 14.7f, 26.1f); p.Line(3.8f, 17.8f);
        p.Curve(1.9f, 16f, 3.8f, 14.4f); p.Line(15.2f, 5.5f);
        p.Finish(Mint, Ink, 1.7f);
        p.Start(7.8f, 15.3f); p.Line(13.7f, 10.6f); p.Stroke(Cream, 1.6f);
    }

    private static void Steps(IconPen p)
    {
        p.Start(7f, 26f); p.Line(7f, 18.8f); p.Curve(7f, 15.3f, 10.8f, 15.3f);
        p.Line(18.5f, 15.3f); p.Curve(22f, 15.3f, 22f, 11.9f); p.Line(22f, 7.7f);
        p.Stroke(Ink, 5.5f);
        p.Start(7f, 25.5f); p.Line(7f, 18.8f); p.Curve(7f, 15.3f, 10.8f, 15.3f);
        p.Line(18.5f, 15.3f); p.Curve(22f, 15.3f, 22f, 11.9f); p.Line(22f, 7.7f);
        p.Stroke(Mint, 2.8f);
        p.Start(15.8f, 8.8f); p.Line(22f, 2.8f); p.Line(28.2f, 8.8f); p.Finish(Gold, Brass, 1.4f);
        p.Disc(7f, 26f, 3.5f, Gold, Brass, 1.1f);
    }

    private static void Trophy(IconPen p)
    {
        p.Start(9.3f, 7.9f); p.Line(3.5f, 7.9f); p.Curve(3.2f, 16.7f, 11.7f, 16.8f);
        p.Stroke(Brass, 4.2f);
        p.Start(22.7f, 7.9f); p.Line(28.5f, 7.9f); p.Curve(28.8f, 16.7f, 20.3f, 16.8f);
        p.Stroke(Brass, 4.2f);
        p.Start(9.3f, 7.9f); p.Line(3.5f, 7.9f); p.Curve(3.2f, 16.7f, 11.7f, 16.8f); p.Stroke(Gold, 2f);
        p.Start(22.7f, 7.9f); p.Line(28.5f, 7.9f); p.Curve(28.8f, 16.7f, 20.3f, 16.8f); p.Stroke(Gold, 2f);
        p.Tile(13.8f, 18.3f, 4.4f, 8.5f, 1.2f, Amber, Brass, 1f);
        p.Start(7.9f, 4.7f); p.Line(24.1f, 4.7f); p.Line(23.5f, 11.9f);
        p.Curve(22.8f, 19.6f, 16f, 20.6f); p.Curve(9.2f, 19.6f, 8.5f, 11.9f);
        p.Finish(Gold, Brass, 1.4f);
        p.Start(11.4f, 7.7f); p.Curve(11.5f, 12f, 13f, 14.6f); p.Stroke(Cream, 1.8f);
        p.Tile(9.3f, 25.4f, 13.4f, 3.8f, 1.3f, Teal, Ink, 1.1f);
    }

    // All icon paths use a shared 32-unit drawing space.
    private struct IconPen
    {
        private readonly Painter2D painter;
        private readonly Vector2 origin;
        private readonly float scale;
        private Vector2 pathStart;

        public IconPen(Painter2D painter, Vector2 origin, float scale)
        {
            this.painter = painter;
            this.origin = origin;
            this.scale = scale;
            pathStart = Vector2.zero;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
        }

        private Vector2 Point(float x, float y) => origin + new Vector2(x, y) * scale;

        public void Start(float x, float y)
        {
            painter.BeginPath();
            pathStart = Point(x, y);
            painter.MoveTo(pathStart);
        }

        public void Line(float x, float y) => painter.LineTo(Point(x, y));

        public void Curve(float cx, float cy, float x, float y) =>
            painter.QuadraticCurveTo(Point(cx, cy), Point(x, y));

        public void Stroke(Color color, float width)
        {
            painter.strokeColor = color;
            painter.lineWidth = width * scale;
            painter.Stroke();
        }

        public void Finish(Color color, Color edge = default, float width = 0f)
        {
            painter.LineTo(pathStart);
            painter.fillColor = color;
            painter.Fill();
            if (width > 0f) Stroke(edge, width);
        }

        public void Disc(float x, float y, float radius, Color fill, Color edge = default, float width = 0f)
        {
            Start(x + radius, y);
            painter.Arc(Point(x, y), radius * scale, Angle.Degrees(0f), Angle.Degrees(360f));
            Finish(fill, edge, width);
        }

        public void Tile(float x, float y, float w, float h, float r, Color fill,
            Color edge = default, float width = 0f)
        {
            Start(x + r, y); Line(x + w - r, y); Curve(x + w, y, x + w, y + r);
            Line(x + w, y + h - r); Curve(x + w, y + h, x + w - r, y + h);
            Line(x + r, y + h); Curve(x, y + h, x, y + h - r);
            Line(x, y + r); Curve(x, y, x + r, y);
            Finish(fill, edge, width);
        }
    }
}
