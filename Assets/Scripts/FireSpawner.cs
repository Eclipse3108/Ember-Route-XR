using UnityEngine;
using System.Collections.Generic;

// Starts fire at a random discovered combustible prop for evacuation scenarios.
// Assign the fire prefab (the parent container that holds the Fire component),
// drop empty GameObjects around the office as spawn points, and set numberOfFires.
// In Guided / Extinguisher-Practice mode this script does nothing — the
// pre-placed scene fires run as normal.
public class FireSpawner : MonoBehaviour
{
    [SerializeField] GameObject firePrefab;
    [SerializeField] Transform[] spawnPoints;
    [SerializeField] int numberOfFires = 3;
    [SerializeField] bool autoDiscoverFuel = true;

    private readonly Dictionary<FireFuel, Fire> fuelFires = new Dictionary<FireFuel, Fire>();

    void Awake()
    {
        FireFuel.Ignited += SpawnFuelFire;
        FireFuel.BurnEnded += EndFuelFire;
        if (autoDiscoverFuel) FireFuel.AutoDiscoverInScene();

        if (!FindFirstObjectByType<SimulationStatus>())
            gameObject.AddComponent<SimulationStatus>();

        // Guided and extinguisher-practice modes keep their authored targets.
        // Only self-guided mode replaces them with random fuel fires.
        if (GameSettings.ExtinguisherPractice || GameSettings.ShowHints) return;

        DisablePreplacedFires();
        SpawnRandomFires();
    }

    void OnDestroy()
    {
        FireFuel.Ignited -= SpawnFuelFire;
        FireFuel.BurnEnded -= EndFuelFire;
    }

    void SpawnFuelFire(FireFuel fuel)
    {
        if (!fuel || firePrefab == null || fuelFires.ContainsKey(fuel)) return;

        GameObject instance = Instantiate(firePrefab, fuel.WorldIgnitionPoint, Quaternion.identity);
        Fire fire = instance.GetComponentInChildren<Fire>();
        if (!fire)
        {
            Destroy(instance);
            Debug.LogWarning("FireSpawner: the fire prefab has no Fire component.");
            return;
        }

        fire.SetExtinguishType(fuel.PreferredExtinguisher);
        fire.BindFuelTarget(fuel);

        bool denseCluster = FireFuel.CountNearbyIgnitable(fuel.WorldCenter, 4.25f, fuel) >= 3;
        fire.ConfigureDenseFuelCluster(denseCluster);
        if (denseCluster)
        {
            SimulationStatus status = FindFirstObjectByType<SimulationStatus>();
            if (status)
            {
                status.ConfigureEvacuationScenario(true);
                Transform exit = status.GetNearestExit(fuel.WorldCenter);
                if (exit) fire.SetEvacuationTarget(exit);
            }
        }

        fuelFires[fuel] = fire;
    }

    void EndFuelFire(FireFuel fuel)
    {
        if (!fuel || !fuelFires.TryGetValue(fuel, out Fire fire)) return;
        fuelFires.Remove(fuel);
        if (fire) fire.EndFuelFire();
    }

    void DisablePreplacedFires()
    {
        foreach (Fire fire in FindObjectsByType<Fire>(FindObjectsSortMode.None))
        {
            GameObject root = fire.transform.parent != null
                ? fire.transform.parent.gameObject
                : fire.gameObject;
            root.SetActive(false);
        }
    }

    void SpawnRandomFires()
    {
        if (firePrefab == null)
        {
            Debug.LogWarning("FireSpawner: firePrefab not assigned.");
            return;
        }

        List<FireFuel> fuelCandidates = new List<FireFuel>();
        IReadOnlyList<FireFuel> discoveredFuels = FireFuel.ActiveFuels;
        for (int i = 0; i < discoveredFuels.Count; i++)
        {
            FireFuel fuel = discoveredFuels[i];
            if (fuel && fuel.CanIgnite) fuelCandidates.Add(fuel);
        }

        if (fuelCandidates.Count > 0)
        {
            int fireCount = Mathf.Min(numberOfFires, fuelCandidates.Count);
            int[] chosenFuels = PickRandom(fuelCandidates.Count, fireCount);
            for (int i = 0; i < chosenFuels.Length; i++)
                fuelCandidates[chosenFuels[i]].TryIgnite();
            return;
        }

        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("FireSpawner: no combustible props or spawn points found.");
            return;
        }

        int count = Mathf.Min(numberOfFires, spawnPoints.Length);
        int[] chosen = PickRandom(spawnPoints.Length, count);

        foreach (int i in chosen)
        {
            GameObject instance = Instantiate(firePrefab, spawnPoints[i].position, spawnPoints[i].rotation);
            Fire fire = instance.GetComponentInChildren<Fire>();
            if (fire != null) fire.SetExtinguishType(FireExtinguish.Type.POWDER);
        }
    }

    // Fisher-Yates shuffle — picks 'count' unique indices from [0, total)
    int[] PickRandom(int total, int count)
    {
        int[] pool = new int[total];
        for (int i = 0; i < total; i++) pool[i] = i;

        for (int i = total - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        int[] result = new int[count];
        System.Array.Copy(pool, result, count);
        return result;
    }
}
