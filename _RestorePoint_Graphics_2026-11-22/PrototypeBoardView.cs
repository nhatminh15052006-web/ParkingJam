using System.Collections.Generic;
using UnityEngine;

public sealed class PrototypeBoardView : MonoBehaviour
{
    public const float CellSize = 1f;

    private readonly Dictionary<string, GameObject> vehicleObjects =
        new Dictionary<string, GameObject>();

    private Sprite squareSprite;
    private Texture2D squareTexture;
    private int boardWidth;
    private int boardHeight;

    public void Build(
        PrototypeLevelData level,
        IList<PrototypeVehicleState> vehicles)
    {
        ClearVisuals();
        EnsureSquareSprite();

        boardWidth = level.width;
        boardHeight = level.height;

        CreateRect(
            "Bãi đỗ",
            Vector2.zero,
            new Vector2(boardWidth + 0.16f, boardHeight + 0.16f),
            new Color(0.24f, 0.30f, 0.33f),
            -3);

        for (int row = 0; row < boardHeight; row++)
        {
            for (int column = 0; column < boardWidth; column++)
            {
                Vector3 position = CellCenter(column, row);
                CreateRect(
                    "Ô " + (row + 1) + "-" + (column + 1),
                    position,
                    new Vector2(0.92f, 0.92f),
                    new Color(0.80f, 0.84f, 0.86f),
                    -2);
            }
        }

        if (level.obstacles != null)
        {
            foreach (PrototypeObstacleData obstacle in level.obstacles)
            {
                CreateRect(
                    "Trụ bê tông",
                    CellCenter(obstacle.column, obstacle.row),
                    new Vector2(0.74f, 0.74f),
                    new Color(0.24f, 0.29f, 0.32f),
                    4);
            }
        }

        Vector3 gatePosition = new Vector3(
            (boardWidth - 1) * 0.5f + 0.56f,
            (boardHeight - 1) * 0.5f - level.exitRow,
            0f);

        CreateRect(
            "Cổng ra",
            gatePosition,
            new Vector2(0.12f, 0.88f),
            new Color(0.26f, 0.61f, 0.49f),
            1);

        for (int i = 0; i < vehicles.Count; i++)
        {
            CreateVehicle(vehicles[i]);
        }
    }

    public int HitTest(Vector2 worldPoint, IList<PrototypeVehicleState> vehicles)
    {
        for (int i = vehicles.Count - 1; i >= 0; i--)
        {
            PrototypeVehicleState vehicle = vehicles[i];
            Vector3 center = VehicleCenter(vehicle);
            Vector2 size = VehicleSize(vehicle);

            if (Mathf.Abs(worldPoint.x - center.x) <= size.x * 0.5f &&
                Mathf.Abs(worldPoint.y - center.y) <= size.y * 0.5f)
            {
                return i;
            }
        }

        return -1;
    }

    public void RenderVehicle(PrototypeVehicleState vehicle)
    {
        if (vehicle == null ||
            !vehicleObjects.TryGetValue(vehicle.id, out GameObject vehicleObject))
        {
            return;
        }

        vehicleObject.transform.position = VehicleCenter(vehicle);
    }

    public Vector3 CellCenter(int column, int row)
    {
        float x = column - (boardWidth - 1) * 0.5f;
        float y = (boardHeight - 1) * 0.5f - row;
        return new Vector3(x * CellSize, y * CellSize, 0f);
    }

    public Vector3 VehicleCenter(PrototypeVehicleState vehicle)
    {
        float column = vehicle.column +
            (vehicle.horizontal ? (vehicle.length - 1) * 0.5f : 0f);
        float row = vehicle.row +
            (vehicle.horizontal ? 0f : (vehicle.length - 1) * 0.5f);

        float x = column - (boardWidth - 1) * 0.5f;
        float y = (boardHeight - 1) * 0.5f - row;
        return new Vector3(x * CellSize, y * CellSize, 0f);
    }

    private void CreateVehicle(PrototypeVehicleState vehicle)
    {
        Color bodyColor = ParseColor(vehicle.colorHex);
        Vector2 bodySize = VehicleSize(vehicle);

        GameObject body = CreateRect(
            vehicle.displayName,
            VehicleCenter(vehicle),
            bodySize,
            bodyColor,
            vehicle.isTarget ? 10 : 8);

        vehicleObjects[vehicle.id] = body;

        GameObject window = new GameObject("Kính xe");
        window.transform.SetParent(body.transform, false);
        window.transform.localPosition = vehicle.horizontal
            ? new Vector3(0.24f, 0f, -0.02f)
            : new Vector3(0f, -0.24f, -0.02f);

        Vector2 windowSize = vehicle.horizontal
            ? new Vector2(0.48f, bodySize.y * 0.48f)
            : new Vector2(bodySize.x * 0.48f, 0.48f);

        window.transform.localScale = new Vector3(
            windowSize.x / bodySize.x,
            windowSize.y / bodySize.y,
            1f);

        SpriteRenderer windowRenderer = window.AddComponent<SpriteRenderer>();
        windowRenderer.sprite = squareSprite;
        windowRenderer.color = Color.Lerp(bodyColor, Color.white, 0.62f);
        windowRenderer.sortingOrder = vehicle.isTarget ? 12 : 9;
    }

    private GameObject CreateRect(
        string objectName,
        Vector3 position,
        Vector2 size,
        Color color,
        int sortingOrder)
    {
        GameObject rectangle = new GameObject(objectName);
        rectangle.transform.SetParent(transform, false);
        rectangle.transform.position = position;
        rectangle.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer renderer = rectangle.AddComponent<SpriteRenderer>();
        renderer.sprite = squareSprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return rectangle;
    }

    private static Vector2 VehicleSize(PrototypeVehicleState vehicle)
    {
        return vehicle.horizontal
            ? new Vector2(vehicle.length * CellSize - 0.10f, 0.78f)
            : new Vector2(0.78f, vehicle.length * CellSize - 0.10f);
    }

    private static Color ParseColor(string colorHex)
    {
        if (ColorUtility.TryParseHtmlString(colorHex, out Color color))
        {
            return color;
        }

        return new Color(0.90f, 0.28f, 0.22f);
    }

    private void EnsureSquareSprite()
    {
        if (squareSprite != null)
        {
            return;
        }

        squareTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        squareTexture.name = "Prototype square";
        squareTexture.filterMode = FilterMode.Point;
        squareTexture.wrapMode = TextureWrapMode.Clamp;
        squareTexture.SetPixel(0, 0, Color.white);
        squareTexture.Apply();

        squareSprite = Sprite.Create(
            squareTexture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            1f);
    }

    private void ClearVisuals()
    {
        vehicleObjects.Clear();

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }

    private void OnDestroy()
    {
        if (squareSprite != null)
        {
            Destroy(squareSprite);
        }

        if (squareTexture != null)
        {
            Destroy(squareTexture);
        }
    }
}
