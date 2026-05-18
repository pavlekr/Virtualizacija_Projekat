using System;

namespace Common
{
    // === ZADATAK 8: EventArgs klase za dogadjaje servisa ===
    // (po uzoru na V6 PaymentEventArgs - nasledjuju EventArgs)

    // OnTransferStarted
    public class TransferStartedEventArgs : EventArgs
    {
        public EegMeta Meta { get; }
        public DateTime StartedAt { get; }

        public TransferStartedEventArgs(EegMeta meta)
        {
            Meta = meta;
            StartedAt = DateTime.Now;
        }
    }

    // OnSampleReceived
    public class SampleReceivedEventArgs : EventArgs
    {
        public int ParticipantId { get; }
        public EegSample Sample { get; }
        public int TotalReceived { get; }

        public SampleReceivedEventArgs(int participantId, EegSample sample, int totalReceived)
        {
            ParticipantId = participantId;
            Sample = sample;
            TotalReceived = totalReceived;
        }
    }

    // OnTransferCompleted
    public class TransferCompletedEventArgs : EventArgs
    {
        public int ParticipantId { get; }
        public int TotalSamples { get; }
        public DateTime CompletedAt { get; }

        public TransferCompletedEventArgs(int participantId, int totalSamples)
        {
            ParticipantId = participantId;
            TotalSamples = totalSamples;
            CompletedAt = DateTime.Now;
        }
    }

    // OnWarningRaised - nosi i WarningType (po specifikaciji)
    public class WarningEventArgs : EventArgs
    {
        public WarningType Type { get; }
        public int ParticipantId { get; }
        public DateTime Timestamp { get; }
        public int RowIndex { get; }
        public string Message { get; }
        public double ValueBefore { get; }
        public double ValueAfter { get; }

        public WarningEventArgs(WarningType type, int participantId, DateTime timestamp,
                                int rowIndex, string message,
                                double valueBefore = 0, double valueAfter = 0)
        {
            Type = type;
            ParticipantId = participantId;
            Timestamp = timestamp;
            RowIndex = rowIndex;
            Message = message;
            ValueBefore = valueBefore;
            ValueAfter = valueAfter;
        }
    }
}
