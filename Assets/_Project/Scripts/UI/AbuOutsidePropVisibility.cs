using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>Recoverable presentation-only suppression of the old outdoor tool rack.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(500)]
    public sealed class AbuOutsidePropVisibility : MonoBehaviour
    {
        public AbuSession session;
        public bool hideOutside = true;
        private Renderer[] visuals;
        private Collider[] colliders;
        private Behaviour[] interactions;
        private bool[] visualStates, colliderStates, interactionStates;
        private bool hidden;

        private void OnEnable() { Refresh(); }
        private void LateUpdate() { Refresh(); }

        private void Refresh()
        {
            bool hide = hideOutside && session != null && session.Phase == GamePhase.Outside;
            if (hide == hidden) return;
            if (!hide) { Restore(); return; }
            // Do not cancel a held interaction. The normal PPE -> Outside path holds no tools.
            if (GetComponentsInChildren<XRGrabInteractable>(true).Any(g => g.isSelected)) return;
            visuals = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
            interactions = GetComponentsInChildren<XRGrabInteractable>(true).Cast<Behaviour>()
                .Concat(GetComponentsInChildren<AbuTool>(true))
                .Concat(GetComponentsInChildren<Canvas>(true)).ToArray();
            visualStates = visuals.Select(r => r.enabled).ToArray();
            colliderStates = colliders.Select(c => c.enabled).ToArray();
            interactionStates = interactions.Select(b => b.enabled).ToArray();
            hidden = true;
            foreach (var b in interactions) b.enabled = false;
            foreach (var c in colliders) c.enabled = false;
            foreach (var r in visuals) r.enabled = false;
        }

        private void Restore()
        {
            if (!hidden) return;
            hidden = false;
            for (int i = 0; i < visuals.Length; i++)
                if (visuals[i] != null) visuals[i].enabled = visualStates[i];
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i] != null) colliders[i].enabled = colliderStates[i];
            for (int i = 0; i < interactions.Length; i++)
                if (interactions[i] != null) interactions[i].enabled = interactionStates[i];
        }

        private void OnDisable() { Restore(); }
    }
}
