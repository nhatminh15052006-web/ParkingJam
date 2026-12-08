using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class PrototypeLevelValidator
{
    private sealed class LevelEntry
    {
        public TextAsset asset;
        public PrototypeLevelData level;
    }

    [MenuItem("Clear The Lot/Validate Level Data")]
    public static void ValidateAll()
    {
        TextAsset[] assets = Resources.LoadAll<TextAsset>("ClearTheLot/Levels");
        var entries = new List<LevelEntry>();
        var seenLevelIds = new HashSet<int>();
        int invalidCount = 0;
        int unsolvedCount = 0;
        int parWarningCount = 0;

        foreach (TextAsset asset in assets)
        {
            PrototypeLevelData level;
            try
            {
                level = JsonUtility.FromJson<PrototypeLevelData>(asset.text);
            }
            catch (Exception exception)
            {
                Debug.LogError("JSON không đọc được: " + exception.Message, asset);
                invalidCount++;
                continue;
            }

            if (!PrototypeRules.ValidateLevel(level, out string reason))
            {
                Debug.LogError("Level " + asset.name + " không hợp lệ: " + reason, asset);
                invalidCount++;
                continue;
            }

            if (level.levelId < 1 || level.levelId > 10 ||
                !seenLevelIds.Add(level.levelId))
            {
                Debug.LogError(
                    "Level " + asset.name + " có levelId ngoài 1-10 hoặc bị trùng.",
                    asset);
                invalidCount++;
                continue;
            }

            if (level.optimalMoves < 1 || level.rewardCoins < 0 || level.rewardHints < 0)
            {
                Debug.LogError(
                    "Level " + asset.name + " cần par dương và phần thưởng không âm.",
                    asset);
                invalidCount++;
                continue;
            }

            if (level.levelId >= 4)
            {
                int expectedThreeStars = Math.Max(
                    level.optimalMoves + 1,
                    (int)Math.Ceiling(level.optimalMoves * 1.2d));
                int expectedTwoStars = (int)Math.Ceiling(level.optimalMoves * 1.75d);
                if (level.threeStarMoves != expectedThreeStars ||
                    level.twoStarMoves != expectedTwoStars)
                {
                    Debug.LogError(
                        "L" + level.levelId + " có ngưỡng sao không khớp quy tắc GDD " +
                        "(3 sao ≤ " + expectedThreeStars + ", 2 sao ≤ " +
                        expectedTwoStars + ").",
                        asset);
                    invalidCount++;
                    continue;
                }
            }

            if (!string.IsNullOrEmpty(level.tutorialVehicleId))
            {
                bool tutorialVehicleExists = false;
                foreach (PrototypeVehicleData vehicle in level.vehicles)
                {
                    if (vehicle.id == level.tutorialVehicleId)
                    {
                        tutorialVehicleExists = true;
                        break;
                    }
                }

                if (!tutorialVehicleExists || level.tutorialDelta == 0)
                {
                    Debug.LogError(
                        "L" + level.levelId + " có hướng dẫn trỏ tới xe hoặc nước đi không hợp lệ.",
                        asset);
                    invalidCount++;
                    continue;
                }
            }

            entries.Add(new LevelEntry { asset = asset, level = level });
        }

        for (int levelId = 1; levelId <= 10; levelId++)
        {
            if (!seenLevelIds.Contains(levelId))
            {
                Debug.LogError("Thiếu dữ liệu level L" + levelId + ".");
                invalidCount++;
            }
        }

        entries.Sort((left, right) => left.level.levelId.CompareTo(right.level.levelId));

        foreach (LevelEntry entry in entries)
        {
            PrototypeSolveResult result = PrototypeSolver.Solve(entry.level);
            if (result.searchLimitReached)
            {
                Debug.LogWarning(
                    "L" + entry.level.levelId + " chưa được xác nhận: " +
                    result.failureReason + " Đã duyệt " + result.exploredStates + " trạng thái.",
                    entry.asset);
                continue;
            }

            if (!result.hasSolution)
            {
                Debug.LogError(
                    "L" + entry.level.levelId + " không giải được: " +
                    result.failureReason,
                    entry.asset);
                unsolvedCount++;
                continue;
            }

            bool parMatches = entry.level.optimalMoves == result.OptimalMoveCount;
            if (!parMatches)
            {
                parWarningCount++;
            }

            string parStatus = parMatches
                ? "par khớp"
                : "par JSON=" + entry.level.optimalMoves +
                  ", cần cập nhật thành " + result.OptimalMoveCount;

            Debug.Log(
                "L" + entry.level.levelId + " giải được trong tối ưu " +
                result.OptimalMoveCount + " nước; " + result.exploredStates +
                " trạng thái; " + parStatus + ".",
                entry.asset);
        }

        Debug.Log(
            "Kiểm tra xong " + assets.Length + " file level: " +
            invalidCount + " dữ liệu lỗi, " + unsolvedCount +
            " level chưa giải được, " + parWarningCount + " par cần xem lại.");
    }
}
