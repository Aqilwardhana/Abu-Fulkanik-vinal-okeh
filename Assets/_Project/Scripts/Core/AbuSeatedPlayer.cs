using UnityEngine;
using System.Linq;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>Seated tracking and collision-based exploration of the room and courtyard.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class AbuSeatedPlayer : MonoBehaviour
    {
        private XRDeviceSimulator simulator;
        public AbuSession session;
        public bool enableRoomExploration;
        private ContinuousMoveProvider moveProvider;
        private InputAction equipHeldAction;
        private Transform leftController;
        private Transform rightController;
        private XRBaseInteractor[] interactors;
        public bool RoomExplorationActive => enableRoomExploration && session != null
            && (session.Phase == GamePhase.PPE || session.Phase == GamePhase.Outside) && session.CanAct;
        private void OnEnable()
        {
            if (equipHeldAction == null)
            {
                equipHeldAction = new InputAction("Equip Held PPE", InputActionType.Button, "<Keyboard>/f");
                equipHeldAction.performed += EquipHeld;
            }
            equipHeldAction.Enable();
        }
        private void Start()
        {
            foreach (var provider in GetComponentsInChildren<LocomotionProvider>(true)) provider.enabled = false;
            moveProvider = GetComponentInChildren<ContinuousMoveProvider>(true);
            simulator = FindFirstObjectByType<XRDeviceSimulator>();
            leftController = GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Left Controller");
            rightController = GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Right Controller");
            interactors = GetComponentsInChildren<XRBaseInteractor>(true);
        }

        private void EquipHeld(InputAction.CallbackContext context)
        {
            if (session == null || session.Phase != GamePhase.PPE || !session.CanAct) return;
            var held = FindObjectsByType<AbuItem>(FindObjectsSortMode.None).Where(i => i.session == session && !i.IsWorn
                && i.kind != ItemKind.Waste && (i.IsHeldBy(leftController) || i.IsHeldBy(rightController))).ToArray();
            var keyboard = Keyboard.current;
            var preferred = keyboard != null && keyboard.spaceKey.isPressed ? rightController : leftController;
            var item = held.FirstOrDefault(i => i.IsHeldBy(preferred)) ?? held.FirstOrDefault();
            if (item == null) { session.Say("Genggam APD dengan G, lalu tekan F."); return; }
            item.TryEquipHeld(true);
        }

        private void Update()
        {
            if (moveProvider != null) moveProvider.enabled = RoomExplorationActive;
            if (simulator == null || !simulator.isActiveAndEnabled) return;
            // Desktop pointer motion must not turn the seated camera without an explicit selector.
            bool selected = simulator.manipulatingLeftDevice || simulator.manipulatingRightDevice
                || (simulator.manipulateHeadAction != null && simulator.manipulateHeadAction.action.IsPressed());
            // U selects the simulator's native torso/FPS mode. It rotates the simulated
            // head and hands together; RMB still means independent HMD-only look.
            // Never synthesize or write physical XR poses.
            bool simulatedOnly = !InputSystem.devices.Any(d => d.enabled && d is XRHMD && !(d is XRSimulatedHMD));
            bool torso = simulatedOnly && simulator.manipulatingFPS;
            SetEnabled(simulator.mouseDeltaAction, selected || torso);
            SetEnabled(simulator.mouseScrollAction, selected);
            // Native V reset must not teleport a controller holding an interactable.
            if (simulatedOnly)
                SetEnabled(simulator.resetAction, interactors == null || !interactors.Any(i => i != null && i.hasSelection));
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
            if (equipHeldAction != null) equipHeldAction.Disable();
            if (simulator == null) return;
            SetEnabled(simulator.mouseDeltaAction, true); SetEnabled(simulator.mouseScrollAction, true);
            SetEnabled(simulator.resetAction, true);
            SetEnabled(simulator.keyboardXTranslateAction, true); SetEnabled(simulator.keyboardYTranslateAction, true);
            SetEnabled(simulator.keyboardZTranslateAction, true);
        }
        private void OnDestroy() { if (equipHeldAction != null) equipHeldAction.Dispose(); }
    }
}
