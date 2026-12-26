/*===========================
  Dữ liệu config.yml và kiểm tra giới hạn trước khi đưa vào ứng dụng
=============================*/
namespace XeTuHanh4WD_Nhom12;

public sealed class AppConfiguration
{
    public ConnectionConfiguration Connection { get; set; } = new();
    public CameraConfiguration Camera { get; set; } = new();
    public MotorConfiguration Motor { get; set; } = new();
    public RecognitionConfiguration Recognition { get; set; } = new();

    public void Validate()
    {
        if (Connection == null || Camera == null || Motor == null || Recognition == null)
            throw new ArgumentException("config.yml không được để trống nhóm connection/camera/motor/recognition.");
        if (!string.IsNullOrWhiteSpace(Connection.Esp32Url)) VehicleHttpService.ParseAddress(Connection.Esp32Url);
        Range(Connection.RequestTimeoutMs, 100, 500, "connection.request_timeout_ms");
        Range(Connection.HeartbeatIntervalMs, 50, 250, "connection.heartbeat_interval_ms");
        if (Connection.RequestTimeoutMs + Connection.HeartbeatIntervalMs > 750)
            throw new ArgumentException("Timeout + heartbeat phải <= 750 ms để chừa thời gian cho watchdog 800 ms.");
        Range(Connection.StatusIntervalMs, 500, 60000, "connection.status_interval_ms");
        Range(Connection.RecoveryAttempts, 1, 5, "connection.recovery_attempts");
        Range(Connection.RecoveryBackoffMs, 50, 1000, "connection.recovery_backoff_ms");
        ValidateCameraAndMotor();
        Range(Recognition.MissingDetectionGraceMs, 0, 300, "recognition.missing_detection_grace_ms");
        Range(Recognition.StableFrames, 3, 30, "recognition.stable_frames");
        Range(Recognition.StableDurationMs, 200, 2000, "recognition.stable_duration_ms");
    }

    private void ValidateCameraAndMotor()
    {
        Range(Camera.Index, 0, 9, "camera.index");
        Range(Camera.Width, 160, 1920, "camera.width");
        Range(Camera.Height, 120, 1080, "camera.height");
        Range(Camera.Fps, 1, 60, "camera.fps");
        Range(Camera.PollIntervalMs, 50, 250, "camera.poll_interval_ms");
        Range(Motor.PwmMinPercent, 0, 100, "motor.pwm_min_percent");
        Range(Motor.PwmMaxPercent, Motor.PwmMinPercent, 100, "motor.pwm_max_percent");
        Range(Motor.PwmPercent, Motor.PwmMinPercent, Motor.PwmMaxPercent, "motor.pwm_percent");
    }

    private static void Range(int value, int minimum, int maximum, string key)
    {
        if (value < minimum || value > maximum)
            throw new ArgumentException($"config.yml: {key} phải nằm trong {minimum}..{maximum}.");
    }
}

public sealed class ConnectionConfiguration
{
    public string Esp32Url { get; set; } = "";
    public int RequestTimeoutMs { get; set; } = 450;
    public int HeartbeatIntervalMs { get; set; } = 150;
    public int StatusIntervalMs { get; set; } = 1500;
    public int RecoveryAttempts { get; set; } = 3;
    public int RecoveryBackoffMs { get; set; } = 150;
}

public sealed class CameraConfiguration
{
    public int Index { get; set; }
    public int Width { get; set; } = 640;
    public int Height { get; set; } = 480;
    public int Fps { get; set; } = 15;
    public int PollIntervalMs { get; set; } = 100;
}

public sealed class MotorConfiguration
{
    public int PwmMinPercent { get; set; } = 40;
    public int PwmMaxPercent { get; set; } = 100;
    public int PwmPercent { get; set; } = 85;
}

public sealed class RecognitionConfiguration
{
    public int StableFrames { get; set; } = 3;
    public int StableDurationMs { get; set; } = 200;
    public int MissingDetectionGraceMs { get; set; } = 250;
}