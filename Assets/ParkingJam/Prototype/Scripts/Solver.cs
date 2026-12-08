using System;
using System.Collections.Generic;
using System.Text;

public sealed class SolverMove
{
    public string vehicleId;
    public int delta;

    public SolverMove(string vehicleId, int delta)
    {
        this.vehicleId = vehicleId;
        this.delta = delta;
    }
}

public sealed class SolveResult
{
    public bool hasSolution;
    public bool completedSearch;
    public bool searchLimitReached;
    public int exploredStates;
    public string failureReason;
    public readonly List<SolverMove> optimalPath =
        new List<SolverMove>();

    public int OptimalMoveCount
    {
        get { return optimalPath.Count; }
    }
}

public static class Solver
{
    public const int DefaultMaxVisitedStates = 100000;

    private sealed class SearchNode
    {
        public readonly VehicleState[] vehicles;
        public readonly SearchNode parent;
        public readonly SolverMove moveFromParent;

        public SearchNode(
            VehicleState[] vehicles,
            SearchNode parent,
            SolverMove moveFromParent)
        {
            this.vehicles = vehicles;
            this.parent = parent;
            this.moveFromParent = moveFromParent;
        }
    }

    public static SolveResult Solve(
        LevelData level,
        int maxVisitedStates = DefaultMaxVisitedStates)
    {
        if (!Rules.ValidateLevel(level, out string reason))
        {
            return Failure(reason);
        }

        var vehicles = new List<VehicleState>(level.vehicles.Length);
        foreach (VehicleData vehicle in level.vehicles)
        {
            vehicles.Add(new VehicleState(vehicle));
        }

        return Solve(level, vehicles, maxVisitedStates);
    }

    public static SolveResult Solve(
        LevelData level,
        IList<VehicleState> startingVehicles,
        int maxVisitedStates = DefaultMaxVisitedStates)
    {
        var result = new SolveResult();

        if (!Rules.ValidateLevel(level, out string levelReason))
        {
            result.failureReason = levelReason;
            return result;
        }

        if (!ValidateStartingState(level, startingVehicles, out string stateReason))
        {
            result.failureReason = stateReason;
            return result;
        }

        if (maxVisitedStates < 1)
        {
            maxVisitedStates = DefaultMaxVisitedStates;
        }

        var initialState = CopyState(startingVehicles);
        int targetIndex = Array.FindIndex(initialState, vehicle => vehicle.isTarget);
        bool targetHorizontal = initialState[targetIndex].horizontal;
        int exitPosition = level.GetExitPosition(initialState[targetIndex].length);
        var initialNode = new SearchNode(initialState, null, null);
        string initialKey = BuildStateKey(initialState);
        var visited = new HashSet<string> { initialKey };
        var queue = new Queue<SearchNode>();
        queue.Enqueue(initialNode);

        while (queue.Count > 0)
        {
            SearchNode current = queue.Dequeue();
            result.exploredStates++;

            VehicleState target = current.vehicles[targetIndex];
            if ((targetHorizontal ? target.column : target.row) == exitPosition)
            {
                result.hasSolution = true;
                result.completedSearch = true;
                CopyPath(current, result.optimalPath);
                return result;
            }

            if (visited.Count >= maxVisitedStates)
            {
                result.searchLimitReached = true;
                result.failureReason = "Solver đã chạm giới hạn trạng thái.";
                return result;
            }

            for (int vehicleIndex = 0;
                 vehicleIndex < current.vehicles.Length;
                 vehicleIndex++)
            {
                VehicleState vehicle = current.vehicles[vehicleIndex];
                int maxDistance = vehicle.horizontal ? level.width : level.height;

                // Try the nearest stop first so equally short solutions can hint a small nudge.
                for (int direction = -1; direction <= 1; direction += 2)
                {
                    for (int distance = 1; distance <= maxDistance; distance++)
                    {
                        int delta = direction * distance;
                        if (!Rules.CanMove(level, current.vehicles, vehicleIndex, delta))
                        {
                            break;
                        }

                        VehicleState[] nextState = CopyState(current.vehicles);
                        if (vehicle.horizontal)
                        {
                            nextState[vehicleIndex].column += delta;
                        }
                        else
                        {
                            nextState[vehicleIndex].row += delta;
                        }

                        string nextKey = BuildStateKey(nextState);
                        if (!visited.Add(nextKey))
                        {
                            continue;
                        }

                        var move = new SolverMove(vehicle.id, delta);
                        var nextNode = new SearchNode(nextState, current, move);
                        queue.Enqueue(nextNode);

                        if (visited.Count >= maxVisitedStates)
                        {
                            result.searchLimitReached = true;
                            result.failureReason = "Solver đã chạm giới hạn trạng thái.";
                            return result;
                        }
                    }
                }
            }
        }

        result.completedSearch = true;
        result.failureReason = "Không tìm thấy lời giải cho level này.";
        return result;
    }

    public static bool TryGetNextHint(
        LevelData level,
        IList<VehicleState> currentVehicles,
        out SolverMove hint,
        out string reason,
        int maxVisitedStates = DefaultMaxVisitedStates)
    {
        hint = null;

        if (level == null || level.levelId < LevelData.ShopAndHintUnlockLevel)
        {
            reason = "Gợi ý mở từ màn 3.";
            return false;
        }

        SolveResult result = Solve(level, currentVehicles, maxVisitedStates);
        if (!result.hasSolution)
        {
            reason = result.failureReason;
            return false;
        }

        if (result.optimalPath.Count == 0)
        {
            reason = "Level đã hoàn thành.";
            return false;
        }

        hint = result.optimalPath[0];
        reason = string.Empty;
        return true;
    }

    private static bool ValidateStartingState(
        LevelData level,
        IList<VehicleState> vehicles,
        out string reason)
    {
        reason = string.Empty;
        if (vehicles == null || vehicles.Count != level.vehicles.Length)
        {
            reason = "Trạng thái xe không khớp dữ liệu level.";
            return false;
        }

        var occupied = new bool[level.height, level.width];
        var ids = new HashSet<string>(StringComparer.Ordinal);

        if (level.obstacles != null)
        {
            foreach (ObstacleData obstacle in level.obstacles)
            {
                occupied[obstacle.row, obstacle.column] = true;
            }
        }

        for (int i = 0; i < vehicles.Count; i++)
        {
            VehicleState vehicle = vehicles[i];
            VehicleData definition = level.vehicles[i];
            if (vehicle == null || definition == null ||
                string.IsNullOrWhiteSpace(vehicle.id) ||
                vehicle.id != definition.id ||
                !ids.Add(vehicle.id))
            {
                reason = "Xe thiếu id, trùng id hoặc sai thứ tự dữ liệu.";
                return false;
            }

            if (vehicle.horizontal != definition.horizontal ||
                vehicle.length != definition.length ||
                vehicle.isTarget != definition.isTarget ||
                (vehicle.horizontal ? vehicle.row != definition.row : vehicle.column != definition.column))
            {
                reason = "Thuộc tính xe không khớp dữ liệu level.";
                return false;
            }

            if (vehicle.row < 0 || vehicle.column < 0 ||
                vehicle.row >= level.height || vehicle.column >= level.width)
            {
                reason = "Một xe bắt đầu ngoài bàn chơi.";
                return false;
            }

            if (vehicle.horizontal && vehicle.column + vehicle.length > level.width ||
                !vehicle.horizontal && vehicle.row + vehicle.length > level.height)
            {
                reason = "Một xe vượt ra ngoài bàn chơi.";
                return false;
            }

            for (int offset = 0; offset < vehicle.length; offset++)
            {
                int row = vehicle.row + (vehicle.horizontal ? 0 : offset);
                int column = vehicle.column + (vehicle.horizontal ? offset : 0);
                if (occupied[row, column])
                {
                    reason = "Có hai xe chiếm cùng một ô.";
                    return false;
                }

                occupied[row, column] = true;
            }
        }

        return true;
    }

    private static VehicleState[] CopyState(
        IList<VehicleState> source)
    {
        var copy = new VehicleState[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            copy[i] = source[i].Copy();
        }

        return copy;
    }

    private static string BuildStateKey(
        IList<VehicleState> vehicles)
    {
        var key = new StringBuilder(vehicles.Count * 8);
        foreach (VehicleState vehicle in vehicles)
        {
            key.Append(vehicle.row).Append(',')
                .Append(vehicle.column).Append(';');
        }

        return key.ToString();
    }

    private static void CopyPath(
        SearchNode finalNode,
        List<SolverMove> destination)
    {
        var reversed = new List<SolverMove>();
        SearchNode node = finalNode;
        while (node.parent != null)
        {
            reversed.Add(node.moveFromParent);
            node = node.parent;
        }

        for (int i = reversed.Count - 1; i >= 0; i--)
        {
            destination.Add(reversed[i]);
        }
    }

    private static SolveResult Failure(string reason)
    {
        return new SolveResult { failureReason = reason };
    }
}
