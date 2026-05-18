using System;
using System.IO;

namespace Client
{
    // === ZADATAK 5: Problematicne redove zapisati u poseban client-side log ===
    public class ClientLog : IDisposable
    {
        private StreamWriter writer;
        private bool disposed = false;
        public string LogPath { get; private set; }
        public int ProblemCount { get; private set; }

        public ClientLog(string logPath)
        {
            LogPath = logPath;
            string dir = Path.GetDirectoryName(logPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            // Append - cuvamo log iz prethodnih pokretanja
            bool exists = File.Exists(logPath);
            writer = new StreamWriter(logPath, append: true);
            if (!exists)
            {
                writer.WriteLine("Vreme,ParticipantId,Fajl,SiroviRed,Razlog");
            }
            writer.WriteLine("=== Pokretanje klijenta: " + DateTime.Now + " ===");
            writer.Flush();
        }

        public void LogProblem(int participantId, string fileName, string rawRow, string reason)
        {
            if (disposed) throw new ObjectDisposedException(nameof(ClientLog));
            string safeRaw = "\"" + (rawRow ?? "").Replace("\"", "\"\"") + "\"";
            writer.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "," +
                participantId + "," + fileName + "," + safeRaw + "," + reason);
            writer.Flush();
            ProblemCount++;
        }

        // === ZADATAK 4: Dispose pattern (po uzoru na V3) ===
        ~ClientLog()
        {
            Dispose(false);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposed)
            {
                if (disposing && writer != null)
                {
                    try
                    {
                        writer.WriteLine("=== Kraj sesije klijenta: " + DateTime.Now +
                            " | Ukupno zabelezenih problema: " + ProblemCount + " ===");
                        writer.Flush();
                        writer.Dispose();
                    }
                    catch (Exception e) { Console.WriteLine("[ClientLog Dispose] " + e.Message); }
                    writer = null;
                }
                disposed = true;
            }
        }
    }
}
