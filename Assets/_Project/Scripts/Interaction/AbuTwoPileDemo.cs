using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>Operates outdoor ash from the existing right-hand tools.</summary>
    public sealed class AbuTwoPileDemo : MonoBehaviour
    {
        public AbuSession session;
        public Transform rightHand;
        public NearFarInteractor rightInteractor;
        public AbuDemoTool[] tools;
        public GameObject toolContainer;
        public GameObject instructionPanel;
        public Text instructionText;
        public LineRenderer aimLine;
        public float range = 3.5f;
        public AbuDemoTool Equipped { get; internal set; }
        private AshFloorPlacement[] patches;
        public int TargetCount => patches?.Count(IsTarget) ?? 0;
        public int Cleaned => patches?.Count(p => IsTarget(p) && Remaining(p) <= .04f) ?? 0;
        public float CleanFraction => TargetCount == 0 ? 0f : patches.Where(IsTarget).Average(p => 1f - Remaining(p));
        public bool Active => session != null && session.Phase == GamePhase.Outside && session.CanAct;
        private InputAction toggle;
        private XRDeviceSimulator simulator;
        private bool pendingToggle;
        private bool outsideStarted;
        private string feedback = "Basahi abu, lalu gerakkan sapu di atasnya.";
        private float nextText, lastSweepAt;
        private AshFloorPlacement previousPatch;
        private Vector3 previousPoint;
        private readonly RaycastHit[] hits = new RaycastHit[32];

        private void Awake()
        {
            simulator = FindFirstObjectByType<XRDeviceSimulator>();
            session.OutdoorAsh = this;
            patches = FindObjectsByType<AshFloorPlacement>(FindObjectsSortMode.None)
                .Where(p => p.gameObject.scene == gameObject.scene &&
                    (p.TryGetComponent<global::AshPatch>(out _) ||
                     (p.TryGetComponent<AbuAshPatch>(out var patch) && patch.IsOutside && patch.session == session)))
                .ToArray();
            toggle = new InputAction("Demo Right Tool Equip", InputActionType.Button);
            toggle.AddBinding("<Keyboard>/f");
            toggle.AddBinding("<XRController>{RightHand}/primaryButton"); // Quest A.
            toggle.performed += ToggleRequested;
            toolContainer.SetActive(false);
            instructionPanel.SetActive(false);
            SetTargetsEnabled(false);
        }
        private void OnEnable() { if (toggle != null) toggle.Enable(); }
        private void ToggleRequested(InputAction.CallbackContext context)
        {
            if (!Active) return;
            if (context.control.device is Keyboard &&
                (simulator == null || !simulator.isActiveAndEnabled ||
                 InputSystem.devices.Any(d => d.enabled && d is XRHMD && !(d is XRSimulatedHMD)))) return;
            pendingToggle = true;
        }
        private void LateUpdate()
        {
            bool outside = session.Phase == GamePhase.Outside;
            if (outside)
                outsideStarted = true;
            else if (outsideStarted && (session.Phase == GamePhase.Menu || session.Phase == GamePhase.PPE))
                ResetPiles();
            if (toolContainer.activeSelf != outside) toolContainer.SetActive(outside);
            if (instructionPanel.activeSelf != Active) instructionPanel.SetActive(Active);
            SetTargetsEnabled(outside);
            if (pendingToggle)
            {
                pendingToggle = false;
                if (Active)
                {
                    var tool = Equipped != null ? Equipped : tools.FirstOrDefault(t => t.Grab != null && t.Grab.isSelected);
                    if (tool != null) tool.ToggleEquip();
                }
            }
            if (aimLine != null)
            {
                bool show = Active && tools.Any(t => t.Grab != null && t.Grab.isSelected);
                if (show)
                {
                    bool target = Target(new Ray(rightInteractor.curveOrigin.position, rightInteractor.curveOrigin.forward), range, out _, out Vector3 end);
                    var start = rightInteractor.curveOrigin.position;
                    show = Finite(start) && Finite(end) && (end - start).sqrMagnitude > .0001f;
                    if (show)
                    {
                        aimLine.SetPosition(0, start); aimLine.SetPosition(1, end);
                        aimLine.startColor = aimLine.endColor = target ? Color.cyan : new Color(.65f,.65f,.65f,.6f);
                    }
                }
                aimLine.enabled = show;
            }
            if (Time.unscaledTime < nextText) return;
            nextText = Time.unscaledTime + .1f;
            bool pc = simulator != null && simulator.isActiveAndEnabled &&
                !InputSystem.devices.Any(d => d.enabled && d is XRHMD && !(d is XRSimulatedHMD));
            instructionText.text = pc
                ? "BERSIHKAN ABU | TANGAN KANAN\n1. Penyiram: SPACE + G, lalu F\n2. Tahan klik kiri dan arahkan ke abu\n3. F: lepas penyiram\n4. Sapu: SPACE + G, lalu F\n5. Tahan klik kiri dan gerakkan bidikan di atas abu basah\n"
                : "BERSIHKAN ABU | TANGAN KANAN\nGrip: ambil / tahan alat\nTrigger penyiram: basahi abu\nGerakkan kepala sapu di atas abu basah\nLepas Grip: jatuhkan alat\nA: pasang/lepas persisten (opsional)\n";
            instructionText.text += "\n" + feedback + "\n" + Cleaned + "/" + TargetCount + " Abu Dibersihkan";
        }

        private void ResetPiles()
        {
            outsideStarted = false;
            previousPatch = null;
            feedback = "Basahi abu, lalu gerakkan sapu di atasnya.";
            foreach (var patch in patches)
            {
                patch.ResetSweep();
                if (patch.TryGetComponent<global::AshPatch>(out var ash))
                    ash.ResetDry();
            }
        }

        private static bool IsTarget(AshFloorPlacement patch) => patch && patch.HasVisibleSurface;

        private static float Remaining(AshFloorPlacement patch)
        {
            if (patch.TryGetComponent<AbuAshPatch>(out var sessionPatch)) return sessionPatch.Remaining;
            if (patch.TryGetComponent<global::AshPatch>(out var ash) && ash.state == global::AshPatch.AshState.Clean)
                return 0f;
            return patch.RemainingCoverage;
        }

        private void SetTargetsEnabled(bool active)
        {
            foreach (var patch in patches)
                if (patch && patch.TryGetComponent<Collider>(out var target))
                    target.enabled = active && IsTarget(patch) && Remaining(patch) > .04f;
        }

        public bool OtherToolSelected(AbuDemoTool tool) =>
            tools.Any(t => t != tool && t.Grab != null && t.Grab.isSelected);

        private static bool Finite(Vector3 p) => !float.IsNaN(p.x) && !float.IsNaN(p.y) && !float.IsNaN(p.z)
            && !float.IsInfinity(p.x) && !float.IsInfinity(p.y) && !float.IsInfinity(p.z);
        private bool Target(Ray ray, float distance, out AshFloorPlacement patch, out Vector3 end)
        {
            patch = null;
            end = ray.GetPoint(distance);
            if (!Finite(end) || !Finite(ray.origin)) return false;
            int count = Physics.RaycastNonAlloc(ray, hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float nearest = float.PositiveInfinity;
            Collider found = null;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider.transform.IsChildOf(session.player.transform) ||
                    hit.collider.GetComponentInParent<AbuDemoTool>() != null || hit.distance >= nearest) continue;
                nearest = hit.distance;
                found = hit.collider;
                end = hit.point;
            }
            if (found != null)
                patch = found.GetComponentInParent<AshFloorPlacement>();
            return IsTarget(patch) && System.Array.IndexOf(patches, patch) >= 0 && Remaining(patch) > .04f;
        }

        public void Use(AbuDemoTool tool, bool triggerHeld)
        {
            if (!Active) return;
            var origin = rightInteractor.curveOrigin;
            var aim = new Ray(origin.position, origin.forward);
            if (tool.kind == AbuDemoTool.Kind.WateringCan)
            {
                if (!triggerHeld || !Target(aim, range, out var watered, out _)) return;
                if (watered.TryGetComponent<AbuAshPatch>(out var sessionPatch))
                {
                    if (sessionPatch.Moisture < .3f) sessionPatch.Spray(.28f);
                }
                else if (watered.TryGetComponent<global::AshPatch>(out var ash)) ash.Wet();
                feedback = "Abu basah. Gerakkan sapu di atas abu.";
                return;
            }

            var contact = new Ray(tool.BroomHead + Vector3.up * .11f, Vector3.down);
            if (!Target(contact, .22f, out var patch, out var point) &&
                (!triggerHeld || !Target(aim, range, out patch, out point)))
            {
                previousPatch = null;
                return;
            }

            patch.TryGetComponent<AbuAshPatch>(out var scored);
            patch.TryGetComponent<global::AshPatch>(out var demoAsh);
            bool wet = scored ? scored.Moisture >= .3f : demoAsh.state != global::AshPatch.AshState.Dry;
            if (!wet)
            {
                previousPatch = null;
                feedback = "Basahi abu sebelum menyapu.";
                return;
            }

            float now = Time.unscaledTime;
            float motion = Vector3.Distance(previousPoint, point);
            if (previousPatch != patch || now - lastSweepAt > .15f || motion > .35f)
            {
                previousPatch = patch;
                previousPoint = point;
            }
            else if (motion >= .012f)
            {
                float remaining = patch.SweepBetween(previousPoint, point);
                previousPoint = point;
                if (scored) scored.SetSweptCoverage(remaining);
                else demoAsh.SetSweptCoverage(remaining);
                feedback = remaining <= .04f ? "Petak bersih." : "Menyapu abu basah.";
                session.CheckProgress();
            }
            lastSweepAt = now;
        }

        private void OnDisable()
        {
            if (toggle != null) toggle.Disable();
            pendingToggle = false;
            if (aimLine != null) aimLine.enabled = false;
            if (toolContainer != null) toolContainer.SetActive(false);
            if (instructionPanel != null) instructionPanel.SetActive(false);
            if (patches != null) SetTargetsEnabled(false);
        }
        private void OnDestroy() { toggle?.Dispose(); }
    }
}
