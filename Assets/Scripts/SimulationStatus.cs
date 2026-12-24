using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

public class SimulationStatus : MonoBehaviour
{
    public const string SmokeFailureMessage = "You stayed in heavy smoke too long.";
    public const string FireFailureMessage = "You stayed in the fire too long.";
    [SerializeField, Min(0.05f)] private float exitReachRadius = 0.2f;

    private readonly List<Transform> exitPoints = new List<Transform>();
    private float timer;
    private bool won;
    private bool failed;
    private bool evacuationScenario;
    private bool hasSeenBurningSource;
    private Transform playerHead;
    private Transform playerRigRoot;
    private Canvas outcomeCanvas;
    private Image outcomePanel;
    private TextMeshProUGUI outcomeText;
    private Canvas taskCanvas;
    private TextMeshProUGUI taskText;
    private string pendingOutcome;
    private Color pendingPanelColor;
    private string failureMessage = SmokeFailureMessage;

    public static event EventHandler<float> GameWon;
    public static event EventHandler<float> GameFailed;
    public static SimulationStatus Instance { get; private set; }
    public bool IsEvacuationScenario => evacuationScenario;
    public bool IsFinished => won || failed;
    public string FailureMessage => failureMessage;

    private void Awake()
    {
        Instance = this;
        // A newly loaded run always starts with an active simulation clock,
        // even if the previous scene ended while Time.timeScale was zero.
        Time.timeScale = 1f;
        CacheExitPoints();
        Fire.fireStarted += OnFireStarted;
        Fire.fireOff += OnFireOff;
    }

    public void ConfigureEvacuationScenario(bool enabled)
    {
        evacuationScenario |= enabled;
        if (enabled && !playerHead) playerHead = FindPlayerHead();
    }

    public Transform GetNearestExit(Vector3 fromPosition)
    {
        if (exitPoints.Count == 0) CacheExitPoints();
        Transform nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (Transform exit in exitPoints)
        {
            if (!exit) continue;
            Vector2 delta = new Vector2(exit.position.x - fromPosition.x, exit.position.z - fromPosition.z);
            float distance = delta.sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            nearest = exit;
        }
        return nearest;
    }

    public static void FailCurrentGame(string message = null)
    {
        if (Instance) Instance.EndFailed(message);
    }

    private void Start()
    {
        playerHead = FindPlayerHead();
        playerRigRoot = FindPlayerRigRoot();
        CreateOutcomeDisplay();
        CreateTaskDisplay();

        if (exitPoints.Count == 0)
            Debug.LogError("Evacuation exit trigger is inactive: no active EvacuationExitTrigger component was found.", this);
        else
            Debug.Log($"Evacuation exit marker ready at {exitPoints[0].position:F2}; radius: {exitReachRadius:0.00} m.", this);

        if (!playerHead && !playerRigRoot)
            Debug.LogError("Evacuation exit trigger cannot read the player position: no active player camera or XR Origin was found.", this);
    }

    private void Update()
    {
        if (IsFinished) return;

        timer += Time.deltaTime;

        bool burningSourceExists = HasBurningSource();
        UpdateTaskGuidance(burningSourceExists);
        if (burningSourceExists)
            hasSeenBurningSource = true;

        if (IsPlayerAtExit())
        {
            EndWon(true);
            return;
        }

        if (hasSeenBurningSource && !burningSourceExists)
        {
            EndWon(false);
        }
    }

    private bool HasBurningSource()
    {
        Fire[] fires = FindObjectsByType<Fire>(FindObjectsSortMode.None);
        foreach (Fire fire in fires)
            if (fire && fire.IsBurning) return true;

        IReadOnlyList<FireFuel> fuels = FireFuel.ActiveFuels;
        for (int i = 0; i < fuels.Count; i++)
            if (fuels[i] && fuels[i].IsBurning) return true;

        return false;
    }

    private void LateUpdate()
    {
        if (pendingOutcome != null && !outcomeText) CreateOutcomeDisplay();
    }

    private bool IsPlayerAtExit()
    {
        if (!playerHead) playerHead = FindPlayerHead();
        if (!playerRigRoot) playerRigRoot = FindPlayerRigRoot();
        if (exitPoints.Count == 0) CacheExitPoints();
        if (!playerHead && !playerRigRoot) return false;

        float radiusSqr = exitReachRadius * exitReachRadius;
        foreach (Transform exit in exitPoints)
        {
            if (!exit) continue;
            if ((playerHead && IsAtExitPosition(playerHead.position, exit.position, radiusSqr)) ||
                (playerRigRoot && IsAtExitPosition(playerRigRoot.position, exit.position, radiusSqr)))
                return true;
        }
        return false;
    }

    public bool TryCompleteEvacuation(Collider other)
    {
        if (!other || IsFinished) return false;

        if (!playerHead) playerHead = FindPlayerHead();
        if (!playerRigRoot) playerRigRoot = FindPlayerRigRoot();

        Transform colliderTransform = other.transform;
        if (!IsPlayerTransform(colliderTransform, playerHead) &&
            !IsPlayerTransform(colliderTransform, playerRigRoot)) return false;

        EndWon(true);
        return true;
    }

    private static bool IsPlayerTransform(Transform candidate, Transform playerRoot)
    {
        return candidate && playerRoot &&
               (candidate == playerRoot || candidate.IsChildOf(playerRoot));
    }

    private Transform FindPlayerHead()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera) return mainCamera.transform;

        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        foreach (Camera candidate in cameras)
            if (candidate && candidate.enabled && candidate.gameObject.activeInHierarchy)
                return candidate.transform;

        return null;
    }

    private bool IsAtExitPosition(Vector3 playerPosition, Vector3 markerPosition, float radiusSqr)
    {
        return IsWithinExitRadius(playerPosition, markerPosition, radiusSqr);
    }

    private Transform FindPlayerRigRoot()
    {
        Transform fallback = playerHead ? playerHead.parent : null;
        for (Transform candidate = playerHead; candidate; candidate = candidate.parent)
        {
            if (candidate.GetComponent("XROrigin") != null ||
                candidate.name.IndexOf("XR Origin", StringComparison.OrdinalIgnoreCase) >= 0 ||
                candidate.name.IndexOf("XROrigin", StringComparison.OrdinalIgnoreCase) >= 0)
                return candidate;
        }

        // Camera.main may be absent in desktop fallback mode. Still track the
        // moving XR Origin root so walking to the exit can complete the run.
        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        foreach (Transform candidate in transforms)
            if (candidate && (candidate.GetComponent("XROrigin") != null ||
                candidate.name.IndexOf("XR Origin", StringComparison.OrdinalIgnoreCase) >= 0 ||
                candidate.name.IndexOf("XROrigin", StringComparison.OrdinalIgnoreCase) >= 0))
                return candidate;

        return fallback;
    }

    private static bool IsWithinExitRadius(Vector3 playerPosition, Vector3 exitPosition, float radiusSqr)
    {
        Vector2 delta = new Vector2(exitPosition.x - playerPosition.x, exitPosition.z - playerPosition.z);
        return delta.sqrMagnitude <= radiusSqr;
    }

    private void CacheExitPoints()
    {
        exitPoints.Clear();
        Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsSortMode.None);

        // Only an explicitly placed evacuation trigger component is a valid exit marker.
        foreach (Transform candidate in allTransforms)
        {
            if (!candidate || !candidate.GetComponent<EvacuationExitTrigger>())
                continue;
            exitPoints.Add(candidate);
            return;
        }
    }

    private void EndWon(bool evacuated)
    {
        if (IsFinished) return;
        won = true;
        if (taskText)
            taskText.text = evacuated
                ? "<b>TASK COMPLETE</b>\nYou evacuated through the FIRE EXIT."
                : "<b>TASK COMPLETE</b>\nAll fires are out.";
        ShowOutcome(evacuated ? "EVACUATED" : "ALL FIRES OUT",
            evacuated ? "You have left the building safely." : "All fires and burning fuel sources are out.",
            new Color(0.05f, 0.36f, 0.2f, 0.9f));
        Debug.Log("Simulation completed and paused.");
        GameWon?.Invoke(this, timer);
        Time.timeScale = 0f;
    }

    private void EndFailed(string message)
    {
        if (IsFinished) return;
        failed = true;
        failureMessage = string.IsNullOrWhiteSpace(message) ? SmokeFailureMessage : message;
        if (taskText) taskText.text = "<b>TASK FAILED</b>\n" + failureMessage;
        ShowOutcome("FAILED", failureMessage, new Color(0.48f, 0.08f, 0.06f, 0.92f));
        Debug.LogWarning($"Simulation failed and paused: {failureMessage}");
        GameFailed?.Invoke(this, timer);
        Time.timeScale = 0f;
    }

    private void ShowOutcome(string title, string message, Color panelColor)
    {
        pendingOutcome = title + "\n" + message;
        pendingPanelColor = panelColor;
        if (!outcomeText) CreateOutcomeDisplay();
        if (!outcomeText) return;

        outcomeText.text = pendingOutcome;
        if (outcomePanel) outcomePanel.color = pendingPanelColor;
        outcomeCanvas.gameObject.SetActive(true);
    }

    private void CreateOutcomeDisplay()
    {
        if (outcomeText) return;
        if (!playerHead) playerHead = FindPlayerHead();
        bool desktopDisplay = !XRSettings.isDeviceActive || !playerHead;

        GameObject canvasObject = new GameObject("Scenario Outcome Display",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        outcomeCanvas = canvasObject.GetComponent<Canvas>();
        outcomeCanvas.renderMode = desktopDisplay ? RenderMode.ScreenSpaceOverlay : RenderMode.WorldSpace;
        outcomeCanvas.sortingOrder = 500;
        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(1000f, 320f);

        if (desktopDisplay)
        {
            canvasRect.localScale = Vector3.one;
        }
        else
        {
            canvasObject.transform.SetParent(playerHead, false);
            canvasObject.transform.localPosition = new Vector3(0f, 0f, 0.85f);
            canvasObject.transform.localRotation = Quaternion.identity;
            canvasObject.transform.localScale = Vector3.one * 0.001f;
        }

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (desktopDisplay)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
        }
        else
        {
            scaler.dynamicPixelsPerUnit = 10f;
        }

        GameObject panelObject = new GameObject("Panel", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        panelObject.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        outcomePanel = panelObject.GetComponent<Image>();
        outcomePanel.color = pendingPanelColor;

        GameObject textObject = new GameObject("Message", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(panelObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(30f, 20f);
        textRect.offsetMax = new Vector2(-30f, -20f);
        outcomeText = textObject.GetComponent<TextMeshProUGUI>();
        outcomeText.alignment = TextAlignmentOptions.Center;
        outcomeText.fontSize = 72f;
        outcomeText.color = Color.white;
        outcomeText.textWrappingMode = TextWrappingModes.Normal;
        if (TMP_Settings.defaultFontAsset) outcomeText.font = TMP_Settings.defaultFontAsset;

        canvasObject.SetActive(false);
        if (pendingOutcome != null)
        {
            outcomeText.text = pendingOutcome;
            outcomePanel.color = pendingPanelColor;
            canvasObject.SetActive(true);
        }
    }

    private void CreateTaskDisplay()
    {
        if (taskText) return;

        bool desktopDisplay = !XRSettings.isDeviceActive || !playerHead;
        GameObject canvasObject = new GameObject("Task Guidance Display",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        taskCanvas = canvasObject.GetComponent<Canvas>();
        taskCanvas.renderMode = desktopDisplay ? RenderMode.ScreenSpaceOverlay : RenderMode.WorldSpace;
        taskCanvas.sortingOrder = 100;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = desktopDisplay ? new Vector2(1280f, 720f) : new Vector2(480f, 140f);

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (desktopDisplay)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
        }
        else
        {
            canvasObject.transform.SetParent(playerHead, false);
            canvasObject.transform.localPosition = new Vector3(0f, 0.27f, 0.85f);
            canvasObject.transform.localRotation = Quaternion.identity;
            canvasObject.transform.localScale = Vector3.one * 0.001f;
            scaler.dynamicPixelsPerUnit = 10f;
        }

        GameObject panelObject = new GameObject("Task Panel", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(Image));
        panelObject.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = desktopDisplay ? new Vector2(0f, 1f) : Vector2.zero;
        panelRect.anchorMax = desktopDisplay ? new Vector2(0f, 1f) : Vector2.one;
        panelRect.pivot = desktopDisplay ? new Vector2(0f, 1f) : new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = desktopDisplay ? new Vector2(390f, 140f) : Vector2.zero;
        panelRect.anchoredPosition = desktopDisplay ? new Vector2(24f, -24f) : Vector2.zero;
        panelObject.GetComponent<Image>().color = new Color(0.025f, 0.035f, 0.05f, 0.84f);

        GameObject textObject = new GameObject("Task Text", typeof(RectTransform),
            typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(panelObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 10f);
        textRect.offsetMax = new Vector2(-14f, -10f);

        taskText = textObject.GetComponent<TextMeshProUGUI>();
        taskText.alignment = TextAlignmentOptions.TopLeft;
        taskText.fontSize = desktopDisplay ? 18f : 20f;
        taskText.color = Color.white;
        taskText.textWrappingMode = TextWrappingModes.Normal;
        if (TMP_Settings.defaultFontAsset) taskText.font = TMP_Settings.defaultFontAsset;
        UpdateTaskGuidance(HasBurningSource());
    }

    private void UpdateTaskGuidance(bool burningSourceExists)
    {
        if (!taskText) return;

        Transform reference = playerHead ? playerHead : playerRigRoot;
        Transform exit = GetNearestExit(reference ? reference.position : transform.position);
        string exitInstruction = "Look for the green FIRE EXIT sign.";

        if (reference && exit)
        {
            Vector3 horizontalToExit = Vector3.ProjectOnPlane(exit.position - reference.position, Vector3.up);
            Vector3 horizontalForward = Vector3.ProjectOnPlane(reference.forward, Vector3.up);
            if (horizontalForward.sqrMagnitude < 0.001f)
                horizontalForward = Vector3.forward;

            float angle = Vector3.SignedAngle(horizontalForward.normalized,
                horizontalToExit.normalized, Vector3.up);
            string direction = Mathf.Abs(angle) <= 25f ? "STRAIGHT ↑"
                : Mathf.Abs(angle) >= 155f ? "TURN AROUND ↓"
                : angle > 0f ? "RIGHT →" : "LEFT ←";
            int distance = Mathf.CeilToInt(horizontalToExit.magnitude);
            exitInstruction = $"{direction}, {distance} m — go to the signed double door.";
        }

        string fireInstruction = burningSourceExists
            ? "FIRE: Use matching extinguisher; pull pin, aim at base, squeeze and sweep."
            : "FIRE: If you find fire, use its matching extinguisher; aim low and sweep.";

        taskText.text = $"<b>TASK / GUIDE</b>\n{fireInstruction}\nEXIT: Follow green FIRE EXIT sign — {exitInstruction}";
    }

    private void OnDestroy()
    {
        Fire.fireStarted -= OnFireStarted;
        Fire.fireOff -= OnFireOff;
        if (Instance == this)
        {
            Instance = null;
            Time.timeScale = 1f;
        }
    }

    private void OnFireStarted() => hasSeenBurningSource = true;

    private void OnFireOff()
    {
        if (hasSeenBurningSource && !HasBurningSource())
            EndWon(false);
    }
}
