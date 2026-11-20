using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Unity.XR.CoreUtils;

namespace Kelompok7.AbuVulkanik
{
    public sealed class AbuSession : MonoBehaviour
    {
        public AbuGameRules rules;
        public GameObject[] stageRoots;
        public GameObject toolRack;
        public XROrigin player;
        public AbuFeedback feedback;
        public AbuHud hud;
        public AbuLocationTransition locations;
        public Renderer electronicScreen;
        public Renderer bagSeal;
        public GamePhase Phase { get; private set; } = GamePhase.Menu;
        public bool Paused { get; private set; }
        public int Safety { get; private set; } = 100;
        public float Elapsed { get; private set; }
        public bool MaskOn { get; private set; }
        public bool GogglesOn { get; private set; }
        public bool GlovesOn { get; private set; }
        public bool PowerOff { get; private set; }
        public bool ElectricalHazard { get; private set; }
        public bool BagClosed { get; private set; }
        public float WashProgress { get; private set; }
        public int Deposited => deposited.Count;
        public bool CanAct => !Paused && (locations == null || !locations.IsTransitioning) && Phase >= GamePhase.PPE && Phase <= GamePhase.Waste;
        public bool ReduceEffects { get; private set; } = true;
        public string LastFeedback { get; private set; } = "Pak Relawan: Duduk nyaman. Bacalah petunjuk, lalu mulai.";
        public IReadOnlyList<string> Mistakes => mistakes;
        private AbuItem[] items;
        private AbuAshPatch[] patches;
        internal AbuTwoPileDemo OutdoorAsh { get; set; }
        private AbuTool[] tools;
        private readonly HashSet<int> deposited = new HashSet<int>();
        private readonly Dictionary<string, int> deducted = new Dictionary<string, int>();
        private readonly Dictionary<string, float> cooldowns = new Dictionary<string, float>();
        private readonly List<string> mistakes = new List<string>();
        private GameCommand? pending;
        private float electricalTimer;
        private bool electricalTimedOut;
        private float advanceAt = -1f;
        private Color screenColor;

        private void Start()
        {
            items = GetComponentsInChildren<AbuItem>(true);
            patches = GetComponentsInChildren<AbuAshPatch>(true);
            tools = GetComponentsInChildren<AbuTool>(true);
            if (electronicScreen != null) screenColor = electronicScreen.sharedMaterial.color;
            ResetSession(false);
        }

        private void Update()
        {
            if (!CanAct) return;
            Elapsed += Time.deltaTime;
            if (ElectricalHazard)
            {
                electricalTimer += Time.deltaTime;
                if (!electricalTimedOut && electricalTimer >= rules.electricalRecoverySeconds)
                {
                    electricalTimedOut = true;
                    Warn("P-10-T", "Terlambat memutus listrik. Tekan MCB MATI sekarang; sesi tetap dapat dilanjutkan.", true);
                }
            }
            if (advanceAt > 0 && Time.time >= advanceAt)
            {
                advanceAt = -1;
                if (Phase == GamePhase.Outside) SetPhase(GamePhase.Inside);
                else if (Phase == GamePhase.Inside) SetPhase(GamePhase.Waste);
            }
        }

        private void LateUpdate()
        {
            if (!pending.HasValue) return;
            var command = pending.Value;
            pending = null;
            Execute(command);
        }

        public void Request(GameCommand command) { if (locations == null || !locations.IsTransitioning) pending = command; }

        private void Execute(GameCommand command)
        {
            if (command == GameCommand.Menu) { ResetSession(false); return; }
            if (command == GameCommand.Retry || command == GameCommand.Start) { ResetSession(true); return; }
            if (command == GameCommand.Pause) { if (Phase > GamePhase.Menu && Phase < GamePhase.Results) { Paused = true; feedback.Calm(); } return; }
            if (command == GameCommand.Resume) { Paused = false; return; }
            if (command == GameCommand.ReduceEffects) { ReduceEffects = !ReduceEffects; Say("Kurangi efek: " + (ReduceEffects ? "AKTIF" : "NONAKTIF")); return; }
            if (command == GameCommand.Calibrate)
            {
                // Device tracking: adjust only the floor offset; never force camera rotation.
                player.CameraYOffset = 1.15f;
                Say("Tinggi pandang duduk diatur. Berpindah lokasi melalui transisi; tidak perlu berjalan.");
                return;
            }
            if (!CanAct) return;
            if (command == GameCommand.ValidatePPE && Phase == GamePhase.PPE)
            {
                if (!MaskOn) { Warn("P-02", "N95 belum dipakai. Genggam N95 dengan G, lalu tekan F."); return; }
                if (!GogglesOn) { Warn("P-03", "Mata belum terlindungi. Gunakan goggles tertutup."); return; }
                if (!GlovesOn) { Warn("P-04", "Tangan belum terlindungi. Kenakan sarung tangan."); return; }
                SetPhase(GamePhase.Outside);
            }
            if (command == GameCommand.PowerOff && Phase == GamePhase.Inside)
            {
                PowerOff = true; ElectricalHazard = false;
                SetColor(electronicScreen, new Color(.08f, .12f, .14f));
                feedback.Calm();
                Say("Listrik diputus. Gunakan lap lembap yang hampir kering pada bodi perangkat, bukan semprotan air.");
                CheckProgress();
            }
            if (command == GameCommand.SealBag && Phase == GamePhase.Waste)
            {
                if (Deposited < 3) { Say("Masukkan ketiga bungkusan abu basah ke mulut karung, lalu lepaskan genggaman."); return; }
                BagClosed = true;
                SetColor(bagSeal, new Color(.15f, .8f, .3f));
                Say("Karung ditutup dan diikat. Sekarang tahan tombol CUCI TANGAN selama 5 detik.");
            }
        }

        public bool Equip(AbuItem item)
        {
            if (!CanAct || Phase != GamePhase.PPE) return false;
            switch (item.kind)
            {
                case ItemKind.Mask: MaskOn = true; break;
                case ItemKind.Goggles: GogglesOn = true; break;
                case ItemKind.Gloves: GlovesOn = true; break;
                case ItemKind.ClothMask: Warn("P-01", "Masker kain tidak cukup untuk abu halus. Pilih N95/FFP2."); return false;
                case ItemKind.Sunglasses: Warn("P-03", "Kacamata hitam tidak menutup sisi mata. Pilih goggles tertutup."); return false;
                default: return false;
            }
            Say(item.name + " dikenakan.");
            return true;
        }

        public void Unequip(AbuItem item)
        {
            switch (item.kind)
            {
                case ItemKind.Mask: MaskOn = false; break;
                case ItemKind.Goggles: GogglesOn = false; break;
                case ItemKind.Gloves: GlovesOn = false; break;
                default: return;
            }
            if (Phase == GamePhase.PPE) Say(item.name + " dilepas. Genggam dan tekan F untuk memakai lagi.");
        }

        public void TripElectronics()
        {
            if (!CanAct || Phase != GamePhase.Inside || ElectricalHazard) return;
            ElectricalHazard = true; PowerOff = false; electricalTimer = 0; electricalTimedOut = false;
            SetColor(electronicScreen, new Color(.9f, .08f, .05f));
            Warn("P-10", "BAHAYA LISTRIK! Jangan semprot elektronik. Tekan MCB MATI di kanan untuk memulihkan keadaan.", true);
        }

        public bool Deposit(AbuItem item, bool correctContainer)
        {
            if (!CanAct || Phase != GamePhase.Waste || item.kind != ItemKind.Waste || item.Grab.isSelected) return false;
            if (!correctContainer) { Warn("P-13", "Ember terbuka menyebarkan abu kembali. Gunakan karung tebal yang dapat ditutup."); item.ReturnHome(); return false; }
            if (!deposited.Add(item.GetInstanceID())) return false;
            Say("Limbah aman: " + Deposited + "/3. " + (Deposited == 3 ? "Sekarang tutup/ikat karung." : "Masukkan bungkusan berikutnya."));
            return true;
        }

        public void Wash(float seconds)
        {
            if (!CanAct || Phase != GamePhase.Waste) return;
            if (!BagClosed) { Say("Selesaikan pengumpulan dan ikat karung terlebih dahulu. Jangan tinggalkan limbah terbuka."); return; }
            WashProgress = Mathf.Min(rules.washSeconds, WashProgress + seconds);
            if (WashProgress >= rules.washSeconds) SetPhase(GamePhase.Results);
        }

        public void CheckProgress()
        {
            if (advanceAt > 0) return;
            bool complete = Phase == GamePhase.Outside
                ? patches.Where(p => p.IsOutside).All(p => p.Cleaned) &&
                    (OutdoorAsh == null || OutdoorAsh.Cleaned == OutdoorAsh.TargetCount)
                : Phase == GamePhase.Inside && PowerOff && !ElectricalHazard && patches.Where(p => !p.IsOutside).All(p => p.Cleaned);
            if (!complete) return;
            Say(Phase == GamePhase.Outside ? "Teras bersih. Berikutnya bersihkan perabot di dalam ruangan." : "Perabot dan elektronik aman. Sekarang kumpulkan limbah.");
            advanceAt = Time.time + 1.2f;
        }

        public float Cleanliness
        {
            get
            {
                if (patches == null) return 0;
                float result = 0;
                float[] weights = { .35f, .25f, .25f, .15f };
                for (int z = 0; z < 4; z++)
                {
                    if (z <= (int)AshZone.Floor && OutdoorAsh != null && OutdoorAsh.TargetCount > 0)
                    {
                        result += weights[z] * OutdoorAsh.CleanFraction;
                        continue;
                    }
                    var zone = patches.Where(p => (int)p.zone == z).ToArray();
                    if (zone.Length > 0) result += weights[z] * zone.Average(p => 1f - p.Remaining);
                }
                return Mathf.Clamp(result * 100f, 0, 100);
            }
        }

        public void Warn(string code, string message, bool electrical = false)
        {
            if (cooldowns.TryGetValue(code, out float next) && Time.time < next) return;
            cooldowns[code] = Time.time + 3;
            var rule = rules.Find(code);
            deducted.TryGetValue(code, out int previous);
            int points = Mathf.Min(rule.points, Mathf.Max(0, rule.cap - previous));
            deducted[code] = previous + points;
            Safety = Mathf.Clamp(Safety - points, 0, 100);
            mistakes.Add(code + " (-" + points + "): " + message);
            Say(message + (points > 0 ? "  Keselamatan -" + points : ""));
            feedback.Warn(electrical, ReduceEffects);
        }

        public void Say(string message) { LastFeedback = "Pak Relawan: " + message; }
        public static string Mark(bool value) { return value ? "OK" : "--"; }
        public string Rating => rules.Rating(Safety, Cleanliness, Elapsed);

        private void SetPhase(GamePhase phase)
        {
            if (locations != null) locations.Travel(phase, () => ApplyPhase(phase));
            else ApplyPhase(phase);
        }

        private void ApplyPhase(GamePhase phase)
        {
            Phase = phase; advanceAt = -1; Paused = false;
            for (int i = 0; i < stageRoots.Length; i++) stageRoots[i].SetActive((int)phase == i + 1);
            toolRack.SetActive(phase == GamePhase.Outside || phase == GamePhase.Inside);
            foreach (var tool in tools) tool.gameObject.SetActive(tool.kind == ToolKind.Sprayer || (tool.kind == ToolKind.Broom ? phase == GamePhase.Outside : phase == GamePhase.Inside));
            if (phase == GamePhase.PPE) Say("Genggam APD dengan G, lalu tekan F. Genggam APD terpasang untuk melepasnya.");
            if (phase == GamePhase.Outside) Say("Tiba di halaman depan. Basahi petak abu, lalu bersihkan dengan sapu.");
            if (phase == GamePhase.Inside) Say("Matikan listrik di MCB. Celup ujung lap ke mangkuk air, lalu usap abu pada meja dan perangkat. Jangan semprot elektronik.");
            if (phase == GamePhase.Waste) Say("Abu telah dikumpulkan menjadi 3 bungkusan basah. Genggam dan lepaskan ke karung, ikat, lalu cuci tangan.");
            if (phase == GamePhase.Results) { feedback.Calm(); Say("Sesi selesai. Terapkan urutan APD - basahi - bersihkan - limbah tertutup - cuci tangan. Ini simulasi edukasi, bukan instruksi klinis."); }
            hud.Refresh();
        }

        private void ResetSession(bool start)
        {
            Phase = GamePhase.Menu; Paused = false; advanceAt = -1;
            feedback.Calm();
            foreach (var item in items) item.ResetItem();
            foreach (var tool in tools) tool.ResetTool();
            foreach (var patch in patches) patch.ResetPatch();
            Safety = 100; Elapsed = 0; MaskOn = GogglesOn = GlovesOn = false;
            PowerOff = ElectricalHazard = BagClosed = false; WashProgress = 0;
            deposited.Clear(); deducted.Clear(); cooldowns.Clear(); mistakes.Clear();
            SetColor(electronicScreen, screenColor); SetColor(bagSeal, new Color(.75f, .22f, .1f));
            SetPhase(start ? GamePhase.PPE : GamePhase.Menu);
            if (!start) Say("Selamat datang. Ini simulasi edukasi, bukan pengganti arahan resmi petugas. Duduk nyaman dan berhenti bila tidak nyaman.");
        }

        public static void SetColor(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color); block.SetColor("_Color", color); renderer.SetPropertyBlock(block);
        }
    }
}
