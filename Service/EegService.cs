using Common;
using System;
using System.Configuration;
using System.IO;
using System.ServiceModel;

namespace Service
{
    // === ZADATAK 2+3: Implementacija WCF servisa ===
    // PerSession: jedan klijent = jedna sesija = jedan SessionWriter
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.PerSession,
                     ConcurrencyMode = ConcurrencyMode.Single)]
    public class EegService : IEegService, IDisposable
    {
        // === ZADATAK 8: Dogadjaji koji se podizu sa servisa ===
        // (po uzoru na V6 - delegate + event)
        public delegate void TransferStartedEventHandler(object sender, TransferStartedEventArgs e);
        public delegate void SampleReceivedEventHandler(object sender, SampleReceivedEventArgs e);
        public delegate void TransferCompletedEventHandler(object sender, TransferCompletedEventArgs e);
        public delegate void WarningRaisedEventHandler(object sender, WarningEventArgs e);

        public static event TransferStartedEventHandler OnTransferStarted;
        public static event SampleReceivedEventHandler OnSampleReceived;
        public static event TransferCompletedEventHandler OnTransferCompleted;
        public static event WarningRaisedEventHandler OnWarningRaised;

        // === ZADATAK 4: Resursi koje treba zatvoriti (IDisposable) ===
        private SessionWriter writer;
        private EegAnalytics analytics;
        private EegMeta currentMeta;
        private int lastRowIndex = int.MinValue;
        private bool sessionActive = false;
        private bool disposed = false;

        // Pragovi i podesavanja iz konfiguracije (Zadatak 1)
        private readonly int batteryLowThreshold;
        private readonly int contactQualityMin;
        private readonly double attentionSpikeThreshold;
        private readonly double engagementDropThreshold;
        private readonly double channelOutOfBandPct;
        private readonly long timestampSkewMaxMs;
        private readonly string dataPath;

        public EegService()
        {
            // === ZADATAK 1+8: Citanje pragova iz konfiguracije (app.config) ===
            // (po uzoru na V5/V6 ConfigurationManager.AppSettings)
            batteryLowThreshold = int.Parse(ConfigurationManager.AppSettings["BatteryLowThreshold"] ?? "70");
            contactQualityMin = int.Parse(ConfigurationManager.AppSettings["ContactQualityMin"] ?? "60");
            attentionSpikeThreshold = double.Parse(
                ConfigurationManager.AppSettings["AttentionSpikeThreshold"] ?? "0.3",
                System.Globalization.CultureInfo.InvariantCulture);
            engagementDropThreshold = double.Parse(
                ConfigurationManager.AppSettings["EngagementDropThreshold"] ?? "0.3",
                System.Globalization.CultureInfo.InvariantCulture);
            channelOutOfBandPct = double.Parse(
                ConfigurationManager.AppSettings["ChannelOutOfBandPct"] ?? "25",
                System.Globalization.CultureInfo.InvariantCulture);
            timestampSkewMaxMs = long.Parse(ConfigurationManager.AppSettings["TimestampSkewMaxMs"] ?? "60000");
            dataPath = ConfigurationManager.AppSettings["DataPath"] ?? "Data";
        }

        // === ZADATAK 1+2+6: StartSession - otvara/kreira strukturu fajlova ===
        public AckResponse StartSession(EegMeta meta)
        {
            if (meta == null)
            {
                throw new FaultException<DataFormatFault>(
                    new DataFormatFault("Meta-zaglavlje sesije je null", "EegMeta"),
                    new FaultReason("Nedostaje meta-zaglavlje"));
            }

            // Osnovna validacija meta-zaglavlja
            if (meta.ParticipantId <= 0)
                throw new FaultException<ValidationFault>(
                    new ValidationFault("Nevalidan ParticipantId", "ParticipantId<=0"),
                    new FaultReason("Nevalidan ParticipantId"));

            if (string.IsNullOrWhiteSpace(meta.FileName))
                throw new FaultException<DataFormatFault>(
                    new DataFormatFault("FileName je prazan", "FileName"),
                    new FaultReason("Prazan FileName"));

            if (meta.TotalRows < 0)
                throw new FaultException<ValidationFault>(
                    new ValidationFault("TotalRows mora biti >= 0", "TotalRows<0", -1),
                    new FaultReason("Nevalidan TotalRows"));

            try
            {
                // === ZADATAK 4+6: Otvaramo IDisposable resurs SessionWriter ===
                writer = new SessionWriter(meta.ParticipantId, dataPath);
                analytics = new EegAnalytics(attentionSpikeThreshold, engagementDropThreshold,
                                             contactQualityMin, batteryLowThreshold);
                currentMeta = meta;
                lastRowIndex = int.MinValue;
                sessionActive = true;

                Console.WriteLine();
                Console.WriteLine("==========================================");
                Console.WriteLine("[StartSession] " + meta);
                Console.WriteLine("[StartSession] Folder: " + writer.SessionFolder);
                Console.WriteLine("==========================================");

                // === ZADATAK 8: Podizemo OnTransferStarted dogadjaj ===
                OnTransferStarted?.Invoke(this, new TransferStartedEventArgs(meta));

                // === ZADATAK 1: ACK + IN_PROGRESS ===
                return new AckResponse(AckType.ACK, SessionStatus.IN_PROGRESS,
                    "Sesija pokrenuta za ispitanika " + meta.ParticipantId);
            }
            catch (FaultException) { throw; }
            catch (Exception ex)
            {
                throw new FaultException<DataFormatFault>(
                    new DataFormatFault("Greska pri otvaranju sesije: " + ex.Message),
                    new FaultReason("StartSession greska"));
            }
        }

        // === ZADATAK 3+7+9+10: PushSample - validacija + skladistenje + analitika ===
        [OperationBehavior(AutoDisposeParameters = true)]
        public AckResponse PushSample(EegSample sample)
        {
            if (!sessionActive || writer == null)
            {
                throw new FaultException<ValidationFault>(
                    new ValidationFault("Sesija nije pokrenuta - pozovi StartSession prvo",
                        "NO_SESSION", -1),
                    new FaultReason("Sesija nije aktivna"));
            }

            if (sample == null)
            {
                writer.AppendReject("NULL_SAMPLE", "");
                throw new FaultException<DataFormatFault>(
                    new DataFormatFault("EegSample je null", "EegSample"),
                    new FaultReason("Null uzorak"));
            }

            string rawRow = SerializeForReject(sample);

            // === ZADATAK 3: Validacija - prisutnost obaveznih polja + realni opsezi ===
            // Timestamp validan (DateTime parsiran sa klijenta, ne sme biti default)
            if (sample.Timestamp == default(DateTime))
            {
                writer.AppendReject("INVALID_TIMESTAMP", rawRow);
                throw new FaultException<DataFormatFault>(
                    new DataFormatFault("Nevalidan Timestamp (default vrednost)", "Timestamp"),
                    new FaultReason("Nevalidan Timestamp"));
            }

            // Metricke vrednosti u opsegu [0, 1] (po prirodi metrika kao Attention, Engagement...)
            if (!InRange(sample.Attention, 0, 1) ||
                !InRange(sample.Engagement, 0, 1) ||
                !InRange(sample.Excitement, 0, 1) ||
                !InRange(sample.Interest, 0, 1) ||
                !InRange(sample.Relaxation, 0, 1) ||
                !InRange(sample.Stress, 0, 1))
            {
                writer.AppendReject("METRIC_OUT_OF_RANGE", rawRow);
                RaiseWarn(new WarningEventArgs(WarningType.OutOfRange, currentMeta.ParticipantId,
                    sample.Timestamp, sample.RowIndex,
                    "Metrika van opsega [0,1]"));
                throw new FaultException<ValidationFault>(
                    new ValidationFault("Metricke vrednosti moraju biti u opsegu [0,1]",
                        "METRIC_RANGE", sample.RowIndex),
                    new FaultReason("Metrika van opsega"));
            }

            // Battery i ContactQuality - ne mogu biti negativni (nenegativne vrednosti gde ima smisla)
            if (sample.Battery < 0 || sample.Battery > 100)
            {
                writer.AppendReject("BATTERY_OUT_OF_RANGE", rawRow);
                throw new FaultException<ValidationFault>(
                    new ValidationFault("Battery van opsega [0,100]", "BATTERY_RANGE", sample.RowIndex),
                    new FaultReason("Battery van opsega"));
            }
            if (sample.ContactQuality < 0 || sample.ContactQuality > 100)
            {
                writer.AppendReject("CQ_OUT_OF_RANGE", rawRow);
                throw new FaultException<ValidationFault>(
                    new ValidationFault("ContactQuality van opsega [0,100]", "CQ_RANGE", sample.RowIndex),
                    new FaultReason("ContactQuality van opsega"));
            }

            // RowIndex >= 0
            if (sample.RowIndex < 0)
            {
                writer.AppendReject("ROWINDEX_NEGATIVE", rawRow);
                throw new FaultException<ValidationFault>(
                    new ValidationFault("RowIndex mora biti >= 0", "ROWINDEX", sample.RowIndex),
                    new FaultReason("Negativan RowIndex"));
            }

            // EEG kanali - nenegativni (mikrovolti se mere kao apsolutne vrednosti u datasetu)
            if (sample.AF3 < 0 || sample.T7 < 0 || sample.Pz < 0 || sample.T8 < 0 || sample.AF4 < 0)
            {
                writer.AppendReject("CHANNEL_NEGATIVE", rawRow);
                throw new FaultException<ValidationFault>(
                    new ValidationFault("EEG kanali ne smeju biti negativni", "CHANNEL", sample.RowIndex),
                    new FaultReason("Negativna vrednost EEG kanala"));
            }

            // === ZADATAK 3: Monotoni rast RowIndex - validacioni warning, ne i fault.
            // Po Zadatku 10 ovo se zapisuje u rejects i podize DuplicateRowWarning,
            // ali NE odbacuje uzorak (jer je validan po formatu).
            // (Strict mode bi mogao da odbaci - mi smo lenient da bi se uzorci sacuvali.)
            if (sample.RowIndex <= lastRowIndex && lastRowIndex != int.MinValue)
            {
                writer.AppendReject("NON_MONOTONIC_ROWINDEX " +
                    "(prev=" + lastRowIndex + " curr=" + sample.RowIndex + ")", rawRow);
                // Warning ce biti podignut iz analitike (EegAnalytics) - duplikat je deo te logike.
            }

            try
            {
                // === ZADATAK 6+7: Nadovezujemo uzorak u session.csv ===
                writer.AppendSample(sample);
                lastRowIndex = sample.RowIndex;

                // === ZADATAK 7: Status "prenos u toku..." ===
                if (writer.SampleCount % 1000 == 0)
                {
                    Console.WriteLine("[PushSample] ...prenos u toku..." +
                        " (primljeno: " + writer.SampleCount + ")");
                }

                // === ZADATAK 8: Podizemo OnSampleReceived dogadjaj ===
                OnSampleReceived?.Invoke(this,
                    new SampleReceivedEventArgs(currentMeta.ParticipantId, sample, writer.SampleCount));

                // === ZADATAK 9+10: Pokrecemo analitiku - moze podici Warning dogadjaje ===
                analytics.Analyze(currentMeta.ParticipantId, sample, RaiseWarn);

                return new AckResponse(AckType.ACK, SessionStatus.IN_PROGRESS);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[PushSample] I/O greska: " + ex.Message);
                throw new FaultException<DataFormatFault>(
                    new DataFormatFault("I/O greska pri snimanju: " + ex.Message),
                    new FaultReason("I/O greska"));
            }
        }

        // === ZADATAK 1+2+7: EndSession - zavrsetak prenosa, status COMPLETED ===
        public AckResponse EndSession()
        {
            if (!sessionActive)
            {
                return new AckResponse(AckType.NACK, SessionStatus.COMPLETED,
                    "Sesija nije bila aktivna");
            }

            int total = writer != null ? writer.SampleCount : 0;
            int rejected = writer != null ? writer.RejectCount : 0;
            int participant = currentMeta != null ? currentMeta.ParticipantId : -1;

            // === ZADATAK 7: "zavrsen prenos" + ukupan broj primljenih uzoraka ===
            Console.WriteLine();
            Console.WriteLine("==========================================");
            Console.WriteLine("[EndSession] ZAVRSEN PRENOS za ispitanika " + participant);
            Console.WriteLine("[EndSession] Ukupno primljenih uzoraka: " + total);
            Console.WriteLine("[EndSession] Odbijenih redova (rejects.csv): " + rejected);
            Console.WriteLine("==========================================");

            // === ZADATAK 8: Podizemo OnTransferCompleted dogadjaj ===
            OnTransferCompleted?.Invoke(this, new TransferCompletedEventArgs(participant, total));

            // === ZADATAK 4: Zatvaramo resurse kroz Dispose pattern ===
            CleanupSession();

            return new AckResponse(AckType.ACK, SessionStatus.COMPLETED,
                "Primljeno uzoraka: " + total + ", odbijenih: " + rejected);
        }

        // === ZADATAK 8: Pomocna metoda za podizanje WarningRaised dogadjaja ===
        private void RaiseWarn(WarningEventArgs args)
        {
            OnWarningRaised?.Invoke(this, args);
        }

        private void CleanupSession()
        {
            sessionActive = false;
            if (writer != null)
            {
                writer.Dispose();
                writer = null;
            }
            if (analytics != null)
            {
                analytics.Reset();
                analytics = null;
            }
            currentMeta = null;
            lastRowIndex = int.MinValue;
        }

        private static bool InRange(double v, double min, double max)
        {
            return v >= min && v <= max && !double.IsNaN(v) && !double.IsInfinity(v);
        }

        private static string SerializeForReject(EegSample s)
        {
            if (s == null) return "";
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            return string.Join(",",
                s.Timestamp.ToString("MM/dd/yyyy HH:mm:ss", ci),
                s.AF3.ToString(ci), s.T7.ToString(ci), s.Pz.ToString(ci),
                s.T8.ToString(ci), s.AF4.ToString(ci),
                s.Attention.ToString(ci), s.Engagement.ToString(ci),
                s.Excitement.ToString(ci), s.Interest.ToString(ci),
                s.Relaxation.ToString(ci), s.Stress.ToString(ci),
                s.Battery.ToString(ci), s.ContactQuality.ToString(ci),
                s.SlideIndex.ToString(ci), s.SetIndex.ToString(ci),
                "rowIndex=" + s.RowIndex);
        }

        // === ZADATAK 4: IDisposable na samom servisu - cisti resurse ako klijent
        // padne pre nego sto je pozvao EndSession (npr. prekid veze usred prenosa) ===
        public void Dispose()
        {
            if (!disposed)
            {
                if (sessionActive)
                {
                    Console.WriteLine("[Dispose] Klijent je prekinuo vezu - cuvam i zatvaram resurse.");
                    if (writer != null)
                    {
                        writer.AppendReject("ABORTED_BY_CLIENT", "Prekid veze usred prenosa");
                    }
                }
                CleanupSession();
                disposed = true;
            }
        }
    }
}
