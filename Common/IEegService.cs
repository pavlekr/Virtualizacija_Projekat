using System.ServiceModel;

namespace Common
{
    // === ZADATAK 2: ServiceContract sa operacijama StartSession, PushSample, EndSession ===
    // (po uzoru na V1 ILibrary i V5 IFileHandling)
    [ServiceContract(SessionMode = SessionMode.Required)]
    public interface IEegService
    {
        // === ZADATAK 1+2: StartSession prima meta-zaglavlje sesije ===
        [OperationContract]
        [FaultContract(typeof(DataFormatFault))]
        [FaultContract(typeof(ValidationFault))]
        AckResponse StartSession(EegMeta meta);

        // === ZADATAK 1+2+7: PushSample - sekvencijalno slanje jednog reda ===
        [OperationContract]
        [FaultContract(typeof(DataFormatFault))]
        [FaultContract(typeof(ValidationFault))]
        AckResponse PushSample(EegSample sample);

        // === ZADATAK 1+2: EndSession - zavrsetak prenosa, server vraca COMPLETED ===
        [OperationContract]
        AckResponse EndSession();
    }
}
