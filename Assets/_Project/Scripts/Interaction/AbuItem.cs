using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Kelompok7.AbuVulkanik
{
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public sealed class AbuItem : MonoBehaviour
    {
        public AbuSession session;
        public ItemKind kind;
        public XRGrabInteractable Grab { get; private set; }
        private Vector3 home;
        private Quaternion rotation;
        private Rigidbody body;
        private bool initialized;
        private bool hidePending;

        private void Awake() { Initialize(); }
        private void Initialize()
        {
            if (initialized) return;
            Grab = GetComponent<XRGrabInteractable>(); body = GetComponent<Rigidbody>();
            home = transform.localPosition; rotation = transform.localRotation;
            Grab.activated.AddListener(Use);
            initialized = true;
        }

        private void Use(ActivateEventArgs args)
        {
            if (Grab.isSelected && session.Equip(this)) hidePending = true;
        }

        private void LateUpdate()
        {
            if (hidePending) { hidePending = false; gameObject.SetActive(false); return; }
            if (!Grab.isSelected && (transform.localPosition.y < home.y - .25f || Vector3.Distance(transform.localPosition, home) > 2f)) ReturnHome();
        }

        public void ReturnHome()
        {
            Initialize();
            if (Grab.isSelected && Grab.interactionManager != null)
                foreach (var hand in Grab.interactorsSelecting.ToArray()) Grab.interactionManager.SelectExit(hand, Grab);
            body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
            transform.SetLocalPositionAndRotation(home, rotation);
        }

        public void ResetItem() { Initialize(); hidePending = false; gameObject.SetActive(true); ReturnHome(); }
        public void Consume() { gameObject.SetActive(false); }
    }
}
