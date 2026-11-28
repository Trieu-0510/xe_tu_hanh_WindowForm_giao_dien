/*===========================
  Điều phối kết nối HTTP, hàng đợi lệnh, PWM và heartbeat
=============================*/
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace XeTuHanh4WD_Nhom12;

public partial class Form1
{
    private VehicleHttpService? vehicle;
    private System.Windows.Forms.Timer httpTimer = null!;
    private bool httpConnected, connectionBusy, networkBusy, closing, allowClose, sensorAvailable, heartbeatDue;
    private long commandVersion, sentVersion;
    private long speedVersion, sentSpeedVersion;
    private bool pwmSupported;
    private int desiredSpeedPercent = 85;
    private Task pumpTask = Task.CompletedTask;
    private Task connectionTask = Task.CompletedTask;
    private DateTime nextStatusUtc;
    private static readonly string AddressFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "XeTuHanhNhom12", "esp32-address.txt");

    // Dùng các control hiện có; không thay đổi Designer hoặc bố cục.
    private void InitializeHttpControl()
    {
        cmbComPorts.DropDownStyle = ComboBoxStyle.DropDown;
        cmbComPorts.Text = configuration.Connection.Esp32Url;
        httpTimer = new System.Windows.Forms.Timer(components) { Interval = configuration.Connection.HeartbeatIntervalMs };
        httpTimer.Tick += HttpTimer_Tick;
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
        catch (Exception ex) { await DisconnectHttpAsync(); AppendLog("Lỗi kết nối HTTP: " + ex.Message); }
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
        await vehicle.StopAsync();
        VehicleStatus status = await vehicle.GetStatusAsync();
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
        AppendLog("AUTO nhận biển từ webcam laptop/USB. Chưa có cảm biến khoảng cách thực.");
        AppendLog(pwmSupported ? "Đã bật thanh điều chỉnh PWM 40–100%." : "Firmware ESP32 cũ chưa hỗ trợ PWM. Cần nạp firmware mới để chỉnh tốc độ.");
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
        btnConnect.Text = httpConnected ? "NGẮT KẾT NỐI" : "KẾT NỐI";
        btnConnect.BackColor = httpConnected ? Color.FromArgb(220, 38, 38) : Color.FromArgb(22, 163, 74);
        cmbComPorts.Enabled = !httpConnected;
        trkSimDistance.Enabled = !httpConnected;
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
        await vehicle!.SendCommandAsync(command);
        sentVersion = version;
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
        DisarmCameraAuto();
        httpConnected = false;
        heartbeatDue = false;
        httpTimer.Stop();
        lastSentCmd = 'S';
        sentVersion = ++commandVersion;
        UpdateHttpConnectionControls();
        AppendLog("HTTP bị gián đoạn, hủy lệnh chạy: " + error.Message);
        if (vehicle == null) return;
        if (canRecover && await TryRecoverHttpAsync()) return;
        try { await vehicle.StopAsync(); }
        catch (Exception ex) { AppendLog("Không xác nhận được dừng; ESP32 tự dừng sau 800 ms: " + ex.Message); }
        AppendLog("Không khôi phục được HTTP. Hãy kiểm tra Wi-Fi và kết nối lại.");
    }

    /*===========================
      Thử phục hồi gián đoạn ngắn bằng dừng và đọc trạng thái; không gửi lại F/B/L/R
    =============================*/
    private async Task<bool> TryRecoverHttpAsync()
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
                    if (closing || connectionBusy) return false;
                    if (status.Cmd != "S") throw new InvalidDataException("ESP32 chưa ở trạng thái dừng sau khi khôi phục.");
                    RestoreStoppedHttpSession(status);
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
      Giữ kết nối đã xác nhận nhưng để xe dừng; AUTO chỉ chạy lại khi người dùng cho phép
    =============================*/
    private void RestoreStoppedHttpSession(VehicleStatus status)
    {
        httpConnected = true;
        pwmSupported = status.SpeedSupported;
        lastSentCmd = 'S';
        sentVersion = ++commandVersion;
        heartbeatDue = false;
        ApplyVehicleStatus(status);
        nextStatusUtc = DateTime.UtcNow.AddMilliseconds(configuration.Connection.StatusIntervalMs);
        httpTimer.Start();
        AppendLog("Đã khôi phục HTTP sau gián đoạn. Xe giữ dừng; nhấn nút lái hoặc AUTO để chạy lại.");
    }
    private void ApplyVehicleStatus(VehicleStatus status)
    {
        sensorAvailable = status.SensorAvailable && status.DistanceCm.HasValue && status.DistanceCm >= 0;
        if (sensorAvailable) UpdateUltrasonicDistance(status.DistanceCm!.Value);
        else
        {
            lblDistanceValue.Text = "—";
            prgDistance.Value = 0;
            lblSafetyNote.Text = "Chưa có dữ liệu cảm biến từ ESP32. Không có tự tránh vật cản.";
            lblSafetyNote.BackColor = Color.FromArgb(113, 63, 18);
            lblSafetyNote.ForeColor = Color.FromArgb(254, 240, 138);
        }
    }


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
        await StopCameraAsync();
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