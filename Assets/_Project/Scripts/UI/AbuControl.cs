using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Kelompok7.AbuVulkanik
{
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class AbuControl : MonoBehaviour
    {
        public AbuSession session;
        public GameCommand command;
        private XRSimpleInteractable interactable;
        public int UIClickCount { get; private set; }
        public void OnUIClick()
        {
            if (session == null || session.Phase != GamePhase.PPE || !session.CanAct) return;
            UIClickCount++;
            session.Request(command);
        }
        private void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            interactable.selectEntered.AddListener(OnSelect);
        }
        private void OnSelect(SelectEnterEventArgs args)
        {
            if (command != GameCommand.Wash) session.Request(command);
            else if (!session.BagClosed) session.Say("Ikat karung terlebih dahulu, baru cuci tangan.");
        }
        private void Update() { if (command == GameCommand.Wash && interactable.isSelected) session.Wash(Time.deltaTime); }
    }
}
