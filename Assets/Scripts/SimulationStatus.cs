using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimulationStatus : MonoBehaviour
{
    [SerializeField] int amountFiresInSim;

    private int firesTurnedOff = 0;
    public static event EventHandler<float> GameWon;

    private bool won = false;
    float timer = 0;

    void Start()
    {
        // Count whichever fires are active in the scene (works for both pre-placed
        // and randomly spawned fires, since FireSpawner.Awake disables pre-placed
        // ones before this Start runs).
        amountFiresInSim = FindObjectsByType<Fire>(FindObjectsSortMode.None).Length;
        Fire.fireOff += TurnFireOff;
    }

    // Update is called once per frame
    void Update()
    {
        if(!won && WonGame())
        {
            GameWon?.Invoke(this, timer);
            //turn off fire alarm
            //turn off npc screaming
            //disable npc
            won = true;
        }
        else if(!won)
        {
            timer += Time.deltaTime;
        }
    }

    void TurnFireOff() => firesTurnedOff++;

    bool WonGame() => firesTurnedOff == amountFiresInSim;

    private void OnDestroy()
    {
        Fire.fireOff -= TurnFireOff;
    }

}
