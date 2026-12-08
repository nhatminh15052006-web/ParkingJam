using System;

[Serializable]
public sealed class PrototypeLevelData
{
    public int levelId;
    public string title;
    public int width;
    public int height;
    public int exitRow;
    public int optimalMoves;
    public int threeStarMoves;
    public int twoStarMoves;
    public int rewardCoins;
    public int rewardHints;
    public int hintUsesOnUnlock;
    public string tutorialVehicleId;
    public int tutorialDelta;
    public PrototypeVehicleData[] vehicles;
    public PrototypeObstacleData[] obstacles;
}

[Serializable]
public sealed class PrototypeVehicleData
{
    public string id;
    public string displayName;
    public int row;
    public int column;
    public int length;
    public bool horizontal;
    public bool isTarget;
    public string colorHex;
}

[Serializable]
public sealed class PrototypeObstacleData
{
    public string id;
    public int row;
    public int column;
}

[Serializable]
public sealed class PrototypeVehicleState
{
    public string id;
    public string displayName;
    public int row;
    public int column;
    public int length;
    public bool horizontal;
    public bool isTarget;
    public string colorHex;

    public PrototypeVehicleState()
    {
    }

    public PrototypeVehicleState(PrototypeVehicleData source)
    {
        id = source.id;
        displayName = source.displayName;
        row = source.row;
        column = source.column;
        length = source.length;
        horizontal = source.horizontal;
        isTarget = source.isTarget;
        colorHex = source.colorHex;
    }

    public PrototypeVehicleState Copy()
    {
        return new PrototypeVehicleState
        {
            id = id,
            displayName = displayName,
            row = row,
            column = column,
            length = length,
            horizontal = horizontal,
            isTarget = isTarget,
            colorHex = colorHex
        };
    }
}
