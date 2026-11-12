using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>Seated tracking, with optional collision-based exploration of the living room.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class AbuSeatedPlayer : MonoBehaviour
    {
        private XRDeviceSimulator simulator;
        public AbuSession session;
        public bool enableRoomExploration;
        private ContinuousMoveProvider moveProvider;
        public bool RoomExplorationActive => enableRoomExploration && session != null && session.Phase == GamePhase.PPE && session.CanAct;
        private void Start()
        {
            foreach (var provider in GetComponentsInChildren<LocomotionProvider>(true)) provider.enabled = false;
            moveProvider = GetComponentInChildren<ContinuousMoveProvider>(true);
            simulator = FindFirstObjectByType<XRDeviceSimulator>();
        }

        private void Update()
        {
            if (moveProvider != null) moveProvider.enabled = RoomExplorationActive;
            if (simulator == null || !simulator.isActiveAndEnabled) return;
            // Desktop pointer motion must not turn the seated camera without an explicit selector.
            bool selected = simulator.manipulatingLeftDevice || simulator.manipulatingRightDevice
                || (simulator.manipulateHeadAction != null && simulator.manipulateHeadAction.action.IsPressed());
            SetEnabled(simulator.mouseDeltaAction, selected);
            SetEnabled(simulator.mouseScrollAction, selected);
            // In the room, WASD belongs to the existing XRI move provider, not device translation.
            SetEnabled(simulator.keyboardXTranslateAction, selected && !RoomExplorationActive);
            SetEnabled(simulator.keyboardYTranslateAction, selected && !RoomExplorationActive);
            SetEnabled(simulator.keyboardZTranslateAction, selected && !RoomExplorationActive);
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
