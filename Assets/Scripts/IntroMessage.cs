using System.Collections;
using UnityEngine;

// Attach to the intro message Canvas GameObject.
// Shows only in Guided mode and auto-hides after displayDuration seconds.
public class IntroMessage : MonoBehaviour
{
    [SerializeField] float displayDuration = 5f;

    void Start()
    {
        if (!GameSettings.ShowHints)
        {
            gameObject.SetActive(false);
            return;
        }

        StartCoroutine(HideAfterDelay());
    }

    IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        gameObject.SetActive(false);
    }
}
