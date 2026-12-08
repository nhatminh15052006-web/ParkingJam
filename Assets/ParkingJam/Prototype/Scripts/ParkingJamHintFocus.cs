using UnityEngine;
using UnityEngine.UIElements;

// Draws only the tutorial artwork. Pointer events still reach the underlying game controls.
internal sealed class ParkingJamHintFocus : VisualElement
{
    private static readonly Color Ink = new Color32(31, 85, 88, 255);
    private static readonly Color Cream = new Color32(255, 249, 211, 255);
    private static readonly Color Gold = new Color32(255, 202, 70, 255);
    private static readonly Color Mint = new Color32(141, 245, 210, 255);
    private bool tap;
    private Rect focus, destination;
    private Vector2 start, end;
    private float unit, reveal, contact, slide;
    private int steps;

    public ParkingJamHintFocus()
    {
        pickingMode = PickingMode.Ignore;
        generateVisualContent += Paint;
    }

    public void SetTap(Rect face, float visibility, float press)
    {
        tap = true;
        start = face.center;
        unit = face.width;
        focus = new Rect(start - new Vector2(unit * 0.88f, unit * 0.85f),
            new Vector2(unit * 1.76f, unit * 2.12f));
        reveal = visibility;
        contact = press;
        MarkDirtyRepaint();
    }

    public void SetRoute(Vector2 from, Vector2 to, Vector2 carSize, int cells, float cell, float progress, float arrival)
    {
        tap = false;
        start = from;
        end = to;
        unit = cell;
        steps = cells;
        slide = progress;
        contact = arrival;
        reveal = 1f;
        destination = new Rect(to - carSize * 0.5f, carSize);
        Vector2 margin = carSize * 0.5f + Vector2.one * (cell * 0.12f);
        focus = Rect.MinMaxRect(Mathf.Min(from.x, to.x) - margin.x, Mathf.Min(from.y, to.y) - margin.y,
            Mathf.Max(from.x, to.x) + margin.x, Mathf.Max(from.y, to.y) + margin.y);
        MarkDirtyRepaint();
    }

    private static void RoundedPath(Painter2D p, Rect r, float radius)
    {
        float k = Mathf.Min(radius, Mathf.Min(r.width, r.height) * 0.5f);
        float x = r.xMin, y = r.yMin, right = r.xMax, bottom = r.yMax;
        p.MoveTo(new Vector2(x + k, y));
        p.LineTo(new Vector2(right - k, y));
        p.QuadraticCurveTo(new Vector2(right, y), new Vector2(right, y + k));
        p.LineTo(new Vector2(right, bottom - k));
        p.QuadraticCurveTo(new Vector2(right, bottom), new Vector2(right - k, bottom));
        p.LineTo(new Vector2(x + k, bottom));
        p.QuadraticCurveTo(new Vector2(x, bottom), new Vector2(x, bottom - k));
        p.LineTo(new Vector2(x, y + k));
        p.QuadraticCurveTo(new Vector2(x, y), new Vector2(x + k, y));
        p.ClosePath();
    }

    private void Paint(MeshGenerationContext ctx)
    {
        if (unit <= 0f || reveal <= 0f) return;
        var p = ctx.painter2D;
        p.lineCap = LineCap.Round;
        p.lineJoin = LineJoin.Round;
        // Two nested cutouts soften the transition from the lit area to the rest of the game.
        for (int i = 0; i < 2; i++)
        {
            float pad = unit * i * 0.13f;
            Rect aperture = Rect.MinMaxRect(focus.xMin - pad, focus.yMin - pad, focus.xMax + pad, focus.yMax + pad);
            p.BeginPath();
            RoundedPath(p, contentRect, 0f);
            RoundedPath(p, aperture, tap ? unit * 0.85f : unit * 0.27f);
            p.fillColor = new Color(0.08f, 0.19f, 0.24f, (tap ? 0.24f : 0.20f) * reveal);
            p.Fill(FillRule.OddEven);
        }
        if (tap)
        {
            float radius = unit * (0.56f + contact * 0.07f);
            p.BeginPath();
            p.Arc(start, radius, Angle.Degrees(0), Angle.Degrees(360));
            p.strokeColor = Color.Lerp(Gold, Cream, contact);
            p.lineWidth = unit * 0.075f;
            p.Stroke();
            if (contact > 0f)
            {
                for (int i = 0; i < 5; i++)
                {
                    float angle = (-168f + i * 32f) * Mathf.Deg2Rad;
                    Vector2 ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    p.BeginPath();
                    p.MoveTo(start + ray * (radius + unit * 0.09f));
                    p.LineTo(start + ray * (radius + unit * (0.10f + 0.13f * contact)));
                    p.strokeColor = new Color(1f, 0.86f, 0.42f, contact);
                    p.lineWidth = unit * 0.055f;
                    p.Stroke();
                }
            }
            return;
        }

        // Leave a subdued trace at the pickup point while the solid demo car follows the finger.
        if (slide > 0f)
        {
            Rect origin = new Rect(start - destination.size * 0.5f, destination.size);
            p.BeginPath();
            RoundedPath(p, origin, unit * 0.25f);
            p.fillColor = new Color(0.13f, 0.23f, 0.30f, 0.55f * Mathf.SmoothStep(0f, 1f, slide * 4f));
            p.Fill();
        }
        // A mint parking space stays visible behind the moving demonstration car.
        p.BeginPath();
        RoundedPath(p, destination, unit * 0.23f);
        p.fillColor = new Color(0.48f, 0.95f, 0.77f, 0.25f + 0.15f * contact);
        p.Fill();
        p.strokeColor = Ink;
        p.lineWidth = unit * 0.085f;
        p.Stroke();
        p.strokeColor = Color.Lerp(Mint, Cream, contact);
        p.lineWidth = unit * 0.044f;
        p.Stroke();

        Vector2 dir = (end - start).normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x);
        for (int i = 1; i <= steps; i++)
        {
            float location = i / (float)steps;
            float opacity = Mathf.Clamp01((location - slide) * 6f);
            if (opacity <= 0f) continue;
            Vector2 at = Vector2.Lerp(start, end, location);
            for (int edge = 0; edge < 2; edge++)
            {
                p.BeginPath();
                p.MoveTo(at - dir * unit * 0.10f - normal * unit * 0.14f);
                p.LineTo(at + dir * unit * 0.08f);
                p.LineTo(at - dir * unit * 0.10f + normal * unit * 0.14f);
                Color c = edge == 0 ? Ink : Cream;
                c.a = opacity;
                p.strokeColor = c;
                p.lineWidth = (edge == 0 ? 0.12f : 0.065f) * unit;
                p.Stroke();
            }
        }
    }
}
