using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectHint : MonoBehaviour
{
    [SerializeField] GameObject hintPrefab;

    private void Awake() => HideHint();
    private void OnEnable() => HideHint();

    public void ActivateHint(bool activate)
    {
        HideHint();
    }

    private void HideHint()
    {
        if (hintPrefab) hintPrefab.SetActive(false);
    }
}
