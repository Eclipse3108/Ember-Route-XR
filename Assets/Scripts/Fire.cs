using System;
using System.Collections.Generic;
using UnityEngine;

// Lightweight 3D cellular fire model. Cells exchange heat at a fixed simulation
// interval; only the aggregate intensity is sent to the existing fire visuals.
public class Fire : MonoBehaviour
{
    [Header("Fire model")]
    [SerializeField, Min(0.01f)] float simulationStep = 0.02f;
    [SerializeField, Min(2)] int cellsPerAxis = 3;
    [SerializeField, Range(0.05f, 1f)] float ignitionTemperature = 0.42f;
    [SerializeField, Min(0f)] float heatTransferRate = 0.65f;
    [SerializeField, Min(0f)] float combustionHeatRate = 0.75f;
    [SerializeField, Min(0f)] float ambientCoolingRate = 0.08f;
    [SerializeField, Min(0.001f)] float fuelBurnRate = 0.012f;
    [SerializeField, Min(0.25f)] float materialSpreadRadius = 1.75f;

    [Header("Extinguishing agent")]
    [SerializeField, Min(0f)] float agentFlowRate = 5f;
    [SerializeField, Min(0f)] float agentCoolingRate = 3f;
    [SerializeField, Min(0f)] float reactionSuppressionRate = 4f;
    [SerializeField, Min(0f)] float suppressionRecoveryRate = 0.12f;
    [SerializeField, Range(0.05f, 1f)] float agentCoverageRadius = 0.75f;
    [SerializeField, Min(0.25f)] float agentSecondsToExtinguish = 1f;
    [SerializeField, Range(1f, 6f)] float extinguishingHitboxMultiplier = 4f;
    [SerializeField, Min(0.1f)] float minimumExtinguishingHitboxRadius = 1.25f;
    [SerializeField, Min(0.1f)] float maximumExtinguishingHitboxRadius = 3f;

    [Header("Scene references")]
    [SerializeField] SphereCollider sphereCollider;
    [SerializeField] GameObject fireTarget;
    [SerializeField] FireExtinguish.Type extinguishNeeded;
    [SerializeField] Canvas wrongExtinguisher;

    [Header("3D fire visuals")]
    [SerializeField] GameObject volumetricFirePrefab;
    [SerializeField, Range(0.1f, 1.5f)] float volumetricVisualScale = 0.72f;

    private float[] cellHeat;
    private float[] nextCellHeat;
    private float[] cellFuel;
    private float[] reactionSuppression;
    private bool[] cellBurning;
    private float accumulatedTime;
    private float spreadTime;
    private bool isFireOn;
    private bool isExtinguished;
    private bool startEventSent;
    private float peakCellHeat;
    private FireFuel linkedFuel;
    private float agentExposure;
    private float currentVisualSize = 0.1f;
    private Vector3 maxSize = Vector3.one;
    private float denseClusterVisualScale = 1f;
    private Transform evacuationTarget;

    public static event Action fireStarted;
    public static event Action fireOff;

    public float AverageTemperature { get; private set; }
    public float BurningFraction { get; private set; }
    public bool IsBurning => isFireOn && !isExtinguished;

    private void Awake()
    {
        if (!sphereCollider) sphereCollider = GetComponentInChildren<SphereCollider>();

        if (volumetricFirePrefab)
        {
            GameObject visual = Instantiate(volumetricFirePrefab, transform, false);
            visual.name = "Volumetric Fire Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * volumetricVisualScale;

            // The Enflame volume needs its collider bounds for rendering, but it
            // should not block the player's hands or evacuation movement.
            Collider visualBounds = visual.GetComponent<Collider>();
            if (visualBounds) visualBounds.isTrigger = true;
        }

        if (fireTarget)
        {
            fireTarget = Instantiate(fireTarget);
            fireTarget.transform.SetParent(transform.parent, true);
            fireTarget.transform.position = transform.position;
            fireTarget.SetActive(false);
        }
    }

    private void Start()
    {
        InitializeCells();
        transform.localScale = Vector3.one * 0.1f;

        FireExtinguish.MissedFire += ActivateHelper;
        FireExtinguish.HitFire += DeactivateHelper;
        SimulationStatus.GameWon += OnMissionEnded;
        SimulationStatus.GameFailed += OnMissionEnded;
        RefreshVisualState();
    }

    private void Update()
    {
        if (isExtinguished) return;

        accumulatedTime += Time.deltaTime;
        float step = Mathf.Max(simulationStep, 0.001f);
        while (accumulatedTime >= step)
        {
            SimulateStep(step);
            accumulatedTime -= step;
            if (isExtinguished) break;
        }
        if (isExtinguished) return;

        spreadTime += Time.deltaTime;
        if (spreadTime >= 0.2f)
        {
            float exposureDuration = spreadTime;
            spreadTime = 0f;
            HeatNearbyMaterials(exposureDuration);
        }

        if (evacuationTarget && fireTarget && fireTarget.activeSelf)
            fireTarget.transform.position = evacuationTarget.position;
    }

    public void SetExtinguishType(FireExtinguish.Type type) => extinguishNeeded = type;

    public bool IsPointInsideFlame(Vector3 point)
    {
        if (!IsBurning) return false;
        if (!sphereCollider || !sphereCollider.enabled)
            return Vector3.Distance(point, transform.position) <= 0.5f;

        const float contactTolerance = 0.05f;
        Vector3 parentScale = sphereCollider.transform.lossyScale;
        float scale = Mathf.Max(Mathf.Abs(parentScale.x),
            Mathf.Max(Mathf.Abs(parentScale.y), Mathf.Abs(parentScale.z)));
        float visualRadius = currentVisualSize * scale;
        Vector3 center = sphereCollider.transform.TransformPoint(sphereCollider.center);
        float contactRadius = visualRadius + contactTolerance;
        return (center - point).sqrMagnitude <= contactRadius * contactRadius;
    }

    public void BindFuelTarget(FireFuel fuel)
    {
        linkedFuel = fuel;
        if (fuel) extinguishNeeded = fuel.PreferredExtinguisher;
    }

    public void EndFuelFire() => ExtinguishCompletely();

    public void ConfigureDenseFuelCluster(bool dense)
    {
        if (!dense) return;

        materialSpreadRadius = Mathf.Max(materialSpreadRadius, 4.25f);
        heatTransferRate *= 1.45f;
        combustionHeatRate *= 1.3f;
        fuelBurnRate *= 1.35f;
        denseClusterVisualScale = 1.4f;
    }

    public void SetEvacuationTarget(Transform target)
    {
        evacuationTarget = target;
        if (!fireTarget || !evacuationTarget) return;

        fireTarget.transform.position = evacuationTarget.position;
        fireTarget.SetActive(true);
    }

    // Called by the nozzle hit test. The hit position localizes cooling to cells
    // around the impact instead of reducing the entire flame uniformly.
    public void ApplyExtinguishingAgent(FireExtinguish.Type agent, Vector3 hitPoint, float deltaTime)
    {
        if (isExtinguished || !isFireOn || cellHeat == null) return;

        // Until extinguisher classification is re-enabled, any agent that
        // continuously hits the fire can put it out.
        if (wrongExtinguisher) wrongExtinguisher.gameObject.SetActive(false);
        agentExposure += Mathf.Max(deltaTime, 0f);
        if (agentExposure >= agentSecondsToExtinguish)
        {
            ExtinguishCompletely();
            return;
        }

        if (linkedFuel && linkedFuel.ApplyExtinguishingAgent(agent,
                agentFlowRate * Mathf.Max(deltaTime, 0f)))
        {
            ExtinguishCompletely();
            return;
        }

        // The hit is on the outer surface of the trigger sphere, while the
        // cellular grid occupies the normalized [-0.5, 0.5] fire volume. Clamp
        // the impact into that volume so surface hits always reach nearby cells.
        Vector3 localHit = transform.InverseTransformPoint(hitPoint);
        localHit = new Vector3(Mathf.Clamp(localHit.x, -0.5f, 0.5f),
                               Mathf.Clamp(localHit.y, -0.5f, 0.5f),
                               Mathf.Clamp(localHit.z, -0.5f, 0.5f));
        int side = cellsPerAxis;
        for (int i = 0; i < cellHeat.Length; i++)
        {
            if (!cellBurning[i]) continue;

            Vector3 center = GetCellCenter(i, side);
            float distance = Vector3.Distance(localHit, center);
            if (distance > agentCoverageRadius) continue;

            float falloff = 1f - distance / Mathf.Max(agentCoverageRadius, 0.001f);
            float localDose = agentFlowRate * Mathf.Max(deltaTime, 0f) * falloff;
            float coolingMultiplier = agent == FireExtinguish.Type.WATER || agent == FireExtinguish.Type.FOAM
                ? 1f
                : 0.55f;
            cellHeat[i] = Mathf.Max(0f, cellHeat[i] - agentCoolingRate * coolingMultiplier * localDose);

            // Powder and CO2 inhibit combustion; water and foam act mainly
            // through cooling in this first-order model.
            if (agent == FireExtinguish.Type.POWDER || agent == FireExtinguish.Type.CO2)
                reactionSuppression[i] = Mathf.Clamp01(reactionSuppression[i] + localDose * reactionSuppressionRate);
        }

        RefreshVisualState();
    }

    private void InitializeCells()
    {
        int side = Mathf.Clamp(cellsPerAxis, 2, 8);
        cellsPerAxis = side;
        int count = side * side * side;
        cellHeat = new float[count];
        nextCellHeat = new float[count];
        cellFuel = new float[count];
        reactionSuppression = new float[count];
        cellBurning = new bool[count];

        for (int i = 0; i < count; i++) cellFuel[i] = 1f;

        // Ignite a small patch at the base of the fire volume.
        int seed = GetIndex(side / 2, 0, side / 2, side);
        cellHeat[seed] = 1f;
        cellBurning[seed] = true;
        isFireOn = true;
    }

    private void SimulateStep(float step)
    {
        if (!startEventSent)
        {
            startEventSent = true;
            fireStarted?.Invoke();
        }

        int side = cellsPerAxis;
        bool anyBurning = false;

        for (int i = 0; i < cellHeat.Length; i++)
        {
            float neighborHeat = SumNeighborHeat(i, side);
            float heat = Mathf.Clamp01(cellHeat[i] +
                neighborHeat * heatTransferRate * step - ambientCoolingRate * step);

            reactionSuppression[i] = Mathf.MoveTowards(reactionSuppression[i], 0f,
                suppressionRecoveryRate * step);
            float reaction = 1f - reactionSuppression[i] * 0.85f;
            if (cellBurning[i] && cellFuel[i] > 0f)
                heat = Mathf.Clamp01(heat + combustionHeatRate * step * reaction);

            bool burning = cellFuel[i] > 0f && heat >= ignitionTemperature;
            if (burning)
            {
                cellFuel[i] = Mathf.Max(0f, cellFuel[i] - fuelBurnRate * step * heat * reaction);
                if (cellFuel[i] <= 0f) heat = 0f;
            }

            nextCellHeat[i] = heat;
            cellBurning[i] = burning && cellFuel[i] > 0f;
            anyBurning |= cellBurning[i];
        }

        float[] oldHeat = cellHeat;
        cellHeat = nextCellHeat;
        nextCellHeat = oldHeat;

        if (!anyBurning)
        {
            ExtinguishCompletely();
            return;
        }

        isFireOn = true;
        RefreshVisualState();
    }

    private float SumNeighborHeat(int index, int side)
    {
        int x = index % side;
        int y = index / side % side;
        int z = index / (side * side);
        float sum = 0f;

        if (x > 0) sum += cellHeat[GetIndex(x - 1, y, z, side)];
        if (x < side - 1) sum += cellHeat[GetIndex(x + 1, y, z, side)];
        if (y > 0) sum += cellHeat[GetIndex(x, y - 1, z, side)];
        if (y < side - 1) sum += cellHeat[GetIndex(x, y + 1, z, side)];
        if (z > 0) sum += cellHeat[GetIndex(x, y, z - 1, side)];
        if (z < side - 1) sum += cellHeat[GetIndex(x, y, z + 1, side)];
        return sum;
    }

    private void RefreshVisualState()
    {
        if (cellHeat == null || cellHeat.Length == 0) return;

        int burningCells = 0;
        float totalHeat = 0f;
        peakCellHeat = 0f;
        for (int i = 0; i < cellHeat.Length; i++)
        {
            if (cellBurning[i]) burningCells++;
            totalHeat += cellHeat[i];
            peakCellHeat = Mathf.Max(peakCellHeat, cellHeat[i]);
        }

        BurningFraction = burningCells / (float)cellHeat.Length;
        AverageTemperature = totalHeat / cellHeat.Length;
        float visualSize = isExtinguished ? 0.05f :
            Mathf.Lerp(0.1f, denseClusterVisualScale, Mathf.Sqrt(BurningFraction));
        currentVisualSize = visualSize;
        transform.localScale = maxSize * visualSize;
        // Keep the spray target generous while leaving the fire-contact check
        // tied to the visible flame size in IsPointInsideFlame.
        if (sphereCollider)
        {
            float desiredWorldRadius = Mathf.Clamp(visualSize * extinguishingHitboxMultiplier,
                minimumExtinguishingHitboxRadius, maximumExtinguishingHitboxRadius);
            Vector3 colliderScale = sphereCollider.transform.lossyScale;
            float largestScale = Mathf.Max(Mathf.Abs(colliderScale.x),
                Mathf.Max(Mathf.Abs(colliderScale.y), Mathf.Abs(colliderScale.z)));
            // Fire visuals scale down over time, and that also scales child
            // colliders. Convert the desired world radius back to local space so
            // the enlarged spray target stays large in the actual scene.
            sphereCollider.radius = desiredWorldRadius / Mathf.Max(largestScale, 0.0001f);
        }
    }

    private void HeatNearbyMaterials(float deltaTime)
    {
        IReadOnlyList<FireFuel> fuels = FireFuel.ActiveFuels;
        float flameTemperatureC = 20f + peakCellHeat * 800f;
        float flameIntensity = Mathf.Clamp01(0.25f + Mathf.Sqrt(BurningFraction));

        for (int i = fuels.Count - 1; i >= 0; i--)
        {
            FireFuel fuel = fuels[i];
            if (!fuel || fuel.IsBurning) continue;

            float distance = fuel.DistanceFrom(transform.position);
            if (distance > materialSpreadRadius) continue;
            fuel.ReceiveFlameExposure(flameTemperatureC, flameIntensity, distance, deltaTime);
        }
    }

    private void ExtinguishCompletely()
    {
        if (isExtinguished) return;
        if (linkedFuel) linkedFuel.FinishBurning();
        isFireOn = false;
        isExtinguished = true;
        BurningFraction = 0f;
        AverageTemperature = 0f;
        fireOff?.Invoke();

        if (transform.parent) transform.parent.gameObject.SetActive(false);
        else gameObject.SetActive(false);
    }

    private static int GetIndex(int x, int y, int z, int side) => x + side * (y + side * z);

    private static Vector3 GetCellCenter(int index, int side)
    {
        int x = index % side;
        int y = index / side % side;
        int z = index / (side * side);
        return new Vector3((x + 0.5f) / side - 0.5f,
                           (y + 0.5f) / side - 0.5f,
                           (z + 0.5f) / side - 0.5f);
    }

    private void ActivateHelper()
    {
        if (!GameSettings.ShowHints || !fireTarget) return;
        fireTarget.SetActive(true);
    }

    private void DeactivateHelper()
    {
        if (fireTarget && !evacuationTarget) fireTarget.SetActive(false);
    }

    private void OnMissionEnded(object sender, float elapsedSeconds)
    {
        evacuationTarget = null;
        if (fireTarget) fireTarget.SetActive(false);
    }

    private void OnDestroy()
    {
        FireExtinguish.MissedFire -= ActivateHelper;
        FireExtinguish.HitFire -= DeactivateHelper;
        SimulationStatus.GameWon -= OnMissionEnded;
        SimulationStatus.GameFailed -= OnMissionEnded;
    }
}
