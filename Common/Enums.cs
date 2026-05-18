using System.Runtime.Serialization;

namespace Common
{
    // === ZADATAK 8: WarningType enum koji se nosi u OnWarningRaised dogadjaju ===
    [DataContract]
    public enum WarningType
    {
        [EnumMember] PoorContact,        // Zadatak 10 - kvalitet kontakta elektroda
        [EnumMember] LowBattery,         // Zadatak 10 - nizak nivo baterije
        [EnumMember] DuplicateRow,       // Zadatak 10 - RowIndex se ne povecava monotono
        [EnumMember] AttentionSpike,     // Zadatak 9  - nagli skok paznje
        [EnumMember] EngagementDrop,     // Zadatak 9  - nagli pad angazovanosti
        [EnumMember] OutOfRange,         // Zadatak 3  - vrednost van realnog opsega
        [EnumMember] TimestampSkew       // Zadatak 3  - nekonzistentni vremenski pecat
    }

    // === ZADATAK 1: Status koji server vraca - ACK/NACK i IN_PROGRESS/COMPLETED ===
    [DataContract]
    public enum AckType
    {
        [EnumMember] ACK,
        [EnumMember] NACK
    }

    [DataContract]
    public enum SessionStatus
    {
        [EnumMember] IN_PROGRESS,
        [EnumMember] COMPLETED
    }
}
