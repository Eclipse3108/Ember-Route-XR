using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectHint : MonoBehaviour
{
    [SerializeField] GameObject hintPrefab;
    
    public void ActivateHint(bool activate)
    {
        // Never show object highlights in self-guided mode.
        hintPrefab.SetActive(activate && GameSettings.ShowHints);
    }
}
