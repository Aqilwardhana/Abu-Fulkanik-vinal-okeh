using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

/// <summary>
/// Prevents a simulated thumbstick from retaining movement after the keyboard
/// hand selector is released. Only affects the assigned simulator test rig.
/// Movement/collision/gravity are still handled by the official XRI provider.
/// </summary>
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public sealed class SimulatorLocomotionSafety : MonoBehaviour
{
    [SerializeField] private XRDeviceSimulator simulator;
    [SerializeField] private ContinuousMoveProvider moveProvider;

    private XRInputValueReader<Vector2> leftInput;
    private XRInputValueReader<Vector2> rightInput;
    private XRInputValueReader.InputSourceMode leftMode;
    private XRInputValueReader.InputSourceMode rightMode;
    private bool overridingInput;

    private void Update()
    {
        if (simulator == null || moveProvider == null || !simulator.isActiveAndEnabled)
        {
            RestoreInput();
            return;
        }

        if (!overridingInput)
        {
            leftInput = moveProvider.leftHandMoveInput;
            rightInput = moveProvider.rightHandMoveInput;
            if (leftInput == null || rightInput == null)
                return;

            leftMode = leftInput.inputSourceMode;
            rightMode = rightInput.inputSourceMode;
            leftInput.inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue;
            rightInput.inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue;
            overridingInput = true;
        }

        bool handSelected = simulator.manipulatingLeftController || simulator.manipulatingRightController;
        bool thumbstickMode = (simulator.axis2DTargets & XRDeviceSimulator.Axis2DTargets.Primary2DAxis) != 0;
        var action = simulator.axis2DAction != null ? simulator.axis2DAction.action : null;
        Vector2 movement = handSelected && thumbstickMode && action != null && action.enabled
            ? action.ReadValue<Vector2>()
            : Vector2.zero;

        // Feed a single vector, even if both hands are selected, to avoid doubled speed.
        leftInput.manualValue = movement;
        rightInput.manualValue = Vector2.zero;
    }

    private void OnDisable()
    {
        RestoreInput();
    }

    private void RestoreInput()
    {
        if (!overridingInput)
            return;

        leftInput.manualValue = Vector2.zero;
        rightInput.manualValue = Vector2.zero;
        leftInput.inputSourceMode = leftMode;
        rightInput.inputSourceMode = rightMode;
        overridingInput = false;
    }
}
