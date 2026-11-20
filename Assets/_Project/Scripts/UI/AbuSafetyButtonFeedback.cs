using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>Presentation only: leave the existing AbuControl commands and colliders intact.</summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class AbuSafetyButtonFeedback : MonoBehaviour
    {
        public Renderer buttonSurface;
        public Color normalColor = new Color32(41,58,68,255);
        public Color hoverColor = new Color32(227,154,82,255);
        public Color pressedColor = new Color32(166,106,54,255);
        private XRSimpleInteractable interactable;
        private MaterialPropertyBlock properties;

        private void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            properties = new MaterialPropertyBlock();
            interactable.hoverEntered.AddListener(_ => Refresh());
            interactable.hoverExited.AddListener(_ => Refresh());
            interactable.selectEntered.AddListener(_ => Refresh());
            interactable.selectExited.AddListener(_ => Refresh());
            Refresh();
        }

        private void Refresh()
        {
            if (buttonSurface == null) return;
            Color color = interactable.isSelected ? pressedColor : interactable.isHovered ? hoverColor : normalColor;
            buttonSurface.GetPropertyBlock(properties);
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_Color", color);
            buttonSurface.SetPropertyBlock(properties);
        }
    }
}
