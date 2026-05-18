using Common;
using System;
using System.Globalization;
using System.IO;

namespace Client
{
    // === ZADATAK 4: Dispose pattern nad citanjem fajla (StreamReader wrapper) ===
    // === ZADATAK 5: Parsiranje CSV-a sa invariant culture i ocekivanom semom kolona ===
    public class EegCsvReader : IDisposable
    {
        private StreamReader reader;
        private bool disposed = false;
        private int currentRowIndex = 0;
        private bool headerSkipped = false;

        public string FilePath { get; private set; }
        public int ParticipantId { get; private set; }

        // Ocekivani redosled kolona:
        // Timestamp,AF3,T7,Pz,T8,AF4,Attention,Engagement,Excitement,
        //   Interest,Relaxation,Stress,Battery,ContactQuality,SlideIndex,SetIndex
        private const int EXPECTED_COLUMNS = 16;

        public EegCsvReader(string filePath, int participantId)
        {
            FilePath = filePath;
            ParticipantId = participantId;

            if (!File.Exists(filePath))
                throw new FileNotFoundException("CSV fajl ne postoji: " + filePath);

            // Otvaramo StreamReader (po uzoru na V4 DataManipulation.ReadFile)
            reader = new StreamReader(filePath);
        }

        // Pomocni getter: broj redova bez header-a (za TotalRows u EegMeta) - jednom prebrojimo
        public static int CountDataRows(string filePath)
        {
            int n = 0;
            using (StreamReader sr = new StreamReader(filePath))
            {
                // preskoci header
                sr.ReadLine();
                while (sr.ReadLine() != null) n++;
            }
            return n;
        }

        // Vraca true ako je procitan jos jedan uzorak, false ako je EOF.
        // Ako red ne uspe da se parsira, postavlja parseError i raw raw line.
        public bool TryReadNext(out EegSample sample, out string parseError, out string rawLine)
        {
            sample = null;
            parseError = null;
            rawLine = null;

            if (disposed) throw new ObjectDisposedException(nameof(EegCsvReader));

            string line;
            // Preskoci header u prvoj iteraciji
            if (!headerSkipped)
            {
                reader.ReadLine();
                headerSkipped = true;
            }

            line = reader.ReadLine();
            if (line == null) return false;
            rawLine = line;

            if (string.IsNullOrWhiteSpace(line))
            {
                parseError = "Prazan red";
                currentRowIndex++;
                return true; // imali smo red ali nije validan
            }

            try
            {
                string[] cols = line.Split(',');
                if (cols.Length < EXPECTED_COLUMNS)
                {
                    parseError = "Pogresan broj kolona: " + cols.Length + " (ocekuje " + EXPECTED_COLUMNS + ")";
                    currentRowIndex++;
                    return true;
                }

                var ci = CultureInfo.InvariantCulture;
                var s = new EegSample();

                // Timestamp - format iz CSV-a npr. "04/07/2025 15:59:33"
                // Pokusavamo vise formata jer datasets cesto mesaju MM/dd i dd/MM
                string tsStr = cols[0].Trim();
                if (!TryParseTimestamp(tsStr, out DateTime ts))
                {
                    parseError = "Nevalidan Timestamp: '" + tsStr + "'";
                    currentRowIndex++;
                    return true;
                }
                s.Timestamp = ts;

                s.AF3 = double.Parse(cols[1].Trim(), NumberStyles.Float, ci);
                s.T7 = double.Parse(cols[2].Trim(), NumberStyles.Float, ci);
                s.Pz = double.Parse(cols[3].Trim(), NumberStyles.Float, ci);
                s.T8 = double.Parse(cols[4].Trim(), NumberStyles.Float, ci);
                s.AF4 = double.Parse(cols[5].Trim(), NumberStyles.Float, ci);

                s.Attention = double.Parse(cols[6].Trim(), NumberStyles.Float, ci);
                s.Engagement = double.Parse(cols[7].Trim(), NumberStyles.Float, ci);
                s.Excitement = double.Parse(cols[8].Trim(), NumberStyles.Float, ci);
                s.Interest = double.Parse(cols[9].Trim(), NumberStyles.Float, ci);
                s.Relaxation = double.Parse(cols[10].Trim(), NumberStyles.Float, ci);
                s.Stress = double.Parse(cols[11].Trim(), NumberStyles.Float, ci);

                s.Battery = int.Parse(cols[12].Trim(), ci);
                s.ContactQuality = int.Parse(cols[13].Trim(), ci);
                s.SlideIndex = int.Parse(cols[14].Trim(), ci);
                s.SetIndex = int.Parse(cols[15].Trim(), ci);

                s.RowIndex = currentRowIndex;
                currentRowIndex++;

                sample = s;
                return true;
            }
            catch (FormatException fex)
            {
                parseError = "FormatException: " + fex.Message;
                currentRowIndex++;
                return true;
            }
            catch (Exception ex)
            {
                parseError = ex.GetType().Name + ": " + ex.Message;
                currentRowIndex++;
                return true;
            }
        }

        private static bool TryParseTimestamp(string s, out DateTime ts)
        {
            // Pokusavamo standardne formate, sve sa invariant culture
            string[] formats = new string[]
            {
                "MM/dd/yyyy HH:mm:ss",
                "M/d/yyyy HH:mm:ss",
                "MM/dd/yyyy H:mm:ss",
                "dd/MM/yyyy HH:mm:ss",
                "d/M/yyyy HH:mm:ss",
                "yyyy-MM-dd HH:mm:ss",
                "yyyy-MM-ddTHH:mm:ss",
                "MM/dd/yyyy HH:mm:ss.fff",
                "dd.MM.yyyy HH:mm:ss"
            };
            return DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture,
                       DateTimeStyles.None, out ts)
                || DateTime.TryParse(s, CultureInfo.InvariantCulture,
                       DateTimeStyles.None, out ts);
        }

        // === ZADATAK 4: Dispose pattern (StreamReader, po uzoru na V3) ===
        ~EegCsvReader()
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
                    if (reader != null)
                    {
                        try { reader.Dispose(); }
                        catch (Exception e) { Console.WriteLine("[EegCsvReader Dispose] " + e.Message); }
                        reader = null;
                    }
                }
                disposed = true;
            }
        }
    }
}
