/*===========================
  Cửa sổ chính: chế độ lái, bàn phím và dữ liệu giám sát
=============================*/
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace XeTuHanh4WD_Nhom11
{
    public partial class Form1 : Form
    {
        private bool isAutoMode = false;
        private int currentDistance = 35;
        private char lastSentCmd = 'S';

        /*===========================
          Khởi tạo giao diện; bỏ qua runtime khi mở bằng Designer
        =============================*/
        public Form1()
        {
            InitializeComponent();
            if (System.ComponentModel.LicenseManager.UsageMode ==
                System.ComponentModel.LicenseUsageMode.Designtime) return;
            LoadApplicationConfiguration();
            InitializeHttpControl();
            InitializeCameraView();
            SetOperationMode(false);
            AppendLog("Kết nối máy tính cùng Wi-Fi với xe, rồi bấm KẾT NỐI XE.");

            // Tự động nạp file logo_hust.png hoặc logo_hust.jpg nếu có trong thư mục chạy
            if (File.Exists(Path.Combine(AppContext.BaseDirectory, "logo_hust.png")))
                picLogo.Image = Image.FromFile(Path.Combine(AppContext.BaseDirectory, "logo_hust.png"));
            else if (File.Exists(Path.Combine(AppContext.BaseDirectory, "logo_hust.jpg")))
                picLogo.Image = Image.FromFile(Path.Combine(AppContext.BaseDirectory, "logo_hust.jpg"));
            InitializeUiRotation();
        }

        private void PicCameraFeed_Paint(object sender, PaintEventArgs e)
        {
            if (picCameraFeed.Image != null) return;
            using var font = new Font("Segoe UI", 13F);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            e.Graphics.DrawString("Hình ảnh từ camera", font, Brushes.LightGray,
                new RectangleF(0, 0, picCameraFeed.Width, picCameraFeed.Height), format);
        }
        // Hiển thị Logo Bách Khoa (ưu tiên ảnh thật logo_hust.png / .jpg)
        private void PicLogo_Paint(object sender, PaintEventArgs e)
        {
            if (picLogo.Image != null) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            using (SolidBrush hustRed = new SolidBrush(Color.FromArgb(185, 28, 28)))
            using (Pen hustPen = new Pen(Color.FromArgb(185, 28, 28), 2f) { DashStyle = DashStyle.Dash })
            {
                g.DrawRectangle(hustPen, 1, 1, picLogo.Width - 3, picLogo.Height - 3);
                using (Font fBk = new Font("Arial", 11F, FontStyle.Bold))
                using (Font fHust = new Font("Arial", 6F, FontStyle.Bold))
                {
                    using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        g.DrawString("LOGO\nBÁCH\nKHOA", fBk, hustRed, new RectangleF(3, 3, picLogo.Width - 6, picLogo.Height - 6), center);
                }
            }
        }

        /*===========================
          Cập nhật khoảng cách và chặn lệnh khi vật cản thật quá gần
        =============================*/
        private void UpdateUltrasonicDistance(int distCm)
        {
            currentDistance = Math.Max(0, distCm);
            lblDistanceValue.Text = $"{currentDistance} cm";

            if (currentDistance <= 10)
            {
                pnlUltraCard.BackColor = Color.White;
                lblDistanceValue.ForeColor = Color.FromArgb(185, 28, 28);
                lblSafetyNote.BackColor = Color.FromArgb(254, 226, 226);
                lblSafetyNote.ForeColor = Color.FromArgb(185, 28, 28);
                lblSafetyNote.Text = "NGUY HIỂM (≤ 10cm): TỰ ĐỘNG DỪNG KHẨN CẤP!";

                if (lastSentCmd == 'F')
                {
                    SendMotorCommand('S', $"Vật cản gần ({currentDistance}cm ≤ 10cm) -> Ép dừng khẩn cấp!");
                }
            }
            else if (currentDistance <= 25)
            {
                pnlUltraCard.BackColor = Color.White;
                lblDistanceValue.ForeColor = Color.FromArgb(180, 83, 9);
                lblSafetyNote.BackColor = Color.FromArgb(255, 247, 237);
                lblSafetyNote.ForeColor = Color.FromArgb(146, 64, 14);
                lblSafetyNote.Text = "Cảnh báo: Phát hiện vật cản phía trước (11-25cm)";
            }
            else
            {
                pnlUltraCard.BackColor = Color.White;
                lblDistanceValue.ForeColor = Color.FromArgb(21, 128, 61);
                lblSafetyNote.BackColor = Color.FromArgb(220, 252, 231);
                lblSafetyNote.ForeColor = Color.FromArgb(22, 101, 52);
                lblSafetyNote.Text = "An toàn: Cách xe ≤ 10cm sẽ tự động DỪNG KHẨN CẤP!";
            }
        }

        /*===========================
          Đồng bộ chế độ được chọn với nút lái và quyền chạy AUTO
        =============================*/
        private void SetOperationMode(bool auto)
        {
            isAutoMode = auto;
            if (isAutoMode)
            {
                btnModeAuto.BackColor = Color.FromArgb(200, 20, 55);
                btnModeAuto.ForeColor = Color.White;
                btnModeManual.BackColor = Color.White;
                btnModeManual.ForeColor = Color.FromArgb(55, 65, 81);
                btnModeAuto.FlatAppearance.BorderColor = Color.FromArgb(200, 20, 55);
                btnModeManual.FlatAppearance.BorderColor = Color.FromArgb(156, 163, 175);

                btnForward.Enabled = btnBackward.Enabled = btnLeft.Enabled = btnRight.Enabled = false;
                AppendLog("Chuyển sang chế độ AUTO (Tự hành theo 5 biển báo).");
                ArmSelectedCameraAuto();
                if (!httpConnected) AppendLog("Đã chọn AUTO. Sau khi kết nối, xe sẽ chờ nhận lại biển mới để chạy.");
                SendMotorCommand('S', "AUTO: chờ biển từ webcam thật");
            }
            else
            {
                DisarmCameraAuto();
                btnModeManual.BackColor = Color.FromArgb(200, 20, 55);
                btnModeManual.ForeColor = Color.White;
                btnModeAuto.BackColor = Color.White;
                btnModeAuto.ForeColor = Color.FromArgb(55, 65, 81);
                btnModeManual.FlatAppearance.BorderColor = Color.FromArgb(200, 20, 55);
                btnModeAuto.FlatAppearance.BorderColor = Color.FromArgb(156, 163, 175);

                btnForward.Enabled = btnBackward.Enabled = btnLeft.Enabled = btnRight.Enabled = true;
                SendMotorCommand('S', "Chuyển sang chế độ MANUAL (Lái tay).");
            }
        }

        private void SimulateTrafficSign(string sign)
        {
            AppendLog($"Nút test {sign}: chỉ xem tên mẫu, không gửi lệnh AUTO. Hãy đưa biển trước webcam.");
            if (webcam == null) lblDetectedSign.Text = $"Biển mẫu: {sign} (chưa nhận diện camera)";
        }
        /*===========================
          Kiểm tra kết nối, vật cản và đưa lệnh mới nhất vào bộ gửi
        =============================*/
        private void SendMotorCommand(char cmd, string logMessage)
        {
            if (closing || !httpConnected)
            {
                lastSentCmd = 'S';
                if (cmd != 'S') AppendLog("Chưa kết nối HTTP với ESP32; không gửi lệnh chạy.");
                return;
            }
            if (sensorAvailable && currentDistance <= 10 && cmd == 'F')
            {
                cmd = 'S';
                logMessage = $"CHẶN LỆNH TIẾN: Vật cản đang ở {currentDistance}cm (≤ 10cm)!";
            }
            lastSentCmd = cmd;
            commandVersion++;
            AppendLog(logMessage);
            StartHttpPump();
        }

        /*===========================
          Xử lý phím lái, dừng khẩn cấp và điều khiển webcam
        =============================*/
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F6 && isAutoMode) { _ = ToggleCameraAsync(); return true; }
            if (keyData == Keys.F7 && isAutoMode) { _ = ToggleCameraAsync(true); return true; }
            if (keyData == Keys.Space) { DisarmCameraAuto(); SendMotorCommand('S', "Phím SPACE -> Dừng khẩn cấp"); return true; }
            if (!isAutoMode)
            {
                if (keyData == Keys.Up) { if (lastSentCmd != 'F') SendMotorCommand('F', "Phím mũi tên LÊN -> Tiến (F)"); return true; }
                if (keyData == Keys.Down) { if (lastSentCmd != 'B') SendMotorCommand('B', "Phím mũi tên XUỐNG -> Lùi (B)"); return true; }
                if (keyData == Keys.Left) { if (lastSentCmd != 'L') SendMotorCommand('L', "Phím mũi tên TRÁI -> Rẽ trái (L)"); return true; }
                if (keyData == Keys.Right) { if (lastSentCmd != 'R') SendMotorCommand('R', "Phím mũi tên PHẢI -> Rẽ phải (R)"); return true; }

            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (!isAutoMode && (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down || e.KeyCode == Keys.Left || e.KeyCode == Keys.Right))
            {
                SendMotorCommand('S', "Nhả phím mũi tên -> Dừng xe (S)");
            }
            base.OnKeyUp(e);
        }

        private void BtnClearLog_Click(object? sender, EventArgs e)
        {
            rtbConsoleLog.Clear();
        }

        private void AppendLog(string message)
        {
            if (IsDisposed || rtbConsoleLog.IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(() => AppendLog(message)); } catch { }
                return;
            }
            string time = DateTime.Now.ToString("HH:mm:ss");
            rtbConsoleLog.AppendText($"[{time}] {message}\n");
            if (rtbConsoleLog.Visible) rtbConsoleLog.ScrollToCaret();
        }
        private async void BtnConnect_Click(object? sender, EventArgs e)
        {
            if (connectionBusy || closing) return;
            connectionTask = ToggleHttpConnectionAsync();
            await connectionTask;
        }
        private async void BtnRefreshCom_Click(object? sender, EventArgs e)
        {
            await RefreshOrDiscoverEsp32Async();
        }

        /*===========================
          Nút AUTO: cho phép nhận biển mới từ webcam
        =============================*/
        private async void BtnModeAuto_Click(object? sender, EventArgs e)
        {
            if (closing) return;
            SetOperationMode(true);
            await UpdateCameraAsync();
        }

        /*===========================
          Nút MANUAL: dừng AUTO và mở các nút lái tay
        =============================*/
        private async void BtnModeManual_Click(object? sender, EventArgs e)
        {
            if (closing) return;
            SetOperationMode(false);
            await UpdateCameraAsync();
        }

        /*===========================
          Nút DỪNG: hủy quyền AUTO và gửi dừng ngay
        =============================*/
        private void BtnStop_Click(object? sender, EventArgs e)
        {
            DisarmCameraAuto();
            SendMotorCommand('S', "Người dùng nhấn DỪNG");
        }

        /*===========================
          Thanh tốc độ: gửi PWM mới và lưu mức được chọn vào config.yml
        =============================*/
        private void TrkPwmSpeed_Scroll(object? sender, EventArgs e)
        {
            lblPwmTitle.Text = $"Tốc độ động cơ (PWM): {trkPwmSpeed.Value}%";
            configuration.Motor.PwmPercent = trkPwmSpeed.Value;
            QueueSpeedChange();
            SaveApplicationConfiguration();
        }

        /*===========================
          Nút mẫu FORWARD: xử lý riêng, không giả làm dữ liệu camera thật
        =============================*/
        private void BtnSimForward_Click(object? sender, EventArgs e)
        {
            SimulateTrafficSign("FORWARD");
        }

        /*===========================
          Nút mẫu BACK: xử lý riêng, không giả làm dữ liệu camera thật
        =============================*/
        private void BtnSimBack_Click(object? sender, EventArgs e)
        {
            SimulateTrafficSign("BACK");
        }

        /*===========================
          Nút mẫu LEFT: xử lý riêng, không giả làm dữ liệu camera thật
        =============================*/
        private void BtnSimLeft_Click(object? sender, EventArgs e)
        {
            SimulateTrafficSign("LEFT");
        }

        /*===========================
          Nút mẫu RIGHT: xử lý riêng, không giả làm dữ liệu camera thật
        =============================*/
        private void BtnSimRight_Click(object? sender, EventArgs e)
        {
            SimulateTrafficSign("RIGHT");
        }

        /*===========================
          Nút mẫu STOP: xử lý riêng, không giả làm dữ liệu camera thật
        =============================*/
        private void BtnSimStop_Click(object? sender, EventArgs e)
        {
            SimulateTrafficSign("STOP");
        }

        /*===========================
          Nút tiến: Click bằng bàn phím chạy một nhịp ngắn; giữ/nhả chuột ở hai hàm bên dưới
        =============================*/
        private async void BtnForward_Click(object? sender, EventArgs e)
        {
            // Click chuột đã được xử lý bằng MouseDown/MouseUp, không khởi động lại sau khi nhả.
            if (e is MouseEventArgs || isAutoMode || !httpConnected || closing) return;
            SendMotorCommand('F', "Kích hoạt nút tiến bằng bàn phím");
            long version = commandVersion;
            await Task.Delay(150);
            if (!closing && !isAutoMode && commandVersion == version)
                SendMotorCommand('S', "Kết thúc nhịp nút tiến");
        }

        private void BtnForward_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !isAutoMode)
                SendMotorCommand('F', "Giữ nút tiến -> F");
        }

        private void BtnForward_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !isAutoMode)
                SendMotorCommand('S', "Nhả nút tiến -> Dừng");
        }

        private void BtnForward_MouseCaptureChanged(object? sender, EventArgs e)
        {
            if (!btnForward.Capture && !isAutoMode && lastSentCmd != 'S')
                SendMotorCommand('S', "Mất giữ nút tiến -> Dừng");
        }

        /*===========================
          Nút lùi: Click bằng bàn phím chạy một nhịp ngắn; giữ/nhả chuột ở hai hàm bên dưới
        =============================*/
        private async void BtnBackward_Click(object? sender, EventArgs e)
        {
            // Click chuột đã được xử lý bằng MouseDown/MouseUp, không khởi động lại sau khi nhả.
            if (e is MouseEventArgs || isAutoMode || !httpConnected || closing) return;
            SendMotorCommand('B', "Kích hoạt nút lùi bằng bàn phím");
            long version = commandVersion;
            await Task.Delay(150);
            if (!closing && !isAutoMode && commandVersion == version)
                SendMotorCommand('S', "Kết thúc nhịp nút lùi");
        }

        private void BtnBackward_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !isAutoMode)
                SendMotorCommand('B', "Giữ nút lùi -> B");
        }

        private void BtnBackward_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !isAutoMode)
                SendMotorCommand('S', "Nhả nút lùi -> Dừng");
        }

        private void BtnBackward_MouseCaptureChanged(object? sender, EventArgs e)
        {
            if (!btnBackward.Capture && !isAutoMode && lastSentCmd != 'S')
                SendMotorCommand('S', "Mất giữ nút lùi -> Dừng");
        }

        /*===========================
          Nút trái: Click bằng bàn phím chạy một nhịp ngắn; giữ/nhả chuột ở hai hàm bên dưới
        =============================*/
        private async void BtnLeft_Click(object? sender, EventArgs e)
        {
            // Click chuột đã được xử lý bằng MouseDown/MouseUp, không khởi động lại sau khi nhả.
            if (e is MouseEventArgs || isAutoMode || !httpConnected || closing) return;
            SendMotorCommand('L', "Kích hoạt nút trái bằng bàn phím");
            long version = commandVersion;
            await Task.Delay(150);
            if (!closing && !isAutoMode && commandVersion == version)
                SendMotorCommand('S', "Kết thúc nhịp nút trái");
        }

        private void BtnLeft_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !isAutoMode)
                SendMotorCommand('L', "Giữ nút trái -> L");
        }

        private void BtnLeft_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !isAutoMode)
                SendMotorCommand('S', "Nhả nút trái -> Dừng");
        }

        private void BtnLeft_MouseCaptureChanged(object? sender, EventArgs e)
        {
            if (!btnLeft.Capture && !isAutoMode && lastSentCmd != 'S')
                SendMotorCommand('S', "Mất giữ nút trái -> Dừng");
        }

        /*===========================
          Nút phải: Click bằng bàn phím chạy một nhịp ngắn; giữ/nhả chuột ở hai hàm bên dưới
        =============================*/
        private async void BtnRight_Click(object? sender, EventArgs e)
        {
            // Click chuột đã được xử lý bằng MouseDown/MouseUp, không khởi động lại sau khi nhả.
            if (e is MouseEventArgs || isAutoMode || !httpConnected || closing) return;
            SendMotorCommand('R', "Kích hoạt nút phải bằng bàn phím");
            long version = commandVersion;
            await Task.Delay(150);
            if (!closing && !isAutoMode && commandVersion == version)
                SendMotorCommand('S', "Kết thúc nhịp nút phải");
        }

        private void BtnRight_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !isAutoMode)
                SendMotorCommand('R', "Giữ nút phải -> R");
        }

        private void BtnRight_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !isAutoMode)
                SendMotorCommand('S', "Nhả nút phải -> Dừng");
        }

        private void BtnRight_MouseCaptureChanged(object? sender, EventArgs e)
        {
            if (!btnRight.Capture && !isAutoMode && lastSentCmd != 'S')
                SendMotorCommand('S', "Mất giữ nút phải -> Dừng");
        }

    }
}