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
        public XRBaseInputInteractor Owner => owner;
        public bool canProcess => isActiveAndEnabled;
        private XRBaseInputInteractor owner;
        private bool converting, waitForGripRelease;
        private Rigidbody body;
        private Transform homeParent;
        private Vector3 homePosition;
        private Quaternion homeRotation;
        private bool homeCaptured, homeKinematic, homeGravity;
        private bool triggerHeld;
        private bool settleDropPending;

        private void CaptureHome()
        {
            if (homeCaptured) return;
            Grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            homeParent = transform.parent; homePosition = transform.localPosition; homeRotation = transform.localRotation;
            homeKinematic = body.isKinematic; homeGravity = body.useGravity; homeCaptured = true;
        }

        private void Awake()
        {
            CaptureHome();
            Grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            Grab.hoverFilters.Add(this);
            Grab.selectFilters.Add(this);
            Grab.selectEntered.AddListener(Selected);
            Grab.selectExited.AddListener(Released);
            Grab.activated.AddListener(Activated);
            Grab.deactivated.AddListener(_ => triggerHeld = false);
            body.isKinematic = true;
            // Sequential tools must not kick one another across the yard on drop.
            if (demo != null && demo.tools != null)
                foreach (var other in demo.tools)
                    if (other != null && other != this)
                        foreach (var a in GetComponentsInChildren<Collider>(true))
                            foreach (var b in other.GetComponentsInChildren<Collider>(true))
                                Physics.IgnoreCollision(a, b, true);
            if (demo != null && demo.session != null)
            {
                var player = demo.session.player.GetComponent<CharacterController>();
                if (player != null)
                    foreach (var c in GetComponentsInChildren<Collider>(true))
                        Physics.IgnoreCollision(c, player, true);
            }
        }

        private bool Allowed(Transform interactor)
        {
            if (demo == null || !demo.Active ||
                !(interactor.IsChildOf(demo.rightHand) || demo.leftHand != null && interactor.IsChildOf(demo.leftHand))) return false;
            if (waitForGripRelease)
            {
                if (owner != null && owner.selectInput.ReadIsPerformed()) return false;
                waitForGripRelease = false;
            }
            return !demo.OtherToolSelected(this);
        }
        public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) => Allowed(interactor.transform);
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => Allowed(interactor.transform);

        private void Selected(SelectEnterEventArgs args)
        {
            settleDropPending = false;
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
            // XRI can send selectExited while the tool's hierarchy is being disabled.
            settleDropPending = gameObject.activeInHierarchy && enabled;
        }
        private void FixedUpdate()
        {
            if (!settleDropPending) return;
            settleDropPending = false;
            if (Grab.isSelected) return;
            body.isKinematic = homeKinematic;
            if (body.isKinematic) return;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        private void Activated(ActivateEventArgs args)
        {
            triggerHeld = true;
            if (demo != null && demo.Active && Grab.isSelected) demo.Use(this);
        }

        private void Update()
        {
            if (kind == Kind.Broom && Grab.isSelected && demo != null)
                demo.SweepMotion(this, triggerHeld);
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
            settleDropPending = false;
            triggerHeld = false;
            if (owner != null && IsEquipped && owner.isPerformingManualInteraction)
                owner.EndManualInteraction();
            if (demo != null && demo.Equipped == this) demo.Equipped = null;
        }

        public void ResetForSession()
        {
            CaptureHome();
            settleDropPending = false;
            converting = true;
            if (owner != null && owner.isPerformingManualInteraction) owner.EndManualInteraction();
            while (Grab.interactorsSelecting.Count > 0)
                Grab.interactionManager.SelectExit(Grab.interactorsSelecting[0], (IXRSelectInteractable)Grab);
            converting = false;
            body.isKinematic = true;
            transform.SetParent(homeParent, false);
            transform.SetLocalPositionAndRotation(homePosition, homeRotation);
            body.position = transform.position; body.rotation = transform.rotation;
            body.useGravity = homeGravity;
            triggerHeld = false;
            owner = null; waitForGripRelease = false; State = ToolState.Available;
            foreach (var p in GetComponentsInChildren<ParticleSystem>(true))
                p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void ReleaseForUI()
        {
            if (Grab == null) return;
            if (owner != null && owner.isPerformingManualInteraction) owner.EndManualInteraction();
            while (Grab.interactorsSelecting.Count > 0)
                Grab.interactionManager.SelectExit(Grab.interactorsSelecting[0], (IXRSelectInteractable)Grab);
            State = ToolState.Dropped;
            waitForGripRelease = true;
            foreach (var p in GetComponentsInChildren<ParticleSystem>(true))
                p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
