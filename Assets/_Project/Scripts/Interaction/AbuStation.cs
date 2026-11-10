using UnityEngine;

namespace Kelompok7.AbuVulkanik
{
    public sealed class AbuStation : MonoBehaviour
    {
        public enum StationKind { Bag, WrongContainer, WaterBowl, Electronics }
        public AbuSession session;
        public StationKind kind;
        private readonly Collider[] buffer = new Collider[24];
        private float nextTick;
        private void Update()
        {
            if (!session.CanAct || session.Phase != GamePhase.Waste || (kind != StationKind.Bag && kind != StationKind.WrongContainer) || Time.time < nextTick) return;
            nextTick = Time.time + .15f;
            int count = Physics.OverlapSphereNonAlloc(transform.position, .2f, buffer, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var item = buffer[i].GetComponentInParent<AbuItem>();
                if (item != null && item.kind == ItemKind.Waste && item.Grab != null && !item.Grab.isSelected)
                    if (session.Deposit(item, kind == StationKind.Bag)) item.Consume();
            }
        }
    }
}
