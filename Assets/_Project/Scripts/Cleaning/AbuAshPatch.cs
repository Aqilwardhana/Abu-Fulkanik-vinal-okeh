using UnityEngine;

namespace Kelompok7.AbuVulkanik
{
    public sealed class AbuAshPatch : MonoBehaviour
    {
        public AbuSession session;
        public AshZone zone;
        public Renderer surface;
        public Transform visual;
        public Color dryColor = new Color(.56f, .5f, .43f);
        public Color wetColor = new Color(.19f, .22f, .25f);
        [Range(.01f, 1f)] public float removalPerStroke = .36f;
        public bool fadeWithRemaining;
        public float Remaining { get; private set; } = 1f;
        public float Moisture { get; private set; }
        public bool Cleaned => Remaining <= .01f;
        public bool IsOutside => zone == AshZone.Terrace || zone == AshZone.Floor;
        public string State => Cleaned ? "CLEANED" : Moisture >= .3f ? "WET" : "DRY";
        private Vector3 size;
        private bool initialized;
        private bool localSweep;
        private float nextStroke;
        private MaterialPropertyBlock properties;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private static readonly int GltfBaseColor = Shader.PropertyToID("baseColorFactor");

        private void Initialize() { if (initialized) return; size = visual.localScale; properties = new MaterialPropertyBlock(); initialized = true; }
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
            Remaining = Mathf.Max(0, Remaining - removalPerStroke);
            Paint();
            session.CheckProgress();
        }

        public void SetSweptCoverage(float remaining)
        {
            if (!IsOutside || Moisture < .3f || Cleaned) return;
            localSweep = true;
            Remaining = remaining <= .04f ? 0f : Mathf.Min(remaining, Remaining);
            Paint();
        }

        public void ResetPatch()
        {
            Initialize();
            Remaining = 1; Moisture = 0; nextStroke = 0; localSweep = false;
            if (TryGetComponent<AshFloorPlacement>(out var placement)) placement.ResetSweep();
            gameObject.SetActive(true);
            Paint();
        }
        private void Paint()
        {
            if (!initialized) Initialize();
            surface.enabled = !Cleaned;
            var collider = GetComponent<Collider>(); if (collider != null) collider.enabled = !Cleaned;
            // Shrink coverage as well as fading transparent glTF ash; never edit the shared material.
            float coverage = localSweep ? 1f : fadeWithRemaining ? Mathf.Sqrt(Remaining) : Remaining;
            visual.localScale = new Vector3(size.x * Mathf.Max(.05f, coverage), size.y, size.z * Mathf.Max(.05f, coverage));
            Color color = Moisture >= .3f ? wetColor : dryColor;
            if (fadeWithRemaining && !localSweep) color.a *= Remaining;
            surface.GetPropertyBlock(properties);
            var material = surface.sharedMaterial;
            if (material != null)
            {
                if (material.HasProperty(BaseColor)) properties.SetColor(BaseColor, color);
                if (material.HasProperty(ColorProperty)) properties.SetColor(ColorProperty, color);
                if (material.HasProperty(GltfBaseColor)) properties.SetColor(GltfBaseColor, color);
            }
            surface.SetPropertyBlock(properties);
        }
    }
}
