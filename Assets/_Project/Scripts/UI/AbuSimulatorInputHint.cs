using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>Read-only feedback about native simulator selection and XR hover, not a second input system.</summary>
    public sealed class AbuSimulatorInputHint : MonoBehaviour
    {
        public AbuSession session;
        public XRDeviceSimulator simulator;
        public NearFarInteractor leftInteractor;
        public NearFarInteractor rightInteractor;
        public Button startButton;
        public Text statusText;
        private float nextRefresh;

        private void Update()
        {
            if (statusText == null || session == null || session.Phase != GamePhase.Menu
                || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .05f;
            if (simulator == null || !simulator.isActiveAndEnabled)
            {
                Set("VR: arahkan controller ke MULAI, lalu tekan trigger.", new Color(.6f, .9f, 1));
                return;
            }
            bool left = simulator.manipulatingLeftController;
            bool right = simulator.manipulatingRightController;
            if (!left && !right)
            {
                Set("Fokus tab GAME, lalu tahan SPACE (kanan) / SHIFT kiri (kiri).", new Color(.7f, .86f, 1));
                return;
            }
            if (left && right)
            {
                Set("DUA TANGAN AKTIF: tekan U, lalu tahan SPACE untuk kanan.", new Color(1, .8f, .35f));
                return;
            }
            var active = right ? rightInteractor : leftInteractor;
            string hand = right ? "KANAN" : "KIRI";
            bool hover = active != null && active.TryGetCurrentUIRaycastResult(out var hit)
                && hit.gameObject != null && startButton != null
                && hit.gameObject.transform.IsChildOf(startButton.transform);
            if (hover)
            {
                Set(hand + " · MULAI SIAP · klik kiri sambil tetap menahan pilihan tangan.", new Color(.4f, 1, .65f));
                return;
            }
            bool control = Keyboard.current != null && Keyboard.current.leftCtrlKey.isPressed;
            bool rotate = simulator.mouseTransformationMode == XRDeviceSimulator.TransformationMode.Rotate || control;
            if (simulator.negateMode) rotate = !rotate;
            Set(hand + (rotate ? " · PUTAR: arahkan ray ke MULAI." : " · GESER: tekan R untuk mode putar/arah."),
                new Color(.7f, .86f, 1));
        }

        private void Set(string message, Color color)
        {
            statusText.text = message;
            statusText.color = color;
        }
    }
}
