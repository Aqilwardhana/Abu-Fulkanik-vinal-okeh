using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Unity 6 + XR Interaction Toolkit 3.x.
/// Pegang watering can, lalu tekan H untuk mulai/berhenti menyemprot.
/// Efek berhenti otomatis ketika watering can dilepas.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(XRGrabInteractable))]
public class WateringCanSprayer : MonoBehaviour
{
    [Header("Prefab efek air (anak dari WaterSpawnPoint baru)")]
    [SerializeField] private GameObject waterEffectRoot;

    private XRGrabInteractable grabInteractable;
    private ParticleSystem[] waterParticles;
    private bool isSpraying;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();

        // Jika kolom belum diisi, cari efek di seluruh anak watering_can.
        GameObject target = waterEffectRoot != null ? waterEffectRoot : gameObject;
        waterParticles = target.GetComponentsInChildren<ParticleSystem>(true);

        if (waterParticles.Length == 0)
        {
            Debug.LogWarning("[WateringCanSprayer] Efek air tidak ditemukan. Seret BloodSprayFX ke Water Effect Root.", this);
            return;
        }

        foreach (ParticleSystem particle in waterParticles)
        {
            if (particle == null)
                continue;

            ParticleSystem.MainModule settings = particle.main;
            settings.playOnAwake = false;
            particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void Update()
    {
        if (waterParticles == null || waterParticles.Length == 0)
            return;

        // Air hanya bisa menyala ketika watering can sedang di-grab.
        if (grabInteractable == null || !grabInteractable.isSelected)
        {
            if (isSpraying)
                StopSpraying();
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.hKey.wasPressedThisFrame)
        {
            if (isSpraying)
                StopSpraying();
            else
                StartSpraying();
        }
    }

    private void StartSpraying()
    {
        isSpraying = true;
        foreach (ParticleSystem particle in waterParticles)
        {
            if (particle != null)
                particle.Play(true);
        }
    }

    private void StopSpraying()
    {
        isSpraying = false;
        foreach (ParticleSystem particle in waterParticles)
        {
            if (particle != null)
                particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void OnDisable()
    {
        if (waterParticles != null)
            StopSpraying();
    }
}
