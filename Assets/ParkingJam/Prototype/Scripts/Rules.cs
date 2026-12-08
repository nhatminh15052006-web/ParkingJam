using System;
using System.Collections.Generic;

public static class Rules
{
    public static int GetVehicleTypeLength(string normalizedType)
    {
        switch (normalizedType)
        {
            case "compact":
            case "hatchback":
            case "sedan":
            case "coupe":
            case "suv":
            case "roadster":
                return 2;
            case "pickup":
            case "van":
            case "boxtruck":
            case "minibus":
            case "schoolbus":
            case "icecreamvan":
            case "mailtruck":
                return 3;
            default:
                return 0;
        }
    }

    public static bool ValidateLevel(LevelData level, out string reason)
    {
        reason = string.Empty;

        if (level == null)
        {
            reason = "Dữ liệu level trống.";
            return false;
        }

        if (level.width < 4 || level.height < 4)
        {
            reason = "Bàn chơi phải có ít nhất 4 cột và 4 hàng.";
            return false;
        }

        if (level.ExitEdge == ExitSide.Invalid)
        {
            reason = "Cạnh có cổng phải là right, left, top hoặc bottom.";
            return false;
        }

        int laneCount = level.HasHorizontalExit ? level.height : level.width;
        if (level.exitRow < 0 || level.exitRow >= laneCount)
        {
            reason = "Cổng ra nằm ngoài bàn chơi.";
            return false;
        }

        if (level.vehicles == null || level.vehicles.Length == 0)
        {
            reason = "Level cần ít nhất một xe.";
            return false;
        }

        var occupied = new bool[level.height, level.width];
        var vehicleIds = new HashSet<string>(StringComparer.Ordinal);
        int targetCount = 0;

        foreach (VehicleData vehicle in level.vehicles)
        {
            if (vehicle == null || string.IsNullOrWhiteSpace(vehicle.id))
            {
                reason = "Mỗi xe cần có id.";
                return false;
            }

            if (!vehicleIds.Add(vehicle.id))
            {
                reason = "Mỗi xe cần có id riêng biệt.";
                return false;
            }

            if (vehicle.length < 2)
            {
                reason = "Mỗi xe phải dài ít nhất 2 ô.";
                return false;
            }

            if (vehicle.horizontal && vehicle.length > level.width ||
                !vehicle.horizontal && vehicle.length > level.height)
            {
                reason = "Một xe dài hơn cạnh bàn chơi.";
                return false;
            }

            if (vehicle.row < 0 || vehicle.column < 0 ||
                vehicle.row >= level.height || vehicle.column >= level.width)
            {
                reason = "Một xe bắt đầu ngoài bàn chơi.";
                return false;
            }

            if (vehicle.isTarget)
            {
                targetCount++;
                if (vehicle.length != 2 ||
                    !level.IsInExitLane(vehicle.horizontal, vehicle.row, vehicle.column))
                {
                    reason = "Xe đỏ phải dài 2 ô và nằm dọc theo làn dẫn tới cổng.";
                    return false;
                }
            }

            for (int offset = 0; offset < vehicle.length; offset++)
            {
                int row = vehicle.row + (vehicle.horizontal ? 0 : offset);
                int column = vehicle.column + (vehicle.horizontal ? offset : 0);

                if (row >= level.height || column >= level.width)
                {
                    reason = "Một xe vượt ra ngoài bàn chơi.";
                    return false;
                }

                if (occupied[row, column])
                {
                    reason = "Có hai xe chiếm cùng một ô.";
                    return false;
                }

                occupied[row, column] = true;
            }
        }

        if (level.obstacles != null)
        {
            foreach (ObstacleData obstacle in level.obstacles)
            {
                if (obstacle == null || string.IsNullOrWhiteSpace(obstacle.id))
                {
                    reason = "Mỗi vật cản cần có id.";
                    return false;
                }

                if (!vehicleIds.Add(obstacle.id))
                {
                    reason = "Id vật cản phải riêng biệt với xe.";
                    return false;
                }

                if (obstacle.row < 0 || obstacle.row >= level.height ||
                    obstacle.column < 0 || obstacle.column >= level.width)
                {
                    reason = "Một vật cản nằm ngoài bàn chơi.";
                    return false;
                }

                if (occupied[obstacle.row, obstacle.column])
                {
                    reason = "Vật cản trùng ô với xe hoặc vật cản khác.";
                    return false;
                }

                occupied[obstacle.row, obstacle.column] = true;
            }
        }

        if (targetCount != 1)
        {
            reason = "Mỗi level cần đúng một xe mục tiêu.";
            return false;
        }

        return true;
    }

    public static int CalculateStars(LevelData level, int moveCount)
    {
        if (level == null || moveCount < 0)
        {
            return 0;
        }

        if (level.levelId <= 3)
        {
            return 3;
        }

        if (level.optimalMoves <= 0)
        {
            return moveCount == 0 ? 3 : 1;
        }

        int threeStarThreshold = level.threeStarMoves > 0
            ? level.threeStarMoves
            : Math.Max(
                level.optimalMoves + 1,
                (int)Math.Ceiling(level.optimalMoves * 1.2d));
        int twoStarThreshold = level.twoStarMoves > 0
            ? level.twoStarMoves
            : (int)Math.Ceiling(level.optimalMoves * 1.75d);

        if (moveCount <= threeStarThreshold)
        {
            return 3;
        }

        if (moveCount <= twoStarThreshold)
        {
            return 2;
        }

        return 1;
    }

    public static bool CanMove(
        LevelData level,
        IList<VehicleState> vehicles,
        int vehicleIndex,
        int delta)
    {
        if (level == null || vehicles == null ||
            vehicleIndex < 0 || vehicleIndex >= vehicles.Count || delta == 0)
        {
            return false;
        }

        VehicleState vehicle = vehicles[vehicleIndex];
        int direction = Math.Sign(delta);
        int distance = Math.Abs(delta);

        for (int step = 1; step <= distance; step++)
        {
            int row;
            int column;

            if (vehicle.horizontal)
            {
                row = vehicle.row;
                column = direction > 0
                    ? vehicle.column + vehicle.length - 1 + step
                    : vehicle.column - step;
            }
            else
            {
                column = vehicle.column;
                row = direction > 0
                    ? vehicle.row + vehicle.length - 1 + step
                    : vehicle.row - step;
            }

            if (row < 0 || row >= level.height ||
                column < 0 || column >= level.width ||
                IsOccupied(level, vehicles, vehicleIndex, row, column))
            {
                return false;
            }
        }

        return true;
    }

    public static int ClampMoveDelta(
        LevelData level,
        IList<VehicleState> vehicles,
        int vehicleIndex,
        int requestedDelta)
    {
        if (requestedDelta == 0)
        {
            return 0;
        }

        int direction = Math.Sign(requestedDelta);
        int maxDistance = Math.Min(
            Math.Abs(requestedDelta),
            Math.Max(level.width, level.height));

        for (int distance = maxDistance; distance > 0; distance--)
        {
            int candidate = direction * distance;
            if (CanMove(level, vehicles, vehicleIndex, candidate))
            {
                return candidate;
            }
        }

        return 0;
    }

    public static bool IsSolved(
        LevelData level,
        IList<VehicleState> vehicles)
    {
        if (level == null || vehicles == null)
        {
            return false;
        }

        bool foundTarget = false;

        foreach (VehicleState vehicle in vehicles)
        {
            if (!vehicle.isTarget)
            {
                continue;
            }

            foundTarget = true;
            if (!level.IsInExitLane(vehicle.horizontal, vehicle.row, vehicle.column) ||
                (vehicle.horizontal ? vehicle.column : vehicle.row) != level.GetExitPosition(vehicle.length))
            {
                return false;
            }
        }

        return foundTarget;
    }

    private static bool IsOccupied(
        LevelData level,
        IList<VehicleState> vehicles,
        int ignoredIndex,
        int row,
        int column)
    {
        if (level.obstacles != null)
        {
            foreach (ObstacleData obstacle in level.obstacles)
            {
                if (obstacle != null &&
                    obstacle.row == row && obstacle.column == column)
                {
                    return true;
                }
            }
        }

        for (int i = 0; i < vehicles.Count; i++)
        {
            if (i == ignoredIndex)
            {
                continue;
            }

            VehicleState other = vehicles[i];

            if (other.horizontal)
            {
                if (other.row == row &&
                    column >= other.column &&
                    column < other.column + other.length)
                {
                    return true;
                }
            }
            else if (other.column == column &&
                     row >= other.row &&
                     row < other.row + other.length)
            {
                return true;
            }
        }

        return false;
    }
}
