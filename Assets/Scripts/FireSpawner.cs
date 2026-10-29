using UnityEngine;

// Randomizes fire positions for Self-Guided mode.
// Assign the fire prefab (the parent container that holds the Fire component),
// drop empty GameObjects around the office as spawn points, and set numberOfFires.
// In Guided / Extinguisher-Practice mode this script does nothing — the
// pre-placed scene fires run as normal.
public class FireSpawner : MonoBehaviour
{
    [SerializeField] GameObject firePrefab;
    [SerializeField] Transform[] spawnPoints;
    [SerializeField] int numberOfFires = 3;

    void Awake()
    {
        // Only randomize in Self-Guided mode (hints off, not practice mode)
        if (GameSettings.ShowHints || GameSettings.ExtinguisherPractice) return;

        DisablePreplacedFires();
        SpawnRandomFires();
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
        if (firePrefab == null || spawnPoints == null || spawnPoints.Length == 0)
        {
            Debug.LogWarning("FireSpawner: firePrefab or spawnPoints not assigned.");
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
