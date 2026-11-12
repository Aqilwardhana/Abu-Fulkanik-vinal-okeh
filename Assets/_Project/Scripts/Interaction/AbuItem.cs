using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Filtering;

namespace Kelompok7.AbuVulkanik
{
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public sealed class AbuItem : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
    {
        public AbuSession session;
        public ItemKind kind;
        public Transform wearAnchor;
        public bool requireWearProximity;
        public float wearDistance = .25f;
        public GameObject itemLabel;
        public Renderer[] gloveHands;
        public Color handColor = new Color(.65f, .43f, .30f);
        public Color gloveColor = new Color(.12f, .40f, .75f);
        public bool IsWorn { get; private set; }
        public XRGrabInteractable Grab { get; private set; }
        private Transform homeParent;
        private Vector3 home;
        private Vector3 homeScale;
        private Vector3 wornScale;
        private Quaternion rotation;
        private Rigidbody body;
        private bool initialized;
        private bool hidePending;
        private bool wearPending;
        private bool equipAttemptedThisGrab;
        private bool originalKinematic;
        private bool originalGravity;
        private float regrabAfter;
        private Renderer[] renderers;
        private bool[] rendererStates;
        public bool canProcess => isActiveAndEnabled;

        // A worn glove must not capture its own controller's near interaction/ray.
        private bool CanInteract(Transform interactor) => !IsWorn || kind != ItemKind.Gloves
            || wearAnchor == null || !interactor.IsChildOf(wearAnchor.parent);
        public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable interactable) => CanInteract(interactor.transform);
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) => CanInteract(interactor.transform);

        private void Awake() { Initialize(); }
        private void OnEnable() { if (initialized) IgnorePlayerCollision(); }
        public void RefreshPlayerCollision() { if (initialized) IgnorePlayerCollision(); }
        private void IgnorePlayerCollision()
        {
            if (kind == ItemKind.Waste || session == null || session.player == null) return;
            var controller = session.player.GetComponent<CharacterController>();
            if (controller == null) return;
            foreach (var collider in GetComponentsInChildren<Collider>(true))
                if (collider.enabled) Physics.IgnoreCollision(collider, controller, true);
        }
        private void Initialize()
        {
            if (initialized) return;
            Grab = GetComponent<XRGrabInteractable>(); body = GetComponent<Rigidbody>();
            homeParent = transform.parent; home = transform.localPosition; rotation = transform.localRotation;
            homeScale = transform.localScale; wornScale = transform.lossyScale;
            originalKinematic = body.isKinematic; originalGravity = body.useGravity;
            renderers = GetComponentsInChildren<Renderer>(true);
            rendererStates = renderers.Select(r => r.enabled).ToArray();
            Grab.activated.AddListener(Use);
            Grab.selectEntered.AddListener(OnGrab);
            Grab.selectExited.AddListener(OnRelease);
            Grab.hoverFilters.Add(this); Grab.selectFilters.Add(this);
            initialized = true;
            IgnorePlayerCollision();
        }

        private void Use(ActivateEventArgs args)
        {
            TryEquipHeld(false);
        }

        public bool IsHeldBy(Transform controller) => controller != null && Grab != null && Grab.isSelected
            && Grab.interactorsSelecting.Any(i => i.transform.IsChildOf(controller));

        public bool TryEquipHeld(bool ignoreProximity)
        {
            if (Grab == null || !Grab.isSelected || IsWorn || wearPending || hidePending || equipAttemptedThisGrab
                || !session.CanAct || session.Phase != GamePhase.PPE) return false;
            bool correct = kind == ItemKind.Mask || kind == ItemKind.Goggles || kind == ItemKind.Gloves;
            if (!ignoreProximity && correct && wearAnchor != null && requireWearProximity
                && Vector3.Distance(transform.position, wearAnchor.position) > wearDistance)
            {
                session.Say("Simulator: genggam APD dengan G, lalu tekan F untuk memakai.");
                return false;
            }
            equipAttemptedThisGrab = true;
            if (session.Equip(this))
            {
                if (wearAnchor != null) wearPending = true;
                else hidePending = true; // Preserve the legacy interaction in other scenes.
                return true;
            }
            return false;
        }

        private void OnGrab(SelectEnterEventArgs args)
        {
            equipAttemptedThisGrab = false;
            if (!IsWorn) return;
            IsWorn = false;
            transform.SetParent(homeParent, true);
            body.isKinematic = originalKinematic; body.useGravity = originalGravity;
            RestoreVisuals();
            session.Unequip(this);
        }

        private void OnRelease(SelectExitEventArgs args)
        {
            if (IsWorn) return;
            // XRI may have captured the worn (kinematic) state before OnGrab detached the item.
            body.isKinematic = originalKinematic;
            body.useGravity = originalGravity;
        }

        private void Wear()
        {
            wearPending = false;
            if (Grab.interactionManager != null)
                foreach (var hand in Grab.interactorsSelecting.ToArray()) Grab.interactionManager.SelectExit(hand, Grab);
            if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
            body.isKinematic = true; body.useGravity = false;
            transform.SetParent(wearAnchor, false);
            transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity; transform.localScale = wornScale;
            IsWorn = true; regrabAfter = Time.time + .35f; Grab.enabled = false;
            if (itemLabel != null) itemLabel.SetActive(false);
            if (kind == ItemKind.Gloves)
            {
                foreach (var renderer in renderers) renderer.enabled = false;
                PaintHands(gloveColor);
            }
        }

        private void PaintHands(Color color)
        {
            if (gloveHands == null) return;
            foreach (var renderer in gloveHands)
            {
                if (renderer == null) continue;
                var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", color); block.SetColor("_Color", color); renderer.SetPropertyBlock(block);
            }
        }

        private void RestoreVisuals()
        {
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = rendererStates[i];
            if (itemLabel != null) itemLabel.SetActive(true);
            if (kind == ItemKind.Gloves) PaintHands(handColor);
        }

        private void LateUpdate()
        {
            if (hidePending) { hidePending = false; gameObject.SetActive(false); return; }
            if (wearPending) { Wear(); return; }
            if (IsWorn) { Grab.enabled = session.Phase == GamePhase.PPE && Time.time >= regrabAfter; return; }
            if (!Grab.isSelected && (transform.localPosition.y < home.y - .25f || Vector3.Distance(transform.localPosition, home) > 2f)) ReturnHome();
        }

        public void ReturnHome()
        {
            Initialize();
            if (Grab.isSelected && Grab.interactionManager != null)
                foreach (var hand in Grab.interactorsSelecting.ToArray()) Grab.interactionManager.SelectExit(hand, Grab);
            if (IsWorn) session.Unequip(this);
            IsWorn = wearPending = equipAttemptedThisGrab = false; Grab.enabled = true;
            transform.SetParent(homeParent, true);
            body.isKinematic = originalKinematic; body.useGravity = originalGravity;
            RestoreVisuals();
            if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
            transform.localScale = homeScale;
            transform.SetLocalPositionAndRotation(home, rotation);
        }

        public void ResetItem() { Initialize(); hidePending = false; gameObject.SetActive(true); ReturnHome(); }
        public void Consume() { gameObject.SetActive(false); }
    }
}
