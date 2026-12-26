/*===========================
  Hiển thị webcam và đồng bộ quyền chạy AUTO với trạng thái kết nối
=============================*/
using System.Drawing;
using System.Windows.Forms;

namespace XeTuHanh4WD_Nhom12;

public partial class Form1
{
    private WebcamService? webcam;
    private System.Windows.Forms.Timer? cameraTimer;
    private SignStabilityGate cameraGate = new();
    private bool cameraAutoArmed, cameraSwitching, cameraFaulted;
    private int cameraIndex;
    private DateTime cameraStartedUtc, lastCameraTick;
    private DateTime cameraAutoNotBeforeUtc;
    private long cameraAutoPermissionVersion;

    /*===========================
      Gắn webcam vào khung ảnh hiện có và đọc chỉ số camera đã cấu hình
    =============================*/
    private void InitializeCameraView()
    {
        picCameraFeed.SizeMode = PictureBoxSizeMode.Zoom;
        lblCamStatus.Text = "● Webcam: chờ mở / F6 bật tắt";
        lblCamStatus.Click += CameraStatus_Click;
        lblDetectedSign.Text = "Chưa nhận diện biển báo";
        cameraTimer = new System.Windows.Forms.Timer(components) { Interval = configuration.Camera.PollIntervalMs };
        cameraTimer.Tick += CameraTimer_Tick;
        cameraIndex = configuration.Camera.Index;
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        AppendLog(File.Exists(YoloSignDetector.DefaultModelPath)
            ? "AI nhận diện: Đã nạp mô hình YOLOv8 ONNX (models/best.onnx)."
            : "AI nhận diện: Chưa có models/best.onnx (đang dùng bộ dự phòng OpenCV). Hãy train theo ai_training/README_AI.md.");
        AppendLog("Webcam chạy cục bộ. F6 bật/tắt, F7 đổi camera; AUTO chỉ nhận biển từ hình thật.");
        await ToggleCameraAsync();
    }

    /*===========================
      Chuyển camera có kiểm soát; hủy AUTO trước khi đổi nguồn ảnh
    =============================*/
    private async void CameraStatus_Click(object? sender, EventArgs e) => await ToggleCameraAsync();

    private async Task ToggleCameraAsync(bool nextCamera = false)
    {
        if (cameraSwitching || closing) return;
        cameraSwitching = true;
        try
        {
            bool wasRunning = webcam != null && webcam.Error == null && !cameraFaulted;
            await StopCameraAsync();
            if (closing || (wasRunning && !nextCamera)) return;
            if (nextCamera)
            {
                cameraIndex = (cameraIndex + 1) % 3;
                configuration.Camera.Index = cameraIndex;
                SaveApplicationConfiguration();
            }
            cameraFaulted = false;
            webcam = new WebcamService(configuration.Camera);
            cameraStartedUtc = lastCameraTick = DateTime.UtcNow;
            webcam.Start(cameraIndex);
            cameraTimer!.Start();
            lblCamStatus.Text = $"● Đang mở webcam {cameraIndex}...";
        }
        catch (Exception ex) { CameraUnavailable(ex.Message); }
        finally { cameraSwitching = false; }
    }

    private async Task StopCameraAsync()
    {
        cameraTimer?.Stop();
        DisarmCameraAuto();
        if (isAutoMode && lastSentCmd != 'S') SendMotorCommand('S', "Tắt camera -> Dừng xe");
        if (webcam != null) { await webcam.StopAsync(); webcam = null; }
        Image? previous = picCameraFeed.Image;
        picCameraFeed.Image = null;
        previous?.Dispose();
        lblCamStatus.Text = "● Webcam đã tắt / F6 bật";
    }

    /*===========================
      Đọc khung mới nhất, phát hiện camera ngừng cập nhật hoặc giao diện bị trễ
    =============================*/
    private void CameraTimer_Tick(object? sender, EventArgs e)
    {
        if (closing || webcam == null) return;
        DateTime now = DateTime.UtcNow;
        if ((now - lastCameraTick).TotalMilliseconds > 750 && cameraAutoArmed)
        {
            DisarmCameraAuto();
            SendMotorCommand('S', "Giao diện bị trễ -> Dừng AUTO, chọn AUTO để chạy lại");
        }
        lastCameraTick = now;
        if (webcam.Error is string error) { CameraUnavailable(error); return; }
        CameraFrame? frame = webcam.TakeLatest();
        if (frame != null) ApplyCameraFrame(frame, now);
        else if (now - (webcam.LastFrameUtc == default ? cameraStartedUtc : webcam.LastFrameUtc) > (webcam.LastFrameUtc == default ? TimeSpan.FromSeconds(8) : TimeSpan.FromMilliseconds(700)))
            CameraUnavailable("Không nhận được hình mới. F6 để thử lại.");
    }

    /*===========================
      Hiển thị hình và chỉ điều khiển xe bằng biển đã ổn định, còn mới
    =============================*/
    private void ApplyCameraFrame(CameraFrame frame, DateTime now)
    {
        if (now - frame.CapturedUtc > TimeSpan.FromMilliseconds(500))
        {
            frame.Image.Dispose();
            CameraUnavailable("Khung hình quá cũ, dừng AUTO.");
            return;
        }
        Image? previous = picCameraFeed.Image;
        picCameraFeed.Image = frame.Image;
        previous?.Dispose();
        lblCamStatus.Text = $"● Webcam {cameraIndex} trực tiếp / F7 đổi";
        SignDetection? detection = frame.Detection;
        lblDetectedSign.Text = detection?.IsConflict == true ? "Các biển hướng mâu thuẫn — dừng" : detection == null ? "Không có biển phù hợp" : $"Biển: {detection.Sign} (khớp {detection.Match:P0})";
        string? stable = ObserveCameraSign(detection, frame.CapturedUtc);
        if (!isAutoMode) return;
        if (!httpConnected) { lblRobotAction.Text = "AUTO: chờ kết nối ESP32"; return; }
        if (!cameraAutoArmed) { lblRobotAction.Text = "AUTO tạm dừng: bấm AUTO để chạy"; return; }
        if (!ContainsFocus) return;
        char command = stable switch { "FORWARD" => 'F', "BACK" => 'B', "LEFT" => 'L', "RIGHT" => 'R', _ => 'S' };
        lblRobotAction.Text = command == 'S' ? "Hành động: Dừng / Chờ biển rõ" : $"Hành động: {stable} ({command})";
        if (lastSentCmd != command) SendMotorCommand(command, $"Camera {stable ?? "chưa chắc chắn"} -> {command}");
    }

    private void CameraUnavailable(string message)
    {
        cameraFaulted = true;
        Image? previous = picCameraFeed.Image;
        picCameraFeed.Image = null;
        previous?.Dispose();
        cameraTimer?.Stop();
        DisarmCameraAuto();
        lblCamStatus.Text = "● Camera lỗi / F6 thử lại";
        lblDetectedSign.Text = "Không có dữ liệu camera";
        if (isAutoMode) SendMotorCommand('S', "Camera lỗi -> Dừng xe");
        AppendLog(message);
    }

    // Connection and AUTO selection start a new recognition window, never replaying an old command.
    /*===========================
      Mở phiên nhận diện mới sau kết nối; không phát lại lệnh hoặc hình cũ
    =============================*/
    private void ArmSelectedCameraAuto()
    {
        cameraAutoPermissionVersion++;
        cameraGate.Reset();
        cameraAutoNotBeforeUtc = DateTime.UtcNow;
        cameraAutoArmed = isAutoMode && httpConnected && !closing;
        if (!isAutoMode) return;
        lblRobotAction.Text = cameraAutoArmed ? "AUTO: chờ biển mới ổn định" : "AUTO: chờ kết nối ESP32";
        if (cameraAutoArmed) AppendLog("AUTO sẵn sàng: nhận lại biển mới rồi mới chạy.");
    }

    /*===========================
      Chỉ tiếp tục AUTO sau gián đoạn nếu người dùng chưa dừng/đổi chế độ/mất focus trong lúc phục hồi
    =============================*/
    private bool ResumeCameraAutoAfterRecovery(bool previouslyArmed, long expectedVersion, bool hasFocus)
    {
        if (!previouslyArmed || expectedVersion != cameraAutoPermissionVersion || !isAutoMode ||
            !httpConnected || closing || cameraFaulted || !hasFocus) return false;
        ArmSelectedCameraAuto();
        return cameraAutoArmed;
    }

    private string? ObserveCameraSign(SignDetection? detection, DateTime capturedUtc)
    {
        if (detection?.IsConflict == true) { cameraGate.Reset(); return null; }
        if (capturedUtc <= cameraAutoNotBeforeUtc) { cameraGate.Reset(); return null; }
        return cameraGate.Observe(detection?.Sign, capturedUtc);
    }
    /*===========================
      Hủy quyền chạy AUTO và xóa trạng thái nhận diện đang tích lũy
    =============================*/
    private void DisarmCameraAuto()
    {
        cameraAutoPermissionVersion++;
        cameraAutoArmed = false;
        cameraGate.Reset();
        if (isAutoMode) lblRobotAction.Text = "AUTO tạm dừng: bấm AUTO để chạy";
    }
}