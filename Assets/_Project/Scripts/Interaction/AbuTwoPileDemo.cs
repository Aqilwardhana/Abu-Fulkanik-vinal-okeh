using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>Two-target adapter over the existing teammate AshPatch state, shared by PC and XR.</summary>
    public sealed class AbuTwoPileDemo : MonoBehaviour
    {
        public AbuSession session;
        public Transform rightHand;
        public NearFarInteractor rightInteractor;
        public AbuDemoTool[] tools;
        public global::AshPatch[] piles;
        public Collider[] pileTargets;
        public GameObject toolContainer;
        public GameObject instructionPanel;
        public Text instructionText;
        public LineRenderer aimLine;
        public float range = 3.5f;
        public float sweepSeconds = .8f;
        public AbuDemoTool Equipped { get; internal set; }
        public int Cleaned => piles.Count(p => p.state == global::AshPatch.AshState.Clean);
        public bool Active => session != null && session.Phase == GamePhase.Outside && session.CanAct;
        private InputAction toggle;
        private XRDeviceSimulator simulator;
        private bool pendingToggle;
        private bool outsideStarted;
        private bool[] sweeping;
        private Vector3[] originalScale;
        private string feedback = "Dua petak demo: basahi dahulu, lalu sapu.";
        private float nextUse, nextText;
        private readonly RaycastHit[] hits = new RaycastHit[32];

        private void Awake()
        {
            simulator = FindFirstObjectByType<XRDeviceSimulator>();
            originalScale = piles.Select(p => p.transform.localScale).ToArray();
            sweeping = new bool[piles.Length];
            toggle = new InputAction("Demo Right Tool Equip", InputActionType.Button);
            toggle.AddBinding("<Keyboard>/f");
            toggle.AddBinding("<XRController>{RightHand}/primaryButton"); // Quest A.
            toggle.performed += ToggleRequested;
            toolContainer.SetActive(false);
            instructionPanel.SetActive(false);
            foreach (var c in pileTargets) c.enabled = false;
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
            for (int i = 0; i < piles.Length; i++)
                pileTargets[i].enabled = outside && piles[i].state != global::AshPatch.AshState.Clean;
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
                    bool target = Target(out _, out _, out Vector3 end);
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
                ? "DEMO 2 ABU · TANGAN KANAN\n1. Penyiram: SPACE + G, lalu F\n2. Arahkan + klik kiri: basahi\n3. F: lepas penyiram\n4. Sapu: SPACE + G, lalu F\n5. Klik abu basah: sapu\n"
                : "DEMO 2 ABU · TANGAN KANAN\nGrip: ambil / tahan alat\nTrigger: basahi atau sapu abu basah\nLepas Grip: jatuhkan alat\nA: pasang/lepas persisten (opsional)\n";
            instructionText.text += "\n" + feedback + "\n" + Cleaned + "/2 Abu Dibersihkan";
        }

        private void ResetPiles()
        {
            outsideStarted = false;
            StopAllCoroutines();
            feedback = "Dua petak demo: basahi dahulu, lalu sapu.";
            for (int i = 0; i < piles.Length; i++)
            {
                piles[i].transform.localScale = originalScale[i];
                piles[i].ResetDry();
                sweeping[i] = false;
            }
        }
        public bool OtherToolSelected(AbuDemoTool tool) =>
            tools.Any(t => t != tool && t.Grab != null && t.Grab.isSelected);

        private static bool Finite(Vector3 p) => !float.IsNaN(p.x) && !float.IsNaN(p.y) && !float.IsNaN(p.z)
            && !float.IsInfinity(p.x) && !float.IsInfinity(p.y) && !float.IsInfinity(p.z);
        private bool Target(out int index, out AbuAshPatch terrace, out Vector3 end)
        {
            var origin = rightInteractor.curveOrigin;
            end = origin.position + origin.forward * range; index = -1; terrace = null;
            if (!Finite(end) || !Finite(origin.position)) return false;
            int count = Physics.RaycastNonAlloc(origin.position, origin.forward, hits, range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            float nearest = float.PositiveInfinity; Collider found = null;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider.transform.IsChildOf(session.player.transform) ||
                    hit.collider.GetComponentInParent<AbuDemoTool>() != null || hit.distance >= nearest) continue;
                nearest = hit.distance; found = hit.collider; end = hit.point;
            }
            if (found == null) return false;
            index = System.Array.IndexOf(piles, found.GetComponentInParent<global::AshPatch>());
            if (index >= 0) return true;
            var patch = found.GetComponentInParent<AbuAshPatch>();
            if (patch != null && patch.session == session && patch.IsOutside && !patch.Cleaned)
                terrace = patch;
            return terrace != null;
        }

        public void Use(AbuDemoTool tool)
        {
            if (!Active || Time.unscaledTime < nextUse) return;
            nextUse = Time.unscaledTime + .12f;
            if (Target(out int i, out var terrace, out _))
            {
                if (terrace != null)
                {
                    if (tool.kind == AbuDemoTool.Kind.WateringCan)
                        terrace.Spray(.28f);
                    else
                        terrace.Stroke(ToolKind.Broom, false);
                    feedback = terrace.Cleaned ? "Petak sudah bersih." :
                        terrace.Moisture >= .3f ? "Petak basah: gunakan sapu." : "Basahi petak sebelum menyapu.";
                    return;
                }
                var ash = piles[i];
                if (tool.kind == AbuDemoTool.Kind.WateringCan)
                {
                    if (ash.state == global::AshPatch.AshState.Dry) ash.Wet();
                    feedback = "Abu basah: sekarang gunakan sapu.";
                }
                else if (ash.state == global::AshPatch.AshState.Dry)
                {
                    feedback = "Jangan menyapu abu kering. Basahi dahulu.";
                    session.Say(feedback);
                }
                else if (ash.state == global::AshPatch.AshState.Wet && !sweeping[i])
                    StartCoroutine(Sweep(i));
                return;
            }
            feedback = "Dekati abu dan arahkan ray sebelum klik.";
        }
        private IEnumerator Sweep(int i)
        {
            sweeping[i] = true;
            var ash = piles[i];
            float t = 0;
            while (t < sweepSeconds)
            {
                if (Active)
                {
                    t += Time.deltaTime;
                    ash.transform.localScale = originalScale[i] * Mathf.Lerp(1, .025f, Mathf.Clamp01(t / sweepSeconds));
                }
                yield return null;
            }
            ash.Clean(); // Existing state is the sole authority; no duplicate scoring.
            pileTargets[i].enabled = false;
            feedback = Cleaned == 2 ? "Demo selesai." : "Abu dibersihkan. Lanjutkan ke petak kedua.";
            if (Cleaned == 2) session.Say("2/2 Abu Dibersihkan");
        }
        private void OnDisable()
        {
            if (toggle != null) toggle.Disable();
            pendingToggle = false;
            if (aimLine != null) aimLine.enabled = false;
            if (toolContainer != null) toolContainer.SetActive(false);
            if (instructionPanel != null) instructionPanel.SetActive(false);
            if (pileTargets != null) foreach (var c in pileTargets) if (c != null) c.enabled = false;
        }
        private void OnDestroy() { toggle?.Dispose(); }
    }
}
