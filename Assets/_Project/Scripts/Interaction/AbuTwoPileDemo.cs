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
    /// <summary>Stage 3 adapter over the existing authoritative AshPatch Dry/Wet/Clean states.</summary>
    public sealed class AbuTwoPileDemo : MonoBehaviour
    {
        public enum CleaningPhase { Watering, Sweeping, Completed }
        public AbuSession session;
        public Transform rightHand, leftHand;
        public NearFarInteractor rightInteractor;
        public AbuDemoTool[] tools;
        public global::AshPatch[] piles;
        public Collider[] pileTargets;
        public GameObject toolContainer, instructionPanel, completionPanel;
        public Text instructionText, wateringText, sweepingText, feedbackText;
        public Image waterProgress, sweepProgress;
        public LineRenderer aimLine;
        public float range = 3.5f;
        public float sweepSeconds = .8f;
        [Header("Editable Stage 3 HUD Copy")]
        public string wateringHeading = "Fase 1 — Membasahi Abu";
        public string sweepingHeading = "Fase 2 — Menyapu Abu";
        public string wetProgressCaption = "Abu Dibasahi";
        public string cleanProgressCaption = "Abu Dibersihkan";
        [TextArea] public string waterInstruction = "Basahi semua abu hingga gelap menggunakan penyiram.";
        [TextArea] public string sweepInstruction = "<b>SAPU SEMUA ABU YANG SUDAH BASAH</b>\nSapu semua abu yang sudah dibasahi.";
        public AbuDemoTool Equipped { get; internal set; }
        public int Total => piles.Length;
        public int Wetted => piles.Count(p => p.state != global::AshPatch.AshState.Dry);
        public int Cleaned => piles.Count(p => p.state == global::AshPatch.AshState.Clean);
        public CleaningPhase Phase => Total > 0 && Cleaned == Total ? CleaningPhase.Completed :
            Wetted == Total ? CleaningPhase.Sweeping : CleaningPhase.Watering;
        public bool Active => session != null && session.Phase == GamePhase.Outside &&
            session.CanAct && Phase != CleaningPhase.Completed;
        private InputAction toggle;
        private XRDeviceSimulator simulator;
        private bool pendingToggle;
        private bool[] sweeping;
        private Vector3[] originalScale;
        private string feedback = "Gunakan penyiram untuk membasahi semua abu.";
        private float nextUse, nextText;
        private readonly RaycastHit[] hits = new RaycastHit[128];
        [Header("Editable HUD State Colors")]
        public Color activePhaseColor = new Color32(227,154,82,255);
        public Color mainTextColor = new Color32(242,245,246,255);
        public Color inactivePhaseColor = new Color32(170,183,192,255);
        public Color successColor = new Color32(156,227,186,255);

        private void Awake()
        {
            if (piles.Length != 12 || piles.Distinct().Count() != 12 || piles.Any(p => p == null))
            {
                Debug.LogError("Stage 3 requires exactly 12 distinct AshPatch targets.", this);
                enabled = false;
                return;
            }
            simulator = FindFirstObjectByType<XRDeviceSimulator>();
            originalScale = piles.Select(p => p.transform.localScale).ToArray();
            sweeping = new bool[Total];
            toggle = new InputAction("Demo Right Tool Equip", InputActionType.Button);
            toggle.AddBinding("<Keyboard>/f");
            toggle.AddBinding("<XRController>{RightHand}/primaryButton");
            toggle.performed += ToggleRequested;
            toolContainer.SetActive(false);
            instructionPanel.SetActive(false);
            if (completionPanel != null) completionPanel.SetActive(false);
            foreach (var c in pileTargets) c.enabled = false;
        }
        private void OnEnable() { toggle?.Enable(); }
        private void ToggleRequested(InputAction.CallbackContext context)
        {
            if (!Active) return;
            if (context.control.device is Keyboard &&
                (simulator == null || !simulator.isActiveAndEnabled ||
                 InputSystem.devices.Any(d => d.enabled && d is XRHMD && !(d is XRSimulatedHMD)))) return;
            pendingToggle = true;
        }
        private NearFarInteractor ActiveInteractor =>
            tools.FirstOrDefault(t => t.Grab != null && t.Grab.isSelected)?.Owner as NearFarInteractor ?? rightInteractor;

        private void LateUpdate()
        {
            bool outside = session.Phase == GamePhase.Outside;
            if (toolContainer.activeSelf != outside) toolContainer.SetActive(outside);
            bool hud = outside && !session.Paused && Phase != CleaningPhase.Completed;
            if (instructionPanel.activeSelf != hud) instructionPanel.SetActive(hud);
            if (completionPanel != null)
                completionPanel.SetActive(outside && !session.Paused && Phase == CleaningPhase.Completed);
            for (int i = 0; i < Total; i++)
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
                    bool target = Target(out _, out Vector3 end);
                    var start = ActiveInteractor.curveOrigin.position;
                    show = Finite(start) && Finite(end) && (end - start).sqrMagnitude > .0001f;
                    if (show)
                    {
                        aimLine.SetPosition(0, start); aimLine.SetPosition(1, end);
                        aimLine.startColor = aimLine.endColor = target ? activePhaseColor : inactivePhaseColor;
                    }
                }
                aimLine.enabled = show;
            }
            if (Time.unscaledTime < nextText) return;
            nextText = Time.unscaledTime + .1f;
            RefreshHUD();
        }

        private void RefreshHUD()
        {
            bool water = Phase == CleaningPhase.Watering;
            wateringText.text = wateringHeading + "\n" + wetProgressCaption + ": " + Wetted + "/" + Total;
            sweepingText.text = sweepingHeading + "\n" + cleanProgressCaption + ": " + Cleaned + "/" + Total;
            wateringText.color = water ? activePhaseColor : successColor;
            sweepingText.color = water ? inactivePhaseColor : activePhaseColor;
            waterProgress.fillAmount = (float)Wetted / Total;
            sweepProgress.fillAmount = (float)Cleaned / Total;
            waterProgress.color = water ? activePhaseColor : successColor;
            sweepProgress.color = water ? inactivePhaseColor : activePhaseColor;
            instructionText.text = water ? waterInstruction : sweepInstruction;
            instructionText.color = mainTextColor;
            feedbackText.text = feedback;
        }

        public void ResetForSession()
        {
            if (originalScale == null) return;
            StopAllCoroutines();
            pendingToggle = false; nextUse = 0; nextText = 0;
            foreach (var t in tools) t.ResetForSession();
            Equipped = null;
            for (int i = 0; i < Total; i++)
            {
                piles[i].transform.localScale = originalScale[i];
                piles[i].ResetDry();
                sweeping[i] = false;
                pileTargets[i].enabled = false;
            }
            feedback = "Gunakan penyiram untuk membasahi semua abu.";
            if (completionPanel != null) completionPanel.SetActive(false);
            RefreshHUD();
        }
        public void RestartFromBeginning() { session.Request(GameCommand.Menu); }
        public bool OtherToolSelected(AbuDemoTool tool) =>
            tools.Any(t => t != tool && t.Grab != null && t.Grab.isSelected);

        public bool TryWet(global::AshPatch ash)
        {
            if (!Active || System.Array.IndexOf(piles, ash) < 0 || ash.state != global::AshPatch.AshState.Dry) return false;
            ash.Wet();
            feedback = Wetted == Total ? "Semua abu basah. Ambil sapu." : "Abu dibasahi. Lanjutkan ke petak berikutnya.";
            if (Wetted == Total) session.Say("SAPU SEMUA ABU YANG SUDAH BASAH");
            return true;
        }
        private static bool Finite(Vector3 p) => !float.IsNaN(p.x) && !float.IsNaN(p.y) && !float.IsNaN(p.z)
            && !float.IsInfinity(p.x) && !float.IsInfinity(p.y) && !float.IsInfinity(p.z);
        private bool Target(out int index, out Vector3 end)
        {
            var origin = ActiveInteractor.curveOrigin;
            end = origin.position + origin.forward * range; index = -1;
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
            if (found != null) index = System.Array.IndexOf(piles, found.GetComponentInParent<global::AshPatch>());
            return index >= 0;
        }
        public void Use(AbuDemoTool tool)
        {
            if (!Active || Time.unscaledTime < nextUse) return;
            nextUse = Time.unscaledTime + .12f;
            if (!Target(out int i, out _)) { feedback = "Dekati dan arahkan ray ke abu yang dapat dibersihkan."; return; }
            var ash = piles[i];
            if (tool.kind == AbuDemoTool.Kind.WateringCan) { TryWet(ash); return; }
            if (ash.state == global::AshPatch.AshState.Dry)
            {
                feedback = "Jangan menyapu abu kering. Basahi dahulu.";
                session.Say(feedback);
                return;
            }
            if (Phase == CleaningPhase.Watering)
            {
                feedback = "Basahi seluruh 12 abu sebelum menyapu.";
                session.Say(feedback);
                return;
            }
            if (ash.state == global::AshPatch.AshState.Wet && !sweeping[i]) StartCoroutine(Sweep(i));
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
            ash.Clean();
            pileTargets[i].enabled = false;
            feedback = Cleaned == Total ? "Seluruh area berhasil dibersihkan" : "Abu dibersihkan. Lanjutkan ke petak berikutnya.";
            if (Cleaned == Total)
            {
                // Near-Far blocks UI while holding an interactable. Release through XRI
                // so the existing pointer can immediately operate the restart button.
                foreach (var tool in tools) tool.ReleaseForUI();
                Equipped = null;
                session.Say(feedback);
            }
        }
        private void OnDisable()
        {
            toggle?.Disable();
            pendingToggle = false;
            if (aimLine != null) aimLine.enabled = false;
            if (toolContainer != null) toolContainer.SetActive(false);
            if (instructionPanel != null) instructionPanel.SetActive(false);
            if (completionPanel != null) completionPanel.SetActive(false);
            if (pileTargets != null) foreach (var c in pileTargets) if (c != null) c.enabled = false;
        }
        private void OnDestroy() { toggle?.Dispose(); }
    }
}
