using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public sealed partial class BoardView
{
    private const int AlleyImageSize = 1088;
    private const int AlleyCellPixels = 128;
    private const int AlleyCells = 6;
    private const int AlleyExitRow = 2;
    private readonly Dictionary<RectInt, Sprite> alleySlices = new Dictionary<RectInt, Sprite>();
    private Sprite alleyGate;

    private bool BuildParkingAlley(LevelData level)
    {
        int paintedExitRow = boardHeight == 4 ? 1 : AlleyExitRow;
        int rowsAboveGateToRemove = AlleyExitRow - paintedExitRow;
        int rowsBelowGateToRemove = AlleyCells - boardHeight - rowsAboveGateToRemove;
        if (parkingAlley == null || boardWidth < 4 || boardWidth > AlleyCells ||
            rowsAboveGateToRemove < 0 || rowsAboveGateToRemove > 1 ||
            rowsBelowGateToRemove < 0 || rowsBelowGateToRemove > 1)
        {
            return false;
        }

        string boardName = $"Bãi đỗ đồ chơi {boardWidth}×{boardHeight}";
        int hiddenWidth = (AlleyCells - boardWidth) * AlleyCellPixels;
        int hiddenAbove = rowsAboveGateToRemove * AlleyCellPixels;
        int hiddenBelow = rowsBelowGateToRemove * AlleyCellPixels;
        GameObject board;
        if (hiddenWidth == 0 && hiddenAbove + hiddenBelow == 0)
        {
            float scale = AlleyImageSize * CellSize / (AlleyCellPixels * parkingAlley.bounds.size.x);
            board = CreateSpriteRect(boardName, Vector3.zero, Vector2.one * scale, Color.white, parkingAlley, -26);
        }
        else
        {
            board = new GameObject(boardName);
            board.transform.SetParent(transform, false);
            // Trim only the empty space between illustrated landmarks.
            const int gardenWidth = 140;
            const int cutX = 456;
            AddAlleyColumn(board, 0, 0, gardenWidth, 368, hiddenAbove + hiddenBelow, 0);
            AddAlleyColumn(board, gardenWidth, gardenWidth, cutX - gardenWidth, 274, hiddenAbove, hiddenBelow);
            AddAlleyColumn(board, cutX + hiddenWidth, cutX, AlleyImageSize - cutX - hiddenWidth,
                274, hiddenAbove, hiddenBelow);
        }
        if (level.ExitEdge != ExitSide.Right || level.exitRow != paintedExitRow)
        {
            RelocateAlleyGate(level, paintedExitRow);
        }
        return true;
    }

    private void RelocateAlleyGate(LevelData level, int paintedExitRow)
    {
        // Close the painted opening with an unbroken stretch of the same curb and lawn.
        Vector3 oldEdge = CellCenter(boardWidth - 1, paintedExitRow) + Vector3.right * (0.5f * CellSize);
        Sprite curb = GetAlleySlice(921, 242, 143, 160);
        CreateChildSprite(gameObject, "Bó vỉa liền", oldEdge + new Vector3(64.5f, -23f) * (CellSize / AlleyCellPixels),
            new Vector2(1f, 1.4f), Color.white, curb, -25);

        if (alleyGate == null)
        {
            alleyGate = Resources.Load<Sprite>("ParkingJam/Art/ParkingExitRamp");
        }
        Vector3 gateCenter = ExitCenter(level) + (Vector3)ExitDirection(level.ExitEdge) * (CellSize * 0.45f);
        CreateChildSprite(gameObject, "Cổng ra", gateCenter, Vector2.one, Color.white, alleyGate, -24, targetHeading);
    }

    private void AddAlleyColumn(GameObject board, int sourceX, int destinationX, int width,
        int upperCut, int hiddenAbove, int hiddenBelow)
    {
        int firstEnd = hiddenAbove == 0 ? 0 : upperCut;
        int lastStart = hiddenBelow == 0 ? AlleyImageSize : 595;
        AddAlleyPiece(board, sourceX, 0, width, firstEnd, destinationX, 0);
        int middleStart = firstEnd + hiddenAbove;
        AddAlleyPiece(board, sourceX, middleStart, width, lastStart - middleStart, destinationX, firstEnd);
        AddAlleyPiece(board, sourceX, lastStart + hiddenBelow, width,
            AlleyImageSize - lastStart - hiddenBelow, destinationX, lastStart - hiddenAbove);
    }

    private void AddAlleyPiece(GameObject board, int x, int y, int width, int height,
        int destinationX, int destinationY)
    {
        if (height == 0)
        {
            return;
        }

        Sprite piece = GetAlleySlice(x, y, width, height);
        const float borderInCells = 160f / AlleyCellPixels;
        float centerX = (destinationX + width * 0.5f) / AlleyCellPixels - boardWidth * 0.5f - borderInCells;
        float centerY = boardHeight * 0.5f + borderInCells - (destinationY + height * 0.5f) / AlleyCellPixels;
        CreateChildSprite(board, $"Mảng bãi đỗ ({destinationX}, {destinationY})",
            new Vector3(centerX * CellSize, centerY * CellSize, 0f),
            Vector2.one, Color.white, piece, -26);
    }

    private Sprite GetAlleySlice(int x, int y, int width, int height)
    {
        // Source coordinates are measured from the image's top-left. Unity sprite rects start below.
        var source = new RectInt(x, AlleyImageSize - y - height, width, height);
        if (!alleySlices.TryGetValue(source, out Sprite piece) || piece.texture != parkingAlley.texture)
        {
            float importScale = parkingAlley.texture.width / (float)AlleyImageSize;
            Rect rect = new Rect(source.x * importScale, source.y * importScale,
                source.width * importScale, source.height * importScale);
            piece = Sprite.Create(parkingAlley.texture, rect, new Vector2(0.5f, 0.5f),
                AlleyCellPixels * importScale / CellSize, 0, SpriteMeshType.FullRect);
            piece.name = $"ParkingAlley_{x}_{y}_{width}_{height}";
            alleySlices[source] = piece;
            generatedSprites.Add(piece);
        }

        return piece;
    }

#if UNITY_EDITOR
    private void PersistAlleySlice(SpriteRenderer renderer, string folder)
    {
        Sprite piece = renderer.sprite;
        if (piece == null || parkingAlley == null || piece.texture != parkingAlley.texture ||
            EditorUtility.IsPersistent(piece))
        {
            return;
        }

        // Save only sprite geometry. All the slices keep using the original parking texture.
        string path = folder.TrimEnd('/') + "/" + piece.name + ".asset";
        Sprite saved = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (saved == null)
        {
            saved = Instantiate(piece);
            saved.name = piece.name;
            AssetDatabase.CreateAsset(saved, path);
        }
        renderer.sprite = saved;
        EditorUtility.SetDirty(renderer);
    }
#endif
}
