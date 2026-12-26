/*===========================
  Giao diện Form1 do Designer quản lý; giữ nguyên thuộc tính và bố cục
=============================*/
using System;
using System.Drawing;
using System.Windows.Forms;

namespace XeTuHanh4WD_Nhom12
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        private Panel pnlHeader;
        private PictureBox picLogo;
        private Label lblTitle;
        private Label lblSubtitle;
        private Label lblComText;
        private ComboBox cmbComPorts;
        private Button btnRefreshCom;
        private Button btnConnect;

        private Panel pnlCameraCard;
        private Label lblCamHeader;
        private Label lblCamStatus;
        private PictureBox picCameraFeed;
        private Label lblDetectedSign;
        private Label lblRobotAction;

        private Panel pnlSimBar;
        private Label lblSimTitle;
        private Button btnSimForward, btnSimBack, btnSimLeft, btnSimRight, btnSimStop;

        private Panel pnlLogCard;
        private Label lblLogHeader;
        private RichTextBox rtbConsoleLog;
        private Button btnClearLog;

        private Panel pnlUltraCard;
        private Label lblUltraHeader;
        private Label lblDistanceValue;
        private Label lblSafetyNote;
        private Label lblScanTitle;
        private Label lblScanLeft;
        private Label lblScanRight;
        private Label lblScanResult;

        private Panel pnlControlCard;
        private Label lblControlHeader;
        private Button btnModeAuto;
        private Button btnModeManual;
        private Button btnForward;
        private Button btnBackward;
        private Button btnLeft;
        private Button btnRight;
        private Button btnStop;
        private Label lblPwmTitle;
        private TrackBar trkPwmSpeed;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.pnlHeader = new Panel();
            this.picLogo = new PictureBox();
            this.lblTitle = new Label();
            this.lblSubtitle = new Label();
            this.lblComText = new Label();
            this.cmbComPorts = new ComboBox();
            this.btnRefreshCom = new Button();
            this.btnConnect = new Button();

            this.pnlCameraCard = new Panel();
            this.lblCamHeader = new Label();
            this.lblCamStatus = new Label();
            this.picCameraFeed = new PictureBox();
            this.lblDetectedSign = new Label();
            this.lblRobotAction = new Label();

            this.pnlSimBar = new Panel();
            this.lblSimTitle = new Label();
            this.btnSimForward = new Button();
            this.btnSimBack = new Button();
            this.btnSimLeft = new Button();
            this.btnSimRight = new Button();
            this.btnSimStop = new Button();

            this.pnlLogCard = new Panel();
            this.lblLogHeader = new Label();
            this.rtbConsoleLog = new RichTextBox();
            this.btnClearLog = new Button();

            this.pnlUltraCard = new Panel();
            this.lblUltraHeader = new Label();
            this.lblDistanceValue = new Label();
            this.lblSafetyNote = new Label();
            this.lblScanTitle = new Label();
            this.lblScanLeft = new Label();
            this.lblScanRight = new Label();
            this.lblScanResult = new Label();

            this.pnlControlCard = new Panel();
            this.lblControlHeader = new Label();
            this.btnModeAuto = new Button();
            this.btnModeManual = new Button();
            this.btnForward = new Button();
            this.btnBackward = new Button();
            this.btnLeft = new Button();
            this.btnRight = new Button();
            this.btnStop = new Button();
            this.lblPwmTitle = new Label();
            this.trkPwmSpeed = new TrackBar();

            this.Text = "Hệ thống Xe Tự Hành 4WD - ĐH Bách Khoa Hà Nội";
            this.Size = new Size(1540, 940);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(243, 244, 246);
            this.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            this.KeyPreview = true;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            // ================= HEADER =================
            this.pnlHeader.BackColor = Color.White;
            this.pnlHeader.Dock = DockStyle.Top;
            this.pnlHeader.Height = 90;
            this.pnlHeader.BorderStyle = BorderStyle.FixedSingle;

            this.picLogo.Location = new Point(32, 12);
            this.picLogo.Size = new Size(66, 66);
            this.picLogo.BackColor = Color.White;
            this.picLogo.SizeMode = PictureBoxSizeMode.StretchImage;
            this.picLogo.Paint += PicLogo_Paint;

            this.lblTitle.Text = "XE TỰ HÀNH NHẬN DIỆN BIỂN BÁO GIAO THÔNG";
            this.lblTitle.ForeColor = Color.FromArgb(136, 19, 55);
            this.lblTitle.Font = new Font("Segoe UI", 25F, FontStyle.Bold);
            this.lblTitle.Location = new Point(118, 10);
            this.lblTitle.AutoSize = true;

            this.lblSubtitle.Text = "Nhóm 12 · Nguyễn Việt Đức · Trần Quốc Triều · Trần Đức Hạnh";
            this.lblSubtitle.ForeColor = Color.FromArgb(71, 85, 105);
            this.lblSubtitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            this.lblSubtitle.Location = new Point(120, 52);
            this.lblSubtitle.AutoSize = true;

            this.lblComText.Text = "Xe qua Wi-Fi:";
            this.lblComText.ForeColor = Color.FromArgb(71, 85, 105);
            this.lblComText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.lblComText.Location = new Point(1060, 31);
            this.lblComText.AutoSize = true;

            this.cmbComPorts.Location = new Point(1144, 20);
            this.cmbComPorts.Size = new Size(180, 42);
            this.cmbComPorts.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cmbComPorts.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            this.btnRefreshCom.Name = "btnRefreshCom";
            this.btnRefreshCom.Text = "TÌM XE";
            this.btnRefreshCom.Location = new Point(1180, 24);
            this.btnRefreshCom.Size = new Size(94, 38);
            this.btnRefreshCom.BackColor = Color.FromArgb(51, 65, 85);
            this.btnRefreshCom.ForeColor = Color.White;
            this.btnRefreshCom.FlatStyle = FlatStyle.Flat;
            this.btnRefreshCom.FlatAppearance.BorderSize = 0;
            this.btnRefreshCom.Click += new EventHandler(this.BtnRefreshCom_Click);

            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Text = "Kết nối xe";
            this.btnConnect.Location = new Point(1290, 20);
            this.btnConnect.Size = new Size(160, 42);
            this.btnConnect.BackColor = Color.FromArgb(22, 163, 74);
            this.btnConnect.ForeColor = Color.White;
            this.btnConnect.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.btnConnect.FlatStyle = FlatStyle.Flat;
            this.btnConnect.FlatAppearance.BorderSize = 0;
            this.btnConnect.Cursor = Cursors.Hand;
            this.btnConnect.Click += new EventHandler(this.BtnConnect_Click);


            this.pnlHeader.Controls.AddRange(new Control[] {
                picLogo, lblTitle, lblSubtitle, lblComText, cmbComPorts, btnRefreshCom, btnConnect
            });

            // ================= LEFT: CAMERA CARD =================
            this.pnlCameraCard.Location = new Point(32, 112);
            this.pnlCameraCard.Size = new Size(1038, 608);
            this.pnlCameraCard.BackColor = Color.White;
            this.pnlCameraCard.BorderStyle = BorderStyle.FixedSingle;

            this.lblCamHeader.Text = "Camera trực tiếp";
            this.lblCamHeader.ForeColor = Color.FromArgb(31, 41, 55);
            this.lblCamHeader.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
            this.lblCamHeader.Location = new Point(18, 14);
            this.lblCamHeader.AutoSize = true;

            this.lblCamStatus.Text = "● Chế độ mô phỏng / Chờ luồng ảnh";
            this.lblCamStatus.ForeColor = Color.FromArgb(74, 222, 128);
            this.lblCamStatus.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.lblCamStatus.Location = new Point(850, 16);
            this.lblCamStatus.AutoSize = true;

            this.picCameraFeed.Location = new Point(18, 54);
            this.picCameraFeed.Size = new Size(1000, 422);
            this.picCameraFeed.BackColor = Color.FromArgb(17, 24, 39);
            this.picCameraFeed.Paint += PicCameraFeed_Paint;

            this.pnlSimBar.Location = new Point(18, 484);
            this.pnlSimBar.Size = new Size(1000, 40);
            this.pnlSimBar.BackColor = Color.FromArgb(243, 244, 246);

            this.lblSimTitle.Text = "Test 5 biển:";
            this.lblSimTitle.ForeColor = Color.FromArgb(71, 85, 105);
            this.lblSimTitle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            this.lblSimTitle.Location = new Point(12, 12);
            this.lblSimTitle.AutoSize = true;

            this.btnSimForward.Name = "btnSimForward";
            this.btnSimForward.Text = "FORWARD";
            this.btnSimForward.Location = new Point(131, 6);
            this.btnSimForward.Size = new Size(138, 35);
            this.btnSimForward.BackColor = Color.FromArgb(37, 99, 235);
            this.btnSimForward.ForeColor = Color.White;
            this.btnSimForward.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.btnSimForward.FlatStyle = FlatStyle.Flat;
            this.btnSimForward.FlatAppearance.BorderSize = 0;
            this.btnSimForward.Cursor = Cursors.Hand;
            this.btnSimForward.Click += new EventHandler(this.BtnSimForward_Click);
            this.btnSimBack.Name = "btnSimBack";
            this.btnSimBack.Text = "BACK";
            this.btnSimBack.Location = new Point(281, 6);
            this.btnSimBack.Size = new Size(138, 35);
            this.btnSimBack.BackColor = Color.FromArgb(124, 58, 237);
            this.btnSimBack.ForeColor = Color.White;
            this.btnSimBack.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.btnSimBack.FlatStyle = FlatStyle.Flat;
            this.btnSimBack.FlatAppearance.BorderSize = 0;
            this.btnSimBack.Cursor = Cursors.Hand;
            this.btnSimBack.Click += new EventHandler(this.BtnSimBack_Click);
            this.btnSimLeft.Name = "btnSimLeft";
            this.btnSimLeft.Text = "LEFT";
            this.btnSimLeft.Location = new Point(431, 6);
            this.btnSimLeft.Size = new Size(138, 35);
            this.btnSimLeft.BackColor = Color.FromArgb(217, 119, 6);
            this.btnSimLeft.ForeColor = Color.White;
            this.btnSimLeft.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.btnSimLeft.FlatStyle = FlatStyle.Flat;
            this.btnSimLeft.FlatAppearance.BorderSize = 0;
            this.btnSimLeft.Cursor = Cursors.Hand;
            this.btnSimLeft.Click += new EventHandler(this.BtnSimLeft_Click);
            this.btnSimRight.Name = "btnSimRight";
            this.btnSimRight.Text = "RIGHT";
            this.btnSimRight.Location = new Point(581, 6);
            this.btnSimRight.Size = new Size(138, 35);
            this.btnSimRight.BackColor = Color.FromArgb(8, 145, 178);
            this.btnSimRight.ForeColor = Color.White;
            this.btnSimRight.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.btnSimRight.FlatStyle = FlatStyle.Flat;
            this.btnSimRight.FlatAppearance.BorderSize = 0;
            this.btnSimRight.Cursor = Cursors.Hand;
            this.btnSimRight.Click += new EventHandler(this.BtnSimRight_Click);
            this.btnSimStop.Name = "btnSimStop";
            this.btnSimStop.Text = "STOP";
            this.btnSimStop.Location = new Point(731, 6);
            this.btnSimStop.Size = new Size(138, 35);
            this.btnSimStop.BackColor = Color.FromArgb(220, 38, 38);
            this.btnSimStop.ForeColor = Color.White;
            this.btnSimStop.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.btnSimStop.FlatStyle = FlatStyle.Flat;
            this.btnSimStop.FlatAppearance.BorderSize = 0;
            this.btnSimStop.Cursor = Cursors.Hand;
            this.btnSimStop.Click += new EventHandler(this.BtnSimStop_Click);

            this.pnlSimBar.Controls.AddRange(new Control[] {
                lblSimTitle, btnSimForward, btnSimBack, btnSimLeft, btnSimRight, btnSimStop
            });

            this.lblDetectedSign.Text = "Biển nhận diện: STOP (96%)";
            this.lblDetectedSign.Location = new Point(18, 540);
            this.lblDetectedSign.Size = new Size(490, 52);
            this.lblDetectedSign.BackColor = Color.FromArgb(243, 244, 246);
            this.lblDetectedSign.ForeColor = Color.FromArgb(31, 41, 55);
            this.lblDetectedSign.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            this.lblDetectedSign.TextAlign = ContentAlignment.MiddleCenter;

            this.lblRobotAction.Text = "Hành động: Xe dừng lại (S)";
            this.lblRobotAction.Location = new Point(518, 540);
            this.lblRobotAction.Size = new Size(500, 52);
            this.lblRobotAction.BackColor = Color.FromArgb(254, 242, 242);
            this.lblRobotAction.ForeColor = Color.FromArgb(185, 28, 28);
            this.lblRobotAction.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            this.lblRobotAction.TextAlign = ContentAlignment.MiddleCenter;

            this.pnlCameraCard.Controls.AddRange(new Control[] {
                lblCamHeader, lblCamStatus, picCameraFeed, pnlSimBar, lblDetectedSign, lblRobotAction
            });

            // ================= LEFT BOTTOM: SYSTEM LOG =================
            this.pnlLogCard.Location = new Point(32, 734);
            this.pnlLogCard.Size = new Size(1038, 150);
            this.pnlLogCard.BackColor = Color.White;
            this.pnlLogCard.BorderStyle = BorderStyle.FixedSingle;

            this.lblLogHeader.Text = "Nhật ký hệ thống";
            this.lblLogHeader.ForeColor = Color.FromArgb(31, 41, 55);
            this.lblLogHeader.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            this.lblLogHeader.Location = new Point(14, 12);
            this.lblLogHeader.AutoSize = true;

            this.rtbConsoleLog.Location = new Point(14, 54);
            this.rtbConsoleLog.Size = new Size(1008, 78);
            this.rtbConsoleLog.BackColor = Color.FromArgb(248, 250, 252);
            this.rtbConsoleLog.ForeColor = Color.FromArgb(22, 101, 52);
            this.rtbConsoleLog.Font = new Font("Consolas", 9.5F);
            this.rtbConsoleLog.BorderStyle = BorderStyle.None;
            this.rtbConsoleLog.ReadOnly = true;

            this.btnClearLog.Name = "btnClearLog";
            this.btnClearLog.Text = "Xóa lịch sử";
            this.btnClearLog.Location = new Point(884, 8);
            this.btnClearLog.Size = new Size(124, 30);
            this.btnClearLog.BackColor = Color.FromArgb(243, 244, 246);
            this.btnClearLog.ForeColor = Color.FromArgb(55, 65, 81);
            this.btnClearLog.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.btnClearLog.FlatStyle = FlatStyle.Flat;
            this.btnClearLog.FlatAppearance.BorderSize = 1;
            this.btnClearLog.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            this.btnClearLog.Cursor = Cursors.Hand;
            this.btnClearLog.Click += new EventHandler(this.BtnClearLog_Click);

            this.pnlLogCard.Controls.AddRange(new Control[] { lblLogHeader, btnClearLog, rtbConsoleLog });

            // ================= RIGHT TOP: ULTRASONIC SENSOR =================
            this.pnlUltraCard.Location = new Point(1090, 112);
            this.pnlUltraCard.Size = new Size(402, 244);
            this.pnlUltraCard.BackColor = Color.White;
            this.pnlUltraCard.BorderStyle = BorderStyle.FixedSingle;

            this.lblUltraHeader.Text = "Khoảng cách vật cản (siêu âm)";
            this.lblUltraHeader.ForeColor = Color.FromArgb(31, 41, 55);
            this.lblUltraHeader.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            this.lblUltraHeader.Location = new Point(16, 16);
            this.lblUltraHeader.AutoSize = false;
            this.lblUltraHeader.Size = new Size(370, 28);
            this.lblUltraHeader.TextAlign = ContentAlignment.MiddleCenter;

            this.lblDistanceValue.Text = "35 cm";
            this.lblDistanceValue.ForeColor = Color.FromArgb(21, 128, 61);
            this.lblDistanceValue.Font = new Font("Segoe UI", 58F, FontStyle.Bold);
            this.lblDistanceValue.Location = new Point(16, 48);
            this.lblDistanceValue.Size = new Size(370, 104);
            this.lblDistanceValue.TextAlign = ContentAlignment.MiddleCenter;




            this.lblSafetyNote.Text = "An toàn: Cách xe ≤ 10cm sẽ tự động DỪNG KHẨN CẤP!";
            this.lblSafetyNote.Location = new Point(20, 164);
            this.lblSafetyNote.Size = new Size(362, 62);
            this.lblSafetyNote.BackColor = Color.FromArgb(220, 252, 231);
            this.lblSafetyNote.ForeColor = Color.FromArgb(22, 101, 52);
            this.lblSafetyNote.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            this.lblSafetyNote.TextAlign = ContentAlignment.MiddleCenter;

            this.pnlUltraCard.Controls.AddRange(new Control[] {
                lblUltraHeader, lblDistanceValue, lblSafetyNote
            });

            // ================= RIGHT BOTTOM: MODE & CONTROLS =================
            this.pnlControlCard.Location = new Point(1090, 372);
            this.pnlControlCard.Size = new Size(402, 512);
            this.pnlControlCard.BackColor = Color.White;
            this.pnlControlCard.BorderStyle = BorderStyle.FixedSingle;

            this.lblControlHeader.Text = "Điều khiển chuyển động";
            this.lblControlHeader.ForeColor = Color.FromArgb(31, 41, 55);
            this.lblControlHeader.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            this.lblControlHeader.Location = new Point(16, 12);
            this.lblControlHeader.AutoSize = true;

            this.btnModeAuto.Name = "btnModeAuto";
            this.btnModeAuto.Text = "AUTO";
            this.btnModeAuto.Location = new Point(20, 42);
            this.btnModeAuto.Size = new Size(178, 48);
            this.btnModeAuto.FlatStyle = FlatStyle.Flat;
            this.btnModeAuto.FlatAppearance.BorderSize = 1;
            this.btnModeAuto.FlatAppearance.BorderColor = Color.FromArgb(156, 163, 175);
            this.btnModeAuto.BackColor = Color.White;
            this.btnModeAuto.ForeColor = Color.FromArgb(55, 65, 81);
            this.btnModeAuto.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.btnModeAuto.Cursor = Cursors.Hand;
            this.btnModeAuto.Click += new EventHandler(this.BtnModeAuto_Click);

            this.btnModeManual.Name = "btnModeManual";
            this.btnModeManual.Text = "MANUAL";
            this.btnModeManual.Location = new Point(204, 42);
            this.btnModeManual.Size = new Size(178, 48);
            this.btnModeManual.FlatStyle = FlatStyle.Flat;
            this.btnModeManual.FlatAppearance.BorderSize = 1;
            this.btnModeManual.FlatAppearance.BorderColor = Color.FromArgb(200, 20, 55);
            this.btnModeManual.BackColor = Color.FromArgb(200, 20, 55);
            this.btnModeManual.ForeColor = Color.White;
            this.btnModeManual.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.btnModeManual.Cursor = Cursors.Hand;
            this.btnModeManual.Click += new EventHandler(this.BtnModeManual_Click);

            this.btnForward.Name = "btnForward";
            this.btnForward.Text = "TIẾN";
            this.btnForward.Location = new Point(160, 104);
            this.btnForward.Size = new Size(80, 68);
            this.btnForward.BackColor = Color.FromArgb(229, 231, 235);
            this.btnForward.ForeColor = Color.FromArgb(17, 24, 39);
            this.btnForward.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.btnForward.FlatStyle = FlatStyle.Flat;
            this.btnForward.FlatAppearance.BorderSize = 1;
            this.btnForward.FlatAppearance.BorderColor = Color.FromArgb(156, 163, 175);
            this.btnForward.Cursor = Cursors.Hand;
            this.btnForward.Click += new EventHandler(this.BtnForward_Click);
            this.btnForward.MouseDown += new MouseEventHandler(this.BtnForward_MouseDown);
            this.btnForward.MouseUp += new MouseEventHandler(this.BtnForward_MouseUp);
            this.btnForward.MouseCaptureChanged += new EventHandler(this.BtnForward_MouseCaptureChanged);
            this.btnLeft.Name = "btnLeft";
            this.btnLeft.Text = "TRÁI";
            this.btnLeft.Location = new Point(76, 182);
            this.btnLeft.Size = new Size(80, 68);
            this.btnLeft.BackColor = Color.FromArgb(229, 231, 235);
            this.btnLeft.ForeColor = Color.FromArgb(17, 24, 39);
            this.btnLeft.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.btnLeft.FlatStyle = FlatStyle.Flat;
            this.btnLeft.FlatAppearance.BorderSize = 1;
            this.btnLeft.FlatAppearance.BorderColor = Color.FromArgb(156, 163, 175);
            this.btnLeft.Cursor = Cursors.Hand;
            this.btnLeft.Click += new EventHandler(this.BtnLeft_Click);
            this.btnLeft.MouseDown += new MouseEventHandler(this.BtnLeft_MouseDown);
            this.btnLeft.MouseUp += new MouseEventHandler(this.BtnLeft_MouseUp);
            this.btnLeft.MouseCaptureChanged += new EventHandler(this.BtnLeft_MouseCaptureChanged);
            this.btnRight.Name = "btnRight";
            this.btnRight.Text = "PHẢI";
            this.btnRight.Location = new Point(246, 182);
            this.btnRight.Size = new Size(80, 68);
            this.btnRight.BackColor = Color.FromArgb(229, 231, 235);
            this.btnRight.ForeColor = Color.FromArgb(17, 24, 39);
            this.btnRight.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.btnRight.FlatStyle = FlatStyle.Flat;
            this.btnRight.FlatAppearance.BorderSize = 1;
            this.btnRight.FlatAppearance.BorderColor = Color.FromArgb(156, 163, 175);
            this.btnRight.Cursor = Cursors.Hand;
            this.btnRight.Click += new EventHandler(this.BtnRight_Click);
            this.btnRight.MouseDown += new MouseEventHandler(this.BtnRight_MouseDown);
            this.btnRight.MouseUp += new MouseEventHandler(this.BtnRight_MouseUp);
            this.btnRight.MouseCaptureChanged += new EventHandler(this.BtnRight_MouseCaptureChanged);
            this.btnBackward.Name = "btnBackward";
            this.btnBackward.Text = "LÙI";
            this.btnBackward.Location = new Point(160, 260);
            this.btnBackward.Size = new Size(80, 68);
            this.btnBackward.BackColor = Color.FromArgb(229, 231, 235);
            this.btnBackward.ForeColor = Color.FromArgb(17, 24, 39);
            this.btnBackward.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.btnBackward.FlatStyle = FlatStyle.Flat;
            this.btnBackward.FlatAppearance.BorderSize = 1;
            this.btnBackward.FlatAppearance.BorderColor = Color.FromArgb(156, 163, 175);
            this.btnBackward.Cursor = Cursors.Hand;
            this.btnBackward.Click += new EventHandler(this.BtnBackward_Click);
            this.btnBackward.MouseDown += new MouseEventHandler(this.BtnBackward_MouseDown);
            this.btnBackward.MouseUp += new MouseEventHandler(this.BtnBackward_MouseUp);
            this.btnBackward.MouseCaptureChanged += new EventHandler(this.BtnBackward_MouseCaptureChanged);

            this.btnStop.Name = "btnStop";
            this.btnStop.Text = "DỪNG";
            this.btnStop.Location = new Point(160, 182);
            this.btnStop.Size = new Size(80, 68);
            this.btnStop.BackColor = Color.FromArgb(220, 38, 38);
            this.btnStop.ForeColor = Color.White;
            this.btnStop.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            this.btnStop.FlatStyle = FlatStyle.Flat;
            this.btnStop.FlatAppearance.BorderSize = 0;
            this.btnStop.Cursor = Cursors.Hand;
            this.btnStop.Click += new EventHandler(this.BtnStop_Click);

            this.lblPwmTitle.Text = "Tốc độ động cơ (PWM): 85%";
            this.lblPwmTitle.ForeColor = Color.FromArgb(55, 65, 81);
            this.lblPwmTitle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.lblPwmTitle.Location = new Point(20, 448);
            this.lblPwmTitle.Size = new Size(362, 28);
            this.lblPwmTitle.TextAlign = ContentAlignment.MiddleCenter;

            this.trkPwmSpeed.Location = new Point(20, 476);
            this.trkPwmSpeed.Size = new Size(362, 30);
            this.trkPwmSpeed.Minimum = 40;
            this.trkPwmSpeed.Maximum = 100;
            this.trkPwmSpeed.Value = 85;
            this.trkPwmSpeed.TickStyle = TickStyle.None;
            this.trkPwmSpeed.Scroll += TrkPwmSpeed_Scroll;

            this.lblScanTitle.Text = "Kết quả quét vật cản";
            this.lblScanTitle.Location = new Point(20, 340);
            this.lblScanTitle.Size = new Size(362, 22);
            this.lblScanTitle.ForeColor = Color.FromArgb(71, 85, 105);
            this.lblScanTitle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.lblScanLeft.Text = "TRÁI: — cm";
            this.lblScanLeft.Location = new Point(20, 364);
            this.lblScanLeft.Size = new Size(174, 32);
            this.lblScanRight.Text = "PHẢI: — cm";
            this.lblScanRight.Location = new Point(208, 364);
            this.lblScanRight.Size = new Size(174, 32);
            this.lblScanLeft.BackColor = Color.FromArgb(243, 244, 246);
            this.lblScanLeft.ForeColor = Color.FromArgb(55, 65, 81);
            this.lblScanLeft.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.lblScanLeft.TextAlign = ContentAlignment.MiddleCenter;

            this.lblScanRight.BackColor = Color.FromArgb(243, 244, 246);
            this.lblScanRight.ForeColor = Color.FromArgb(55, 65, 81);
            this.lblScanRight.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.lblScanRight.TextAlign = ContentAlignment.MiddleCenter;
            this.lblScanResult.Text = "Chưa quét vật cản";
            this.lblScanResult.Location = new Point(20, 400);
            this.lblScanResult.Size = new Size(362, 32);
            this.lblScanResult.BackColor = Color.FromArgb(243, 244, 246);
            this.lblScanResult.ForeColor = Color.FromArgb(55, 65, 81);
            this.lblScanResult.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.lblScanResult.TextAlign = ContentAlignment.MiddleCenter;

            this.pnlControlCard.Controls.AddRange(new Control[] {
                lblControlHeader, btnModeAuto, btnModeManual,
                btnForward, btnLeft, btnStop, btnRight, btnBackward,
                lblScanTitle, lblScanLeft, lblScanRight, lblScanResult,
                lblPwmTitle, trkPwmSpeed
            });

            this.Controls.AddRange(new Control[] {
                pnlHeader, pnlCameraCard, pnlLogCard, pnlUltraCard, pnlControlCard
            });
        }

    }
}
