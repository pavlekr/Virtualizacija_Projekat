using System.Runtime.Serialization;

namespace Common
{
    // === ZADATAK 3: Standardizovani izuzeci - DataFormatFault i ValidationFault ===
    // (po uzoru na V1 CustomException sa vezbi)

    [DataContract]
    public class DataFormatFault
    {
        [DataMember] public string Message { get; set; }
        [DataMember] public string Field { get; set; }

        public DataFormatFault() { }

        public DataFormatFault(string message, string field = "")
        {
            Message = message;
            Field = field;
        }
    }

    [DataContract]
    public class ValidationFault
    {
        [DataMember] public string Message { get; set; }
        [DataMember] public string Reason { get; set; }
        [DataMember] public int RowIndex { get; set; }

        public ValidationFault() { }

        public ValidationFault(string message, string reason = "", int rowIndex = -1)
        {
            Message = message;
            Reason = reason;
            RowIndex = rowIndex;
        }
    }
}
