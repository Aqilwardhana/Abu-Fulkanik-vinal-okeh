using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Kelompok7.AbuVulkanik
{
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public sealed class AbuTool : MonoBehaviour
    {
        public AbuSession session;
        public ToolKind kind;
        public Transform tip;
        public LineRenderer sprayLine;
        public ParticleSystem sprayParticles;
        public bool Damp { get; private set; }
        public XRGrabInteractable Grab { get; private set; }
        private Rigidbody body;
        private Vector3 home;
        private Quaternion rotation;
        private Vector3 previousTip;
        private float nextTick;
        private bool firing;
        private bool initialized;
        private readonly Collider[] overlaps = new Collider[24];

        private void Awake() { Initialize(); }
        private void Initialize()
        {
            if (initialized) return;
            Grab = GetComponent<XRGrabInteractable>(); body = GetComponent<Rigidbody>();
            home = transform.localPosition; rotation = transform.localRotation;
            Grab.activated.AddListener(OnActivate); Grab.deactivated.AddListener(OnDeactivate);
            previousTip = tip.position; initialized = true;
        }
        private void OnActivate(ActivateEventArgs args) { firing = true; }
        private void OnDeactivate(DeactivateEventArgs args) { firing = false; }
        private void OnDisable() { firing = false; StopEffects(); }

        private void Update()
        {
            bool held = Grab.isSelected && session.CanAct;
            bool spraying = held && firing && kind == ToolKind.Sprayer;
            if (sprayLine != null)
            {
                sprayLine.enabled = spraying;
                if (spraying) { sprayLine.SetPosition(0, tip.position); sprayLine.SetPosition(1, tip.position + tip.forward * 1.4f); }
            }
            if (sprayParticles != null)
            {
                if (spraying && !sprayParticles.isPlaying) sprayParticles.Play();
                if (!spraying && sprayParticles.isPlaying) sprayParticles.Stop();
            }
            if (Time.time < nextTick) return;
            nextTick = Time.time + .1f;
            float movement = Vector3.Distance(previousTip, tip.position); previousTip = tip.position;
            if (!held)
            {
                firing = false;
                if (transform.localPosition.y < home.y - .25f || Vector3.Distance(transform.localPosition, home) > 2f) ReturnHome();
                return;
            }
            if (spraying)
            {
                if (Physics.SphereCast(tip.position, .035f, tip.forward, out var hit, 1.4f, ~(1 << 2), QueryTriggerInteraction.Collide))
                {
                    var patch = hit.collider.GetComponentInParent<AbuAshPatch>();
                    if (patch != null) patch.Spray(.1f);
                    var station = hit.collider.GetComponentInParent<AbuStation>();
                    if (station != null && station.kind == AbuStation.StationKind.Electronics) session.TripElectronics();
                }
            }
            if (kind == ToolKind.Sprayer) return;
            int count = Physics.OverlapSphereNonAlloc(tip.position, kind == ToolKind.Broom ? .15f : .12f, overlaps, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var station = overlaps[i].GetComponentInParent<AbuStation>();
                if (kind == ToolKind.Cloth && station != null && station.kind == AbuStation.StationKind.WaterBowl)
                { Damp = true; session.Say("Lap sudah lembap. Usap perabot dan bodi elektronik setelah listrik diputus."); }
                var patch = overlaps[i].GetComponentInParent<AbuAshPatch>();
                if (patch != null && movement >= .004f) patch.Stroke(kind, Damp);
            }
        }

        private void StopEffects() { if (sprayLine != null) sprayLine.enabled = false; if (sprayParticles != null) sprayParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        public void ReturnHome()
        {
            Initialize();
            if (Grab.isSelected && Grab.interactionManager != null)
                foreach (var hand in Grab.interactorsSelecting.ToArray()) Grab.interactionManager.SelectExit(hand, Grab);
            body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
            transform.SetLocalPositionAndRotation(home, rotation); previousTip = tip.position;
        }
        public void ResetTool() { Initialize(); Damp = firing = false; StopEffects(); ReturnHome(); }
    }
}
