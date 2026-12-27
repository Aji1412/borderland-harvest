using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Handles 05_CYCLE_DEBRIEF causal arrow summary + Victory & Game Over screens (Zero UI package dependency).
    /// </summary>
    public class DebriefUI : MonoBehaviour
    {
        public bool IsOpen { get; private set; }

        private bool _isEndScreen;
        private string _header;
        private string _body;
        private string _stats;
        private string _btnLabel;

        public void HideAll()
        {
            IsOpen = false;
        }

        public void ShowCycleDebrief(int cycle, List<string> causalLogs, int trust, int coins)
        {
            IsOpen = true;
            _isEndScreen = false;
            _header = $"RINGKASAN SIKLUS {cycle} — SEBAB & AKIBAT";

            var sb = new StringBuilder();
            if (causalLogs == null || causalLogs.Count == 0)
            {
                sb.AppendLine("• Tidak ada transaksi atau perubahan besar pada siklus ini.");
            }
            else
            {
                int start = Mathf.Max(0, causalLogs.Count - 7);
                for (int i = start; i < causalLogs.Count; i++)
                    sb.AppendLine($"-> {causalLogs[i]}");
            }
            _body = sb.ToString();
            var gm = GameManager.Instance;
            int food = gm != null ? gm.FoodStock : 0;
            int nextWage = gm != null ? gm.TotalCycleWages : 0;
            _stats = $"Trust: {trust}/80  |  Kas: {coins}/{EconomyCaps.MaxCoins}g  |  Pangan: {food}/{EconomyCaps.MaxFoodStock}  |  Gaji Berikut: {nextWage}g";
            _btnLabel = "> Tidur Malam (Istirahat Koloni)";
        }

        public void ShowEndScreen(bool isVictory, int cycle, int trust, int coins)
        {
            IsOpen = true;
            _isEndScreen = true;
            _header = isVictory ? "KEMENANGAN! PERBATASAN MENJADI SEKUTU" : "KOLONI KOLAPS — GAME OVER";
            _body = isVictory
                ? $"Dalam {cycle} siklus, koloni Dunia Bawah dan Desa Manusia berhasil membangun kepercayaan (Trust {trust}). Pertanian hibrida dan teknologi manusia menyelamatkan kedua pihak!"
                : $"Pada siklus {cycle}, seluruh petak gagal panen dan kas koloni habis ({coins}g). Coba kombinasi benih tahan cuaca dan bangun kepercayaan lebih awal.";
            _stats = $"Siklus Akhir: {cycle}   |   Trust Akhir: {trust} / 80   |   Koin: {coins}g";
            _btnLabel = "> Main Ulang";
        }

        public void DrawGUI()
        {
            if (!IsOpen) return;
            PlaceholderUIStyle.SetFullScreenModalOpen(true);

            PlaceholderUIStyle.DrawSolidRect(new Rect(0, 0, 1920, 1080), new Color(0.05f, 0.04f, 0.07f, 0.88f));
            Rect card = new Rect(460f, 220f, 1000f, 600f);
            PlaceholderUIStyle.DrawRpgWindow(card, PlaceholderUIStyle.ColPanel, PlaceholderUIStyle.ColGold, true);

            PlaceholderUIStyle.DrawText(new Rect(card.x + 32f, card.y + 28f, card.width - 64f, 44f), _header, 24, PlaceholderUIStyle.ColEmber, FontStyle.Bold);
            PlaceholderUIStyle.DrawText(new Rect(card.x + 32f, card.y + 94f, card.width - 64f, 330f), _body, 18, PlaceholderUIStyle.ColText);
            PlaceholderUIStyle.DrawText(new Rect(card.x + 32f, card.y + 440f, card.width - 64f, 36f), _stats, 18, PlaceholderUIStyle.ColTrust, FontStyle.Bold);

            if (PlaceholderUIStyle.DrawButton(new Rect(card.x + 32f, card.y + 506f, 420f, 58f), _btnLabel, PlaceholderUIStyle.ColEmber, PlaceholderUIStyle.ColCanvas, true, 18))
            {
                if (_isEndScreen) GameManager.Instance?.RestartGame();
                else GameManager.Instance?.AdvanceFromDebriefToNextCycle();
            }
        }
    }
}
