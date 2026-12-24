using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Fills the room with smoke (animated fog) while any fire is burning, and
// clears it once the fires are out. Purely event-driven, no other scripts touched.
public class RoomSmoke : MonoBehaviour
{
    [Tooltip("How thick the smoke gets at its worst. 0.04-0.10 is a good range; higher hurts visibility.")]
    [SerializeField] float maxDensity = 0.06f;

    [Tooltip("Seconds to go from clear to max density while a fire burns.")]
    [SerializeField] float buildUpTime = 25f;

    [Tooltip("Seconds to clear from max density back to nothing once fires are out.")]
    [SerializeField] float clearTime = 8f;

    [SerializeField] Color smokeColor = new Color(0.35f, 0.35f, 0.35f, 1f);

    [SerializeField] FogMode fogMode = FogMode.ExponentialSquared;

    [Header("Duck-to-see (height based)")]
    [Tooltip("The player's head/VR camera. Leave empty to auto-find the main camera at runtime.")]
    [SerializeField] Transform playerHead;

    [Tooltip("Head Y (world height) at or below which the smoke fully clears — i.e. fully ducked.")]
    [SerializeField] float clearBelowY = 0.6f;

    [Tooltip("Head Y (world height) at or above which the smoke is at full density — i.e. standing.")]
    [SerializeField] float fullAboveY = 1.3f;

    [Header("Smoke exposure outcome")]
    [Tooltip("Visible fog density at which prolonged exposure becomes dangerous.")]
    [SerializeField, Min(0.01f)] float failureSmokeDensity = 0.18f;
    [Tooltip("Continuous seconds in dangerous smoke before the scenario fails.")]
    [SerializeField, Min(1f)] float maxSmokeExposureSeconds = 12f;
    [Tooltip("How quickly the wrist health meter recovers after leaving dangerous smoke.")]
    [SerializeField, Min(0f)] float smokeHealthRecoveryPerSecond = 0.12f;

    [Header("Flame exposure")]
    [Tooltip("The player's health loss per second while their body is inside an active flame.")]
    [SerializeField, Min(0f)] float fireHealthLossPerSecond = 0.35f;
    [Tooltip("Approximate distance from the camera down to the player's torso for flame contact checks.")]
    [SerializeField, Min(0f)] float fireBodyOffsetBelowHead = 0.9f;

    [Header("Two-zone smoke layer")]
    [Tooltip("Approximate ceiling height where the smoke layer begins before it descends.")]
    [SerializeField] float smokeLayerCeilingY = 2.6f;

    // Fired once when the smoke first builds up enough to hurt visibility, so the
    // wrist menu can tell the player to duck.
    public static event Action smokeThick;

    private int activeFires = 0;
    private float currentDensity = 0f;
    private float smokeInterfaceY;
    private bool announcedThick = false;
    private float smokeExposureTime;
    private float health = 1f;
    private Fire[] sceneFires = Array.Empty<Fire>();
    private float nextFireSearchTime;

    public float Health => health;

    // Original scene fog settings, restored on destroy so we never leave the
    // project's lighting in a changed state.
    private bool savedFogEnabled;
    private Color savedFogColor;
    private FogMode savedFogMode;
    private float savedFogDensity;

    private void Awake()
    {
        savedFogEnabled = RenderSettings.fog;
        savedFogColor = RenderSettings.fogColor;
        savedFogMode = RenderSettings.fogMode;
        savedFogDensity = RenderSettings.fogDensity;

        SmokeHealthWristDisplay display = GetComponent<SmokeHealthWristDisplay>();
        if (!display) display = gameObject.AddComponent<SmokeHealthWristDisplay>();
        display.Initialize(this);
    }

    private void Start()
    {
        Fire.fireStarted += FireStarted;
        Fire.fireOff += FireOff;
        SimulationStatus.GameWon += WonGame;

        // Fall back to the main (VR) camera if no head was assigned.
        if (!playerHead && Camera.main) playerHead = Camera.main.transform;

        // Start with no smoke; we turn fog on the moment a fire ignites.
        smokeInterfaceY = smokeLayerCeilingY;
        RenderSettings.fog = false;
        RenderSettings.fogMode = fogMode;
        RenderSettings.fogColor = smokeColor;
        RenderSettings.fogDensity = 0f;
    }

    private void Update()
    {
        // 1. Fire-driven build-up: how much smoke exists in the room right now.
        float target = activeFires > 0 ? maxDensity : 0f;
        if (!Mathf.Approximately(currentDensity, target))
        {
            // Build up slowly, clear a bit faster — feels right and keeps the room
            // playable once the player starts winning.
            float rate = target > currentDensity
                ? maxDensity / Mathf.Max(buildUpTime, 0.01f)
                : maxDensity / Mathf.Max(clearTime, 0.01f);

            currentDensity = Mathf.MoveTowards(currentDensity, target, rate * Time.deltaTime);
        }

        // Two-zone approximation: smoke occupies the upper zone and its lower
        // interface descends while fires burn, then rises as the room clears.
        float targetInterface = activeFires > 0 ? clearBelowY : smokeLayerCeilingY;
        float interfaceDuration = activeFires > 0 ? buildUpTime : clearTime;
        float interfaceRate = Mathf.Abs(smokeLayerCeilingY - clearBelowY) /
                              Mathf.Max(interfaceDuration, 0.01f);
        smokeInterfaceY = Mathf.MoveTowards(smokeInterfaceY, targetInterface,
                                            interfaceRate * Time.deltaTime);

        // Notify the wrist menu once, when the smoke is halfway to full.
        if (!announcedThick && currentDensity >= maxDensity * 0.5f)
        {
            announcedThick = true;
            smokeThick?.Invoke();
        }
        else if (announcedThick && activeFires == 0 && currentDensity <= 0.001f)
        {
            // Reset so a fresh fire can warn the player again.
            announcedThick = false;
        }

        // 2. Duck-to-see: thin the smoke out as the player's head drops below it.
        float visibleDensity = currentDensity * HeightFactor();
        RenderSettings.fogDensity = visibleDensity;
        RenderSettings.fog = visibleDensity > 0f;

        bool inDangerousSmoke = activeFires > 0 && visibleDensity >= failureSmokeDensity &&
                                (SimulationStatus.Instance == null || !SimulationStatus.Instance.IsFinished);
        bool inFlame = playerHead && IsPlayerInFlame();
        if (inDangerousSmoke || inFlame)
        {
            if (inDangerousSmoke)
            {
                smokeExposureTime += Time.deltaTime;
                health = Mathf.Max(0f, health - Time.deltaTime / maxSmokeExposureSeconds);
            }

            if (inFlame)
                health = Mathf.Max(0f, health - fireHealthLossPerSecond * Time.deltaTime);

            bool smokeExposureExpired = inDangerousSmoke && smokeExposureTime >= maxSmokeExposureSeconds;
            if (smokeExposureExpired || health <= 0f)
                SimulationStatus.FailCurrentGame(inFlame
                    ? SimulationStatus.FireFailureMessage
                    : SimulationStatus.SmokeFailureMessage);
        }
        else
        {
            // Leaving the smoke or ducking below the smoke layer resets the
            // continuous exposure interval.
            smokeExposureTime = 0f;
            health = Mathf.MoveTowards(health, 1f,
                smokeHealthRecoveryPerSecond * Time.deltaTime);
        }
    }

    private bool IsPlayerInFlame()
    {
        if (Time.time >= nextFireSearchTime)
        {
            sceneFires = FindObjectsByType<Fire>(FindObjectsSortMode.None);
            nextFireSearchTime = Time.time + 0.2f;
        }

        Vector3 bodyPoint = playerHead.position - Vector3.up * fireBodyOffsetBelowHead;
        foreach (Fire fire in sceneFires)
            if (fire && fire.IsPointInsideFlame(bodyPoint)) return true;

        return false;
    }

    // 1 when the head is above the descending smoke interface, 0 below it.
    private float HeightFactor()
    {
        if (!playerHead) return 1f;

        float transitionHeight = Mathf.Max(fullAboveY - clearBelowY, 0.1f);
        float t = Mathf.InverseLerp(smokeInterfaceY - transitionHeight,
                                    smokeInterfaceY, playerHead.position.y);
        return Mathf.SmoothStep(0f, 1f, t);
    }

    private void FireStarted() => activeFires++;

    private void FireOff()
    {
        activeFires--;
        if (activeFires < 0) activeFires = 0;
    }

    private void WonGame(object sender, float timer) => activeFires = 0;

    private void OnDestroy()
    {
        Fire.fireStarted -= FireStarted;
        Fire.fireOff -= FireOff;
        SimulationStatus.GameWon -= WonGame;

        // Restore the scene's original fog settings.
        RenderSettings.fog = savedFogEnabled;
        RenderSettings.fogColor = savedFogColor;
        RenderSettings.fogMode = savedFogMode;
        RenderSettings.fogDensity = savedFogDensity;
    }
}
