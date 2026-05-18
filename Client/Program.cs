using Common;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.ServiceModel;
using System.Text.RegularExpressions;

namespace Client
{
    public class Program
    {
        // Schema verzija - moze se promeniti kako se CSV format menja
        private const string SCHEMA_VERSION = "v1.0";

        static void Main(string[] args)
        {
            Console.Title = "EEG WCF Klijent";
            Console.WriteLine("==================================================");
            Console.WriteLine("  EEG WCF Klijent");
            Console.WriteLine("==================================================");

            // === ZADATAK 1+5: Putanja do EEG/ direktorijuma iz konfiguracije ===
            string eegPath = ConfigurationManager.AppSettings["EegPath"] ?? "EEG";
            string clientLogPath = ConfigurationManager.AppSettings["ClientLogPath"] ?? "client_problems.csv";

            if (!Directory.Exists(eegPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Direktorijum '" + eegPath + "' ne postoji. " +
                    "Postavi CSV fajlove u 'EEG/' folder pored klijentskog exe-a.");
                Console.ResetColor();
                Console.ReadKey();
                return;
            }

            // === ZADATAK 5: Rekurzivno prolazimo kroz EEG/ direktorijum ===
            // (po uzoru na V4 Directory.GetFiles, ali rekurzivno)
            string[] csvFiles = Directory.GetFiles(eegPath, "subject_*_results.csv",
                SearchOption.AllDirectories);
            Array.Sort(csvFiles, (a, b) =>
                ExtractParticipantId(a).CompareTo(ExtractParticipantId(b)));

            Console.WriteLine("Pronadjeno CSV fajlova: " + csvFiles.Length);
            Console.WriteLine();

            // === ZADATAK 5: Client-side log za problematicne redove ===
            using (ClientLog clientLog = new ClientLog(clientLogPath))
            {
                foreach (string csvFile in csvFiles)
                {
                    int pid = ExtractParticipantId(csvFile);
                    if (pid < 0)
                    {
                        Console.WriteLine("[SKIP] Ne mogu da izvucem ParticipantId iz: " + csvFile);
                        continue;
                    }
                    ProcessOneFile(csvFile, pid, clientLog);
                }

                Console.WriteLine();
                Console.WriteLine("==================================================");
                Console.WriteLine("  Klijent zavrsen. Ukupno problematicnih redova: " +
                    clientLog.ProblemCount);
                Console.WriteLine("==================================================");
            }

            Console.WriteLine("Pritisni bilo koji taster za izlaz...");
            Console.ReadKey();
        }

        // === ZADATAK 5: Iz naziva fajla subject_X_results.csv izvuci ParticipantId = X ===
        private static int ExtractParticipantId(string filePath)
        {
            string name = Path.GetFileNameWithoutExtension(filePath);
            // Regex: subject_<broj>_results
            Match m = Regex.Match(name, @"subject_(\d+)_results", RegexOptions.IgnoreCase);
            if (m.Success && int.TryParse(m.Groups[1].Value, out int id))
                return id;
            return -1;
        }

        private static void ProcessOneFile(string csvFile, int participantId, ClientLog clientLog)
        {
            string fileName = Path.GetFileName(csvFile);
            Console.WriteLine();
            Console.WriteLine("--------------------------------------------------");
            Console.WriteLine("OBRAĐUJEM: " + fileName + " (ParticipantId=" + participantId + ")");
            Console.WriteLine("--------------------------------------------------");

            int totalRows = 0;
            try { totalRows = EegCsvReader.CountDataRows(csvFile); }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] Ne mogu da prebrojim redove: " + ex.Message);
                clientLog.LogProblem(participantId, fileName, "", "ROW_COUNT_FAILED: " + ex.Message);
                return;
            }
            Console.WriteLine("Ukupno redova podataka: " + totalRows);

            // === ZADATAK 2+7: ChannelFactory + proxy (po uzoru na V1/V5/V8) ===
            ChannelFactory<IEegService> factory = null;
            IEegService proxy = null;
            EegCsvReader csvReader = null;

            try
            {
                factory = new ChannelFactory<IEegService>("EegService");
                proxy = factory.CreateChannel();
                ((ICommunicationObject)proxy).Open();
                // === ZADATAK 1+2: Salje meta-zaglavlje sesije ===
                EegMeta meta = new EegMeta(participantId, fileName, totalRows, SCHEMA_VERSION);
                AckResponse startAck;
                try
                {
                    startAck = proxy.StartSession(meta);
                    Console.WriteLine("[StartSession] " + startAck);
                }
                catch (FaultException<DataFormatFault> fex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("[StartSession DataFormatFault] " + fex.Detail.Message);
                    Console.ResetColor();
                    clientLog.LogProblem(participantId, fileName, meta.ToString(),
                        "StartSession DataFormatFault: " + fex.Detail.Message);
                    SafeClose(factory, proxy);
                    return;
                }
                catch (FaultException<ValidationFault> fex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("[StartSession ValidationFault] " + fex.Detail.Message);
                    Console.ResetColor();
                    clientLog.LogProblem(participantId, fileName, meta.ToString(),
                        "StartSession ValidationFault: " + fex.Detail.Message);
                    SafeClose(factory, proxy);
                    return;
                }

                // === ZADATAK 4+5: StreamReader wrapper sa Dispose pattern-om ===
                csvReader = new EegCsvReader(csvFile, participantId);

                // === ZADATAK 1+7: For-petljom prolazimo kroz CSV i saljemo po jedan red ===
                int sentOk = 0;
                int sentFailed = 0;
                while (csvReader.TryReadNext(out EegSample sample, out string parseErr, out string rawLine))
                {
                    // === ZADATAK 5: Problematicne redove zapisi u client-side log i preskoci ===
                    if (parseErr != null)
                    {
                        clientLog.LogProblem(participantId, fileName, rawLine,
                            "PARSE_ERROR: " + parseErr);
                        Console.ForegroundColor = ConsoleColor.DarkYellow;
                        Console.WriteLine("[CLIENT PARSE ERROR] " + parseErr +
                            " | red: " + Truncate(rawLine, 80));
                        Console.ResetColor();
                        continue;
                    }

                    try
                    {
                        // === ZADATAK 7: PushSample - jedan red u realnom vremenu ===
                        AckResponse ack = proxy.PushSample(sample);
                        sentOk++;
                        if (sentOk % 5000 == 0)
                            Console.WriteLine("[Klijent] poslato uzoraka: " + sentOk + " / " + totalRows);
                    }
                    catch (FaultException<DataFormatFault> fex)
                    {
                        sentFailed++;
                        clientLog.LogProblem(participantId, fileName, rawLine,
                            "SERVER DataFormatFault: " + fex.Detail.Message);
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("[SERVER DataFormat] row=" + sample.RowIndex +
                            " | " + fex.Detail.Message);
                        Console.ResetColor();
                    }
                    catch (FaultException<ValidationFault> fex)
                    {
                        sentFailed++;
                        clientLog.LogProblem(participantId, fileName, rawLine,
                            "SERVER ValidationFault: " + fex.Detail.Message);
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("[SERVER Validation] row=" + sample.RowIndex +
                            " | " + fex.Detail.Message);
                        Console.ResetColor();
                    }
                    catch (CommunicationException cex)
                    {
                        // === ZADATAK 4: prekid veze usred prenosa - dokazujemo Dispose ===
                        sentFailed++;
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("[CommunicationException] " + cex.Message +
                            " - prekidam prenos i zatvaram resurse.");
                        Console.ResetColor();
                        clientLog.LogProblem(participantId, fileName, rawLine,
                            "CommunicationException: " + cex.Message);
                        break;
                    }
                    catch (TimeoutException tex)
                    {
                        sentFailed++;
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("[TimeoutException] " + tex.Message);
                        Console.ResetColor();
                        clientLog.LogProblem(participantId, fileName, rawLine,
                            "TimeoutException: " + tex.Message);
                        break;
                    }
                }

                // === ZADATAK 1+7: Saljemo EndSession ===
                try
                {
                    AckResponse endAck = proxy.EndSession();
                    Console.WriteLine("[EndSession] " + endAck);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("[EndSession] Greska: " + ex.Message);
                }

                Console.WriteLine("Rezime za fajl " + fileName + ": poslato OK=" + sentOk +
                    ", greska=" + sentFailed);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[ERROR] " + ex.Message);
                Console.ResetColor();
                clientLog.LogProblem(participantId, fileName, "", "UNHANDLED: " + ex.Message);
            }
            finally
            {
                // === ZADATAK 4: Garantujemo zatvaranje resursa i konekcije ===
                if (csvReader != null) csvReader.Dispose();
                SafeClose(factory, proxy);
            }
        }

        // === ZADATAK 4: Sigurno zatvaranje WCF kanala - Abort ako Close ne uspe ===
        private static void SafeClose(ChannelFactory<IEegService> factory, IEegService proxy)
        {
            ICommunicationObject commObj = proxy as ICommunicationObject;
            if (commObj != null)
            {
                try
                {
                    if (commObj.State == CommunicationState.Faulted) commObj.Abort();
                    else commObj.Close();
                }
                catch { try { commObj.Abort(); } catch { } }
            }
            if (factory != null)
            {
                try
                {
                    if (factory.State == CommunicationState.Faulted) factory.Abort();
                    else factory.Close();
                }
                catch { try { factory.Abort(); } catch { } }
            }
        }

        private static string Truncate(string s, int len)
        {
            if (s == null) return "";
            return s.Length > len ? s.Substring(0, len) + "..." : s;
        }
    }
}
