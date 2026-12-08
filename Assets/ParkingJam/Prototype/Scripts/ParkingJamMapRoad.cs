using UnityEngine;
using UnityEngine.UIElements;

internal sealed class ParkingJamMapRoad : VisualElement
{
    // Each entry is a stop on the road, ordered from the first puzzle to the last.
    private static readonly Vector2[] PortraitStops =
    {
        new Vector2(.24f, .98f), new Vector2(.54f, .92f), new Vector2(.79f, .81f),
        new Vector2(.66f, .675f), new Vector2(.36f, .625f), new Vector2(.16f, .50f),
        new Vector2(.34f, .375f), new Vector2(.66f, .32f), new Vector2(.80f, .155f),
        new Vector2(.52f, .035f)
    };
    private static readonly Vector2[] LandscapeStops =
    {
        new Vector2(.055f, .78f), new Vector2(.245f, .675f), new Vector2(.44f, .80f),
        new Vector2(.64f, .72f), new Vector2(.86f, .79f), new Vector2(.94f, .24f),
        new Vector2(.73f, .16f), new Vector2(.52f, .295f), new Vector2(.31f, .16f),
        new Vector2(.10f, .24f)
    };

    private bool across;
    private float nodeSize;

    public ParkingJamMapRoad()
    {
        pickingMode = PickingMode.Ignore;
        generateVisualContent += Paint;
    }

    public static Vector2 StopPosition(int index, bool horizontal)
    {
        return (horizontal ? LandscapeStops : PortraitStops)[index];
    }

    public void SetLayout(bool horizontal, float diameter)
    {
        if (across == horizontal && Mathf.Approximately(nodeSize, diameter))
            return;
        across = horizontal;
        nodeSize = diameter;
        MarkDirtyRepaint();
    }

    private Vector2 Point(int index)
    {
        var stops = across ? LandscapeStops : PortraitStops;
        return Vector2.Scale(stops[Mathf.Clamp(index, 0, stops.Length - 1)], contentRect.size);
    }

    private void Paint(MeshGenerationContext context)
    {
        var p = context.painter2D;
        p.lineJoin = LineJoin.Round;
        p.lineCap = LineCap.Round;
        DrawRibbon(p, nodeSize * .56f, new Color32(133, 150, 131, 255), new Vector2(0, nodeSize * .04f));
        DrawRibbon(p, nodeSize * .55f, new Color32(255, 237, 192, 255), Vector2.zero);
        DrawRibbon(p, nodeSize * .465f, new Color32(138, 145, 178, 255), Vector2.zero);

        p.strokeColor = new Color32(255, 248, 227, 255);
        p.lineWidth = Mathf.Max(1.2f, nodeSize * .045f);
        p.BeginPath();
        for (int i = 0; i < PortraitStops.Length - 1; i++)
        {
            Vector2 a = Point(i), b = Point(i + 1);
            Vector2 c1 = a + (b - Point(i - 1)) / 6f;
            Vector2 c2 = b - (Point(i + 2) - a) / 6f;
            int marks = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(a, b) / (nodeSize * .43f)));
            for (int j = 0; j < marks; j++)
            {
                p.MoveTo(Bezier(a, c1, c2, b, (j + .25f) / marks));
                p.LineTo(Bezier(a, c1, c2, b, (j + .72f) / marks));
            }
        }
        p.Stroke();
    }

    private void DrawRibbon(Painter2D p, float width, Color color, Vector2 offset)
    {
        p.strokeColor = color;
        p.lineWidth = width;
        p.BeginPath();
        p.MoveTo(Point(0) + offset);
        for (int i = 0; i < PortraitStops.Length - 1; i++)
        {
            Vector2 a = Point(i), b = Point(i + 1);
            p.BezierCurveTo(a + (b - Point(i - 1)) / 6f + offset,
                b - (Point(i + 2) - a) / 6f + offset, b + offset);
        }
        p.Stroke();
    }

    private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
    {
        float u = 1f - t;
        return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
    }
}
