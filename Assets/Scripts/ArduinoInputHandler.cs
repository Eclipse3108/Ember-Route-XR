using UnityEngine;
using System.IO.Ports;

public class ArduinoInputHandler : MonoBehaviour
{
    [SerializeField] private FireExtinguish fireExtinguisher; // גרור את המטף
    [SerializeField] private ParticleSystem foamParticles;    // גרור את האובייקט של הקצף
    [SerializeField] private AudioSource extinguisherAudio;   // גרור לכאן את ה-AudioSource
    [SerializeField] private PinPull pinPullScript;

    public string portName = "COM6";
    private SerialPort serialPort;

    // The live extinguisher this handler drives. Practice mode uses this to mount
    // the exact same extinguisher on the controller, so it always sprays correctly.
    public Transform ExtinguisherTransform => fireExtinguisher != null ? fireExtinguisher.transform : null;

    void Start()
    {
        serialPort = new SerialPort(portName, 9600);
        try { serialPort.Open(); serialPort.ReadTimeout = 100; }
        catch { Debug.LogError("Port error"); }
    }

    void Update()
    {
        if (serialPort != null && serialPort.IsOpen && serialPort.BytesToRead > 0)
        {
            string data = serialPort.ReadLine().Trim();
            if (data == "2")
            {
                pinPullScript.PullPin();
            }
            if (data == "1")
            {
                // הפעלה כפולה: גם רייקאסט וגם קצף
                fireExtinguisher.ActivateRaycast();
                if (foamParticles != null) foamParticles.Play();
                // הפעלת סאונד רק אם הוא לא כבר מתנגן
                if (extinguisherAudio != null && !extinguisherAudio.isPlaying)
                {
                    extinguisherAudio.Play();
                }
            }
            else if (data == "0")
            {
                // כיבוי כפול
                fireExtinguisher.DeactivateRaycast();
                if (foamParticles != null) foamParticles.Stop();
                // עצירת הסאונד
                if (extinguisherAudio != null)
                {
                    extinguisherAudio.Stop();
                }
            }
        }
    }

    void OnDestroy() { if (serialPort != null && serialPort.IsOpen) serialPort.Close(); }
}