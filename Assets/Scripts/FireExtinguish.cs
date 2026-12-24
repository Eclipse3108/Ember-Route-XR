using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(Animator))]
public class FireExtinguish : MonoBehaviour
{
    [SerializeField, Min(0f)] float raycastLength = 75f;
    [SerializeField, Min(0f)] float minimumXrTapSeconds = 0.1f;
    [SerializeField] Type type;
    [SerializeField] Animator animator;
    [SerializeField] AudioSource colAudio;

    Transform sprayOrigin;
    Transform desktopAimOrigin;
    ParticleSystem sprayParticles;
    XRGrabInteractable grabInteractable;
    bool xrInputOwned;
    bool xrWasSpraying;
    const float forgivingAimAngle = 65f;
    const float visualRangeMultiplier = 1.5f;

    public static event Action MissedFire;
    public static event Action HitFire;

    public bool isEnabled = false;
    public Type ExtinguisherType => type;

    public enum Type
    {
        CO2,
        POWDER,
        WATER,
        FOAM
    };

    bool canRaycast = false;

    private void Awake()
    {
        if (!animator) animator = GetComponent<Animator>();
        grabInteractable = GetComponent<XRGrabInteractable>();
        sprayParticles = GetComponentInChildren<ParticleSystem>(true);
        if (sprayParticles)
        {
            sprayOrigin = sprayParticles.transform;
            var main = sprayParticles.main;
            main.startSpeedMultiplier *= visualRangeMultiplier;
        }
    }

    public void SetSprayOrigin(Transform origin)
    {
        if (!origin) return;
        sprayOrigin = origin;
        ParticleSystem particles = origin.GetComponent<ParticleSystem>();
        if (particles) sprayParticles = particles;
    }

    public void SetDesktopAimOrigin(Transform origin)
    {
        desktopAimOrigin = origin;
    }

    void Update()
    {
        // Keep the physical XR input and UI available after an outcome, but do
        // not let unscaled controller input continue changing the paused fire
        // simulation. The desktop fallback stops spraying at the same point.
        if (SimulationStatus.Instance && SimulationStatus.Instance.IsFinished)
        {
            if (canRaycast) DeactivateRaycast();
            return;
        }

        bool xrSprayStarted = UpdateXrSpray();
        if (canRaycast && isEnabled)
        {
            float doseTime = Time.unscaledDeltaTime;
            if (xrSprayStarted) doseTime = Mathf.Max(doseTime, minimumXrTapSeconds);
            ShootRaycast(doseTime);
        }
    }

    bool UpdateXrSpray()
    {
        // Desktop and serial input keep their existing control paths. On XR,
        // read the selected interactor's current trigger state every frame.
        if (desktopAimOrigin || !grabInteractable) return false;

        bool hasXrInteractor = false;
        bool pressed = false;
        foreach (var selecting in grabInteractable.interactorsSelecting)
        {
            if (selecting is XRBaseInputInteractor input)
            {
                hasXrInteractor = true;
                pressed |= input.logicalActivateState.isPerformed;
            }
        }

        if (!hasXrInteractor)
        {
            if (xrInputOwned) SetXrSpraying(false);
            xrInputOwned = false;
            xrWasSpraying = false;
            return false;
        }

        xrInputOwned = true;
        pressed &= isEnabled;
        bool started = pressed && !xrWasSpraying;
        xrWasSpraying = pressed;
        SetXrSpraying(pressed);
        return started;
    }

    void SetXrSpraying(bool spraying)
    {
        if (spraying)
        {
            if (!canRaycast) ActivateRaycast();
            if (sprayParticles && !sprayParticles.isPlaying) sprayParticles.Play(true);
        }
        else
        {
            if (canRaycast) DeactivateRaycast();
            if (sprayParticles && sprayParticles.isPlaying) sprayParticles.Stop(true);
        }
    }

    void ShootRaycast(float doseTime)
    {
        Transform source = desktopAimOrigin ? desktopAimOrigin : sprayOrigin ? sprayOrigin : transform;
        Vector3 direction = source.forward;
        if (!desktopAimOrigin && sprayParticles && source == sprayParticles.transform)
        {
            var shape = sprayParticles.shape;
            // The particle cone can be rotated relative to its Transform.
            if (shape.enabled)
                direction = source.TransformDirection(Quaternion.Euler(shape.rotation) * Vector3.forward).normalized;
        }
        float minAimDot = Mathf.Cos(forgivingAimAngle * Mathf.Deg2Rad);
        Fire[] activeFires = FindObjectsByType<Fire>(FindObjectsSortMode.None);
        Fire targetFire = null;
        float bestAimDot = minAimDot;
        float nearestDistance = float.PositiveInfinity;

        // Target the nearest burning fire in a broad cone in front of the
        // nozzle/camera. This avoids fragile dependence on trigger tags,
        // particle colliders, the held extinguisher and nearby room colliders.
        foreach (Fire candidate in activeFires)
        {
            if (!candidate || !candidate.IsBurning) continue;

            Vector3 toFire = candidate.transform.position - source.position;
            float distance = toFire.magnitude;
            if (distance <= 0.001f || distance > raycastLength)
                continue;

            float aimDot = Vector3.Dot(direction, toFire / distance);
            if (aimDot < minAimDot || aimDot < bestAimDot ||
                (Mathf.Approximately(aimDot, bestAimDot) && distance >= nearestDistance))
                continue;

            targetFire = candidate;
            bestAimDot = aimDot;
            nearestDistance = distance;
        }

        if (!targetFire)
        {
            MissedFire?.Invoke();
            return;
        }

        targetFire.ApplyExtinguishingAgent(type, targetFire.transform.position, doseTime);
        HitFire?.Invoke();
    }

    public void ActivateRaycast() // Called by trigger
    {
        canRaycast = true;
        if (!animator) return;
        animator.SetBool("isFiring", true);
    }

    public void DeactivateRaycast() // Called by trigger
    {
        canRaycast = false;
        if (!animator) return;
        animator.SetBool("isFiring", false);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Hand") && !collision.gameObject.CompareTag("ExtinguisherContainer"))
        {
            colAudio.Play();
        }
    }
}
