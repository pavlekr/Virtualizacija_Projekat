using System.Runtime.Serialization;

namespace Common
{
    // === ZADATAK 1 + 2: Meta-zaglavlje sesije ===
    // {ParticipantId (iz naziva fajla subject_X), FileName, TotalRows, SchemaVersion}
    [DataContract]
    public class EegMeta
    {
        [DataMember]
        public int ParticipantId { get; set; }

        [DataMember]
        public string FileName { get; set; }

        [DataMember]
        public int TotalRows { get; set; }

        [DataMember]
        public string SchemaVersion { get; set; }

        public EegMeta() { }

        public EegMeta(int participantId, string fileName, int totalRows, string schemaVersion)
        {
            ParticipantId = participantId;
            FileName = fileName;
            TotalRows = totalRows;
            SchemaVersion = schemaVersion;
        }

        public override string ToString()
        {
            return $"ParticipantId={ParticipantId}, FileName={FileName}, " +
                   $"TotalRows={TotalRows}, SchemaVersion={SchemaVersion}";
        }
    }
}
