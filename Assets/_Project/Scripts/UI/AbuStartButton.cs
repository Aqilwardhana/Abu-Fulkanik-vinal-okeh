using UnityEngine;
using UnityEngine.EventSystems;

namespace Kelompok7.AbuVulkanik
{
    /// <summary>World-space uGUI Start button, driven by the XR UI Input Module.</summary>
    public sealed class AbuStartButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public AbuSession session;
        public int HoverCount { get; private set; }
        public int PointerClickCount { get; private set; }
        public int StartRequests { get; private set; }

        public void OnPointerEnter(PointerEventData eventData) { HoverCount++; }
        public void OnPointerClick(PointerEventData eventData) { PointerClickCount++; }

        // Connected as a persistent Button.onClick listener in the scene.
        public void StartGame()
        {
            if (session == null || session.Phase != GamePhase.Menu) return;
            StartRequests++;
            session.Request(GameCommand.Start);
        }
    }
}
