using Common;
using System;
using System.Globalization;
using System.IO;

namespace Service
{
    // === ZADATAK 4: Dispose pattern nad pisanjem fajlova (FileStream + StreamWriter wrapper) ===
    // === ZADATAK 6: Snimanje i organizacija fajlova na serveru:
    //      Data/<ParticipantId>/<YYYY-MM-DD>/session.csv + rejects.csv ===
    // === ZADATAK 7: Nadovezivanje uzoraka tokom prijema (StreamWriter, rotacija po sesiji) ===
    public class SessionWriter : IDisposable
    {
        // Resursi koji moraju da se zatvore - po uzoru na V3 TextManipulation
        private FileStream sessionFs;
        private StreamWriter sessionSw;
        private FileStream rejectsFs;
        private StreamWriter rejectsSw;

        private bool disposed = false;

        public int ParticipantId { get; private set; }
        public string SessionFolder { get; private set; }
        public string SessionFilePath { get; private set; }
        public string RejectsFilePath { get; private set; }
        public int SampleCount { get; private set; }
        public int RejectCount { get; private set; }

        public SessionWriter(int participantId, string baseDataPath)
        {
            ParticipantId = participantId;

            // === ZADATAK 6: Struktura Data/<ParticipantId>/<YYYY-MM-DD>/session.csv ===
            string day = DateTime.Now.ToString("yyyy-MM-dd");
            SessionFolder = Path.Combine(baseDataPath, ParticipantId.ToString(), day);

            if (!Directory.Exists(SessionFolder))
            {
                Directory.CreateDirectory(SessionFolder);
            }

            // Rotacija po sesiji - ako fajl postoji dodajemo timestamp sufiks
            string baseName = "session";
            SessionFilePath = Path.Combine(SessionFolder, baseName + ".csv");
            if (File.Exists(SessionFilePath))
            {
                string stamp = DateTime.Now.ToString("HHmmss");
                SessionFilePath = Path.Combine(SessionFolder, baseName + "_" + stamp + ".csv");
            }
            RejectsFilePath = Path.Combine(SessionFolder, "rejects.csv");

            // FileStream/StreamWriter - po uzoru na V4/V5 vezbe
            sessionFs = new FileStream(SessionFilePath, FileMode.Create, FileAccess.Write, FileShare.Read);
            sessionSw = new StreamWriter(sessionFs);
            sessionSw.WriteLine("Timestamp,AF3,T7,Pz,T8,AF4,Attention,Engagement,Excitement,Interest,Relaxation,Stress,Battery,ContactQuality,SlideIndex,SetIndex,RowIndex");

            // rejects.csv otvaramo u append modu da ne bismo prebrisali prethodne odbijene redove
            bool rejectsExists = File.Exists(RejectsFilePath);
            rejectsFs = new FileStream(RejectsFilePath, FileMode.Append, FileAccess.Write, FileShare.Read);
            rejectsSw = new StreamWriter(rejectsFs);
            if (!rejectsExists)
            {
                rejectsSw.WriteLine("Vreme,Razlog,SiroviRed");
            }
        }

        // === ZADATAK 7: Dopisivanje uzorka u session.csv ===
        public void AppendSample(EegSample sample)
        {
            if (disposed) throw new ObjectDisposedException(nameof(SessionWriter));
            var ci = CultureInfo.InvariantCulture;
            string line = string.Join(",",
                sample.Timestamp.ToString("MM/dd/yyyy HH:mm:ss", ci),
                sample.AF3.ToString(ci),
                sample.T7.ToString(ci),
                sample.Pz.ToString(ci),
                sample.T8.ToString(ci),
                sample.AF4.ToString(ci),
                sample.Attention.ToString(ci),
                sample.Engagement.ToString(ci),
                sample.Excitement.ToString(ci),
                sample.Interest.ToString(ci),
                sample.Relaxation.ToString(ci),
                sample.Stress.ToString(ci),
                sample.Battery.ToString(ci),
                sample.ContactQuality.ToString(ci),
                sample.SlideIndex.ToString(ci),
                sample.SetIndex.ToString(ci),
                sample.RowIndex.ToString(ci));
            sessionSw.WriteLine(line);
            sessionSw.Flush(); // odmah na disk - vazno ako pukne veza usred prenosa (Zadatak 4)
            SampleCount++;
        }

        // === ZADATAK 6+10: rejects.csv (vreme, razlog, sirov red) ===
        public void AppendReject(string reason, string rawRow)
        {
            if (disposed) throw new ObjectDisposedException(nameof(SessionWriter));
            // Escapujemo zarez i navodnike u sirovom redu
            string safeRow = "\"" + (rawRow ?? "").Replace("\"", "\"\"") + "\"";
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "," + reason + "," + safeRow;
            rejectsSw.WriteLine(line);
            rejectsSw.Flush();
            RejectCount++;
        }

        // === ZADATAK 4: Dispose pattern (po uzoru na V3 TextManipulation) ===
        ~SessionWriter()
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
                if (disposing)
                {
                    // Zatvaramo SVE resurse - ovo se izvrsava i kad pukne veza usred prenosa
                    try { if (sessionSw != null) { sessionSw.Flush(); sessionSw.Dispose(); sessionSw = null; } }
                    catch (Exception e) { Console.WriteLine("[Dispose] sessionSw greska: " + e.Message); }

                    try { if (sessionFs != null) { sessionFs.Dispose(); sessionFs = null; } }
                    catch (Exception e) { Console.WriteLine("[Dispose] sessionFs greska: " + e.Message); }

                    try { if (rejectsSw != null) { rejectsSw.Flush(); rejectsSw.Dispose(); rejectsSw = null; } }
                    catch (Exception e) { Console.WriteLine("[Dispose] rejectsSw greska: " + e.Message); }

                    try { if (rejectsFs != null) { rejectsFs.Dispose(); rejectsFs = null; } }
                    catch (Exception e) { Console.WriteLine("[Dispose] rejectsFs greska: " + e.Message); }

                    Console.WriteLine("[SessionWriter] Resursi zatvoreni za ispitanika " + ParticipantId +
                        " (uzoraka: " + SampleCount + ", odbijenih: " + RejectCount + ")");
                }
                disposed = true;
            }
        }
    }
}
