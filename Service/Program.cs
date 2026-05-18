using System;
using System.ServiceModel;

namespace Service
{
    public class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "EEG WCF Server";

            // === ZADATAK 4: ServiceHost u using bloku - po uzoru na V8 ===
            // ServiceHost je IDisposable, pri kraju se sigurno zatvara.
            using (ServiceHost host = new ServiceHost(typeof(EegService)))
            {
                // === ZADATAK 8: Pretplata na dogadjaje (delegate += handler) ===
                ConsoleSubscriber consoleSub = new ConsoleSubscriber();
                EegService.OnTransferStarted += consoleSub.OnTransferStarted;
                EegService.OnSampleReceived += consoleSub.OnSampleReceived;
                EegService.OnTransferCompleted += consoleSub.OnTransferCompleted;
                EegService.OnWarningRaised += consoleSub.OnWarningRaised;

                // Drugi subscriber - loguje u fajl (po V6 vise observera istog publishera)
                using (FileLogSubscriber fileSub = new FileLogSubscriber())
                {
                    EegService.OnTransferStarted += fileSub.OnTransferStarted;
                    EegService.OnSampleReceived += fileSub.OnSampleReceived;
                    EegService.OnTransferCompleted += fileSub.OnTransferCompleted;
                    EegService.OnWarningRaised += fileSub.OnWarningRaised;

                    try
                    {
                        host.Open();
                        Console.WriteLine("==================================================");
                        Console.WriteLine("  EEG WCF Server uspesno pokrenut");
                        Console.WriteLine("==================================================");
                        foreach (var ep in host.Description.Endpoints)
                        {
                            Console.WriteLine("  Endpoint: " + ep.Address);
                            Console.WriteLine("  Binding:  " + ep.Binding.Name);
                            Console.WriteLine("  Contract: " + ep.Contract.ContractType.FullName);
                        }
                        Console.WriteLine("==================================================");
                        Console.WriteLine("  Pritisni <Enter> za zatvaranje servisa.");
                        Console.WriteLine("==================================================");
                        Console.ReadLine();

                        // Odjavljujemo se sa eventova pre zatvaranja
                        EegService.OnTransferStarted -= consoleSub.OnTransferStarted;
                        EegService.OnSampleReceived -= consoleSub.OnSampleReceived;
                        EegService.OnTransferCompleted -= consoleSub.OnTransferCompleted;
                        EegService.OnWarningRaised -= consoleSub.OnWarningRaised;

                        EegService.OnTransferStarted -= fileSub.OnTransferStarted;
                        EegService.OnSampleReceived -= fileSub.OnSampleReceived;
                        EegService.OnTransferCompleted -= fileSub.OnTransferCompleted;
                        EegService.OnWarningRaised -= fileSub.OnWarningRaised;

                        host.Close();
                        Console.WriteLine("Servis je zatvoren.");
                    }
                    catch (Exception ex)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("Greska pri pokretanju servisa: " + ex.Message);
                        Console.ResetColor();
                        if (host.State != CommunicationState.Closed)
                            host.Abort();
                    }
                }
            }

            Console.WriteLine("Pritisni bilo koji taster za izlaz...");
            Console.ReadKey();
        }
    }
}
