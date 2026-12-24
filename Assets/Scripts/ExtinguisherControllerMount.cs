using UnityEngine;

// Optionally locks the virtual fire extinguisher onto the right controller for
// practice mode when the player is holding a physical extinguisher.
//
// In the real setup the player holds an actual extinguisher with the Arduino
// sensors (and the right controller) mounted on it. Parenting the virtual model
// to the controller makes the in-VR extinguisher line up with the real one, so
// the player sees it exactly where they feel it.
//
// This only does anything when GameSettings.ExtinguisherPractice is true, so
// Realistic and Guided modes are completely unaffected.
public class ExtinguisherControllerMount : MonoBehaviour
{
    [Tooltip("The extinguisher object to lock onto the controller.")]
    [SerializeField] Transform extinguisher;

    [Tooltip("The right-hand controller transform to mount the extinguisher on.")]
    [SerializeField] Transform rightController;

    [Tooltip("Local position offset from the controller. Tune in Play mode so the " +
             "virtual extinguisher lines up with the real one.")]
    [SerializeField] Vector3 positionOffset = Vector3.zero;

    [Tooltip("Local rotation offset (euler angles) from the controller.")]
    //[SerializeField] Vector3 rotationOffset = Vector3.zero;
    [SerializeField] Vector3 rotationOffset = new Vector3(30f, 0f, 0f);

    [Tooltip("Optional: the XR grab interactable on the extinguisher. Disabled in " +
             "controller-lock mode so the extinguisher can't be dropped.")]
    [SerializeField] Behaviour grabInteractable;
    [Tooltip("Enable only when using a physical extinguisher that must stay aligned " +
             "with the right controller. Leave off to pick up and drop the virtual extinguisher.")]
    [SerializeField] bool lockToControllerForPractice;
    bool mounted;

    void Start()
    {
        // Do nothing unless controller locking is explicitly requested.
        // With the default setting, the extinguisher remains grabbable and its
        // dynamic Rigidbody can simulate normally after it is released.
        if (!GameSettings.ExtinguisherPractice || !lockToControllerForPractice)
        {
            Debug.Log("ExtinguisherControllerMount: controller lock is off — extinguisher remains grabbable.");
            return;
        }

        // If the extinguisher is missing — or was accidentally assigned the prefab
        // ASSET instead of the scene object — resolve the real one from the Arduino
        // handler, which always holds a valid scene reference to the live extinguisher.
        if (extinguisher == null || !extinguisher.gameObject.scene.IsValid())
        {
            ArduinoInputHandler arduino = FindFirstObjectByType<ArduinoInputHandler>();
            if (arduino != null && arduino.ExtinguisherTransform != null)
            {
                extinguisher = arduino.ExtinguisherTransform;
                Debug.Log("ExtinguisherControllerMount: auto-resolved extinguisher from ArduinoInputHandler.");
            }
        }

        if (extinguisher == null || rightController == null)
        {
            Debug.LogWarning("ExtinguisherControllerMount: assign the right controller (extinguisher could not be found).");
            return;
        }

        Debug.Log("ExtinguisherControllerMount: practice mode ON — mounting '" + extinguisher.name + "' on right controller.");

        // Stop normal grab so neither the hand nor the socket can pull the
        // extinguisher off the controller. Use the assigned component if given,
        // otherwise find the XR Grab Interactable on the extinguisher and disable it.
        
        if (grabInteractable != null)
        {
            grabInteractable.enabled = false;
        }
        else
        {
            foreach (MonoBehaviour mb in extinguisher.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.GetType().Name == "XRGrabInteractable")
                    mb.enabled = false;
            }
        }

        // Kinematic so physics doesn't fight the parenting.
        if (extinguisher.TryGetComponent(out Rigidbody body)) body.isKinematic = true;

        // Mount the extinguisher on the controller with the tuned offset.
        extinguisher.SetParent(rightController, worldPositionStays: false);
        extinguisher.localPosition = positionOffset;
        extinguisher.localEulerAngles = rotationOffset;
        mounted = true;
        
    }
    void Update()
    {
        if (mounted && GameSettings.ExtinguisherPractice && extinguisher != null)
        {
            extinguisher.localEulerAngles = new Vector3(30f, 0f, 0f);
        }
    }
}
