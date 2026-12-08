using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class ParkingJam : MonoBehaviour
{
    private enum ScreenMode
    {
        LevelSelect,
        Gameplay,
        Shop
    }

    private readonly List<VehicleState> vehicles =
        new List<VehicleState>();
    private readonly List<Texture2D> uiTextures =
        new List<Texture2D>();
    private readonly Dictionary<int, int> bestStarsByLevel =
        new Dictionary<int, int>();
    private readonly HashSet<int> claimedLevelRewards =
        new HashSet<int>();
    private const int LevelCount = 10;
    private const string UiBackground = "ui-background";

    private LevelData level;
    private ScreenMode screenMode = ScreenMode.LevelSelect;
    private ScreenMode shopReturnScreen = ScreenMode.LevelSelect;
    private BoardView boardView;
    private Camera gameCamera;
    private Rect cameraSafeArea;
    private Texture2D guidanceHandTexture;
    private Texture2D guidanceHaloTexture;
    private int moveCount;
    private int draggingIndex = -1;
    private bool pointerWasPressed;
    private string pressedUiAction;
    private Vector2 dragStartWorld;
    [SerializeField] private AudioSource vehicleEngine;
    [SerializeField] private AudioSource levelCompleteSound;
    private AudioSource uiClickSound;
    private AudioSource purchaseSound;
    private float engineVolume;
    private double lastEngineMotion;
    private float lastEngineDragPosition;
    private bool dragHasMoved;
    private int minDragDelta;
    private int maxDragDelta;
    private bool isSolved;
    private bool showWinPopup;
    private bool tutorialDismissed;
    private float idleSeconds;
    private bool reverseHintFinished;
    private bool levelThreeGiftClaimed;
    private bool hintIntroPending;
    private bool showingFirstHintMove;
    private double hintGestureStart;
    private Texture2D hintGestureHand;

    private bool ShopUnlocked => highestUnlockedLevel >= LevelData.ShopAndHintUnlockLevel;
    private bool TeachingHint => hintIntroPending && level != null && level.levelId == LevelData.ShopAndHintUnlockLevel;
    private int highestUnlockedLevel = 1;
    private int selectedLevelId = 1;
    private int totalCoins;
    private int hintUses;
    private float hintDisplayTime;
    private SolverMove displayedHint;
    private string statusMessage = string.Empty;

    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle smallStyle;
    private GUIStyle buttonStyle;
    private GUIStyle selectedButtonStyle;
    private GUIStyle lockedButtonStyle;

    private GUIStyle metricValueStyle;
    private GUIStyle menuCardTitleStyle;

    private GUIStyle menuInstructionStyle;

    private void Start()
    {
        uiClickSound = CreateSoundEffect("Tiếng bấm nút", "ParkingJam/Audio/UiClick");
        purchaseSound = CreateSoundEffect("Âm thanh mua hàng", "ParkingJam/Audio/PurchaseSuccess");
        ApplyAudioVolumes();
        boardView = GetComponent<BoardView>();
        if (boardView == null)
        {
            boardView = GetComponentInChildren<BoardView>();
        }
        if (boardView == null)
        {
            boardView = gameObject.AddComponent<BoardView>();
        }

        gameCamera = Camera.main;
        if (gameCamera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            gameCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        LoadProgress();
        screenMode = ScreenMode.LevelSelect;
    }

#if UNITY_EDITOR
    public void RebuildScenePreview(int levelNumber = 1)
    {
        if (Application.isPlaying)
        {
            return;
        }

        Transform boardTransform = transform.Find("Gameplay Board");
        if (boardTransform == null)
        {
            boardTransform = transform.Find("Board Preview");
        }

        if (boardTransform == null)
        {
            GameObject boardObject = new GameObject("Gameplay Board");
            boardTransform = boardObject.transform;
            boardTransform.SetParent(transform, false);
        }

        boardTransform.name = "Gameplay Board";
        boardView = boardTransform.GetComponent<BoardView>();
        if (boardView == null)
        {
            boardView = boardTransform.gameObject.AddComponent<BoardView>();
        }

        gameObject.name = "Clear The Lot";
        gameCamera = Camera.main;
        if (gameCamera == null)
        {
            gameCamera = FindAnyObjectByType<Camera>();
        }

        highestUnlockedLevel = Mathf.Max(highestUnlockedLevel, levelNumber);
        LoadLevel(levelNumber);
    }
#endif

    private void Update()
    {
        if (showLevelTutorial || showAudioSettings || screenMode != ScreenMode.Gameplay || showWinPopup)
        {
            UpdateUiOnlyInput();
            return;
        }

        if (level == null)
        {
            return;
        }

        if (hintDisplayTime > 0f && !showingFirstHintMove)
        {
            hintDisplayTime = Mathf.Max(0f, hintDisplayTime - Time.deltaTime);
            if (hintDisplayTime == 0f)
            {
                displayedHint = null;
            }
        }

        if (draggingIndex < 0)
        {
            idleSeconds += Time.deltaTime;
            if (level.levelId == 7 && idleSeconds >= 30f && !reverseHintFinished)
            {
                reverseHintFinished = true;
                if (TryGetHint(out SolverMove move, out _))
                {
                    displayedHint = move;
                    hintDisplayTime = 4f;
                }
            }
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.rKey.wasPressedThisFrame)
            {
                ExecuteUiAction("restart");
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
            else
            {
                ActivatePressedButton(screenPoint);
            }

            pressedUiAction = null;
        }

        pointerWasPressed = pointerIsPressed;
    }

    private void UpdateUiOnlyInput()
    {
        if ((showLevelTutorial || showAudioSettings || screenMode == ScreenMode.Shop) &&
            Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            pressedUiAction = null;
            pointerWasPressed = Pointer.current?.press.isPressed ?? false;
            ExecuteUiAction(showLevelTutorial ? "tutorial:close" : showAudioSettings ? "settings:close" : "shop:back");
            return;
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
        if (pointerIsPressed && !pointerWasPressed)
        {
            pressedUiAction = GetUiAction(screenPoint);
        }

        if (showAudioSettings && (pressedUiAction == "settings:music" || pressedUiAction == "settings:effects"))
        {
            AdjustAudioSlider(pressedUiAction, ScreenToUiPoint(screenPoint));
            if (!pointerIsPressed)
            {
                SaveAudioSettings();
                if (pressedUiAction == "settings:effects" && effectsVolume > 0f && uiClickSound != null)
                    uiClickSound.Play();
                pressedUiAction = null;
            }
        }
        else if (!pointerIsPressed && pointerWasPressed)
        {
            ActivatePressedButton(screenPoint);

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
        Rect safeFrame = SafeUiFrame();
        float contentWidth = Mathf.Min(900f, safeFrame.width - 36f);
        float left = safeFrame.center.x - contentWidth * 0.5f;
        Vector2 guiPoint = ScreenToUiPoint(screenPoint);
        if (showLevelTutorial)
            return GetLevelTutorialAction(guiPoint);
        if (showAudioSettings)
            return GetAudioSettingsAction(guiPoint);

        if (screenMode == ScreenMode.Shop)
        {
            if (purchaseDialog != PurchaseDialog.None)
                return GetPurchaseDialogAction(guiPoint);
            return GetShopUiAction(guiPoint, left, contentWidth, landscape);
        }

        if (screenMode == ScreenMode.LevelSelect)
        {
            LevelMenuLayout menu = GetLevelMenuLayout(safeFrame, landscape);
            if (ShopUnlocked && menu.coins.Contains(guiPoint)) return OpenCoinShop;
            if (ShopUnlocked && menu.hints.Contains(guiPoint)) return OpenHintShop;
            if (menu.settings.Contains(guiPoint))
                return "settings:open";
            if (ShopUnlocked && menu.shop.Contains(guiPoint))
            {
                return "shop:open";
            }

            for (int levelNumber = 1; levelNumber <= LevelCount; levelNumber++)
            {
                if (HitMapStop(menu, levelNumber, guiPoint))
                {
                    return ButtonActions.Levels[levelNumber - 1];
                }
            }

            return UiBackground;
        }

        if (showWinPopup)
        {
            foreach (string action in ButtonActions.Win)
            {
                if (IsWinActionVisible(action) &&
                    GetWinPopupButtonRect(
                        action, viewWidth, viewHeight, landscape).Contains(guiPoint))
                {
                    return action;
                }
            }

            return UiBackground;
        }

        GameplayLayout layout = GetGameplayLayout(viewWidth, viewHeight);
        if (ShopUnlocked && layout.coins.Contains(guiPoint)) return OpenCoinShop;
        if (ShopUnlocked && layout.hints.Contains(guiPoint)) return OpenHintShop;
        if (layout.settings.Contains(guiPoint))
            return "settings:open";
        if (layout.back.Contains(guiPoint))
        {
            return "show-level-select";
        }
        if (layout.restart.Contains(guiPoint))
            return "restart";
        if (layout.hintAction.Contains(guiPoint))
            return "hint";
        return layout.board.Contains(guiPoint) ? null : UiBackground;
    }

    private void ExecuteUiAction(string action)
    {
        if (string.IsNullOrEmpty(action) || action == UiBackground)
            return;

        if (uiClickSound != null)
            uiClickSound.Play();

        if (showLevelTutorial)
        {
            if (action == "tutorial:close") CloseLevelTutorial();
            else if (action == "tutorial:replay") ReplayLevelTutorial();
            return;
        }

        if (screenMode == ScreenMode.Shop)
        {
            if (purchaseDialog != PurchaseDialog.None)
            {
                HandlePurchaseDialogAction(action);
                return;
            }
            if (action == "shop:tab:items" || action == "shop:tab:coins")
            {
                coinShopTab = action == "shop:tab:coins";
                shopMessage = string.Empty;
                return;
            }
            const string offerAction = "shop:offer:";
            if (action.StartsWith(offerAction, System.StringComparison.Ordinal))
            {
                if (int.TryParse(action.Substring(offerAction.Length), out int index) &&
                    index >= 0 && index < CurrentShopOffers.Length)
                {
                    SelectShopOffer(CurrentShopOffers[index]);
                }
                return;
            }
        }

        if (action.StartsWith("select-level:"))
        {
            if (int.TryParse(
                    action.Substring("select-level:".Length),
                    out int levelNumber))
            {
                if (levelNumber > highestUnlockedLevel)
                {
                    statusMessage = "Hoàn thành màn trước để mở màn này.";
                    return;
                }
                selectedLevelId = levelNumber;
                screenMode = ScreenMode.Gameplay;
                showWinPopup = false;
                LoadLevel(levelNumber);
                if (level != null && level.levelId == 1)
                    OpenLevelTutorial();
            }

            return;
        }

        switch (action)
        {
            case "settings:open":
                showAudioSettings = true;
                break;
            case "settings:close":
                showAudioSettings = false;
                SaveAudioSettings();
                break;
            case "shop:open":
            case OpenHintShop:
            case OpenCoinShop:
                if (!ShopUnlocked) return;
                if (screenMode != ScreenMode.Shop)
                    shopReturnScreen = screenMode;
                coinShopTab = action == OpenCoinShop;
                shopMessage = string.Empty;
                screenMode = ScreenMode.Shop;
                break;
            case "shop:back":
                screenMode = shopReturnScreen;
                if (screenMode == ScreenMode.Gameplay)
                    ConfigureCamera();
                else
                    statusMessage = string.Empty;
                break;
            case "show-level-select":
                StopEngine();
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
                statusMessage = string.Empty;
                screenMode = ScreenMode.LevelSelect;
                break;
            case "win:next":
                if (isSolved && level != null && level.levelId < LevelCount)
                {
                    showWinPopup = false;
                    selectedLevelId = level.levelId + 1;
                    LoadLevel(selectedLevelId);
                }
                break;
            case "restart":
                RestartLevel();
                break;
            case "hint":
                UseHint();
                break;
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
            idleSeconds = 0f;
            dragStartWorld = worldPoint;
            int boardSize = Mathf.Max(level.width, level.height);
            minDragDelta = Rules.ClampMoveDelta(level, vehicles, draggingIndex, -boardSize);
            maxDragDelta = Rules.ClampMoveDelta(level, vehicles, draggingIndex, boardSize);
            dragHasMoved = false;
            lastEngineDragPosition = 0f;
        }
    }

    private void UpdateDragPreview(Vector2 worldPoint)
    {
        VehicleState vehicle = vehicles[draggingIndex];
        int delta = TrackDrag(vehicle, worldPoint, out _);

        VehicleState preview = vehicle.Copy();
        ApplyDelta(preview, delta);
        boardView.RenderVehicle(preview);
    }

    private void FinishDrag(Vector2 worldPoint)
    {
        VehicleState vehicle = vehicles[draggingIndex];
        int delta = TrackDrag(vehicle, worldPoint, out int requestedDelta);

        if (delta != requestedDelta)
        {
            boardView.ShowBlockedObstacle(vehicle, delta, requestedDelta, level);
        }
        if (delta != 0)
        {
            if (level.levelId == 7 && vehicle.isTarget && delta < 0)
            {
                reverseHintFinished = true;
            }
            ApplyDelta(vehicle, delta);
            showingFirstHintMove = false;
            moveCount++;
            tutorialDismissed = true;
            displayedHint = null;
            hintDisplayTime = 0f;
            isSolved = Rules.IsSolved(level, vehicles);

            if (isSolved)
            {
                CompleteLevel();
            }
            else
            {
                statusMessage = "Đã dời " + boardView.GetVehicleDisplayName(vehicle) + ".";
            }
        }

        boardView.RenderVehicle(vehicle);
        draggingIndex = -1;
    }

    private int TrackDrag(VehicleState vehicle, Vector2 worldPoint, out int requestedDelta)
    {
        float distance = vehicle.horizontal
            ? worldPoint.x - dragStartWorld.x
            : dragStartWorld.y - worldPoint.y;
        float cells = distance / BoardView.CellSize;
        requestedDelta = Mathf.RoundToInt(cells);
        float position = Mathf.Clamp(cells, minDragDelta, maxDragDelta);
        int delta = Mathf.RoundToInt(position);

        // A legal step starts the motor. Motion between cell centres keeps it running.
        if (delta != 0)
            dragHasMoved = true;
        if (dragHasMoved && vehicleEngine != null &&
            Mathf.Abs(position - lastEngineDragPosition) >= 0.03f)
        {
            lastEngineDragPosition = position;
            lastEngineMotion = AudioSettings.dspTime;
            vehicleEngine.pitch = vehicle.length >= 3 ? 0.86f : 1f;
            if (!vehicleEngine.isPlaying)
            {
                engineGain = 0f;
                vehicleEngine.volume = 0f;
                vehicleEngine.Play();
            }
        }
        return delta;
    }

    private void UpdateEngineVolume()
    {
        if (vehicleEngine == null || !vehicleEngine.isPlaying)
            return;

        float elapsed = (float)(AudioSettings.dspTime - lastEngineMotion);
        if (elapsed >= 0.55f)
        {
            StopEngine();
            return;
        }

        float target = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 0.55f, elapsed));
        engineGain = Mathf.MoveTowards(engineGain, target, Time.unscaledDeltaTime / 0.05f);
        vehicleEngine.volume = engineVolume * effectsVolume * engineGain;
    }

    private void StopEngine()
    {
        if (vehicleEngine != null && vehicleEngine.isPlaying)
            vehicleEngine.Stop();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            StopEngine();
            SaveAudioSettings();
            pressedUiAction = null;
            ClearButtonFeedback();
        }
    }

    private static void ApplyDelta(VehicleState vehicle, int delta)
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
        if (levelNumber < 1 || levelNumber > LevelCount ||
            levelNumber > highestUnlockedLevel)
        {
            return;
        }

        showWinPopup = false;
        StopEngine();
        draggingIndex = -1;
        pointerWasPressed = false;
        pressedUiAction = null;
        vehicles.Clear();
        showingFirstHintMove = false;
        hintGestureStart = Time.unscaledTimeAsDouble;
        moveCount = 0;
        isSolved = false;
        tutorialDismissed = false;
        idleSeconds = 0f;
        reverseHintFinished = false;
        displayedHint = null;
        hintDisplayTime = 0f;

        string resourcePath = string.Format(
            "ParkingJam/Levels/level_{0:00}",
            levelNumber);
        TextAsset json = Resources.Load<TextAsset>(resourcePath);

        if (json == null)
        {
            level = null;
            statusMessage = "Không tìm thấy dữ liệu " + resourcePath + ".";
            Debug.LogError(statusMessage);
            return;
        }

        level = JsonUtility.FromJson<LevelData>(json.text);
        if (!Rules.ValidateLevel(level, out string reason))
        {
            statusMessage = "Level không hợp lệ: " + reason;
            Debug.LogError(statusMessage);
            level = null;
            return;
        }

        foreach (VehicleData vehicle in level.vehicles)
        {
            vehicles.Add(new VehicleState(vehicle));
        }

        ConfigureCamera();
        boardView.Build(level, vehicles);

        if (Application.isPlaying && level.levelId == LevelData.ShopAndHintUnlockLevel && !levelThreeGiftClaimed)
        {
            hintUses += Mathf.Max(0, level.hintUsesOnUnlock);
            levelThreeGiftClaimed = true;
            hintIntroPending = true;
            SaveProgress();
        }

        statusMessage = string.Empty;
    }

    private void ConfigureCamera()
    {
        if (gameCamera == null)
        {
            return;
        }

        gameCamera.orthographic = true;
        gameCamera.allowMSAA = true;
        gameCamera.clearFlags = CameraClearFlags.SolidColor;
        gameCamera.backgroundColor = new Color(0.73f, 0.88f, 0.95f);

        float scale = GetUiScale();
        float viewWidth = Mathf.Max(1f, Screen.width / scale);
        float viewHeight = Mathf.Max(1f, Screen.height / scale);
        Rect area = GetGameplayLayout(viewWidth, viewHeight).board;
        // The illustrated border extends 160 px beyond the grid at 128 px per cell.
        const float sceneryMargin = 1.30f;
        float unitsPerPoint = Mathf.Max(
            (level.width + 2f * sceneryMargin) / Mathf.Max(1f, area.width),
            (level.height + 2f * sceneryMargin) / Mathf.Max(1f, area.height));
        gameCamera.orthographicSize = viewHeight * unitsPerPoint * 0.5f;
        gameCamera.transform.position = new Vector3(
            (viewWidth * 0.5f - area.center.x) * unitsPerPoint,
            (area.center.y - viewHeight * 0.5f) * unitsPerPoint, -10f);
        boardView?.FitBackdrop(gameCamera);
    }

    private void RestartLevel()
    {
        if (level != null)
        {
            LoadLevel(level.levelId);
        }
    }

    public bool TryGetHint(
        out SolverMove hint,
        out string reason)
    {
        hint = null;
        if (level == null || level.levelId < LevelData.ShopAndHintUnlockLevel)
        {
            reason = "Gợi ý mở từ màn 3.";
            return false;
        }

        if (isSolved)
        {
            reason = "Level đã hoàn thành.";
            return false;
        }

        return Solver.TryGetNextHint(
            level,
            vehicles,
            out hint,
            out reason);
    }

    private void UseHint()
    {
        idleSeconds = 0f;
        statusMessage = string.Empty;
        if (hintUses <= 0 || showingFirstHintMove)
        {
            return;
        }

        if (!TryGetHint(out SolverMove hint, out _))
        {
            return;
        }

        showingFirstHintMove = TeachingHint;
        hintGestureStart = Time.unscaledTimeAsDouble;
        hintIntroPending = false;
        hintUses--;
        SaveProgress();
        displayedHint = hint;
        hintDisplayTime = 4f;
    }

    private void CompleteLevel()
    {
        int stars = Rules.CalculateStars(level, moveCount);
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
            Mathf.Min(LevelCount, level.levelId + 1));
        SaveProgress();

        if (level.levelId == LevelCount)
        {
            int chapterStars = GetTotalStars();
            string milestone = chapterStars >= 20
                ? "Đạt mốc " + chapterStars + "/30 sao của chương."
                : "Còn " + (20 - chapterStars) + " sao để đạt mốc 20 sao.";
            statusMessage = firstCompletion
                ? "+" + coinsEarned + " xu và +" + hintsEarned + " gợi ý. " + milestone
                : milestone;
        }
        else if (firstCompletion)
        {
            statusMessage = "Nhận " + stars + " sao, +" + coinsEarned + " xu";
            if (hintsEarned > 0)
            {
                statusMessage += ", +" + hintsEarned + " gợi ý";
            }
            statusMessage += ". Màn tiếp theo đã mở.";
        }
        else if (stars > previousBest)
        {
            statusMessage = "Kỷ lục mới: " + stars + " sao!";
        }
        else
        {
            statusMessage = "Bạn đã nhận phần thưởng của màn này.";
        }

        showWinPopup = true;
        if (levelCompleteSound != null)
            levelCompleteSound.Play();
        boardView.CelebrateLevel(level.levelId, vehicles);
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

    private void LateUpdate()
    {
        UpdateEngineVolume();
        UpdateButtonFeedback();
        EnsureStyles();
        if (uiLayer == null)
        {
            uiLayer = new ParkingJamUiLayer(transform, uiFont);
        }

        uiScale = GetUiScale();
        Vector2 mouse = Mouse.current?.position.ReadValue() ?? new Vector2(-1f, -1f);
        uiPointer = new Vector2(mouse.x, Screen.height - mouse.y);
        Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
        Rect safeArea = Screen.safeArea;
        if (screenSize != uiScreenSize || cameraSafeArea != safeArea)
        {
            uiScreenSize = screenSize;
            cameraSafeArea = safeArea;
            if (screenMode == ScreenMode.Gameplay && level != null)
            {
                ConfigureCamera();
            }
        }

        uiLayer.Begin(screenSize.x, screenSize.y);
        try
        {
            RenderUi();
            if (showAudioSettings)
                DrawAudioSettings(screenSize.x / uiScale, screenSize.y / uiScale);
        }
        finally
        {
            uiLayer.End();
        }
    }

    private void OnGUI()
    {
        if (Event.current.type == EventType.Repaint)
        {
            uiLayer?.Composite();
        }
    }

    private void RenderUi()
    {
        bool landscape = IsLandscapeLayout();
        float viewWidth = Screen.width / uiScale;
        float viewHeight = Screen.height / uiScale;
        Rect safeFrame = SafeUiFrame();
        float contentWidth = Mathf.Min(900f, safeFrame.width - 36f);
        float left = safeFrame.center.x - contentWidth * 0.5f;

        if (screenMode == ScreenMode.Shop)
        {
            DrawShopScreen(left, contentWidth, viewWidth, viewHeight, landscape);
            if (purchaseDialog != PurchaseDialog.None)
                DrawPurchaseDialog(viewWidth, viewHeight);
            return;
        }

        if (screenMode == ScreenMode.LevelSelect)
        {
            DrawLevelSelectionScreen(viewWidth, viewHeight, GetLevelMenuLayout(safeFrame, landscape));
            return;
        }

        if (level == null)
        {
            return;
        }

        DrawGameplayHud(GetGameplayLayout(viewWidth, viewHeight));
        if (showLevelTutorial)
        {
            DrawLevelTutorial();
        }
        else if (showWinPopup)
        {
            DrawWinPopup(viewWidth, viewHeight, landscape);
        }
        else
        {
            DrawGuidanceOverlay();
        }
    }

    private void DrawWinPopup(float viewWidth, float viewHeight, bool landscape)
    {
        DrawUiPanel(new Rect(0f, 0f, viewWidth, viewHeight),
            new Color32(26, 54, 56, 159), radius: 0f);

        Rect popup = GetWinPopupRect(viewWidth, viewHeight, landscape);
        DrawToyPlate(popup, new Color32(255, 217, 131, 255),
            new Color32(187, 124, 62, 255), radius: 33f, depth: 7f);
        Rect inset = new Rect(popup.x + 7f, popup.y + 6f, popup.width - 14f, popup.height - 14f);
        DrawUiPanel(inset, UiSurface, radius: 27f);
        DrawUiLabel(
            new Rect(inset.x + 12f, inset.y + 9f, inset.width - 24f, 46f),
            level.levelId == LevelCount ? "Hoàn thành chương!" : "Qua màn rồi!",
            winTitleStyle);

        Rect ribbon = new Rect(inset.x + 18f, popup.y + 70f, inset.width - 36f, landscape ? 77f : 88f);
        DrawToyPlate(ribbon, new Color32(166, 224, 208, 255),
            new Color32(87, 158, 147, 255), radius: 20f, depth: 3f);
        DrawFinishChecks(ribbon.x + 20f, ribbon.center.y);
        DrawFinishChecks(ribbon.xMax - 52f, ribbon.center.y);
        int stars = Rules.CalculateStars(level, moveCount);
        for (int i = 0; i < 3; i++)
        {
            float size = i == 1 ? 62f : 51f;
            float centerX = ribbon.center.x + (i - 1) * 76f;
            float centerY = ribbon.center.y + (i == 1 ? -3f : 4f);
            Rect socket = new Rect(centerX - size * 0.5f, centerY - size * 0.5f, size, size);
            DrawToyPlate(socket, i < stars ? UiGold : new Color32(143, 195, 180, 255),
                i < stars ? new Color32(213, 162, 67, 255) : new Color32(122, 173, 161, 255),
                radius: size * 0.5f, depth: 3f);
            if (i < stars)
            {
                DrawToyIcon(new Rect(socket.x + 4f, socket.y + 4f, size - 8f, size - 8f), ToyIcon.Star);
            }
        }
        DrawUiLabel(
            new Rect(inset.x + 14f, ribbon.yMax + 9f, inset.width - 28f, 34f),
            "Hoàn thành sau " + moveCount + " nước đi.",
            winBodyStyle);
        float feedbackY = ribbon.yMax + 44f;
        string primaryAction = level.levelId < LevelCount ? "win:next" : "win:levels";
        float primaryY = GetWinPopupButtonRect(primaryAction, viewWidth, viewHeight, landscape).y;
        DrawUiLabel(
            new Rect(inset.x + 16f, feedbackY, inset.width - 32f, primaryY - feedbackY - 8f),
            statusMessage,
            winStatusStyle);

        DrawWinPopupButton(
            "win:retry",
            "Chơi lại",
            buttonStyle,
            viewWidth,
            viewHeight,
            landscape);
        DrawBackButton(
            ButtonFeedbackRect(GetWinPopupButtonRect("win:levels", viewWidth, viewHeight, landscape), "win:levels"),
            level.levelId < LevelCount ? buttonStyle : selectedButtonStyle,
            interactive: true);
        if (level.levelId < LevelCount)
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

    private void DrawFinishChecks(float x, float centerY)
    {
        const float tile = 8f;
        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                Color color = (row + col) % 2 == 0 ? UiSurface : new Color32(88, 149, 142, 255);
                DrawUiPanel(new Rect(x + col * tile, centerY + (row - 1.5f) * tile, tile, tile),
                    color, radius: 1f);
            }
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
        DrawUiBox(
            ButtonFeedbackRect(GetWinPopupButtonRect(action, viewWidth, viewHeight, landscape), action),
            label,
            style,
            interactive: true);
    }

    private void DrawMetricCard(Rect rect, string label, string value, string shopAction = null)
    {
        DrawToyPlate(rect, UiSurface, new Color32(194, 171, 123, 255), 16f, 3f);
        ToyIcon icon = label switch
        {
            "Xu" => ToyIcon.Coin,
            "Gợi ý" => ToyIcon.Hint,
            "Nước đi" => ToyIcon.Steps,
            "Màn đã mở" => ToyIcon.Flag,
            "Sao tốt nhất" => ToyIcon.Trophy,
            _ => ToyIcon.Star
        };
        float size = Mathf.Min(44f, rect.height - 12f);
        DrawToyIcon(new Rect(rect.x + 8f, rect.center.y - size * 0.5f, size, size), icon);
        float x = rect.x + 13f + size;
        float width = DrawBalancePlus(rect, shopAction) - x - 5f;
        DrawUiLabel(new Rect(x, rect.y - 1f, width, rect.height), value, metricValueStyle);
    }

    private static Rect GetWinPopupRect(
        float viewWidth,
        float viewHeight,
        bool landscape)
    {
        Rect frame = SafeUiFrame();
        float width = Mathf.Min(568f, frame.width - 40f);
        float height = landscape ? 432f : 462f;
        return new Rect(
            frame.center.x - width * 0.5f,
            frame.center.y - height * 0.5f,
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
        bool hasNext = level != null && level.levelId < LevelCount;
        float left = popup.x + 28f;
        float width = popup.width - 56f;
        bool primary = action == (hasNext ? "win:next" : "win:levels");
        if (primary)
        {
            if (!hasNext)
                return new Rect(popup.center.x - 44f, popup.yMax - 184f, 88f, 78f);
            return new Rect(left, popup.yMax - 184f, width, 78f);
        }
        const float gap = 12f;
        const float backWidth = 84f;
        float retryWidth = (width - gap) * 0.5f;
        float start = popup.center.x - (retryWidth + (hasNext ? gap + backWidth : 0f)) * 0.5f;
        return action == "win:levels"
            ? new Rect(start + retryWidth + gap, popup.yMax - 92f, backWidth, 72f)
            : new Rect(start, popup.yMax - 92f, retryWidth, 72f);
    }

    private bool IsWinActionVisible(string action)
    {
        if (!showWinPopup || level == null)
        {
            return false;
        }

        return action == "win:retry" || action == "win:levels" ||
            (action == "win:next" && level.levelId < LevelCount);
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
                return true;
            case "hint":
                return level.levelId >= LevelData.ShopAndHintUnlockLevel && !isSolved;
            default:
                return false;
        }
    }

    private void DrawBackButton(Rect rect, GUIStyle style, bool interactive)
    {
        DrawUiBox(rect, null, style, interactive);
        float size = Mathf.Min(rect.width, rect.height) * 0.65f;
        DrawToyIcon(new Rect(rect.center.x - size * 0.5f, rect.center.y - size * 0.5f, size, size), ToyIcon.Back);
    }

    private void DrawGuidanceOverlay()
    {
        if (level.levelId == 2 && !tutorialDismissed && !bestStarsByLevel.ContainsKey(2))
        {
            if (guidanceHaloTexture == null)
            {
                guidanceHaloTexture = CreateGuidanceHaloTexture();
            }
            Vector3 gate = boardView.ExitCenter(level) + (Vector3)BoardView.ExitDirection(level.ExitEdge) * 0.42f;
            Vector3 screenGate = gameCamera.WorldToScreenPoint(gate);
            float cellPixels = gameCamera.pixelHeight * BoardView.CellSize / (2f * gameCamera.orthographicSize);
            float radius = cellPixels * Mathf.Lerp(0.36f, 0.66f, Mathf.PingPong(Time.unscaledTime, 1f));
            uiLayer.Image(new Rect(screenGate.x - radius, Screen.height - screenGate.y - radius,
                radius * 2f, radius * 2f), guidanceHaloTexture, new Color(1f, 0.98f, 0.68f, 0.85f));
        }

        string vehicleId = null;
        int delta = 0;
        bool isHint = displayedHint != null && hintDisplayTime > 0f;

        if (isHint)
        {
            vehicleId = displayedHint.vehicleId;
            delta = displayedHint.delta;
        }
        else if (!TeachingHint && !tutorialDismissed &&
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

        if (isHint && level.levelId == LevelData.ShopAndHintUnlockLevel)
        {
            if (draggingIndex < 0 && !showAudioSettings)
                DrawHintSwipeGesture(vehicles[vehicleIndex], delta);
            return;
        }

        if (guidanceHandTexture == null)
        {
            guidanceHandTexture = CreateGuidanceHandTexture();
        }
        if (guidanceHaloTexture == null)
        {
            guidanceHaloTexture = CreateGuidanceHaloTexture();
        }

        Vector3 screen = gameCamera.WorldToScreenPoint(
            boardView.VehicleCenter(vehicles[vehicleIndex]));
        Vector2 guiCenter = new Vector2(
            screen.x,
            Screen.height - screen.y);
        Vector2 direction = GetGuidanceDirection(vehicles[vehicleIndex], delta);
        float pulse = Mathf.PingPong(Time.unscaledTime * 0.75f, 1f);
        Vector2 handCenter = guiCenter + direction * ((34f + pulse * 30f) * uiScale);

        float haloRadius = 42f * uiScale;
        uiLayer.Image(
            new Rect(guiCenter.x - haloRadius, guiCenter.y - haloRadius,
                haloRadius * 2f, haloRadius * 2f),
            guidanceHaloTexture, new Color(0.24f, 0.74f, 0.85f, 0.25f));

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float handRadius = 19f * uiScale;
        Rect handRect = new Rect(handCenter.x - handRadius, handCenter.y - handRadius,
            handRadius * 2f, handRadius * 2f);
        uiLayer.Image(new Rect(
            handRect.x + 2f * uiScale, handRect.y + 3f * uiScale, handRect.width, handRect.height),
            guidanceHandTexture, new Color(0.12f, 0.20f, 0.22f, 0.42f), angle);
        uiLayer.Image(handRect, guidanceHandTexture, new Color(0.91f, 0.98f, 1f, 0.96f), angle);
    }

    private static Vector2 GetGuidanceDirection(
        VehicleState vehicle,
        int delta)
    {
        if (vehicle.horizontal)
        {
            return delta >= 0 ? Vector2.right : Vector2.left;
        }

        return new Vector2(0f, delta >= 0 ? 1f : -1f);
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

    private static Rect SafePixels()
    {
        Rect safe = Screen.safeArea;
        return safe.width > 0f && safe.height > 0f ? safe : new Rect(0f, 0f, Screen.width, Screen.height);
    }

    private static float GetUiScale()
    {
        Rect safe = SafePixels();
        float scale = Mathf.Min(safe.width / 720f, safe.height / (IsLandscapeLayout() ? 600f : 1080f));
        return scale > 0f ? scale : 1f;
    }

    private static Rect SafeUiFrame()
    {
        Rect safe = SafePixels();
        float scale = GetUiScale();
        return new Rect(safe.x / scale, (Screen.height - safe.yMax) / scale, safe.width / scale, safe.height / scale);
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
        const int size = 96;
        const float designSize = 32f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.name = "Tutorial ghost hand";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Trilinear;

        Vector2[] starts =
        {
            new Vector2(12f, 12f), new Vector2(10f, 16f),
            new Vector2(8f, 20f), new Vector2(10f, 24f),
            new Vector2(9f, 17f), new Vector2(5f, 14f)
        };
        Vector2[] ends =
        {
            new Vector2(27f, 12f), new Vector2(17f, 16f),
            new Vector2(17f, 20f), new Vector2(16f, 24f),
            new Vector2(14f, 26f), new Vector2(9f, 22f)
        };
        float[] radii = { 2.6f, 3.4f, 3.2f, 2.9f, 3f, 2.4f };
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 point = new Vector2(x + 0.5f, y + 0.5f) * (designSize / size);
                float distance = float.PositiveInfinity;
                for (int part = 0; part < starts.Length; part++)
                {
                    Vector2 axis = ends[part] - starts[part];
                    Vector2 offset = point - starts[part];
                    float t = Mathf.Clamp01(Vector2.Dot(offset, axis) / axis.sqrMagnitude);
                    distance = Mathf.Min(distance, (offset - axis * t).magnitude - radii[part]);
                }

                float alpha = Mathf.Clamp01(0.5f - distance * size / designSize);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(true, true);
        uiTextures.Add(texture);
        return texture;
    }

    private void OnDestroy()
    {
        uiLayer?.Dispose();
        foreach (Texture2D texture in uiTextures)
        {
            if (texture != null)
            {
                Destroy(texture);
            }
        }
    }

    private void OnDisable()
    {
        CloseLevelTutorial();
        pressedUiAction = null;
        ClearButtonFeedback();
        SaveAudioSettings();
        StopEngine();
        uiLayer?.Dispose();
        uiLayer = null;
    }
}
