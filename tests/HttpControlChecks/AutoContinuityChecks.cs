using OpenCvSharp;
using XeTuHanh4WD_Nhom11;

internal static partial class Program
{
    private static void AutoContinuityChecks()
    {
        DateTime t = DateTime.UtcNow;
        var gate = new SignStabilityGate(3, 200, 250);
        Check(gate.Observe("FORWARD", t) == null && gate.Observe("FORWARD", t.AddMilliseconds(100)) == null,
            "Grace period cannot start movement before initial stable recognition");
        Check(gate.Observe("FORWARD", t.AddMilliseconds(210)) == "FORWARD", "Initial stable direction is accepted");
        Check(gate.Observe(null, t.AddMilliseconds(300)) == "FORWARD" && gate.Observe(null, t.AddMilliseconds(450)) == "FORWARD",
            "Brief missing detections keep the previously confirmed direction");
        Check(gate.Observe(null, t.AddMilliseconds(461)) == null, "Repeated missing detections cannot extend the 250 ms grace");
        Check(gate.Observe("FORWARD", t.AddMilliseconds(470)) == null, "Expired detection must stabilize again");
        gate.Reset();
        gate.Observe("FORWARD", t); gate.Observe("FORWARD", t.AddMilliseconds(100)); gate.Observe("FORWARD", t.AddMilliseconds(210));
        Check(gate.Observe("RIGHT", t.AddMilliseconds(220)) == null, "Conflicting direction stops old movement immediately");
        Check(gate.Observe("RIGHT", t.AddMilliseconds(320)) == null && gate.Observe("RIGHT", t.AddMilliseconds(430)) == "RIGHT",
            "A changed direction still needs three stable frames over 200 ms");
        Check(gate.Observe("STOP", t.AddMilliseconds(440)) == "STOP" && gate.Observe(null, t.AddMilliseconds(450)) == null,
            "STOP bypasses grace and clears the held movement");
        var strict = new SignStabilityGate(3, 200, 0);
        strict.Observe("FORWARD", t); strict.Observe("FORWARD", t.AddMilliseconds(100)); strict.Observe("FORWARD", t.AddMilliseconds(210));
        Check(strict.Observe(null, t.AddMilliseconds(211)) == null, "Zero grace restores strict immediate-stop behavior");
        var settings = new AppConfiguration();
        settings.Recognition.MissingDetectionGraceMs = 301;
        ExpectSynchronousFailure(settings.Validate, "Configuration rejects excessive detection grace");

        using var form = new Form1();
        Set(form, "httpConnected", true);
        Set(form, "isAutoMode", true);
        Invoke(form, "DisarmCameraAuto");
        long permission = Get<long>(form, "cameraAutoPermissionVersion");
        Check((bool)Invoke(form, "ResumeCameraAutoAfterRecovery", true, permission, true)! && Get<bool>(form, "cameraAutoArmed"),
            "Focused previously active AUTO can resume after verified network recovery");
        DateTime barrier = Get<DateTime>(form, "cameraAutoNotBeforeUtc");
        var forward = new SignDetection("FORWARD", 0.85, new Rect(0, 0, 20, 20));
        Check(Invoke(form, "ObserveCameraSign", forward, barrier.AddMilliseconds(-1)) == null,
            "AUTO recovery never consumes pre-recovery camera frames");
        Check(Invoke(form, "ObserveCameraSign", forward, barrier.AddMilliseconds(1)) == null &&
            Invoke(form, "ObserveCameraSign", forward, barrier.AddMilliseconds(101)) == null &&
            (string?)Invoke(form, "ObserveCameraSign", forward, barrier.AddMilliseconds(211)) == "FORWARD",
            "AUTO recovery waits for fresh stable sign before permitting a direction");
        Check(Get<char>(form, "lastSentCmd") == 'S', "Permission restoration alone does not emit a motor movement");
        Check(Invoke(form, "ObserveCameraSign", new SignDetection("CONFLICT", 0, default, true), barrier.AddMilliseconds(220)) == null &&
            Invoke(form, "ObserveCameraSign", forward, barrier.AddMilliseconds(230)) == null,
            "Multiple conflicting signs bypass the missing-detection grace and clear held movement");

        Invoke(form, "DisarmCameraAuto");
        permission = Get<long>(form, "cameraAutoPermissionVersion");
        Invoke(form, "BtnStop_Click", null, EventArgs.Empty);
        Check(!(bool)Invoke(form, "ResumeCameraAutoAfterRecovery", true, permission, true)!,
            "User STOP during recovery cannot be overridden by network restoration");
        Invoke(form, "DisarmCameraAuto");
        permission = Get<long>(form, "cameraAutoPermissionVersion");
        Invoke(form, "OnDeactivate", EventArgs.Empty);
        Check(!(bool)Invoke(form, "ResumeCameraAutoAfterRecovery", true, permission, true)!,
            "Focus loss during recovery remains stopped even if focus later returns");
        Invoke(form, "DisarmCameraAuto");
        permission = Get<long>(form, "cameraAutoPermissionVersion");
        Check(!(bool)Invoke(form, "ResumeCameraAutoAfterRecovery", true, permission, false)!,
            "Unfocused window cannot resume AUTO");
        Check(!(bool)Invoke(form, "ResumeCameraAutoAfterRecovery", false, permission, true)!,
            "Previously paused AUTO is not activated by network recovery");
        Invoke(form, "SetOperationMode", false);
        permission = Get<long>(form, "cameraAutoPermissionVersion");
        Check(!(bool)Invoke(form, "ResumeCameraAutoAfterRecovery", true, permission, true)!,
            "MANUAL selection cannot be overridden by recovery");
        Set(form, "isAutoMode", true);
        Invoke(form, "DisarmCameraAuto");
        permission = Get<long>(form, "cameraAutoPermissionVersion");
        Invoke(form, "CameraUnavailable", "test fault while recovering");
        Check(!(bool)Invoke(form, "ResumeCameraAutoAfterRecovery", true, permission, true)!,
            "Camera failure during recovery prevents AUTO restoration");
        Set(form, "cameraFaulted", false);
        Invoke(form, "DisarmCameraAuto");
        permission = Get<long>(form, "cameraAutoPermissionVersion");
        Set(form, "closing", true);
        Check(!(bool)Invoke(form, "ResumeCameraAutoAfterRecovery", true, permission, true)!,
            "Closing cannot restore AUTO");
    }
}