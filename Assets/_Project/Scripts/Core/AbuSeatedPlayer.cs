using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>PRD task-focus seated mode: tasks move between stages, never the camera.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class AbuSeatedPlayer : MonoBehaviour
    {
        private XRDeviceSimulator simulator;
        private void Start()
        {
            foreach (var provider in GetComponentsInChildren<LocomotionProvider>(true)) provider.enabled = false;
            simulator = FindFirstObjectByType<XRDeviceSimulator>();
        }

        private void Update()
        {
            if (simulator == null || !simulator.isActiveAndEnabled) return;
            // Desktop pointer motion must not turn the seated camera without an explicit selector.
            bool selected = simulator.manipulatingLeftDevice || simulator.manipulatingRightDevice
                || (simulator.manipulateHeadAction != null && simulator.manipulateHeadAction.action.IsPressed());
            SetEnabled(simulator.mouseDeltaAction, selected);
            SetEnabled(simulator.mouseScrollAction, selected);
            SetEnabled(simulator.keyboardXTranslateAction, selected);
            SetEnabled(simulator.keyboardYTranslateAction, selected);
            SetEnabled(simulator.keyboardZTranslateAction, selected);
        }

        private static void SetEnabled(InputActionReference reference, bool enabled)
        {
            if (reference == null || reference.action == null || reference.action.enabled == enabled) return;
            if (enabled) reference.action.Enable(); else reference.action.Disable();
        }

        private void OnDisable()
        {
            if (simulator == null) return;
            SetEnabled(simulator.mouseDeltaAction, true); SetEnabled(simulator.mouseScrollAction, true);
            SetEnabled(simulator.keyboardXTranslateAction, true); SetEnabled(simulator.keyboardYTranslateAction, true);
            SetEnabled(simulator.keyboardZTranslateAction, true);
        }
    }
}
