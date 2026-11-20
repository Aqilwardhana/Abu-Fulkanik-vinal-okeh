using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hubungkan ke watering_can (objek yang sudah memiliki WateringCanSprayer).
/// Membaca posisi partikel air yang benar-benar keluar, kemudian memanggil
/// AshPatch.Wet() jika partikel menyentuh collider abu demo. Sapu tetap wajib.
/// Script AshPatch.cs dan WateringCanSprayer.cs tidak perlu diubah.
/// </summary>
[DisallowMultipleComponent]
public sealed class WaterAshCleaner : MonoBehaviour
{
    [Header("Efek air yang sudah terpasang di ujung corong")]
    [SerializeField] private GameObject waterEffectRoot;

    [Header("Pendeteksian partikel ke abu")]
    [SerializeField, Min(0.02f)] private float particleContactRadius = 0.12f;
    [SerializeField, Min(0.02f)] private float checkInterval = 0.08f;

    private ParticleSystem[] waterSystems;
    private readonly ParticleSystem.Particle[] particles = new ParticleSystem.Particle[256];
    private readonly Collider[] nearbyColliders = new Collider[32];
    private readonly HashSet<AshPatch> touchedThisCheck = new HashSet<AshPatch>();
    private float nextCheckTime;

    private void Awake()
    {
        GameObject source = waterEffectRoot != null ? waterEffectRoot : gameObject;
        waterSystems = source.GetComponentsInChildren<ParticleSystem>(true);
        demoTool = GetComponent<Kelompok7.AbuVulkanik.AbuDemoTool>();
        if (waterSystems.Length == 0)
            Debug.LogWarning("[WaterAshCleaner] Particle System air tidak ditemukan. Isi Water Effect Root dengan BloodSprayFX.", this);
    }
    private Kelompok7.AbuVulkanik.AbuDemoTool demoTool;

    private void Update()
    {
        if (demoTool == null || demoTool.demo == null || !demoTool.demo.Active ||
            demoTool.Grab == null || !demoTool.Grab.isSelected ||
            waterSystems == null || waterSystems.Length == 0 || Time.time < nextCheckTime)
            return;

        nextCheckTime = Time.time + checkInterval;

        touchedThisCheck.Clear();
        bool spraying = false;

        foreach (ParticleSystem system in waterSystems)
        {
            if (system == null || !system.isEmitting)
                continue;

            spraying = true;
            int count = system.GetParticles(particles);
            var main = system.main;
            Transform simulationTransform = system.transform;
            if (main.simulationSpace == ParticleSystemSimulationSpace.Custom && main.customSimulationSpace != null)
                simulationTransform = main.customSimulationSpace;

            for (int i = 0; i < count; ++i)
            {
                Vector3 worldPosition = particles[i].position;
                if (main.simulationSpace != ParticleSystemSimulationSpace.World)
                    worldPosition = simulationTransform.TransformPoint(worldPosition);

                int nearbyCount = Physics.OverlapSphereNonAlloc(
                    worldPosition, particleContactRadius, nearbyColliders,
                    ~0, QueryTriggerInteraction.Collide);

                for (int j = 0; j < nearbyCount; ++j)
                {
                    Collider hit = nearbyColliders[j];
                    if (hit == null) continue;
                    AshPatch ash = hit.GetComponentInParent<AshPatch>();
                    if (ash != null && System.Array.IndexOf(demoTool.demo.piles, ash) >= 0 &&
                        ash.state != AshPatch.AshState.Clean)
                        touchedThisCheck.Add(ash);
                }
            }
        }

        if (!spraying) return;

        foreach (AshPatch ash in touchedThisCheck)
        {
            if (ash == null) continue;
            demoTool.demo.TryWet(ash);

            // Water only wets. AbuTwoPileDemo's broom owns Wet -> Clean and progress.
        }
    }
}
