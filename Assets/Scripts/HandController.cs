using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(ActionBasedController))]
[DefaultExecutionOrder(10000)]
public class HandController : MonoBehaviour
{
    [SerializeField] InputActionReference PrimarySecondaryButtonsTouched;
    [SerializeField] Hand hand;
    [SerializeField] bool leftHand;
    [Header("Tracked hand collision")]
    [SerializeField, Range(0.02f, 0.12f)] float collisionRadius = 0.05f;
    [SerializeField, Range(0f, 0.02f)] float collisionSkin = 0.004f;
    [SerializeField] LayerMask obstacleLayers = ~0;
    [SerializeField, Range(1, 6)] int slideIterations = 3;

    ActionBasedController controller;
    UnityEngine.XR.InputDevice controllerDevice;
    XRDirectInteractor directInteractor;
    XRBaseInteractor[] rigInteractors;
    readonly RaycastHit[] castHits = new RaycastHit[32];
    Vector3 lastResolvedLocalPosition;
    Vector3 lastResolvedWorldPosition;
    Transform lastResolvedParent;
    bool hasResolvedPosition;
    bool desktopAnchored;
    float nextInputDiagnosticTime;
    static ulong lastObstacleBuildSceneHandle = ulong.MaxValue;

    public bool IsLeftHand => leftHand;

    private void Awake()
    {
        controller = GetComponent<ActionBasedController>();
        controllerDevice = InputDevices.GetDeviceAtXRNode(leftHand ? XRNode.LeftHand : XRNode.RightHand);
        directInteractor = GetComponent<XRDirectInteractor>();
        rigInteractors = transform.root.GetComponentsInChildren<XRBaseInteractor>(true);
        EnsureStaticEnvironmentColliders();
    }

    private void OnEnable()
    {
        hasResolvedPosition = false;
        Application.onBeforeRender += ConstrainTrackedPose;
    }

    private void OnDisable()
    {
        Application.onBeforeRender -= ConstrainTrackedPose;
        hasResolvedPosition = false;
    }

    public void SetDesktopViewAnchor(Transform viewAnchor, Vector3 localPosition)
    {
        if (!viewAnchor) return;

        Quaternion worldRotation = transform.rotation;
        bool parentChanged = transform.parent != viewAnchor;
        if (!controller) controller = GetComponent<ActionBasedController>();
        if (controller) controller.enableInputTracking = false;
        desktopAnchored = true;

        if (parentChanged)
        {
            transform.SetParent(viewAnchor, false);
            transform.localRotation = Quaternion.Inverse(viewAnchor.rotation) * worldRotation;
            hasResolvedPosition = false;
        }

        transform.localPosition = localPosition;
    }

    public bool IsHolding(Transform target)
    {
        if (!target) return false;
        if (target == transform || target.IsChildOf(transform)) return true;

        if (!directInteractor) directInteractor = GetComponent<XRDirectInteractor>();
        if (!directInteractor) return false;

        foreach (var selected in directInteractor.interactablesSelected)
        {
            if (selected == null) continue;
            Transform selectedTransform = selected.transform;
            if (target == selectedTransform || target.IsChildOf(selectedTransform) ||
                selectedTransform.IsChildOf(target))
                return true;
        }

        return false;
    }

    // Update is called once per frame
    void Update()
    {
        if (!hand || !controller) return;

        // Use the analog value actions so the hand animation follows the
        // controller's grip/trigger travel instead of only changing at press.
        float grip = ReadAnalogOrButton(controller.selectActionValue.action, controller.selectAction.action);
        float trigger = ReadAnalogOrButton(controller.activateActionValue.action, controller.activateAction.action);
        if (!controllerDevice.isValid)
            controllerDevice = InputDevices.GetDeviceAtXRNode(leftHand ? XRNode.LeftHand : XRNode.RightHand);
        if (controllerDevice.isValid)
        {
            if (controllerDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float deviceGrip))
                grip = Mathf.Max(grip, Mathf.Clamp01(deviceGrip));
            if (controllerDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out float deviceTrigger))
                trigger = Mathf.Max(trigger, Mathf.Clamp01(deviceTrigger));
        }

        if (leftHand) hand.SetLeftGrip(grip);
        else hand.SetGrip(grip);
        hand.SetTrigger(trigger);

        var thumbAction = PrimarySecondaryButtonsTouched != null ? PrimarySecondaryButtonsTouched.action : null;
        bool thumbTouched = thumbAction != null && thumbAction.IsPressed();
        if (controllerDevice.isValid)
        {
            if (controllerDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryTouch, out bool primaryTouch))
                thumbTouched |= primaryTouch;
            if (controllerDevice.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryTouch, out bool secondaryTouch))
                thumbTouched |= secondaryTouch;
        }
        hand.SetThumb(thumbTouched ? 1f : 0f);

        if (Time.unscaledTime >= nextInputDiagnosticTime)
        {
            nextInputDiagnosticTime = Time.unscaledTime + 1f;
            Animator handAnimator = hand.GetComponent<Animator>();
            int gripParameter = Animator.StringToHash("Grip");
            int triggerParameter = Animator.StringToHash("Trigger");
            int thumbParameter = Animator.StringToHash("Thumb");
            string animatorValues = handAnimator
                ? $"animGrip={handAnimator.GetFloat(gripParameter):F2} " +
                  $"animTrigger={handAnimator.GetFloat(triggerParameter):F2} " +
                  $"animThumb={handAnimator.GetFloat(thumbParameter):F2}"
                : "animParams=missing";
            Debug.Log($"[XRInputProbe] {(leftHand ? "left" : "right")} hand " +
                      $"grip={grip:F2} trigger={trigger:F2} thumb={thumbTouched} " +
                      $"deviceValid={controllerDevice.isValid} " +
                      $"animator={handAnimator != null} timeScale={Time.timeScale:F2} " +
                      $"unscaledDt={Time.unscaledDeltaTime:F4} {animatorValues}");
        }
    }

    static float ReadAnalogOrButton(InputAction analogAction, InputAction buttonAction)
    {
        float analog = analogAction != null && analogAction.enabled
            ? Mathf.Clamp01(analogAction.ReadValue<float>())
            : 0f;
        float pressed = buttonAction != null && buttonAction.IsPressed() ? 1f : 0f;
        return Mathf.Max(analog, pressed);
    }

    private void LateUpdate()
    {
        ConstrainTrackedPose();
    }

    private void ConstrainTrackedPose()
    {
        if (!isActiveAndEnabled || !controller ||
            (!controller.enableInputTracking && !desktopAnchored)) return;

        Transform currentParent = transform.parent;
        if (!hasResolvedPosition || currentParent != lastResolvedParent)
        {
            // In desktop mode the hands start at a camera-relative anchor. Sweep
            // from the camera to that anchor once, so starting close to a wall
            // cannot place the hand through it on the first frame.
            if (desktopAnchored && currentParent)
            {
                Vector3 origin = currentParent.position;
                Vector3 target = transform.position;
                Vector3 motion = target - origin;
                float distance = motion.magnitude;
                float initialSweepRadius = Mathf.Max(collisionRadius, 0.001f);
                if (distance > 0.0001f &&
                    TryFindObstacle(origin, motion / distance, distance + collisionSkin, initialSweepRadius, out RaycastHit hit))
                {
                    transform.position = origin + motion / distance * Mathf.Max(0f, hit.distance - collisionSkin);
                }
            }

            lastResolvedLocalPosition = transform.localPosition;
            lastResolvedWorldPosition = transform.position;
            lastResolvedParent = currentParent;
            hasResolvedPosition = true;
            return;
        }

        // Desktop hands are anchored to the camera. Their parent moves every
        // frame, so reconstructing the previous position from the current
        // parent makes the sweep start at the new target and skips collisions.
        // Keep their last resolved world position instead, so walking or
        // turning into room geometry produces a real sweep.
        Vector3 resolvedPosition = desktopAnchored
            ? lastResolvedWorldPosition
            : currentParent
                ? currentParent.TransformPoint(lastResolvedLocalPosition)
                : lastResolvedLocalPosition;
        Vector3 desiredPosition = transform.position;
        Vector3 remainingMotion = desiredPosition - resolvedPosition;
        float radius = Mathf.Max(collisionRadius, 0.001f);
        int iterations = Mathf.Clamp(slideIterations, 1, 6);

        for (int i = 0; i < iterations; i++)
        {
            float distance = remainingMotion.magnitude;
            if (distance <= 0.0001f) break;

            Vector3 direction = remainingMotion / distance;
            if (!TryFindObstacle(resolvedPosition, direction, distance + collisionSkin, radius, out RaycastHit hit))
            {
                resolvedPosition += remainingMotion;
                break;
            }

            float safeDistance = Mathf.Max(0f, hit.distance - collisionSkin);
            resolvedPosition += direction * safeDistance;
            Vector3 untraveledMotion = desiredPosition - resolvedPosition;
            remainingMotion = Vector3.ProjectOnPlane(untraveledMotion, hit.normal);

            if (remainingMotion.sqrMagnitude < 0.000001f) break;
        }

        transform.position = resolvedPosition;
        lastResolvedLocalPosition = transform.localPosition;
        lastResolvedWorldPosition = resolvedPosition;
        lastResolvedParent = currentParent;
    }

    private bool TryFindObstacle(Vector3 origin, Vector3 direction, float distance, float radius, out RaycastHit nearestHit)
    {
        int hitCount = Physics.SphereCastNonAlloc(origin, radius, direction, castHits, distance,
            obstacleLayers, QueryTriggerInteraction.Ignore);

        float nearestDistance = float.PositiveInfinity;
        nearestHit = default;
        Transform rigRoot = transform.root;

        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = castHits[i].collider;
            if (!hitCollider || hitCollider.transform == rigRoot || hitCollider.transform.IsChildOf(rigRoot))
                continue;

            // Let the tracked hand reach grabbable/interactable objects. The
            // direct interactor needs its collider to overlap the target;
            // treating the target as an environment wall stops the hand just
            // short of the grab volume.
            if (hitCollider.GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>())
                continue;

            if (IsHeldObjectCollider(hitCollider)) continue;

            if (castHits[i].distance < nearestDistance)
            {
                nearestDistance = castHits[i].distance;
                nearestHit = castHits[i];
            }
        }

        return nearestDistance < float.PositiveInfinity;
    }

    private bool IsHeldObjectCollider(Collider candidate)
    {
        if (rigInteractors == null || rigInteractors.Length == 0) return false;

        foreach (XRBaseInteractor interactor in rigInteractors)
        {
            if (!interactor || interactor.interactablesSelected.Count == 0) continue;

            foreach (var selected in interactor.interactablesSelected)
            {
                if (selected == null) continue;
                Transform selectedTransform = selected.transform;
                if (candidate.transform == selectedTransform ||
                    candidate.transform.IsChildOf(selectedTransform) ||
                    selectedTransform.IsChildOf(candidate.transform))
                    return true;
            }
        }

        return false;
    }

    private void EnsureStaticEnvironmentColliders()
    {
        ulong sceneHandle = gameObject.scene.handle.GetRawData();
        if (lastObstacleBuildSceneHandle == sceneHandle) return;

        MeshRenderer[] renderers = FindObjectsByType<MeshRenderer>();
        foreach (MeshRenderer meshRenderer in renderers)
        {
            if (!meshRenderer || !meshRenderer.gameObject.activeInHierarchy || !meshRenderer.gameObject.isStatic)
                continue;

            string objectName = meshRenderer.gameObject.name.ToLowerInvariant();
            if (objectName.Contains("fire") || objectName.Contains("flame") ||
                objectName.Contains("smoke") || objectName.Contains("particle") ||
                objectName.Contains("hand") || objectName.Contains("player") ||
                objectName.Contains("npc"))
                continue;

            if (meshRenderer.GetComponentInParent<Collider>()) continue;
            MeshFilter meshFilter = meshRenderer.GetComponent<MeshFilter>();
            if (!meshFilter || !meshFilter.sharedMesh) continue;

            Bounds meshBounds = meshFilter.sharedMesh.bounds;
            if (meshBounds.size.sqrMagnitude < 0.0001f) continue;

            BoxCollider obstacle = meshRenderer.gameObject.AddComponent<BoxCollider>();
            obstacle.center = meshBounds.center;
            obstacle.size = meshBounds.size;
        }

        lastObstacleBuildSceneHandle = sceneHandle;
    }
}
