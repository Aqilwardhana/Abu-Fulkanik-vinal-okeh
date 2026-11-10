using System;
using UnityEngine;

namespace Kelompok7.AbuVulkanik
{
    public enum GamePhase { Menu, PPE, Outside, Inside, Waste, Results }
    public enum ItemKind { Mask, Goggles, Gloves, ClothMask, Sunglasses, Waste }
    public enum ToolKind { Sprayer, Broom, Cloth }
    public enum AshZone { Terrace, Floor, Furniture, Electronics }
    public enum GameCommand { Start, ValidatePPE, Pause, Resume, Retry, Menu, PowerOff, SealBag, Wash, Calibrate, ReduceEffects }

    [CreateAssetMenu(menuName = "Kelompok 7/Aturan Abu Vulkanik")]
    public sealed class AbuGameRules : ScriptableObject
    {
        [Serializable]
        public struct Penalty
        {
            public string code;
            public int points;
            public int cap;
            public Penalty(string code, int points, int cap) { this.code = code; this.points = points; this.cap = cap; }
        }

        public float washSeconds = 5f;
        public float electricalRecoverySeconds = 8f;
        public int goldSafety = 85;
        public float goldCleanliness = 90f;
        public float goldSeconds = 300f;
        public int silverSafety = 70;
        public float silverCleanliness = 75f;
        public int bronzeSafety = 50;
        public float bronzeCleanliness = 60f;
        public Penalty[] penalties = {
            new Penalty("P-01", 15, 15), new Penalty("P-02", 25, 25),
            new Penalty("P-03", 10, 10), new Penalty("P-04", 10, 10),
            new Penalty("P-06", 10, 30), new Penalty("P-10", 25, 25),
            new Penalty("P-10-T", 10, 10), new Penalty("P-12", 8, 8),
            new Penalty("P-13", 8, 8)
        };

        public Penalty Find(string code)
        {
            foreach (var penalty in penalties) if (penalty.code == code) return penalty;
            return new Penalty(code, 0, 0);
        }

        public string Rating(int safety, float clean, float seconds)
        {
            if (safety >= goldSafety && clean >= goldCleanliness && seconds <= goldSeconds) return "SIAGA EMAS";
            if (safety >= silverSafety && clean >= silverCleanliness) return "SIAGA PERAK";
            if (safety >= bronzeSafety && clean >= bronzeCleanliness) return "SIAGA PERUNGGU";
            return "PERLU LATIHAN";
        }
    }
}
