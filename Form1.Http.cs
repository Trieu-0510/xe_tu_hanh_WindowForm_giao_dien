/*===========================
  Điều phối kết nối HTTP, hàng đợi lệnh, PWM và heartbeat
=============================*/
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace XeTuHanh4WD_Nhom11;

public partial class Form1
{
    private VehicleHttpService? vehicle;
    private System.Windows.Forms.Timer httpTimer = null!;
    private bool httpConnected, connectionBusy, networkBusy, closing, allowClose, sensorAvailable, heartbeatDue;
    private bool lastServoScanning;
    private string lastServoScanSignature = "";
    private long commandVersion, sentVersion;
    private long speedVersion, sentSpeedVersion;
    private bool pwmSupported;
    private int desiredSpeedPercent = 85;
    private Task pumpTask = Task.CompletedTask;
    private Task connectionTask = Task.CompletedTask;
    private DateTime nextStatusUtc;
    private static readonly string AddressFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "XeTuHanhNhom11", "esp32-address.txt");

    // Dùng các control hiện có; không thay đổi Designer hoặc bố cục.
    private void InitializeHttpControl()
    {
        lblComText.Text = "Xe qua Wi-Fi:";
        cmbComPorts.Visible = false;
        if (!cmbComPorts.Items.Contains("http://xetuhanh-nhom11.local/"))
            cmbComPorts.Items.Add("http://xetuhanh-nhom11.local/");
        string saved = configuration.Connection.Esp32Url ?? "";
        if (string.IsNullOrWhiteSpace(saved) || saved.StartsWith("http://192.168.4.1/", StringComparison.OrdinalIgnoreCase))
            saved = "http://xetuhanh-nhom11.local/";
        if (!cmbComPorts.Items.Contains(saved)) cmbComPorts.Items.Add(saved);
        cmbComPorts.Text = saved;
        httpTimer = new System.Windows.Forms.Timer(components) { Interval = configuration.Connection.HeartbeatIntervalMs };
        httpTimer.Tick += HttpTimer_Tick;
    }


    private async Task RefreshOrDiscoverEsp32Async()
    {
        if (httpConnected)
        {
            nextStatusUtc = DateTime.MinValue;
            StartHttpPump();
            return;
        }
        if (connectionBusy || closing) return;
        connectionBusy = true;
        btnConnect.Enabled = btnRefreshCom.Enabled = cmbComPorts.Enabled = false;
        AppendLog("Đang tìm xe Nhóm 11 trên Wi-Fi hiện tại...");
        try
        {
            string? foundUrl = await VehicleHttpService.FindLanVehicleAsync(cmbComPorts.Text, configuration.Connection.RequestTimeoutMs);
            if (closing) return;
            if (foundUrl == null && VehicleHttpService.GetVehicleNetworkAddress() != null)
            {
                await ConfigureVehicleWifiAsync();
                return;
            }

            if (!string.IsNullOrEmpty(foundUrl))
            {
                SaveVehicleAddress(foundUrl);
                AppendLog("Đã tìm thấy xe. Bấm KẾT NỐI để điều khiển.");
            }
            else
            {
                AppendLog("Chưa tìm thấy xe. Kiểm tra xe và máy tính cùng Wi-Fi. Để cài mạng cho xe, mở http://192.168.4.1/wifi khi nối Wi-Fi XeTuHanh-Nhom11.");
            }
        }
        catch (Exception ex)
        {
            AppendLog("Lỗi khi quét tìm ESP32: " + ex.Message);
        }
        finally
        {
            connectionBusy = false;
            if (!closing)
            {
                btnConnect.Enabled = btnRefreshCom.Enabled = true;
                cmbComPorts.Enabled = !httpConnected;
            }
        }
    }

    private void AppendVehicleNetworkHint()
    {
        try
        {
            var localAddress = VehicleHttpService.GetVehicleNetworkAddress();
            AppendLog(localAddress == null
                ? "Kiểm tra xe và máy tính cùng một Wi-Fi. Nếu xe đang phát XeTuHanh-Nhom11, mở trang cài đặt mạng của xe."
                : $"Máy có IP {localAddress} trong dải của xe, nhưng HTTP chưa dùng được. Mở http://xetuhanh-nhom11.local/api/status để kiểm tra.");
        }
        catch (System.Net.NetworkInformation.NetworkInformationException)
        {
            AppendLog("Không đọc được địa chỉ mạng Windows. Kiểm tra Wi-Fi XeTuHanh-Nhom11.");
        }
    }

    private async Task ToggleHttpConnectionAsync()
    {
        if (connectionBusy || closing) return;
        connectionBusy = true;
        btnConnect.Enabled = btnRefreshCom.Enabled = false;
        try
        {
            if (httpConnected) await DisconnectHttpAsync();
            else await ConnectHttpAsync();
        }
        catch (Exception ex)
        {
            await DisconnectHttpAsync();
            AppendLog("Lỗi kết nối HTTP: " + ex.Message);
            AppendVehicleNetworkHint();
        }
        finally
        {
            connectionBusy = false;
            if (!closing) btnConnect.Enabled = btnRefreshCom.Enabled = true;
        }
    }

    /*===========================
      Xác nhận xe dừng rồi kết nối và khôi phục chế độ AUTO được chọn
    =============================*/
    private async Task ConnectHttpAsync()
    {
        await DisconnectHttpAsync();
        vehicle = new VehicleHttpService(cmbComPorts.Text, requestTimeoutMs: configuration.Connection.RequestTimeoutMs);
        VehicleStatus status = await ConfirmStoppedSessionAsync(vehicle);
        if (closing) return;
        pwmSupported = status.SpeedSupported;
        desiredSpeedPercent = trkPwmSpeed.Value;
        sentSpeedVersion = ++speedVersion;
        if (pwmSupported) await vehicle.SetSpeedAsync(desiredSpeedPercent);
        if (closing) return;
        httpConnected = true;
        lastSentCmd = 'S';
        sentVersion = ++commandVersion;
        UpdateHttpConnectionControls();
        ApplyVehicleStatus(status);
        ArmSelectedCameraAuto();
        nextStatusUtc = DateTime.UtcNow.AddMilliseconds(configuration.Connection.StatusIntervalMs);
        httpTimer.Start();
        SaveVehicleAddress(vehicle.Address.AbsoluteUri);
        AppendLog($"Đã kết nối {vehicle.Address}. Giữ nút/phím để chạy, nhả để dừng.");
        AppendLog(status.SensorAvailable
            ? "Đã bật cảm biến HC-SR04 (≤ 10cm tự dừng) & Servo quét Trái/Phải."
            : "AUTO nhận biển từ webcam laptop/USB. Chưa có cảm biến khoảng cách thực.");
        AppendLog(pwmSupported ? "Đã bật thanh điều chỉnh PWM 40–100%." : "Firmware ESP32 cũ chưa hỗ trợ PWM. Cần nạp firmware mới để chỉnh tốc độ.");
    }

    private async Task<VehicleStatus> ConfirmStoppedSessionAsync(VehicleHttpService connection)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                await connection.StopAsync();
                VehicleStatus status = await connection.GetStatusAsync();
                if (!status.WifiConnected) throw new InvalidDataException("Xe chưa vào Wi-Fi của bạn. Nối mạng XeTuHanh-Nhom11 và mở http://192.168.4.1/wifi để cài đặt.");
                if (status.Cmd != "S")
                    throw new InvalidDataException("ESP32 chưa xác nhận trạng thái dừng.");
                return status;
            }
            catch (Exception ex) when (!closing && attempt < configuration.Connection.RecoveryAttempts &&
                (ex is System.Net.Http.HttpRequestException || ex is TaskCanceledException))
            {
                await Task.Delay(configuration.Connection.RecoveryBackoffMs);
                if (closing) throw;
            }
        }
    }

    private void SaveVehicleAddress(string address)
    {
        configuration.Connection.Esp32Url = address;
        SaveApplicationConfiguration();
        if (!cmbComPorts.Items.Contains(address)) cmbComPorts.Items.Add(address);
        cmbComPorts.Text = address;
    }

    /*===========================
      Hủy quyền chạy và gửi dừng trước khi giải phóng kết nối
    =============================*/
    private async Task DisconnectHttpAsync()
    {
        DisarmCameraAuto();
        httpConnected = false;
        heartbeatDue = false;
        httpTimer.Stop();
        lastSentCmd = 'S';
        commandVersion++;
        await pumpTask;
        if (vehicle != null)
        {
            try { await vehicle.StopAsync(); }
            catch (Exception ex) { AppendLog("Không xác nhận được dừng HTTP; xe sẽ dừng theo timeout: " + ex.Message); }
            vehicle.Dispose();
            vehicle = null;
        }
        UpdateHttpConnectionControls();
    }

    private void UpdateHttpConnectionControls()
    {
        btnConnect.Text = httpConnected ? "Ngắt kết nối" : "Kết nối xe";
        btnConnect.BackColor = httpConnected ? Color.FromArgb(220, 38, 38) : Color.FromArgb(22, 163, 74);
        cmbComPorts.Enabled = !httpConnected;
        trkPwmSpeed.Enabled = !httpConnected || pwmSupported;
    }


    private void HttpTimer_Tick(object? sender, EventArgs e)
    {
        if (!httpConnected || closing) return;
        // Heartbeat chỉ giữ kết nối, không tự khởi động lại xe đã dừng theo timeout.
        if (lastSentCmd != 'S') heartbeatDue = true;
        StartHttpPump();
    }

    private void StartHttpPump()
    {
        if (httpConnected && !networkBusy) pumpTask = PumpHttpAsync();
    }

    // Chỉ một request đang chạy; sau request đó luôn lấy lệnh mới nhất.
    // Nhả nút khi F đang chờ sẽ gửi S, bỏ qua các lệnh di chuyển đang xếp hàng.
    /*===========================
      Gửi tuần tự, ưu tiên dừng và heartbeat trước các cập nhật khác
    =============================*/
    private async Task PumpHttpAsync()
    {
        networkBusy = true;
        try
        {
            while (httpConnected && vehicle != null)
            {
                if (sentVersion != commandVersion && lastSentCmd == 'S') await FlushLatestCommandAsync();
                else if (heartbeatDue) await SendHeartbeatAsync();
                else if (pwmSupported && sentSpeedVersion != speedVersion) await FlushLatestSpeedAsync();
                else if (sentVersion != commandVersion) await FlushLatestCommandAsync();
                else if (DateTime.UtcNow >= nextStatusUtc) await PollVehicleStatusAsync();
                else break;
            }
        }
        catch (Exception ex) { await HandleHttpFailureAsync(ex); }
        finally { networkBusy = false; }
    }

    /*===========================
      Gộp các lần kéo PWM để chỉ gửi mức mới nhất
    =============================*/
    private void QueueSpeedChange()
    {
        desiredSpeedPercent = trkPwmSpeed.Value;
        if (!httpConnected || closing) return;
        if (!pwmSupported) { AppendLog("Cần nạp firmware ESP32 hỗ trợ PWM."); return; }
        speedVersion++;
        StartHttpPump();
    }

    private async Task FlushLatestSpeedAsync()
    {
        long version = speedVersion;
        int percent = desiredSpeedPercent;
        await vehicle!.SetSpeedAsync(percent);
        sentSpeedVersion = version;
        if (version == speedVersion) AppendLog($"ESP32 đã xác nhận PWM {percent}%.");
    }
    private async Task SendHeartbeatAsync()
    {
        heartbeatDue = false;
        if (lastSentCmd != 'S') await vehicle!.PingAsync();
    }

    private async Task FlushLatestCommandAsync()
    {
        long version = commandVersion;
        char command = lastSentCmd;
        bool accepted = await vehicle!.SendCommandAsync(command);
        sentVersion = version;
        if (!accepted && version == commandVersion)
        {
            DisarmCameraAuto();
            lastSentCmd = 'S';
            sentVersion = ++commandVersion;
            AppendLog("ESP32 chặn lệnh TIẾN do vật cản ≤ 10cm!");
        }
    }

    /*===========================
      Đọc trạng thái và hủy ý định chạy khi ESP32 đã dừng hoặc failsafe
    =============================*/
    private async Task PollVehicleStatusAsync()
    {
        long version = commandVersion;
        VehicleStatus status = await vehicle!.GetStatusAsync();
        nextStatusUtc = DateTime.UtcNow.AddMilliseconds(configuration.Connection.StatusIntervalMs);
        if (!httpConnected || version != commandVersion) return;
        ApplyVehicleStatus(status);
        if (status.Failsafe || (status.Cmd == "S" && lastSentCmd != 'S'))
        {
            DisarmCameraAuto();
            lastSentCmd = 'S';
            sentVersion = ++commandVersion;
            AppendLog("ESP32 đã dừng xe. Nhấn lại nút điều khiển để chạy tiếp.");
        }
    }

    /*===========================
      Dừng phát lệnh khi HTTP lỗi và thử xác nhận dừng xe
    =============================*/
    private async Task HandleHttpFailureAsync(Exception error)
    {
        bool canRecover = httpConnected && !closing && !connectionBusy &&
            (error is System.Net.Http.HttpRequestException || error is TaskCanceledException);
        bool resumeAuto = isAutoMode && cameraAutoArmed;
        DisarmCameraAuto();
        long resumeVersion = cameraAutoPermissionVersion;
        httpConnected = false;
        heartbeatDue = false;
        httpTimer.Stop();
        lastSentCmd = 'S';
        sentVersion = ++commandVersion;
        UpdateHttpConnectionControls();
        AppendLog("HTTP bị gián đoạn, hủy lệnh chạy: " + error.Message);
        if (vehicle == null) return;
        if (canRecover && await TryRecoverHttpAsync(resumeAuto, resumeVersion)) return;
        try { await vehicle.StopAsync(); }
        catch (Exception ex) { AppendLog("Không xác nhận được dừng; ESP32 tự dừng sau 800 ms: " + ex.Message); }
        AppendLog("Không khôi phục được HTTP. Hãy kiểm tra Wi-Fi và kết nối lại.");
        AppendVehicleNetworkHint();
    }

    /*===========================
      Thử phục hồi gián đoạn ngắn bằng dừng và đọc trạng thái; không gửi lại F/B/L/R
    =============================*/
    private async Task<bool> TryRecoverHttpAsync(bool resumeAuto, long resumeVersion)
    {
        btnConnect.Enabled = btnRefreshCom.Enabled = false;
        btnConnect.Text = "ĐANG THỬ…";
        try
        {
            for (int attempt = 0; attempt < configuration.Connection.RecoveryAttempts; attempt++)
            {
                if (closing || connectionBusy || vehicle == null) return false;
                try
                {
                    await vehicle.StopAsync();
                    VehicleStatus status = await vehicle.GetStatusAsync();
                    if (!status.WifiConnected) throw new InvalidDataException("Xe chưa vào Wi-Fi của bạn. Nối mạng XeTuHanh-Nhom11 và mở http://192.168.4.1/wifi để cài đặt.");
                    if (closing || connectionBusy) return false;
                    if (status.Cmd != "S") throw new InvalidDataException("ESP32 chưa ở trạng thái dừng sau khi khôi phục.");
                    RestoreStoppedHttpSession(status, resumeAuto, resumeVersion);
                    return true;
                }
                catch (Exception ex) when (ex is System.Net.Http.HttpRequestException || ex is TaskCanceledException)
                {
                    if (attempt + 1 < configuration.Connection.RecoveryAttempts) await Task.Delay(configuration.Connection.RecoveryBackoffMs);
                }
            }
            return false;
        }
        catch (Exception ex)
        {
            AppendLog("Phản hồi khôi phục HTTP không hợp lệ: " + ex.Message);
            return false;
        }
        finally
        {
            UpdateHttpConnectionControls();
            if (!closing && !connectionBusy) btnConnect.Enabled = btnRefreshCom.Enabled = true;
        }
    }

    /*===========================
      Xác nhận dừng trước; chỉ khôi phục AUTO đang hoạt động và chờ khung hình mới
    =============================*/
    private void RestoreStoppedHttpSession(VehicleStatus status, bool resumeAuto, long resumeVersion)
    {
        httpConnected = true;
        pwmSupported = status.SpeedSupported;
        lastSentCmd = 'S';
        sentVersion = ++commandVersion;
        heartbeatDue = false;
        ApplyVehicleStatus(status);
        nextStatusUtc = DateTime.UtcNow.AddMilliseconds(configuration.Connection.StatusIntervalMs);
        httpTimer.Start();
        bool resumed = ResumeCameraAutoAfterRecovery(resumeAuto, resumeVersion, ContainsFocus);
        AppendLog(resumed
            ? "Đã khôi phục HTTP. AUTO chờ nhận lại biển mới ổn định rồi tiếp tục."
            : "Đã khôi phục HTTP. Xe giữ dừng; nhấn nút lái hoặc AUTO để chạy lại.");
    }
    private void ApplyVehicleStatus(VehicleStatus status)
    {
        sensorAvailable = status.SensorAvailable && HasDistanceReading(status.DistanceCm);
        if (sensorAvailable)
        {
            UpdateUltrasonicDistance(status.DistanceCm!.Value);
        }
        else
        {
            if (!status.Scanning && !status.ObstacleDetected && !HasCompletedScan(status))
            {
                lastServoScanning = false;
                lastServoScanSignature = "";
            }
            lblDistanceValue.Text = "— cm";
            lblScanLeft.Text = "TRÁI: — cm";
            lblScanRight.Text = "PHẢI: — cm";
            lblScanResult.Text = "Không có dữ liệu cảm biến";
            lblSafetyNote.Text = "Chưa có số đo khoảng cách từ ESP32.";
            lblSafetyNote.BackColor = Color.FromArgb(255, 247, 237);
            lblSafetyNote.ForeColor = Color.FromArgb(146, 64, 14);
        }
        if (sensorAvailable || status.Scanning || status.ObstacleDetected || HasCompletedScan(status))
            UpdateObstacleScanDisplay(status);
    }

    // Keep the last completed scan even after the obstacle leaves the front sensor.
    private static bool HasCompletedScan(VehicleStatus status) =>
        !status.Scanning && status.LeftDistanceCm >= 0 && status.RightDistanceCm >= 0 &&
        status.ClearDirection is "LEFT" or "RIGHT" or "BOTH" or "BACK" or "UNKNOWN";

    private static bool HasDistanceReading(int? cm) => cm is >= 0 and not 400;

    private static string FormatScanDistance(int cm) => HasDistanceReading(cm) ? $"{cm} cm" : "Không có số đo";

    private void UpdateObstacleScanDisplay(VehicleStatus status)
    {
        if (status.Scanning)
        {
            lblScanLeft.Text = status.LeftDistanceCm >= 0 ? $"TRÁI: {FormatScanDistance(status.LeftDistanceCm)}" : "TRÁI: Đang đo";
            lblScanRight.Text = status.LeftDistanceCm >= 0 ? "PHẢI: Đang đo" : "PHẢI: Chờ";
            lblScanResult.Text = "Servo đang quét hai phía...";
            lblScanResult.BackColor = Color.FromArgb(255, 247, 237);
            lblScanResult.ForeColor = Color.FromArgb(146, 64, 14);
            lblSafetyNote.Text = "VẬT CẢN ≤ 10cm: SERVO ĐANG QUÉT TRÁI / PHẢI...";
            lblRobotAction.Text = "Hành động: Đang quét đường tránh";
            if (!lastServoScanning)
                AppendLog($"Vật cản ≤ 10cm ({status.DistanceCm}cm)! Xe tự dừng, Servo đang quét Trái / Phải...");
        }
        else if (HasCompletedScan(status))
        {
            string? direction = HasDistanceReading(status.LeftDistanceCm) && HasDistanceReading(status.RightDistanceCm)
                ? status.ClearDirection : "UNKNOWN";
            string dirVi = TranslateClearDirection(direction);
            string left = FormatScanDistance(status.LeftDistanceCm);
            string right = FormatScanDistance(status.RightDistanceCm);
            lblScanLeft.Text = $"TRÁI: {left}";
            lblScanRight.Text = $"PHẢI: {right}";
            lblScanResult.Text = $"Lần quét gần nhất: {dirVi}";
            bool blockedBoth = direction is "BACK" or "UNKNOWN";
            lblScanResult.BackColor = blockedBoth ? Color.FromArgb(254, 226, 226) : Color.FromArgb(220, 252, 231);
            lblScanResult.ForeColor = blockedBoth ? Color.FromArgb(185, 28, 28) : Color.FromArgb(22, 101, 52);
            if (status.ObstacleDetected)
            {
                lblSafetyNote.Text = $"T:{left} | P:{right} -> {dirVi}";
                lblRobotAction.Text = $"Kết quả quét: {dirVi}";
            }
            string sig = $"{status.LeftDistanceCm}:{status.RightDistanceCm}:{status.ClearDirection}";
            if (sig != lastServoScanSignature)
            {
                lastServoScanSignature = sig;
                AppendLog($"[SERVO] Trái: {left} | Phải: {right} -> Kết quả quét: {dirVi}");
            }
        }
        else if (!status.ObstacleDetected)
        {
            lastServoScanSignature = "";
            lblScanLeft.Text = "TRÁI: Sẵn sàng";
            lblScanRight.Text = "PHẢI: Sẵn sàng";
            lblScanResult.Text = "Phía trước thông thoáng";
            lblScanResult.BackColor = Color.FromArgb(220, 252, 231);
            lblScanResult.ForeColor = Color.FromArgb(22, 101, 52);
        }
        lastServoScanning = status.Scanning;
    }

    private static string TranslateClearDirection(string? dir) => dir switch
    {
        "LEFT" => "BÊN TRÁI ĐI ĐƯỢC",
        "RIGHT" => "BÊN PHẢI ĐI ĐƯỢC",
        "BOTH" => "CẢ HAI BÊN ĐI ĐƯỢC",
        "BACK" => "CẢ HAI BÊN BỊ CHẮN – NÊN LÙI",
        "UNKNOWN" => "CHƯA XÁC ĐỊNH HƯỚNG ĐI",
        "SCANNING" => "ĐANG QUÉT...",
        _ => "CHỜ"
    };


    protected override void OnDeactivate(EventArgs e)
    {
        DisarmCameraAuto();
        SendMotorCommand('S', "Cửa sổ mất focus -> Dừng xe");
        base.OnDeactivate(e);
    }

    /*===========================
      Đóng camera và HTTP theo thứ tự để không bỏ lại lệnh chạy
    =============================*/
    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (allowClose || e.Cancel) return;
        e.Cancel = true;
        if (closing) return;
        closing = true;
        await UpdateCameraAsync();
        await connectionTask;
        await DisconnectHttpAsync();
        allowClose = true;
        Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        httpTimer?.Dispose();
        vehicle?.Dispose();
        base.OnFormClosed(e);
    }
}