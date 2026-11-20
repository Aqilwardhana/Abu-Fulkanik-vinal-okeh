using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Kelompok7.AbuVulkanik
{
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public sealed class AbuDemoTool : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
    {
        public enum Kind { WateringCan, Broom }
        public enum ToolState { Available, Grabbed, Equipped, Dropped }
        public AbuTwoPileDemo demo;
        public Kind kind;
        public ToolState State { get; private set; }
        public XRGrabInteractable Grab { get; private set; }
        public bool IsEquipped => State == ToolState.Equipped;
        public bool canProcess => isActiveAndEnabled;
        private XRBaseInputInteractor owner;
        private bool converting, waitForGripRelease;
        private Rigidbody body;
        private Vector3 homePosition;
        private Quaternion homeRotation;
        private bool originalKinematic;
        private bool triggerHeld;
        public Vector3 BroomHead => transform.TransformPoint(0f, -.76f, .05f);

        private void Awake()
        {
            Grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            homePosition = transform.localPosition;
            homeRotation = transform.localRotation;
            originalKinematic = body.isKinematic;
            Grab.hoverFilters.Add(this);
            Grab.selectFilters.Add(this);
            Grab.selectEntered.AddListener(Selected);
            Grab.selectExited.AddListener(Released);
            Grab.activated.AddListener(Activated);
            Grab.deactivated.AddListener(_ => triggerHeld = false);
            if (demo != null && demo.session != null)
            {
                var player = demo.session.player.GetComponent<CharacterController>();
                if (player != null)
                    foreach (var c in GetComponentsInChildren<Collider>(true))
                        Physics.IgnoreCollision(c, player, true);
            }
        }

        private void OnEnable()
        {
            // Keep the authored pose until the player picks up and releases the tool.
            body.isKinematic = true;
            transform.SetLocalPositionAndRotation(homePosition, homeRotation);
            owner = null;
            waitForGripRelease = false;
            State = ToolState.Available;
        }

        private bool Allowed(Transform interactor)
        {
            if (demo == null || !demo.Active || !interactor.IsChildOf(demo.rightHand)) return false;
            if (waitForGripRelease)
            {
                if (demo.rightInteractor.selectInput.ReadIsPerformed()) return false;
                waitForGripRelease = false;
            }
            return !demo.OtherToolSelected(this);
        }
        public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) => Allowed(interactor.transform);
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => Allowed(interactor.transform);

        private void Selected(SelectEnterEventArgs args)
        {
            owner = args.interactorObject as XRBaseInputInteractor;
            if (!converting) State = ToolState.Grabbed;
        }
        private void Released(SelectExitEventArgs args)
        {
            if (converting) return;
            triggerHeld = false;
            State = ToolState.Dropped;
            if (demo != null && demo.Equipped == this) demo.Equipped = null;
            waitForGripRelease = true;
            if (isActiveAndEnabled) StartCoroutine(SettleDrop());
        }
        private IEnumerator SettleDrop()
        {
            yield return new WaitForFixedUpdate();
            if (!Grab.isSelected && isActiveAndEnabled)
            {
                body.isKinematic = originalKinematic;
                if (body.isKinematic) yield break;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }
        private void Activated(ActivateEventArgs args)
        {
            triggerHeld = true;
            if (demo != null && demo.Active && Grab.isSelected) demo.Use(this, true);
        }

        private void Update()
        {
            if (Grab.isSelected && demo != null && (triggerHeld || kind == Kind.Broom))
                demo.Use(this, triggerHeld);
        }

        public void ToggleEquip()
        {
            if (demo == null || !demo.Active || owner == null) return;
            if (IsEquipped)
            {
                State = ToolState.Dropped;
                demo.Equipped = null;
                waitForGripRelease = true;
                if (owner.isPerformingManualInteraction) owner.EndManualInteraction();
                return;
            }
            if (!Grab.isSelected || demo.OtherToolSelected(this) || owner.isPerformingManualInteraction) return;
            // Transfer the existing normal grip selection into XRI's supported manual
            // selection. XRI continues to own attachment, activation, tracking and drop.
            converting = true;
            owner.interactionManager.SelectExit((IXRSelectInteractor)owner, (IXRSelectInteractable)Grab);
            owner.StartManualInteraction((IXRSelectInteractable)Grab);
            converting = false;
            if (Grab.isSelected && owner.isPerformingManualInteraction)
            {
                State = ToolState.Equipped;
                demo.Equipped = this;
            }
        }

        private void OnDisable()
        {
            triggerHeld = false;
            if (owner != null && IsEquipped && owner.isPerformingManualInteraction)
                owner.EndManualInteraction();
            if (demo != null && demo.Equipped == this) demo.Equipped = null;
        }
    }
}
