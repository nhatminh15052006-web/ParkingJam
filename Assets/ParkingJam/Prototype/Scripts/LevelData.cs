using System;

public enum ExitSide { Right, Left, Top, Bottom, Invalid }

[Serializable]
public sealed class LevelData
{
    public const int ShopAndHintUnlockLevel = 3;

    public int levelId;
    public string title;
    public int width;
    public int height;
    public string exitSide;
    // Zero-based row on the left/right edges, or column on the top/bottom edges.
    public int exitRow;
    public int optimalMoves;
    public int threeStarMoves;
    public int twoStarMoves;
    public int rewardCoins;
    public int rewardHints;
    public int hintUsesOnUnlock;
    public string tutorialVehicleId;
    public int tutorialDelta;
    public VehicleData[] vehicles;
    public ObstacleData[] obstacles;

    public ExitSide ExitEdge
    {
        get
        {
            switch (exitSide)
            {
                case null:
                case "":
                case "right": return ExitSide.Right;
                case "left": return ExitSide.Left;
                case "top": return ExitSide.Top;
                case "bottom": return ExitSide.Bottom;
                default: return ExitSide.Invalid;
            }
        }
    }

    public bool HasHorizontalExit => ExitEdge == ExitSide.Left || ExitEdge == ExitSide.Right;

    public bool IsInExitLane(bool horizontal, int row, int column)
    {
        return ExitEdge != ExitSide.Invalid && horizontal == HasHorizontalExit &&
               (horizontal ? row : column) == exitRow;
    }

    public int GetExitPosition(int vehicleLength)
    {
        switch (ExitEdge)
        {
            case ExitSide.Left:
            case ExitSide.Top: return 0;
            case ExitSide.Right: return width - vehicleLength;
            case ExitSide.Bottom: return height - vehicleLength;
            default: return -1;
        }
    }
}

[Serializable]
public sealed class VehicleData
{
    public string id;
    public string displayName;
    public string vehicleType;
    public int row;
    public int column;
    public int length;
    public bool horizontal;
    public bool isTarget;
    public string colorHex;
}

[Serializable]
public sealed class ObstacleData
{
    public string id;
    public int row;
    public int column;
}

[Serializable]
public sealed class VehicleState
{
    public string id;
    public string displayName;
    public string vehicleType;
    public int row;
    public int column;
    public int length;
    public bool horizontal;
    public bool isTarget;
    public string colorHex;

    public VehicleState()
    {
    }

    public VehicleState(VehicleData source)
    {
        id = source.id;
        displayName = source.displayName;
        vehicleType = source.vehicleType;
        row = source.row;
        column = source.column;
        length = source.length;
        horizontal = source.horizontal;
        isTarget = source.isTarget;
        colorHex = source.colorHex;
    }

    public VehicleState Copy()
    {
        return new VehicleState
        {
            id = id,
            displayName = displayName,
            vehicleType = vehicleType,
            row = row,
            column = column,
            length = length,
            horizontal = horizontal,
            isTarget = isTarget,
            colorHex = colorHex
        };
    }
}
