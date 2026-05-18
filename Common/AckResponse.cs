using System.Runtime.Serialization;

namespace Common
{
    // === ZADATAK 1: Odgovor servera - ACK/NACK + status IN_PROGRESS/COMPLETED ===
    [DataContract]
    public class AckResponse
    {
        [DataMember] public AckType Ack { get; set; }
        [DataMember] public SessionStatus Status { get; set; }
        [DataMember] public string Message { get; set; }

        public AckResponse() { }

        public AckResponse(AckType ack, SessionStatus status, string message = "")
        {
            Ack = ack;
            Status = status;
            Message = message;
        }

        public override string ToString()
        {
            return $"[{Ack}] Status={Status} {(string.IsNullOrEmpty(Message) ? "" : "- " + Message)}";
        }
    }
}
