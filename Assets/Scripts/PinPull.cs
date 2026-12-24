using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PinPull : MonoBehaviour
{
    [SerializeField] FireExtinguish extinguisherScript;
    [SerializeField] AudioSource audioSource;
    [SerializeField] GameObject particles;
    [SerializeField] Animator handlesAnim;
    Animator anim;
    ParticleSystem sprayParticleSystem;
    bool pinPulled;
    bool spraying;

    public FireExtinguish Extinguisher => extinguisherScript;

    public void Configure(FireExtinguish extinguisher, AudioSource sprayAudio, ParticleSystem sprayParticles)
    {
        if (!extinguisherScript) extinguisherScript = extinguisher;
        if (!audioSource) audioSource = sprayAudio;
        if (!particles && sprayParticles) particles = sprayParticles.gameObject;
        if (!sprayParticleSystem && sprayParticles) sprayParticleSystem = sprayParticles;
        ResolveReferences();
    }

    void Awake()
    {
        ResolveReferences();
    }

    void Start()
    {
        ResolveReferences();
        if (extinguisherScript && particles) extinguisherScript.SetSprayOrigin(particles.transform);
    }

    void ResolveReferences()
    {
        if (!anim) anim = GetComponent<Animator>();
        if (!extinguisherScript) extinguisherScript = GetComponentInParent<FireExtinguish>();
        if (!extinguisherScript) extinguisherScript = GetComponentInChildren<FireExtinguish>(true);

        if (!particles && extinguisherScript)
            particles = extinguisherScript.GetComponentInChildren<ParticleSystem>(true)?.gameObject;
        if (!particles)
            particles = GetComponentInChildren<ParticleSystem>(true)?.gameObject;

        if (particles)
        {
            sprayParticleSystem = particles.GetComponent<ParticleSystem>();
            if (!sprayParticleSystem)
                sprayParticleSystem = particles.GetComponentInChildren<ParticleSystem>(true);
        }

        if (!audioSource && extinguisherScript)
            audioSource = extinguisherScript.GetComponent<AudioSource>();
        if (!handlesAnim && extinguisherScript)
            handlesAnim = extinguisherScript.GetComponentInChildren<Animator>(true);
    }

    public void PullPin()
    {
        if (pinPulled) return;

        ResolveReferences();
        if (anim) anim.SetBool("pulledPin", true);
        if (extinguisherScript) extinguisherScript.isEnabled = true;
        if (audioSource) audioSource.enabled = true;
        if (handlesAnim) handlesAnim.enabled = true;
        if (particles) particles.SetActive(true);
        pinPulled = true;
    }

    public void SetSpraying(bool shouldSpray)
    {
        if (shouldSpray)
        {
            if (spraying || !extinguisherScript || !extinguisherScript.isEnabled) return;

            spraying = true;
            if (particles) extinguisherScript.SetSprayOrigin(particles.transform);
            extinguisherScript.ActivateRaycast();

            if (particles)
            {
                particles.SetActive(true);
                if (sprayParticleSystem) sprayParticleSystem.Play();
            }

            if (audioSource)
            {
                audioSource.enabled = true;
                if (!audioSource.isPlaying) audioSource.Play();
            }
        }
        else
        {
            spraying = false;
            if (extinguisherScript) extinguisherScript.DeactivateRaycast();
            if (particles)
            {
                if (sprayParticleSystem) sprayParticleSystem.Stop();
            }
            if (audioSource) audioSource.Stop();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Hand"))
            PullPin();
    }
}
