using System;
using System.IO;
using System.Threading.Tasks;

public partial class DobotController
{
    private async Task<int> ReadExactAsync(Stream stream, byte[] buffer, int length)
    {
        int total = 0;
        while (total < length)
        {
            int read = await stream.ReadAsync(buffer, total, length - total).ConfigureAwait(false);
            if (read <= 0) break;
            total += read;
        }
        return total;
    }
    // Counters are lifetime totals for this controller instance; snapshots include connection generation.
    private long receivedPackets, acceptedPackets, badHeaders, oldTimestamps, delayedPackets, backlogPackets, feedbackGeneration;
    // A measurement bracket must also notice a move-and-return or a gap between its two GetPose reads.
    private long visionHoldGeneration, alignmentHoldGeneration;
    private double alignmentHoldSpeed = .01;

    public void ConfigureAlignmentHoldSpeed(double limit)
    {
        if (!(limit > 0 && limit <= 1)) throw new ArgumentOutOfRangeException(nameof(limit));
        lock (feedbackLock)
        {
            if (limit == alignmentHoldSpeed) return;
            alignmentHoldSpeed = limit;
            alignmentHoldGeneration++;
        }
    }
    // One continuous position envelope for read-only photography, including the whole burst.
    private readonly double[] photoLow = new double[6], photoHigh = new double[6];
    private long photoGeneration;
    private int photoSamples, photoMode, photoUser, photoTool;
    private ulong photoStartMs, photoLastMs, photoCommand;
    private long photoConnection;
    private double lastPacketUnixSeconds;

    private void ResetPhotoWindow()
    {
        photoSamples = 0;
        photoGeneration++;
    }

    private bool PhotoWindowReady => photoSamples >= 3 && photoLastMs - photoStartMs >= 500;

    private void ObservePhotoFeedback(double received)
    {
        if ((currentRobotMode != 4 && currentRobotMode != 5) || robotError != 0 || robotCollision != 0 ||
            Array.Exists(actualJoints, v => !Finite(v)) || Array.Exists(protocolJointSpeeds, v => !Finite(v)))
        { ResetPhotoWindow(); return; }
        bool restart = photoSamples == 0 || photoConnection != feedbackGeneration || photoCommand != currentCommandId ||
            photoMode != currentRobotMode || photoUser != actualUser || photoTool != actualTool ||
            received - lastFeedbackUnixSeconds > .25 || received < lastFeedbackUnixSeconds ||
            robotTimestamp <= photoLastMs || robotTimestamp - photoLastMs > 250;
        for (int i = 0; !restart && i < 6; i++)
            restart = Math.Max(photoHigh[i], actualJoints[i]) - Math.Min(photoLow[i], actualJoints[i]) > .001;
        if (restart)
        {
            ResetPhotoWindow();
            photoStartMs = robotTimestamp;
            photoCommand = currentCommandId; photoConnection = feedbackGeneration;
            photoMode = currentRobotMode; photoUser = actualUser; photoTool = actualTool;
            Array.Copy(actualJoints, photoLow, 6); Array.Copy(actualJoints, photoHigh, 6);
        }
        for (int i = 0; i < 6; i++)
        {
            photoLow[i] = Math.Min(photoLow[i], actualJoints[i]);
            photoHigh[i] = Math.Max(photoHigh[i], actualJoints[i]);
        }
        if (photoSamples < 3) photoSamples++;
        photoLastMs = robotTimestamp;
    }
    private string feedbackReadError = "none";
    private string feedbackEndpoint = "not_connected";

    private void RecordFeedbackPacket(bool discardedPrevious)
    {
        lock (feedbackLock)
        {
            receivedPackets++;
            if (discardedPrevious) backlogPackets++;
            lastPacketUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
        }
    }

    private string FeedbackDiagnosticCounters()
    {
        lock (feedbackLock)
            return $"connection={feedbackGeneration} endpoint={feedbackEndpoint} rx_total={receivedPackets} accepted_total={acceptedPackets} bad_header_total={badHeaders} old_timestamp_total={oldTimestamps} delayed_total={delayedPackets} backlog_total={backlogPackets} last_rx_unix={Number(lastPacketUnixSeconds)} read_error={feedbackReadError}";
    }

    private void ParseFeedbackPacket(byte[] packet)
    {
        if (!BitConverter.IsLittleEndian || packet.Length != 1440) throw new IOException("反馈要求1440字节和小端平台");
        lock (feedbackLock)
        {
            if (BitConverter.ToUInt16(packet, 0) != 1440 || BitConverter.ToUInt64(packet, 48) != 0x123456789ABCDEFUL)
            { badHeaders++; ResetPhotoWindow(); return; }
            ulong timestamp = BitConverter.ToUInt64(packet, 32);
            if (protocolFeedbackSequence > 0 && timestamp <= robotTimestamp) { oldTimestamps++; ResetPhotoWindow(); return; }
            double offset = System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency - timestamp / 1000.0;
            feedbackClockOffset = Math.Min(feedbackClockOffset, offset);
            // Existing protection unchanged. Counters reveal received-but-rejected data.
            if (offset - feedbackClockOffset > 0.25) { delayedPackets++; ResetPhotoWindow(); lastFeedbackUnixSeconds = 0; return; }
            acceptedPackets++;
            robotTimestamp = timestamp;
            protocolFeedbackSequence++;
            currentCommandId = BitConverter.ToUInt64(packet, 1112);
            actualUser = packet[1012]; actualTool = packet[1013]; sixForceOnline = packet[1037];
            EnsureFeedbackArrays();
            currentRobotMode = (int)BitConverter.ToUInt64(packet, 24);
            currentRobotModeText = RobotModeToText(currentRobotMode);
            speedScaling = BitConverter.ToDouble(packet, 64);
            velocityRatio = packet[1016];
            robotError = packet[1029]; robotCollision = packet[1038];
            for (int i = 0; i < 6; i++)
            {
                actualForce[i] = BitConverter.ToDouble(packet, 576 + i * 8);
                actualToolPose[i] = BitConverter.ToDouble(packet, 624 + i * 8);
                actualJoints[i] = BitConverter.ToDouble(packet, 432 + i * 8);
                actualJointSpeeds[i] = BitConverter.ToDouble(packet, 480 + i * 8);
                protocolJointSpeeds[i] = actualJointSpeeds[i];
            }
            feedbackSequence++;
            double received = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
            bool interrupted = received - lastFeedbackUnixSeconds > .25 || received < lastFeedbackUnixSeconds ||
                (currentRobotMode != 4 && currentRobotMode != 5) || robotError != 0 || robotCollision != 0;
            double peakSpeed = 0;
            foreach (double speed in protocolJointSpeeds)
                peakSpeed = Math.Max(peakSpeed, Math.Abs(speed));
            if (interrupted || !(peakSpeed <= .01)) visionHoldGeneration++;
            if (interrupted || !(peakSpeed <= alignmentHoldSpeed)) alignmentHoldGeneration++;
            ObservePhotoFeedback(received);
            lastFeedbackUnixSeconds = received;
        }
    }
}
