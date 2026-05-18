using Common;
using System;
using System.Configuration;
using System.IO;

namespace Service
{
    // === ZADATAK 8: Pretplate na dogadjaje - konzolne notifikacije + logovanje u fajl ===
    // (po uzoru na V6 TransactionTextObserver/TransactionEmailObserver)
    public class ConsoleSubscriber
    {
        public void OnTransferStarted(object sender, TransferStartedEventArgs e)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine(">> [EVENT OnTransferStarted] " + e.StartedAt.ToString("HH:mm:ss") +
                " | Ispitanik=" + e.Meta.ParticipantId +
                " | Fajl=" + e.Meta.FileName +
                " | TotalRows=" + e.Meta.TotalRows);
            Console.ResetColor();
        }

        public void OnSampleReceived(object sender, SampleReceivedEventArgs e)
        {
            // Da ne preplavimo konzolu - ispisujemo svaki 5000. uzorak
            if (e.TotalReceived % 5000 == 0)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine(">> [EVENT OnSampleReceived] Ispitanik=" + e.ParticipantId +
                    " | Primljeno=" + e.TotalReceived + " | " + e.Sample);
                Console.ResetColor();
            }
        }

        public void OnTransferCompleted(object sender, TransferCompletedEventArgs e)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(">> [EVENT OnTransferCompleted] " + e.CompletedAt.ToString("HH:mm:ss") +
                " | Ispitanik=" + e.ParticipantId + " | Ukupno uzoraka=" + e.TotalSamples);
            Console.ResetColor();
        }

        public void OnWarningRaised(object sender, WarningEventArgs e)
        {
            // === Boja zavisi od tipa upozorenja - pragovi/poruke iz app.config ===
            switch (e.Type)
            {
                case WarningType.LowBattery:
                case WarningType.PoorContact:
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    break;
                case WarningType.AttentionSpike:
                case WarningType.EngagementDrop:
                    Console.ForegroundColor = ConsoleColor.Magenta;
                    break;
                case WarningType.DuplicateRow:
                case WarningType.OutOfRange:
                case WarningType.TimestampSkew:
                    Console.ForegroundColor = ConsoleColor.Red;
                    break;
            }
            Console.WriteLine(">> [WARNING " + e.Type + "] Ispitanik=" + e.ParticipantId +
                " | Row=" + e.RowIndex + " | TS=" + e.Timestamp.ToString("HH:mm:ss") +
                " | " + e.Message);
            Console.ResetColor();
        }
    }

    // Subscriber koji loguje u fajl - drugi nacin pretplate (po V6 - vise observera)
    public class FileLogSubscriber : IDisposable
    {
        private StreamWriter writer;
        private readonly string logPath;
        private bool disposed = false;
        private readonly object lockObj = new object();

        public FileLogSubscriber()
        {
            logPath = ConfigurationManager.AppSettings["ServerLogPath"] ?? "server_events.log";
            string dir = Path.GetDirectoryName(logPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            writer = new StreamWriter(logPath, append: true);
            writer.WriteLine("=== Server podignut " + DateTime.Now + " ===");
            writer.Flush();
        }

        public void OnTransferStarted(object sender, TransferStartedEventArgs e)
        {
            Write("OnTransferStarted | " + e.Meta);
        }

        public void OnSampleReceived(object sender, SampleReceivedEventArgs e)
        {
            // U fajl logujemo samo na "milestone" tackama
            if (e.TotalReceived % 10000 == 0)
                Write("OnSampleReceived | Ispitanik=" + e.ParticipantId +
                      " primljeno=" + e.TotalReceived);
        }

        public void OnTransferCompleted(object sender, TransferCompletedEventArgs e)
        {
            Write("OnTransferCompleted | Ispitanik=" + e.ParticipantId +
                  " ukupno=" + e.TotalSamples);
        }

        public void OnWarningRaised(object sender, WarningEventArgs e)
        {
            Write("WARNING " + e.Type + " | Ispitanik=" + e.ParticipantId +
                  " | Row=" + e.RowIndex + " | " + e.Message);
        }

        private void Write(string msg)
        {
            lock (lockObj)
            {
                if (writer == null) return;
                writer.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " | " + msg);
                writer.Flush();
            }
        }

        // === ZADATAK 4: IDisposable za log fajl ===
        public void Dispose()
        {
            if (!disposed)
            {
                lock (lockObj)
                {
                    if (writer != null)
                    {
                        writer.WriteLine("=== Server zaustavljen " + DateTime.Now + " ===");
                        writer.Flush();
                        writer.Dispose();
                        writer = null;
                    }
                }
                disposed = true;
            }
        }
    }
}
