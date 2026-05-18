using Common;
using System;

namespace Service
{
    // === ZADATAK 9: Analitika 1 - detekcija promena metrika (ΔAttention i ΔEngagement) ===
    // === ZADATAK 10: Analitika 2 - kvalitet elektroda, baterija i duplikati redova ===
    // Klasa cuva stanje prethodnog uzorka i racuna razlike.
    public class EegAnalytics
    {
        private EegSample previous;
        private bool hasPrev = false;

        // Pragovi iz konfiguracije (Zadaci 1 i 8)
        public double AttentionSpikeThreshold { get; set; }
        public double EngagementDropThreshold { get; set; }
        public int ContactQualityMin { get; set; }
        public int BatteryLowThreshold { get; set; }

        public EegAnalytics(double attentionSpikeThreshold, double engagementDropThreshold,
                            int contactQualityMin, int batteryLowThreshold)
        {
            AttentionSpikeThreshold = attentionSpikeThreshold;
            EngagementDropThreshold = engagementDropThreshold;
            ContactQualityMin = contactQualityMin;
            BatteryLowThreshold = batteryLowThreshold;
        }

        // Vraca listu upozorenja (mogu biti vise od jednog za isti red)
        // delegate koji poziva eventove je u EegService - ovde samo detektujemo
        public void Analyze(int participantId, EegSample current,
                            Action<WarningEventArgs> raiseWarning)
        {
            if (current == null || raiseWarning == null) return;

            // === ZADATAK 10: Kvalitet kontakta < ContactQualityMin -> PoorContactWarning ===
            if (current.ContactQuality < ContactQualityMin)
            {
                raiseWarning(new WarningEventArgs(
                    WarningType.PoorContact, participantId, current.Timestamp, current.RowIndex,
                    "Los kvalitet kontakta elektroda: ContactQuality=" + current.ContactQuality +
                    " (min=" + ContactQualityMin + ")",
                    current.ContactQuality, ContactQualityMin));
            }

            // === ZADATAK 10: Baterija < BatteryLowThreshold -> LowBatteryWarning ===
            if (current.Battery < BatteryLowThreshold)
            {
                raiseWarning(new WarningEventArgs(
                    WarningType.LowBattery, participantId, current.Timestamp, current.RowIndex,
                    "Nizak nivo baterije: Battery=" + current.Battery +
                    " (prag=" + BatteryLowThreshold + ")",
                    current.Battery, BatteryLowThreshold));
            }

            if (hasPrev)
            {
                // === ZADATAK 10: RowIndex se ne povecava monotono -> DuplicateRowWarning ===
                if (current.RowIndex <= previous.RowIndex)
                {
                    raiseWarning(new WarningEventArgs(
                        WarningType.DuplicateRow, participantId, current.Timestamp, current.RowIndex,
                        "Nemonoton RowIndex: prethodni=" + previous.RowIndex +
                        ", trenutni=" + current.RowIndex,
                        previous.RowIndex, current.RowIndex));
                }

                // === ZADATAK 9: ΔAttention = Attention[n] - Attention[n-1] ===
                double dAtt = current.Attention - previous.Attention;
                if (Math.Abs(dAtt) > AttentionSpikeThreshold)
                {
                    string smer = dAtt > 0 ? "porast" : "pad";
                    raiseWarning(new WarningEventArgs(
                        WarningType.AttentionSpike, participantId, current.Timestamp, current.RowIndex,
                        "Nagli " + smer + " paznje: ΔAttention=" + dAtt.ToString("F4") +
                        " (prag=" + AttentionSpikeThreshold + "), pre=" + previous.Attention.ToString("F4") +
                        ", posle=" + current.Attention.ToString("F4"),
                        previous.Attention, current.Attention));
                }

                // === ZADATAK 9: ΔEngagement - simetricno pravilo za angazovanost ===
                double dEng = current.Engagement - previous.Engagement;
                if (Math.Abs(dEng) > EngagementDropThreshold)
                {
                    string smer = dEng > 0 ? "porast" : "pad";
                    raiseWarning(new WarningEventArgs(
                        WarningType.EngagementDrop, participantId, current.Timestamp, current.RowIndex,
                        "Nagli " + smer + " angazovanosti: ΔEngagement=" + dEng.ToString("F4") +
                        " (prag=" + EngagementDropThreshold + "), pre=" + previous.Engagement.ToString("F4") +
                        ", posle=" + current.Engagement.ToString("F4"),
                        previous.Engagement, current.Engagement));
                }
            }

            previous = current;
            hasPrev = true;
        }

        public void Reset()
        {
            previous = null;
            hasPrev = false;
        }
    }
}
