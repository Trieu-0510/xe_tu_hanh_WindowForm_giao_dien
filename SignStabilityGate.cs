namespace XeTuHanh4WD_Nhom11;

// Accept a direction only after repeated, stable observations.
public sealed class SignStabilityGate
{
    private readonly int minimumFrames;
    private readonly TimeSpan minimumDuration, missingGrace;
    private string? candidate, accepted;
    private int frames;
    private DateTime first, lastAccepted;

    public SignStabilityGate(int minimumFrames = 3, int minimumDurationMs = 200, int missingDetectionGraceMs = 250)
    {
        if (minimumFrames < 3 || minimumDurationMs < 200) throw new ArgumentOutOfRangeException(nameof(minimumFrames));
        if (missingDetectionGraceMs < 0 || missingDetectionGraceMs > 300) throw new ArgumentOutOfRangeException(nameof(missingDetectionGraceMs));
        this.minimumFrames = minimumFrames;
        minimumDuration = TimeSpan.FromMilliseconds(minimumDurationMs);
        missingGrace = TimeSpan.FromMilliseconds(missingDetectionGraceMs);
    }

    public void Reset() { candidate = accepted = null; frames = 0; }

    /*===========================
      Giữ hướng đã xác nhận qua mất nhận diện ngắn; không giữ qua STOP hoặc hướng mâu thuẫn
    =============================*/
    public string? Observe(string? sign, DateTime timestamp)
    {
        if (sign == "STOP") { Reset(); return sign; }
        if (sign == null)
        {
            if (accepted != null && timestamp >= lastAccepted && timestamp - lastAccepted <= missingGrace) return accepted;
            Reset();
            return null;
        }
        if (sign == accepted) { lastAccepted = timestamp; return accepted; }
        if (accepted != null) Reset();
        if (sign != candidate) { candidate = sign; frames = 0; first = timestamp; }
        frames++;
        if (frames < minimumFrames || timestamp - first < minimumDuration) return null;
        accepted = sign;
        lastAccepted = timestamp;
        return accepted;
    }
}
