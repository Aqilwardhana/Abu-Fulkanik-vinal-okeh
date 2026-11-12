using System.Linq;
using UnityEngine.UI;
using UnityEngine;

namespace Kelompok7.AbuVulkanik
{
    public sealed class AbuHud : MonoBehaviour
    {
        public AbuSession session;
        public Text stageText;
        public Text statsText;
        public Text guideText;
        public Text resultText;
        public GameObject menuPanel;
        public GameObject resultPanel;
        public GameObject pausePanel;
        public GameObject validatePPE;
        public GameObject gameplayPanel;
        public GameObject roomObjectiveHUD;
        public Text roomObjectiveText;
        public Text roomChecklistText;
        public Text roomFeedbackText;
        private float nextRefresh;
        private void Update() { if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + .15f; Refresh(); } }
        public void Refresh()
        {
            if (session == null) return;
            menuPanel.SetActive(session.Phase == GamePhase.Menu && (session.locations == null || !session.locations.IsTransitioning));
            resultPanel.SetActive(session.Phase == GamePhase.Results);
            pausePanel.SetActive(session.Paused);
            bool compactRoom = (session.Phase == GamePhase.PPE || session.Phase == GamePhase.Outside) && roomObjectiveHUD != null;
            if (roomObjectiveHUD != null) roomObjectiveHUD.SetActive(compactRoom && !session.Paused);
            if (gameplayPanel != null)
                gameplayPanel.SetActive(session.Phase != GamePhase.Menu && session.Phase != GamePhase.Results && !session.Paused && !compactRoom);
            validatePPE.SetActive(session.Phase == GamePhase.PPE && !session.Paused);
            string[] names = { "MENU UTAMA", "1 / 4 - PERSIAPAN APD", "2 / 4 - BASAHI LALU SAPU", "3 / 4 - PEMBERSIHAN DALAM RUANG", "4 / 4 - LIMBAH DAN HIGIENITAS", "HASIL SESI" };
            stageText.text = (session.Paused ? "JEDA - " : "") + names[(int)session.Phase];
            statsText.text = "Keselamatan " + session.Safety + "/100     Kebersihan " + session.Cleanliness.ToString("0") + "%     Waktu " + FormatTime(session.Elapsed);
            guideText.text = session.LastFeedback;
            if (compactRoom)
            {
                roomObjectiveText.text = session.Phase == GamePhase.PPE
                    ? "Genggam APD (G), lalu tekan F.\nLengkapi perlengkapan keselamatan."
                    : "Jelajahi halaman depan.\nWASD bergerak; lepaskan untuk berhenti.";
                roomChecklistText.text = "N95 " + AbuSession.Mark(session.MaskOn) + " | Goggles " + AbuSession.Mark(session.GogglesOn)
                    + "\nSarung tangan " + AbuSession.Mark(session.GlovesOn);
                roomFeedbackText.text = session.LastFeedback;
            }
            if (session.Phase == GamePhase.PPE) guideText.text += "\nAPD: N95 " + AbuSession.Mark(session.MaskOn) + " | Goggles " + AbuSession.Mark(session.GogglesOn) + " | Sarung " + AbuSession.Mark(session.GlovesOn);
            if (session.Phase == GamePhase.Waste) guideText.text += "\nLimbah " + session.Deposited + "/3 | Karung " + (session.BagClosed ? "TERIKAT" : "TERBUKA") + " | Cuci tangan " + session.WashProgress.ToString("0.0") + "/5 detik";
            if (session.Phase == GamePhase.Results)
            {
                resultText.text = session.Rating + "\nKeselamatan: " + session.Safety + "/100\nKebersihan: " + session.Cleanliness.ToString("0") + "%   Durasi: " + FormatTime(session.Elapsed)
                    + "\n" + (session.Mistakes.Count == 0 ? "Tanpa pelanggaran. Pertahankan urutan aman!" : "Pelanggaran: " + session.Mistakes.Count + "\n" + string.Join("\n", session.Mistakes.Take(3)))
                    + "\nIngat: APD lengkap; basahi abu tipis; putus listrik; limbah tertutup; cuci tangan.";
            }
        }
        public static string FormatTime(float seconds) { int t = Mathf.FloorToInt(seconds); return (t / 60).ToString("00") + ":" + (t % 60).ToString("00"); }
    }
}
