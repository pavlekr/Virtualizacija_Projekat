using System;
using System.Runtime.Serialization;

namespace Common
{
    // === ZADATAK 2: EegSample slozeni tip ===
    // Obavezna polja: Timestamp, AF3, T7, Pz, T8, AF4 (double),
    // Attention, Engagement, Excitement, Interest, Relaxation, Stress (double),
    // Battery (int), ContactQuality (int), SlideIndex, SetIndex (int), RowIndex (int)
    [DataContract]
    public class EegSample
    {
        [DataMember] public DateTime Timestamp { get; set; }

        // EEG kanali
        [DataMember] public double AF3 { get; set; }
        [DataMember] public double T7 { get; set; }
        [DataMember] public double Pz { get; set; }
        [DataMember] public double T8 { get; set; }
        [DataMember] public double AF4 { get; set; }

        // Kognitivne metrike
        [DataMember] public double Attention { get; set; }
        [DataMember] public double Engagement { get; set; }
        [DataMember] public double Excitement { get; set; }
        [DataMember] public double Interest { get; set; }
        [DataMember] public double Relaxation { get; set; }
        [DataMember] public double Stress { get; set; }

        // Metapodaci
        [DataMember] public int Battery { get; set; }
        [DataMember] public int ContactQuality { get; set; }
        [DataMember] public int SlideIndex { get; set; }
        [DataMember] public int SetIndex { get; set; }

        // RowIndex - redni broj uzorka u CSV fajlu (za detekciju duplikata - Zadatak 10)
        [DataMember] public int RowIndex { get; set; }

        public EegSample() { }

        public override string ToString()
        {
            return $"Row={RowIndex} TS={Timestamp:HH:mm:ss.fff} " +
                   $"Att={Attention:F3} Eng={Engagement:F3} " +
                   $"Bat={Battery} CQ={ContactQuality}";
        }
    }
}
