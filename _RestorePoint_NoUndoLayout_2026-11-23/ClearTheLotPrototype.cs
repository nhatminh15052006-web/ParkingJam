using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ClearTheLotPrototype : MonoBehaviour
{
    private static readonly string[] actionOrder =
        { "restart", "undo", "hint" };

    private enum ScreenMode
    {
        LevelSelect,
        Gameplay
    }

    private sealed class MoveRecord
    {
        public int vehicleIndex;
        public int row;
        public int column;
    }

    private readonly List<PrototypeVehicleState> vehicles =
        new List<PrototypeVehicleState>();
    private readonly Stack<MoveRecord> undoStack =
        new Stack<MoveRecord>();
    private readonly List<Texture2D> uiTextures =
        new List<Texture2D>();
    private readonly Dictionary<int, int> bestStarsByLevel =
        new Dictionary<int, int>();
    private readonly HashSet<int> claimedLevelRewards =
        new HashSet<int>();
    private readonly string[] levelTitles = new string[10];

    private PrototypeLevelData level;
    private ScreenMode screenMode = ScreenMode.LevelSelect;
    private PrototypeBoardView boardView;
    private Camera gameCamera;
    private Texture2D guidanceHandTexture;
    private Texture2D guidanceHaloTexture;
    private int moveCount;
    private int draggingIndex = -1;
    private bool pointerWasPressed;
    private string pressedUiAction;
    private Vector2 dragStartWorld;
    private bool isSolved;
    private bool showWinPopup;
    private bool tutorialDismissed;
    private bool hintUnlockGranted;
    private int highestUnlockedLevel = 1;
    private int selectedLevelId = 1;
    private int totalCoins;
    private int hintUses;
    private float hintDisplayTime;
    private PrototypeSolverMove displayedHint;
    private string statusMessage = string.Empty;

    private GUIStyle cardStyle;
    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle bodyStyle;
    private GUIStyle instructionStyle;
    private GUIStyle smallStyle;
    private GUIStyle buttonStyle;
    private GUIStyle selectedButtonStyle;
    private GUIStyle lockedButtonStyle;
    private GUIStyle solvedStyle;
    private GUIStyle guidanceStyle;
    private GUIStyle metricLabelStyle;
    private GUIStyle metricValueStyle;
    private GUIStyle menuCardTitleStyle;
    private GUIStyle menuCardInfoStyle;
    private GUIStyle menuCardStateStyle;
    private GUIStyle menuInstructionStyle;

    private void Start()
    {
        boardView = GetComponent<PrototypeBoardView>();
        if (boardView == null)
        {
            boardView = gameObject.AddComponent<PrototypeBoardView>();
        }

        gameCamera = Camera.main;
        if (gameCamera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            gameCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        CacheLevelTitles();
        screenMode = ScreenMode.LevelSelect;
    }

    private void Update()
    {
        if (screenMode == ScreenMode.LevelSelect || showWinPopup)
        {
            UpdateUiOnlyInput();
            return;
        }

        if (level == null)
        {
            return;
        }

        if (hintDisplayTime > 0f)
        {
            hintDisplayTime = Mathf.Max(0f, hintDisplayTime - Time.deltaTime);
            if (hintDisplayTime == 0f)
            {
                displayedHint = null;
            }
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.rKey.wasPressedThisFrame && level.levelId >= 2)
            {
                RestartLevel();
            }

            if (keyboard.ctrlKey.isPressed &&
                keyboard.zKey.wasPressedThisFrame)
            {
                UndoLastMove();
            }
        }

        Pointer pointer = Pointer.current;
        if (pointer == null)
        {
            pointerWasPressed = false;
            pressedUiAction = null;
            return;
        }

        bool pointerIsPressed = pointer.press.isPressed;
        Vector2 screenPoint = pointer.position.ReadValue();
        Vector2 worldPoint = ScreenToWorld(screenPoint);

        if (pointerIsPressed && !pointerWasPressed)
        {
            pressedUiAction = GetUiAction(screenPoint);
            if (string.IsNullOrEmpty(pressedUiAction))
            {
                BeginDrag(worldPoint);
            }
        }

        if (draggingIndex >= 0 && pointerIsPressed)
        {
            UpdateDragPreview(worldPoint);
        }

        if (!pointerIsPressed && pointerWasPressed)
        {
            if (draggingIndex >= 0)
            {
                FinishDrag(worldPoint);
            }
            else if (!string.IsNullOrEmpty(pressedUiAction))
            {
                ExecuteUiAction(pressedUiAction);
            }

            pressedUiAction = null;
        }

        pointerWasPressed = pointerIsPressed;
    }

    private void UpdateUiOnlyInput()
    {
        Pointer pointer = Pointer.current;
        if (pointer == null)
        {
            pointerWasPressed = false;
            pressedUiAction = null;
            return;
        }

        bool pointerIsPressed = pointer.press.isPressed;
        Vector2 screenPoint = pointer.position.ReadValue();
        if (pointerIsPressed && !pointerWasPressed)
        {
            pressedUiAction = GetUiAction(screenPoint);
        }

        if (!pointerIsPressed && pointerWasPressed)
        {
            if (!string.IsNullOrEmpty(pressedUiAction))
            {
                ExecuteUiAction(pressedUiAction);
            }

            pressedUiAction = null;
        }

        pointerWasPressed = pointerIsPressed;
    }

    private string GetUiAction(Vector2 screenPoint)
    {
        bool landscape = IsLandscapeLayout();
        float scale = GetUiScale();
        float viewWidth = Screen.width / scale;
        float viewHeight = Screen.height / scale;
        float contentWidth = Mathf.Min(760f, viewWidth - 48f);
        float left = (viewWidth - contentWidth) * 0.5f;
        Vector2 guiPoint = new Vector2(
            screenPoint.x / scale,
            (Screen.height - screenPoint.y) / scale);

        if (screenMode == ScreenMode.LevelSelect)
        {
            for (int levelNumber = 1; levelNumber <= 10; levelNumber++)
            {
                if (GetLevelCardRect(left, contentWidth, levelNumber, landscape)
                    .Contains(guiPoint))
                {
                    return levelNumber <= highestUnlockedLevel
                        ? "select-level:" + levelNumber
                        : "locked-level";
                }
            }

            return "menu-block";
        }

        if (showWinPopup)
        {
            string[] winActions = { "win:retry", "win:levels", "win:next" };
            foreach (string action in winActions)
            {
                if (IsWinActionVisible(action) &&
                    GetWinPopupButtonRect(
                        action, viewWidth, viewHeight, landscape).Contains(guiPoint))
                {
                    return action;
                }
            }

            return "modal-block";
        }

        if (GetGameplayBackRect(left, landscape).Contains(guiPoint))
        {
            return "show-level-select";
        }

        float panelY = GetPanelY(viewHeight, landscape);
        string[] actionIds = { "restart", "undo", "hint" };
        foreach (string actionId in actionIds)
        {
            if (IsActionVisible(actionId) &&
                GetActionRect(actionId, left, contentWidth, panelY, landscape)
                    .Contains(guiPoint))
            {
                return actionId;
            }
        }

        return null;
    }

    private void ExecuteUiAction(string action)
    {
        if (action.StartsWith("select-level:"))
        {
            if (int.TryParse(
                    action.Substring("select-level:".Length),
                    out int levelNumber) &&
                levelNumber <= highestUnlockedLevel)
            {
                selectedLevelId = levelNumber;
                screenMode = ScreenMode.Gameplay;
                showWinPopup = false;
                LoadLevel(levelNumber);
            }

            return;
        }

        switch (action)
        {
            case "show-level-select":
                screenMode = ScreenMode.LevelSelect;
                showWinPopup = false;
                draggingIndex = -1;
                displayedHint = null;
                hintDisplayTime = 0f;
                break;
            case "win:retry":
                if (level != null)
                {
                    showWinPopup = false;
                    LoadLevel(level.levelId);
                }
                break;
            case "win:levels":
                showWinPopup = false;
                screenMode = ScreenMode.LevelSelect;
                break;
            case "win:next":
                if (isSolved && level != null && level.levelId < 10)
                {
                    showWinPopup = false;
                    selectedLevelId = level.levelId + 1;
                    LoadLevel(selectedLevelId);
                }
                break;
            case "restart":
                RestartLevel();
                break;
            case "undo":
                UndoLastMove();
                break;
            case "hint":
                UseHint();
                break;
            case "locked-level":
                statusMessage = "Hoàn thành màn trước để mở màn này.";
                break;
        }
    }

    private void CacheLevelTitles()
    {
        for (int levelNumber = 1; levelNumber <= levelTitles.Length; levelNumber++)
        {
            string resourcePath = string.Format(
                "ClearTheLot/Levels/level_{0:00}",
                levelNumber);
            TextAsset json = Resources.Load<TextAsset>(resourcePath);
            if (json == null)
            {
                levelTitles[levelNumber - 1] = "Màn chơi";
                continue;
            }

            PrototypeLevelData data = JsonUtility.FromJson<PrototypeLevelData>(json.text);
            levelTitles[levelNumber - 1] = data != null &&
                !string.IsNullOrWhiteSpace(data.title)
                    ? data.title
                    : "Màn chơi";
        }
    }

    private void BeginDrag(Vector2 worldPoint)
    {
        if (isSolved)
        {
            return;
        }

        draggingIndex = boardView.HitTest(worldPoint, vehicles);
        if (draggingIndex >= 0)
        {
            dragStartWorld = worldPoint;
        }
    }

    private void UpdateDragPreview(Vector2 worldPoint)
    {
        PrototypeVehicleState vehicle = vehicles[draggingIndex];
        int requestedDelta = GetRequestedDelta(vehicle, worldPoint);
        int delta = PrototypeRules.ClampMoveDelta(
            level,
            vehicles,
            draggingIndex,
            requestedDelta);

        PrototypeVehicleState preview = vehicle.Copy();
        ApplyDelta(preview, delta);
        boardView.RenderVehicle(preview);
    }

    private void FinishDrag(Vector2 worldPoint)
    {
        PrototypeVehicleState vehicle = vehicles[draggingIndex];
        int requestedDelta = GetRequestedDelta(vehicle, worldPoint);
        int delta = PrototypeRules.ClampMoveDelta(
            level,
            vehicles,
            draggingIndex,
            requestedDelta);

        if (delta != 0)
        {
            undoStack.Push(new MoveRecord
            {
                vehicleIndex = draggingIndex,
                row = vehicle.row,
                column = vehicle.column
            });

            ApplyDelta(vehicle, delta);
            moveCount++;
            tutorialDismissed = true;
            displayedHint = null;
            hintDisplayTime = 0f;
            isSolved = PrototypeRules.IsSolved(level, vehicles);

            if (isSolved)
            {
                CompleteLevel();
            }
            else
            {
                statusMessage = "Đã dời " + vehicle.displayName + ".";
            }
        }

        boardView.RenderVehicle(vehicle);
        draggingIndex = -1;
    }

    private int GetRequestedDelta(
        PrototypeVehicleState vehicle,
        Vector2 worldPoint)
    {
        float worldDistance = vehicle.horizontal
            ? worldPoint.x - dragStartWorld.x
            : dragStartWorld.y - worldPoint.y;

        return Mathf.RoundToInt(worldDistance / PrototypeBoardView.CellSize);
    }

    private static void ApplyDelta(PrototypeVehicleState vehicle, int delta)
    {
        if (vehicle.horizontal)
        {
            vehicle.column += delta;
        }
        else
        {
            vehicle.row += delta;
        }
    }

    private Vector2 ScreenToWorld(Vector2 screenPoint)
    {
        float distanceFromCamera = -gameCamera.transform.position.z;
        Vector3 world = gameCamera.ScreenToWorldPoint(
            new Vector3(screenPoint.x, screenPoint.y, distanceFromCamera));
        return new Vector2(world.x, world.y);
    }

    private void LoadLevel(int levelNumber)
    {
        if (levelNumber < 1 || levelNumber > 10 ||
            levelNumber > highestUnlockedLevel)
        {
            return;
        }

        showWinPopup = false;
        draggingIndex = -1;
        pointerWasPressed = false;
        pressedUiAction = null;
        undoStack.Clear();
        vehicles.Clear();
        moveCount = 0;
        isSolved = false;
        tutorialDismissed = false;
        displayedHint = null;
        hintDisplayTime = 0f;

        string resourcePath = string.Format(
            "ClearTheLot/Levels/level_{0:00}",
            levelNumber);
        TextAsset json = Resources.Load<TextAsset>(resourcePath);

        if (json == null)
        {
            level = null;
            statusMessage = "Không tìm thấy dữ liệu " + resourcePath + ".";
            Debug.LogError(statusMessage);
            return;
        }

        level = JsonUtility.FromJson<PrototypeLevelData>(json.text);
        if (!PrototypeRules.ValidateLevel(level, out string reason))
        {
            statusMessage = "Level không hợp lệ: " + reason;
            Debug.LogError(statusMessage);
            level = null;
            return;
        }

        foreach (PrototypeVehicleData vehicle in level.vehicles)
        {
            vehicles.Add(new PrototypeVehicleState(vehicle));
        }

        ConfigureCamera();
        boardView.Build(level, vehicles);

        if (level.levelId == 6 && !hintUnlockGranted)
        {
            hintUses += Mathf.Max(0, level.hintUsesOnUnlock);
            hintUnlockGranted = true;
            statusMessage = "Đã mở Gợi ý: +" + level.hintUsesOnUnlock + " lượt miễn phí.";
        }
        else
        {
            statusMessage = string.Empty;
        }
    }

    private void ConfigureCamera()
    {
        if (gameCamera == null)
        {
            return;
        }

        gameCamera.orthographic = true;
        gameCamera.clearFlags = CameraClearFlags.SolidColor;
        gameCamera.backgroundColor = new Color(0.06f, 0.10f, 0.13f);
        gameCamera.transform.position = new Vector3(0f, -0.15f, -10f);

        float aspect = Screen.height > 0
            ? Screen.width / (float)Screen.height
            : 9f / 16f;
        float fitWidth = level.width / (2f * Mathf.Max(0.1f, aspect)) + 0.65f;
        float fitHeight = level.height * 0.5f + 1.55f;
        gameCamera.orthographicSize = Mathf.Max(2.8f, fitWidth, fitHeight);
        if (Screen.width > Screen.height)
        {
            gameCamera.orthographicSize *= 1.25f;
        }
    }

    private void RestartLevel()
    {
        if (level != null && level.levelId >= 2)
        {
            LoadLevel(level.levelId);
        }
    }

    private void UndoLastMove()
    {
        if (level == null || level.levelId < 3 || isSolved || undoStack.Count == 0)
        {
            return;
        }

        MoveRecord record = undoStack.Pop();
        PrototypeVehicleState vehicle = vehicles[record.vehicleIndex];
        vehicle.row = record.row;
        vehicle.column = record.column;
        moveCount = Mathf.Max(0, moveCount - 1);
        statusMessage = "Đã hoàn tác nước đi gần nhất.";
        boardView.RenderVehicle(vehicle);
    }

    public bool TryGetHint(
        out PrototypeSolverMove hint,
        out string reason)
    {
        hint = null;
        if (level == null || level.levelId < 6)
        {
            reason = "Gợi ý được mở từ level 6.";
            return false;
        }

        if (isSolved)
        {
            reason = "Level đã hoàn thành.";
            return false;
        }

        return PrototypeSolver.TryGetNextHint(
            level,
            vehicles,
            out hint,
            out reason);
    }

    private void UseHint()
    {
        if (hintUses <= 0)
        {
            statusMessage = "Bạn đã dùng hết lượt gợi ý hiện có.";
            return;
        }

        if (!TryGetHint(out PrototypeSolverMove hint, out string reason))
        {
            statusMessage = reason;
            return;
        }

        hintUses--;
        displayedHint = hint;
        hintDisplayTime = 4f;
        int vehicleIndex = FindVehicleIndex(hint.vehicleId);
        string vehicleName = vehicleIndex >= 0
            ? vehicles[vehicleIndex].displayName
            : hint.vehicleId;
        statusMessage = "Gợi ý: dời " + vehicleName + " " +
            GetMoveLabel(vehicleIndex, hint.delta) + ".";
    }

    private void CompleteLevel()
    {
        int stars = PrototypeRules.CalculateStars(level, moveCount);
        bestStarsByLevel.TryGetValue(level.levelId, out int previousBest);
        int earnedStars = Mathf.Max(previousBest, stars);
        bestStarsByLevel[level.levelId] = earnedStars;

        bool firstCompletion = claimedLevelRewards.Add(level.levelId);
        int coinsEarned = 0;
        int hintsEarned = 0;
        if (firstCompletion)
        {
            coinsEarned = Mathf.Max(0, level.rewardCoins);
            hintsEarned = Mathf.Max(0, level.rewardHints);
            totalCoins += coinsEarned;
            hintUses += hintsEarned;
        }

        highestUnlockedLevel = Mathf.Max(
            highestUnlockedLevel,
            Mathf.Min(10, level.levelId + 1));

        if (level.levelId == 10)
        {
            statusMessage = "Hoàn tất chương 1!  " + stars + "/3 sao";
        }
        else if (firstCompletion)
        {
            statusMessage = "Nhận " + stars + " sao, +" + coinsEarned + " xu";
            if (hintsEarned > 0)
            {
                statusMessage += ", +" + hintsEarned + " gợi ý";
            }
            statusMessage += ". Level tiếp theo đã mở.";
        }
        else if (stars > previousBest)
        {
            statusMessage = "Kỷ lục mới: " + stars + " sao!";
        }
        else
        {
            statusMessage = "Level đã hoàn thành. Phần thưởng đã nhận trước đó.";
        }

        showWinPopup = true;
    }

    private string GetInstruction()
    {
        switch (level.levelId)
        {
            case 1:
                return "Kéo xe đỏ sang phải để chạm cổng.";
            case 2:
                return "Dời xe vàng xuống trước khi kéo xe đỏ.";
            case 3:
                return "Dời xe xanh sang trái để giải phóng xe đỏ.";
            case 4:
                return "Xe dài chắn đường: dời xe dọc để mở lối.";
            case 5:
                return "Trụ không dời được. Tìm đường quanh vật cản.";
            case 6:
                return "Kéo xe theo thân xe. Bạn có thể dùng Gợi ý.";
            case 7:
                return "Đôi khi cần lùi xe để nhường chỗ.";
            case 8:
                return "Các xe liên kết đường đi với nhau.";
            case 9:
                return "Mượn tạm làn trống để sắp xếp lại.";
            case 10:
                return "Giờ cao điểm: lên kế hoạch từng nước.";
            default:
                return "Kéo xe dọc theo thân xe.";
        }
    }

    private string GetStarLabel()
    {
        int stars = PrototypeRules.CalculateStars(level, moveCount);
        return new string('★', stars) + new string('☆', 3 - stars);
    }

    private int GetTotalStars()
    {
        int total = 0;
        foreach (int stars in bestStarsByLevel.Values)
        {
            total += stars;
        }

        return total;
    }

    private int GetBestStars(int levelNumber)
    {
        return bestStarsByLevel.TryGetValue(levelNumber, out int stars)
            ? stars
            : 0;
    }

    private void OnGUI()
    {
        EnsureStyles();
        bool landscape = IsLandscapeLayout();
        float scale = GetUiScale();
        GUI.matrix = Matrix4x4.TRS(
            Vector3.zero,
            Quaternion.identity,
            new Vector3(scale, scale, 1f));

        float viewWidth = Screen.width / scale;
        float viewHeight = Screen.height / scale;
        float contentWidth = Mathf.Min(760f, viewWidth - 48f);
        float left = (viewWidth - contentWidth) * 0.5f;

        if (screenMode == ScreenMode.LevelSelect)
        {
            DrawLevelSelectionScreen(left, contentWidth, viewWidth, viewHeight, landscape);
            GUI.matrix = Matrix4x4.identity;
            return;
        }

        if (level == null)
        {
            GUI.matrix = Matrix4x4.identity;
            return;
        }

        if (landscape)
        {
            float topY = 12f;
            float summaryWidth = Mathf.Min(250f, contentWidth * 0.36f);
            float cardGap = 10f;
            float backWidth = 112f;
            float titleX = left + backWidth + 8f;
            float titleWidth = contentWidth - backWidth - 8f - summaryWidth - cardGap;
            Rect backRect = GetGameplayBackRect(left, landscape);
            Rect titleRect = new Rect(titleX, topY, titleWidth, 74f);
            Rect resourcesRect = new Rect(
                titleX + titleWidth + cardGap,
                topY,
                summaryWidth,
                74f);

            GUI.Box(backRect, "‹ Chọn màn", buttonStyle);
            GUI.Box(titleRect, GUIContent.none, cardStyle);
            GUI.Label(
                new Rect(titleRect.x + 16f, topY + 6f, titleWidth - 32f, 32f),
                "GỠ KẸT BÃI XE",
                titleStyle);
            GUI.Label(
                new Rect(titleRect.x + 16f, topY + 39f, titleWidth - 32f, 27f),
                "L" + level.levelId + "  ·  " + level.title,
                subtitleStyle);

            GUI.Box(resourcesRect, GUIContent.none, cardStyle);
            GUI.Label(
                new Rect(resourcesRect.x + 12f, topY + 7f, summaryWidth - 24f, 22f),
                "TÀI NGUYÊN",
                metricLabelStyle);
            GUI.Label(
                new Rect(resourcesRect.x + 12f, topY + 31f, summaryWidth - 24f, 31f),
                "Xu " + totalCoins + "   ·   Gợi ý " + hintUses,
                metricValueStyle);
        }
        else
        {
            float backWidth = 100f;
            float titleX = left + backWidth + 8f;
            Rect backRect = GetGameplayBackRect(left, landscape);
            Rect titleRect = new Rect(
                titleX,
                18f,
                contentWidth - backWidth - 8f,
                80f);
            GUI.Box(backRect, "‹ Màn", buttonStyle);
            GUI.Box(titleRect, GUIContent.none, cardStyle);
            GUI.Label(
                new Rect(titleRect.x + 12f, 23f, titleRect.width - 24f, 34f),
                "GỠ KẸT BÃI XE",
                titleStyle);
            GUI.Label(
                new Rect(titleRect.x + 12f, 58f, titleRect.width - 24f, 28f),
                "L" + level.levelId + "  ·  " + level.title,
                subtitleStyle);

            Rect resourcesRect = new Rect(left, 105f, contentWidth, 38f);
            GUI.Box(resourcesRect, GUIContent.none, cardStyle);
            GUI.Label(
                new Rect(left + 14f, 107f, contentWidth - 28f, 34f),
                "Sao " + GetTotalStars() + "/30    ·    Xu " + totalCoins +
                "    ·    Gợi ý " + hintUses,
                smallStyle);
        }

        float panelY = GetPanelY(viewHeight, landscape);
        string mainLabel = GetInstruction();
        Rect instructionRect;
        Rect statsRect;
        if (landscape)
        {
            float instructionWidth = Mathf.Min(360f, contentWidth * 0.48f);
            float gap = 8f;
            float statWidth = (contentWidth - instructionWidth - gap * 3f) / 3f;
            instructionRect = new Rect(left, panelY, instructionWidth, 58f);
            statsRect = new Rect(left + instructionWidth + gap, panelY, statWidth, 58f);
            DrawMetricCard(
                statsRect,
                "NƯỚC",
                moveCount.ToString(),
                true);
            DrawMetricCard(
                new Rect(statsRect.x + statWidth + gap, panelY, statWidth, 58f),
                "KỶ LỤC",
                GetBestStars(level.levelId) > 0
                    ? new string('★', GetBestStars(level.levelId))
                    : "—",
                true);
            DrawMetricCard(
                new Rect(statsRect.x + (statWidth + gap) * 2f, panelY, statWidth, 58f),
                "CHƯƠNG",
                GetTotalStars() + "/30 sao",
                true);
        }
        else
        {
            instructionRect = new Rect(left, panelY, contentWidth, 48f);
            float gap = 8f;
            float statWidth = (contentWidth - gap * 2f) / 3f;
            statsRect = new Rect(left, panelY + 54f, statWidth, 44f);
            DrawMetricCard(statsRect, "NƯỚC", moveCount.ToString(), false);
            DrawMetricCard(
                new Rect(left + statWidth + gap, panelY + 54f, statWidth, 44f),
                "KỶ LỤC",
                GetBestStars(level.levelId) > 0
                    ? new string('★', GetBestStars(level.levelId))
                    : "—",
                false);
            DrawMetricCard(
                new Rect(left + (statWidth + gap) * 2f, panelY + 54f, statWidth, 44f),
                "CHƯƠNG",
                GetTotalStars() + "/30 sao",
                false);
        }

        DrawInstructionCard(instructionRect, mainLabel, landscape);

        DrawActionButton(
            "restart", "Chơi lại", buttonStyle, left, contentWidth, panelY, landscape);
        DrawActionButton(
            "undo", "Hoàn tác", buttonStyle, left, contentWidth, panelY, landscape);
        DrawActionButton(
            "hint",
            hintUses > 0 ? "Gợi ý (" + hintUses + ")" : "Hết gợi ý",
            hintUses > 0 ? selectedButtonStyle : lockedButtonStyle,
            left,
            contentWidth,
            panelY,
            landscape);
        if (showWinPopup)
        {
            DrawWinPopup(viewWidth, viewHeight, landscape);
        }
        else
        {
            DrawGuidanceOverlay(scale);
        }

        GUI.matrix = Matrix4x4.identity;
    }

    private void DrawLevelSelectionScreen(
        float left,
        float contentWidth,
        float viewWidth,
        float viewHeight,
        bool landscape)
    {
        Color oldColor = GUI.color;
        GUI.color = new Color(0.045f, 0.075f, 0.085f, 0.98f);
        GUI.DrawTexture(new Rect(0f, 0f, viewWidth, viewHeight), Texture2D.whiteTexture);
        GUI.color = oldColor;

        float headerY = landscape ? 36f : 32f;
        Rect headerRect = new Rect(left, headerY, contentWidth, 86f);
        GUI.Box(headerRect, GUIContent.none, cardStyle);
        GUI.Label(
            new Rect(headerRect.x + 20f, headerY + 8f, contentWidth - 40f, 38f),
            "GỠ KẸT BÃI XE",
            titleStyle);
        GUI.Label(
            new Rect(headerRect.x + 20f, headerY + 47f, contentWidth - 40f, 28f),
            "CHỌN MÀN CHƠI",
            subtitleStyle);

        float resourcesY = landscape ? 132f : 126f;
        Rect resourcesRect = new Rect(left, resourcesY, contentWidth, 46f);
        GUI.Box(resourcesRect, GUIContent.none, cardStyle);
        GUI.Label(
            new Rect(left + 14f, resourcesY + 4f, contentWidth - 28f, 38f),
            "Mở " + highestUnlockedLevel + "/10 màn    ·    Sao " +
            GetTotalStars() + "/30    ·    Xu " + totalCoins +
            "    ·    Gợi ý " + hintUses,
            smallStyle);

        GUI.Label(
            new Rect(left, landscape ? 190f : 180f, contentWidth, 32f),
            "Chọn một màn đã mở để bắt đầu",
            menuInstructionStyle);

        for (int levelNumber = 1; levelNumber <= 10; levelNumber++)
        {
            Rect cardRect = GetLevelCardRect(
                left,
                contentWidth,
                levelNumber,
                landscape);
            bool unlocked = levelNumber <= highestUnlockedLevel;
            GUI.Box(
                cardRect,
                GUIContent.none,
                unlocked ? buttonStyle : lockedButtonStyle);

            GUI.Label(
                new Rect(cardRect.x + 8f, cardRect.y + 6f, cardRect.width - 16f, 27f),
                "MÀN " + levelNumber.ToString("00"),
                menuCardTitleStyle);
            GUI.Label(
                new Rect(
                    cardRect.x + 10f,
                    cardRect.y + 33f,
                    cardRect.width - 20f,
                landscape ? 48f : 28f),
                levelTitles[levelNumber - 1],
                menuCardInfoStyle);

            int stars = GetBestStars(levelNumber);
            string progressLabel = !unlocked
                ? "ĐANG KHÓA"
                : stars > 0
                    ? new string('★', stars)
                    : levelNumber == selectedLevelId
                        ? "ĐANG CHỌN"
                        : "SẴN SÀNG";
            GUI.Label(
                new Rect(
                    cardRect.x + 8f,
                    cardRect.y + cardRect.height - 29f,
                    cardRect.width - 16f,
                    22f),
                progressLabel,
                unlocked ? menuCardStateStyle : metricLabelStyle);
        }

        if (!string.IsNullOrEmpty(statusMessage))
        {
            GUI.Label(
                new Rect(left, landscape ? 520f : 730f, contentWidth, 30f),
                statusMessage,
                menuInstructionStyle);
        }
    }

    private void DrawWinPopup(float viewWidth, float viewHeight, bool landscape)
    {
        Color oldColor = GUI.color;
        GUI.color = new Color(0.015f, 0.035f, 0.04f, 0.72f);
        GUI.DrawTexture(
            new Rect(0f, 0f, viewWidth, viewHeight),
            Texture2D.whiteTexture);
        GUI.color = oldColor;

        Rect popup = GetWinPopupRect(viewWidth, viewHeight, landscape);
        GUI.Box(popup, GUIContent.none, cardStyle);
        GUI.Label(
            new Rect(popup.x + 18f, popup.y + 18f, popup.width - 36f, 42f),
            level.levelId == 10 ? "CHƯƠNG HOÀN THÀNH!" : "MÀN HOÀN THÀNH!",
            titleStyle);
        GUI.Label(
            new Rect(popup.x + 18f, popup.y + 67f, popup.width - 36f, 44f),
            GetStarLabel(),
            solvedStyle);
        GUI.Label(
            new Rect(popup.x + 18f, popup.y + 112f, popup.width - 36f, 32f),
            "Hoàn thành sau " + moveCount + " nước đi.",
            bodyStyle);
        GUI.Label(
            new Rect(popup.x + 22f, popup.y + 148f, popup.width - 44f, 54f),
            statusMessage,
            smallStyle);

        DrawWinPopupButton(
            "win:retry",
            "Chơi lại",
            buttonStyle,
            viewWidth,
            viewHeight,
            landscape);
        DrawWinPopupButton(
            "win:levels",
            "Chọn màn",
            buttonStyle,
            viewWidth,
            viewHeight,
            landscape);
        if (level.levelId < 10)
        {
            DrawWinPopupButton(
                "win:next",
                "Màn tiếp",
                selectedButtonStyle,
                viewWidth,
                viewHeight,
                landscape);
        }
    }

    private void DrawWinPopupButton(
        string action,
        string label,
        GUIStyle style,
        float viewWidth,
        float viewHeight,
        bool landscape)
    {
        GUI.Box(
            GetWinPopupButtonRect(action, viewWidth, viewHeight, landscape),
            label,
            style);
    }

    private void DrawInstructionCard(Rect rect, string message, bool landscape)
    {
        GUI.Box(rect, GUIContent.none, cardStyle);
        GUIStyle mainStyle = instructionStyle;
        float messageHeight = landscape ? 34f : 28f;
        GUI.Label(
            new Rect(rect.x + 10f, rect.y + (landscape ? 0f : 2f), rect.width - 20f, messageHeight),
            message,
            mainStyle);

        if (!showWinPopup && !string.IsNullOrEmpty(statusMessage))
        {
            GUI.Label(
                new Rect(
                    rect.x + 10f,
                    rect.y + (landscape ? 35f : 27f),
                    rect.width - 20f,
                    landscape ? 22f : 17f),
                statusMessage,
                metricLabelStyle);
        }
    }

    private void DrawMetricCard(Rect rect, string label, string value, bool landscape)
    {
        GUI.Box(rect, GUIContent.none, cardStyle);
        if (landscape)
        {
            GUI.Label(
                new Rect(rect.x + 8f, rect.y + 1f, rect.width - 16f, 23f),
                label,
                metricLabelStyle);
            GUI.Label(
                new Rect(rect.x + 8f, rect.y + 24f, rect.width - 16f, 31f),
                value,
                metricValueStyle);
        }
        else
        {
            GUI.Label(
                new Rect(rect.x + 6f, rect.y + 0f, rect.width - 12f, 20f),
                label,
                metricLabelStyle);
            GUI.Label(
                new Rect(rect.x + 6f, rect.y + 19f, rect.width - 12f, 24f),
                value,
                metricValueStyle);
        }
    }

    private static Rect GetLevelCardRect(
        float left,
        float contentWidth,
        int levelNumber,
        bool landscape)
    {
        int columns = landscape ? 5 : 2;
        int index = levelNumber - 1;
        int row = index / columns;
        int column = index % columns;
        float gap = landscape ? 14f : 10f;
        float cardWidth = (contentWidth - (columns - 1) * gap) / columns;
        float cardHeight = landscape ? 132f : 90f;
        float top = landscape ? 228f : 220f;
        return new Rect(
            left + column * (cardWidth + gap),
            top + row * (cardHeight + gap),
            cardWidth,
            cardHeight);
    }

    private static Rect GetGameplayBackRect(float left, bool landscape)
    {
        return landscape
            ? new Rect(left, 12f, 112f, 74f)
            : new Rect(left, 18f, 100f, 80f);
    }

    private static Rect GetWinPopupRect(
        float viewWidth,
        float viewHeight,
        bool landscape)
    {
        float width = Mathf.Min(520f, viewWidth - 36f);
        float height = landscape ? 306f : 334f;
        return new Rect(
            (viewWidth - width) * 0.5f,
            (viewHeight - height) * 0.5f,
            width,
            height);
    }

    private Rect GetWinPopupButtonRect(
        string action,
        float viewWidth,
        float viewHeight,
        bool landscape)
    {
        Rect popup = GetWinPopupRect(viewWidth, viewHeight, landscape);
        int buttonCount = level != null && level.levelId < 10 ? 3 : 2;
        int buttonIndex;
        switch (action)
        {
            case "win:retry": buttonIndex = 0; break;
            case "win:levels": buttonIndex = 1; break;
            case "win:next": buttonIndex = 2; break;
            default: buttonIndex = -1; break;
        }

        const float gap = 10f;
        float buttonWidth = Mathf.Min(
            154f,
            (popup.width - 36f - (buttonCount - 1) * gap) / buttonCount);
        float totalWidth = buttonCount * buttonWidth + (buttonCount - 1) * gap;
        float startX = popup.x + (popup.width - totalWidth) * 0.5f;
        int visibleIndex = action == "win:next" && buttonCount == 2
            ? -1
            : buttonIndex;
        float buttonY = popup.y + (landscape ? 238f : 264f);
        return new Rect(
            startX + visibleIndex * (buttonWidth + gap),
            buttonY,
            buttonWidth,
            landscape ? 46f : 48f);
    }

    private bool IsWinActionVisible(string action)
    {
        if (!showWinPopup || level == null)
        {
            return false;
        }

        return action == "win:retry" || action == "win:levels" ||
            (action == "win:next" && level.levelId < 10);
    }

    private bool IsActionVisible(string action)
    {
        if (level == null)
        {
            return false;
        }

        switch (action)
        {
            case "restart":
                return level.levelId >= 2;
            case "undo":
                return level.levelId >= 3 && !isSolved;
            case "hint":
                return level.levelId >= 6 && !isSolved;
            case "next":
                return false;
            default:
                return false;
        }
    }

    private Rect GetActionRect(
        string action,
        float left,
        float contentWidth,
        float panelY,
        bool landscape)
    {
        int actionIndex = -1;
        int visibleActions = 0;
        for (int i = 0; i < actionOrder.Length; i++)
        {
            if (!IsActionVisible(actionOrder[i]))
            {
                continue;
            }

            if (actionOrder[i] == action)
            {
                actionIndex = visibleActions;
            }

            visibleActions++;
        }

        const float gap = 8f;
        float buttonWidth = Mathf.Min(
            landscape ? 168f : 156f,
            (contentWidth - (visibleActions - 1) * gap) / visibleActions);
        float totalWidth = visibleActions * buttonWidth +
            (visibleActions - 1) * gap;
        float startX = left + (contentWidth - totalWidth) * 0.5f;
        return new Rect(
            startX + actionIndex * (buttonWidth + gap),
            panelY + (landscape ? 66f : 104f),
            buttonWidth,
            landscape ? 40f : 44f);
    }

    private void DrawActionButton(
        string action,
        string label,
        GUIStyle style,
        float left,
        float contentWidth,
        float panelY,
        bool landscape)
    {
        if (!IsActionVisible(action))
        {
            return;
        }

        GUI.Box(
            GetActionRect(action, left, contentWidth, panelY, landscape),
            label,
            style);
    }

    private void DrawGuidanceOverlay(float scale)
    {
        string vehicleId = null;
        int delta = 0;
        bool isHint = displayedHint != null && hintDisplayTime > 0f;

        if (isHint)
        {
            vehicleId = displayedHint.vehicleId;
            delta = displayedHint.delta;
        }
        else if (!tutorialDismissed &&
                 !bestStarsByLevel.ContainsKey(level.levelId) &&
                 !string.IsNullOrEmpty(level.tutorialVehicleId))
        {
            vehicleId = level.tutorialVehicleId;
            delta = level.tutorialDelta;
        }

        int vehicleIndex = FindVehicleIndex(vehicleId);
        if (vehicleIndex < 0 || gameCamera == null)
        {
            return;
        }

        if (guidanceHandTexture == null)
        {
            guidanceHandTexture = CreateGuidanceHandTexture();
            guidanceHaloTexture = CreateGuidanceHaloTexture();
        }

        Vector3 screen = gameCamera.WorldToScreenPoint(
            boardView.VehicleCenter(vehicles[vehicleIndex]));
        Vector2 guiCenter = new Vector2(
            screen.x / scale,
            (Screen.height - screen.y) / scale);
        Vector2 direction = GetGuidanceDirection(vehicles[vehicleIndex], delta);
        float pulse = Mathf.PingPong(Time.unscaledTime * 0.75f, 1f);
        Vector2 handCenter = guiCenter + direction * (34f + pulse * 30f);

        Color oldColor = GUI.color;
        GUI.color = new Color(0.24f, 0.74f, 0.85f, 0.25f);
        GUI.DrawTexture(
            new Rect(guiCenter.x - 42f, guiCenter.y - 42f, 84f, 84f),
            guidanceHaloTexture);

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Rect handRect = new Rect(handCenter.x - 19f, handCenter.y - 19f, 38f, 38f);
        Matrix4x4 oldMatrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(angle, handCenter);
        GUI.color = new Color(0.12f, 0.20f, 0.22f, 0.42f);
        GUI.DrawTexture(new Rect(
            handRect.x + 2f, handRect.y + 3f, handRect.width, handRect.height),
            guidanceHandTexture);
        GUI.color = new Color(0.91f, 0.98f, 1f, 0.96f);
        GUI.DrawTexture(handRect, guidanceHandTexture);
        GUI.matrix = oldMatrix;

        if (isHint)
        {
            GUI.color = Color.white;
            string name = vehicles[vehicleIndex].displayName;
            GUI.Label(
                new Rect(handCenter.x - 100f, handCenter.y - 58f, 200f, 28f),
                "Gợi ý: " + name + " " + GetMoveLabel(vehicleIndex, delta),
                guidanceStyle);
        }

        GUI.color = oldColor;
    }

    private static Vector2 GetGuidanceDirection(
        PrototypeVehicleState vehicle,
        int delta)
    {
        if (vehicle.horizontal)
        {
            return delta >= 0 ? Vector2.right : Vector2.left;
        }

        return new Vector2(0f, delta >= 0 ? 1f : -1f);
    }

    private string GetMoveLabel(int vehicleIndex, int delta)
    {
        if (vehicleIndex < 0)
        {
            return "";
        }

        PrototypeVehicleState vehicle = vehicles[vehicleIndex];
        string direction;
        if (vehicle.horizontal)
        {
            direction = delta >= 0 ? "→" : "←";
        }
        else
        {
            direction = delta >= 0 ? "↓" : "↑";
        }

        return direction + " " + Mathf.Abs(delta) + " ô";
    }

    private int FindVehicleIndex(string vehicleId)
    {
        if (string.IsNullOrEmpty(vehicleId))
        {
            return -1;
        }

        for (int i = 0; i < vehicles.Count; i++)
        {
            if (vehicles[i].id == vehicleId)
            {
                return i;
            }
        }

        return -1;
    }

    private static bool IsLandscapeLayout()
    {
        return Screen.width > Screen.height;
    }

    private static float GetPanelY(float viewHeight, bool landscape)
    {
        return viewHeight - (landscape ? 116f : 154f);
    }

    private static float GetUiScale()
    {
        float designHeight = IsLandscapeLayout() ? 700f : 1280f;
        float scale = Mathf.Min(Screen.width / 720f, Screen.height / designHeight);
        return scale > 0f ? scale : 1f;
    }

    private void EnsureStyles()
    {
        if (cardStyle != null)
        {
            return;
        }

        cardStyle = new GUIStyle(GUI.skin.box);
        cardStyle.normal.background = CreateTexture(
            new Color(0.96f, 0.97f, 0.94f, 0.94f));
        cardStyle.border = new RectOffset(12, 12, 12, 12);

        metricLabelStyle = new GUIStyle(GUI.skin.label);
        metricLabelStyle.fontSize = 14;
        metricLabelStyle.fontStyle = FontStyle.Bold;
        metricLabelStyle.alignment = TextAnchor.MiddleLeft;
        metricLabelStyle.normal.textColor = new Color(0.32f, 0.42f, 0.42f);

        metricValueStyle = new GUIStyle(GUI.skin.label);
        metricValueStyle.fontSize = 18;
        metricValueStyle.fontStyle = FontStyle.Bold;
        metricValueStyle.alignment = TextAnchor.MiddleLeft;
        metricValueStyle.normal.textColor = new Color(0.08f, 0.16f, 0.17f);

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 34;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleLeft;
        titleStyle.normal.textColor = new Color(0.08f, 0.13f, 0.15f);

        subtitleStyle = new GUIStyle(GUI.skin.label);
        subtitleStyle.fontSize = 24;
        subtitleStyle.fontStyle = FontStyle.Bold;
        subtitleStyle.alignment = TextAnchor.MiddleLeft;
        subtitleStyle.normal.textColor = new Color(0.12f, 0.20f, 0.22f);

        bodyStyle = new GUIStyle(GUI.skin.label);
        bodyStyle.fontSize = 22;
        bodyStyle.fontStyle = FontStyle.Bold;
        bodyStyle.alignment = TextAnchor.MiddleLeft;
        bodyStyle.normal.textColor = new Color(0.10f, 0.16f, 0.18f);

        smallStyle = new GUIStyle(bodyStyle);
        smallStyle.fontSize = 18;
        smallStyle.fontStyle = FontStyle.Bold;
        smallStyle.wordWrap = true;

        instructionStyle = new GUIStyle(smallStyle);
        instructionStyle.fontSize = 17;
        instructionStyle.wordWrap = false;

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 19;
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.alignment = TextAnchor.MiddleCenter;
        buttonStyle.normal.background = CreateTexture(
            new Color(0.88f, 0.91f, 0.91f));
        buttonStyle.normal.textColor = new Color(0.08f, 0.15f, 0.17f);
        buttonStyle.hover.background = CreateTexture(
            new Color(0.82f, 0.87f, 0.87f));
        buttonStyle.active.background = CreateTexture(
            new Color(0.73f, 0.82f, 0.82f));

        selectedButtonStyle = new GUIStyle(buttonStyle);
        selectedButtonStyle.normal.background = CreateTexture(
            new Color(0.22f, 0.42f, 0.47f));
        selectedButtonStyle.normal.textColor = Color.white;

        lockedButtonStyle = new GUIStyle(buttonStyle);
        lockedButtonStyle.normal.background = CreateTexture(
            new Color(0.83f, 0.85f, 0.84f));
        lockedButtonStyle.normal.textColor = new Color(0.31f, 0.37f, 0.38f);

        SetStateTextColor(buttonStyle, new Color(0.08f, 0.15f, 0.17f));
        SetStateTextColor(selectedButtonStyle, Color.white);
        SetStateTextColor(lockedButtonStyle, new Color(0.31f, 0.37f, 0.38f));

        solvedStyle = new GUIStyle(subtitleStyle);
        solvedStyle.fontSize = 25;
        solvedStyle.normal.textColor = new Color(0.07f, 0.38f, 0.27f);

        menuCardTitleStyle = new GUIStyle(subtitleStyle);
        menuCardTitleStyle.fontSize = 22;
        menuCardTitleStyle.alignment = TextAnchor.MiddleCenter;
        menuCardTitleStyle.normal.textColor = new Color(0.08f, 0.15f, 0.17f);

        menuCardInfoStyle = new GUIStyle(smallStyle);
        menuCardInfoStyle.fontSize = 16;
        menuCardInfoStyle.alignment = TextAnchor.MiddleCenter;
        menuCardInfoStyle.wordWrap = true;
        menuCardInfoStyle.normal.textColor = new Color(0.22f, 0.30f, 0.31f);

        menuCardStateStyle = new GUIStyle(smallStyle);
        menuCardStateStyle.fontSize = 14;
        menuCardStateStyle.alignment = TextAnchor.MiddleCenter;
        menuCardStateStyle.normal.textColor = new Color(0.17f, 0.39f, 0.33f);

        menuInstructionStyle = new GUIStyle(bodyStyle);
        menuInstructionStyle.fontSize = 20;
        menuInstructionStyle.alignment = TextAnchor.MiddleCenter;
        menuInstructionStyle.normal.textColor = new Color(0.86f, 0.90f, 0.88f);

        guidanceStyle = new GUIStyle(GUI.skin.box);
        guidanceStyle.fontSize = 18;
        guidanceStyle.fontStyle = FontStyle.Bold;
        guidanceStyle.alignment = TextAnchor.MiddleCenter;
        guidanceStyle.normal.background = CreateTexture(
            new Color(0.10f, 0.24f, 0.28f, 0.88f));
        guidanceStyle.normal.textColor = Color.white;

        SetStateTextColor(titleStyle, titleStyle.normal.textColor);
        SetStateTextColor(subtitleStyle, subtitleStyle.normal.textColor);
        SetStateTextColor(bodyStyle, bodyStyle.normal.textColor);
        SetStateTextColor(smallStyle, smallStyle.normal.textColor);
        SetStateTextColor(solvedStyle, solvedStyle.normal.textColor);
        SetStateTextColor(guidanceStyle, guidanceStyle.normal.textColor);
        SetStateTextColor(metricLabelStyle, metricLabelStyle.normal.textColor);
        SetStateTextColor(metricValueStyle, metricValueStyle.normal.textColor);
        SetStateTextColor(menuCardTitleStyle, menuCardTitleStyle.normal.textColor);
        SetStateTextColor(menuCardInfoStyle, menuCardInfoStyle.normal.textColor);
        SetStateTextColor(menuCardStateStyle, menuCardStateStyle.normal.textColor);
        SetStateTextColor(menuInstructionStyle, menuInstructionStyle.normal.textColor);
    }

    private static void SetStateTextColor(GUIStyle style, Color color)
    {
        style.normal.textColor = color;
        style.hover.textColor = color;
        style.active.textColor = color;
        style.focused.textColor = color;
        style.onNormal.textColor = color;
        style.onHover.textColor = color;
        style.onActive.textColor = color;
        style.onFocused.textColor = color;
    }

    private Texture2D CreateTexture(Color color)
    {
        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        uiTextures.Add(texture);
        return texture;
    }

    private Texture2D CreateGuidanceHaloTexture()
    {
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Tutorial ghost hand halo";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01((1f - distance) * 0.75f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        uiTextures.Add(texture);
        return texture;
    }

    private Texture2D CreateGuidanceHandTexture()
    {
        const int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Tutorial ghost hand";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.SetPixels(new Color[size * size]);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool pointingFinger = x >= 14 && x <= 30 && y >= 9 && y <= 14;
                bool palm = x >= 8 && x <= 20 && y >= 10 && y <= 23;
                bool curledFingerA = x >= 4 && x <= 16 && y >= 18 && y <= 22;
                bool curledFingerB = x >= 6 && x <= 16 && y >= 22 && y <= 26;
                bool wrist = x >= 10 && x <= 18 && y >= 24 && y <= 31;
                bool thumb = x >= 3 && x <= 11 && y >= 14 && y <= 19;
                if (pointingFinger || palm || curledFingerA || curledFingerB || wrist || thumb)
                {
                    texture.SetPixel(x, y, Color.white);
                }
            }
        }

        texture.Apply();
        uiTextures.Add(texture);
        return texture;
    }

    private void OnDestroy()
    {
        foreach (Texture2D texture in uiTextures)
        {
            if (texture != null)
            {
                Destroy(texture);
            }
        }
    }
}
