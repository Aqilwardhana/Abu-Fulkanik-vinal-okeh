using UnityEngine;

namespace Kelompok7.AbuVulkanik
{
    public sealed class AbuAshPatch : MonoBehaviour
    {
        public AbuSession session;
        public AshZone zone;
        public Renderer surface;
        public Transform visual;
        public float Remaining { get; private set; } = 1f;
        public float Moisture { get; private set; }
        public bool Cleaned => Remaining <= .01f;
        public bool IsOutside => zone == AshZone.Terrace || zone == AshZone.Floor;
        public string State => Cleaned ? "CLEANED" : Moisture >= .3f ? "WET" : "DRY";
        private Vector3 size;
        private bool initialized;
        private float nextStroke;

        private void Initialize() { if (initialized) return; size = visual.localScale; initialized = true; }
        private void Awake() { Initialize(); Paint(); }
        public void Spray(float seconds)
        {
            if (!session.CanAct || Cleaned) return;
            if (!IsOutside) { if (zone == AshZone.Electronics) session.TripElectronics(); return; }
            if (session.Phase != GamePhase.Outside) return;
            Moisture = Mathf.Min(.7f, Moisture + seconds * 1.2f);
            Paint();
        }

        public void Stroke(ToolKind tool, bool damp)
        {
            if (!session.CanAct || Cleaned || Time.time < nextStroke) return;
            if (IsOutside && session.Phase != GamePhase.Outside || !IsOutside && session.Phase != GamePhase.Inside) return;
            nextStroke = Time.time + .22f;
            if (IsOutside)
            {
                if (tool != ToolKind.Broom) return;
                if (Moisture < .3f) { session.Warn("P-06", "Sapu kering menerbangkan abu. Hentikan sapu dan basahi petak abu tipis terlebih dahulu."); return; }
            }
            else
            {
                if (tool != ToolKind.Cloth) return;
                if (!damp) { session.Warn("P-12", "Lap masih kering. Celup ke mangkuk air agar sedikit lembap, tidak menetes."); return; }
                if (zone == AshZone.Electronics && (!session.PowerOff || session.ElectricalHazard))
                { session.Say("Hentikan pekerjaan elektronik. Putuskan sumber listrik dengan tombol MCB MATI terlebih dahulu."); return; }
                Moisture = .5f;
            }
            Remaining = Mathf.Max(0, Remaining - .36f);
            Paint();
            session.CheckProgress();
        }

        public void ResetPatch() { Initialize(); Remaining = 1; Moisture = 0; nextStroke = 0; gameObject.SetActive(true); Paint(); }
        private void Paint()
        {
            if (!initialized) Initialize();
            surface.enabled = !Cleaned;
            var collider = GetComponent<Collider>(); if (collider != null) collider.enabled = !Cleaned;
            visual.localScale = new Vector3(size.x * Mathf.Max(.05f, Remaining), size.y, size.z * Mathf.Max(.05f, Remaining));
            AbuSession.SetColor(surface, Moisture >= .3f ? new Color(.19f, .22f, .25f) : new Color(.56f, .5f, .43f));
        }
    }
}
