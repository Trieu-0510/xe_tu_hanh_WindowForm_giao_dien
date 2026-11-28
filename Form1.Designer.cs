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
        private Label lblGroupBadge;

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

        private Panel pnlUltraCard;
        private Label lblUltraHeader;
        private Label lblDistanceValue;
        private ProgressBar prgDistance;
        private TrackBar trkSimDistance;
        private Label lblSafetyNote;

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

        private System.Windows.Forms.Timer tmrSimulation;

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
            this.lblGroupBadge = new Label();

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

            this.pnlUltraCard = new Panel();
            this.lblUltraHeader = new Label();
            this.lblDistanceValue = new Label();
            this.prgDistance = new ProgressBar();
            this.trkSimDistance = new TrackBar();
            this.lblSafetyNote = new Label();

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

            this.tmrSimulation = new System.Windows.Forms.Timer(this.components);

            this.Text = "Hệ thống Xe Tự Hành 4WD - ĐH Bách Khoa Hà Nội";
            this.Size = new Size(1240, 760);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(15, 23, 42);
            this.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            this.KeyPreview = true;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            // ================= HEADER =================
            this.pnlHeader.BackColor = Color.FromArgb(185, 28, 28);
            this.pnlHeader.Dock = DockStyle.Top;
            this.pnlHeader.Height = 76;

            this.picLogo.Location = new Point(18, 10);
            this.picLogo.Size = new Size(44, 56);
            this.picLogo.BackColor = Color.White;
            this.picLogo.SizeMode = PictureBoxSizeMode.StretchImage;
            this.picLogo.Paint += PicLogo_Paint;

            this.lblTitle.Text = "XE TỰ HÀNH NHẬN DIỆN BIỂN BÁO GIAO THÔNG";
            this.lblTitle.ForeColor = Color.White;
            this.lblTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            this.lblTitle.Location = new Point(76, 12);
            this.lblTitle.AutoSize = true;

            this.lblSubtitle.Text = "Đại học Bách khoa Hà Nội (HUST) - Hệ thống điều khiển & giám sát thời gian thực";
            this.lblSubtitle.ForeColor = Color.FromArgb(254, 202, 202);
            this.lblSubtitle.Font = new Font("Segoe UI", 9.5F);
            this.lblSubtitle.Location = new Point(78, 42);
            this.lblSubtitle.AutoSize = true;

            this.lblComText.Text = "Cổng COM:";
            this.lblComText.ForeColor = Color.White;
            this.lblComText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.lblComText.Location = new Point(695, 26);
            this.lblComText.AutoSize = true;

            this.cmbComPorts.Location = new Point(782, 23);
            this.cmbComPorts.Size = new Size(95, 28);
            this.cmbComPorts.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cmbComPorts.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            this.btnRefreshCom.Name = "btnRefreshCom";
            this.btnRefreshCom.Text = "↻";
            this.btnRefreshCom.Location = new Point(882, 22);
            this.btnRefreshCom.Size = new Size(34, 30);
            this.btnRefreshCom.BackColor = Color.FromArgb(51, 65, 85);
            this.btnRefreshCom.ForeColor = Color.White;
            this.btnRefreshCom.FlatStyle = FlatStyle.Flat;
            this.btnRefreshCom.FlatAppearance.BorderSize = 0;
            this.btnRefreshCom.Click += new EventHandler(this.BtnRefreshCom_Click);

            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Text = "KẾT NỐI";
            this.btnConnect.Location = new Point(924, 20);
            this.btnConnect.Size = new Size(125, 34);
            this.btnConnect.BackColor = Color.FromArgb(22, 163, 74);
            this.btnConnect.ForeColor = Color.White;
            this.btnConnect.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.btnConnect.FlatStyle = FlatStyle.Flat;
            this.btnConnect.FlatAppearance.BorderSize = 0;
            this.btnConnect.Cursor = Cursors.Hand;
            this.btnConnect.Click += new EventHandler(this.BtnConnect_Click);

            this.lblGroupBadge.Text = "Nhóm 12";
            this.lblGroupBadge.Location = new Point(1068, 18);
            this.lblGroupBadge.Size = new Size(140, 38);
            this.lblGroupBadge.BackColor = Color.White;
            this.lblGroupBadge.ForeColor = Color.FromArgb(185, 28, 28);
            this.lblGroupBadge.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.lblGroupBadge.TextAlign = ContentAlignment.MiddleCenter;

            this.pnlHeader.Controls.AddRange(new Control[] {
                picLogo, lblTitle, lblSubtitle, lblComText, cmbComPorts, btnRefreshCom, btnConnect, lblGroupBadge
            });

            // ================= LEFT: CAMERA CARD =================
            this.pnlCameraCard.Location = new Point(20, 94);
            this.pnlCameraCard.Size = new Size(760, 445);
            this.pnlCameraCard.BackColor = Color.FromArgb(30, 41, 59);

            this.lblCamHeader.Text = "Camera trực tiếp & Nhận diện 5 biển báo";
            this.lblCamHeader.ForeColor = Color.White;
            this.lblCamHeader.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
            this.lblCamHeader.Location = new Point(16, 12);
            this.lblCamHeader.AutoSize = true;

            this.lblCamStatus.Text = "● Chế độ mô phỏng / Chờ luồng ảnh";
            this.lblCamStatus.ForeColor = Color.FromArgb(74, 222, 128);
            this.lblCamStatus.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.lblCamStatus.Location = new Point(515, 14);
            this.lblCamStatus.AutoSize = true;

            this.picCameraFeed.Location = new Point(16, 44);
            this.picCameraFeed.Size = new Size(728, 295);
            this.picCameraFeed.BackColor = Color.FromArgb(11, 17, 32);
            this.picCameraFeed.Paint += PicCameraFeed_Paint;

            this.pnlSimBar.Location = new Point(16, 346);
            this.pnlSimBar.Size = new Size(728, 38);
            this.pnlSimBar.BackColor = Color.FromArgb(15, 23, 42);

            this.lblSimTitle.Text = "Test 5 biển:";
            this.lblSimTitle.ForeColor = Color.FromArgb(148, 163, 184);
            this.lblSimTitle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            this.lblSimTitle.Location = new Point(10, 10);
            this.lblSimTitle.AutoSize = true;

            this.btnSimForward.Name = "btnSimForward";
            this.btnSimForward.Text = "FORWARD";
            this.btnSimForward.Location = new Point(105, 5);
            this.btnSimForward.Size = new Size(110, 28);
            this.btnSimForward.BackColor = Color.FromArgb(37, 99, 235);
            this.btnSimForward.ForeColor = Color.White;
            this.btnSimForward.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.btnSimForward.FlatStyle = FlatStyle.Flat;
            this.btnSimForward.FlatAppearance.BorderSize = 0;
            this.btnSimForward.Cursor = Cursors.Hand;
            this.btnSimForward.Click += new EventHandler(this.BtnSimForward_Click);
            this.btnSimBack.Name = "btnSimBack";
            this.btnSimBack.Text = "BACK";
            this.btnSimBack.Location = new Point(225, 5);
            this.btnSimBack.Size = new Size(110, 28);
            this.btnSimBack.BackColor = Color.FromArgb(124, 58, 237);
            this.btnSimBack.ForeColor = Color.White;
            this.btnSimBack.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.btnSimBack.FlatStyle = FlatStyle.Flat;
            this.btnSimBack.FlatAppearance.BorderSize = 0;
            this.btnSimBack.Cursor = Cursors.Hand;
            this.btnSimBack.Click += new EventHandler(this.BtnSimBack_Click);
            this.btnSimLeft.Name = "btnSimLeft";
            this.btnSimLeft.Text = "LEFT";
            this.btnSimLeft.Location = new Point(345, 5);
            this.btnSimLeft.Size = new Size(110, 28);
            this.btnSimLeft.BackColor = Color.FromArgb(217, 119, 6);
            this.btnSimLeft.ForeColor = Color.White;
            this.btnSimLeft.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.btnSimLeft.FlatStyle = FlatStyle.Flat;
            this.btnSimLeft.FlatAppearance.BorderSize = 0;
            this.btnSimLeft.Cursor = Cursors.Hand;
            this.btnSimLeft.Click += new EventHandler(this.BtnSimLeft_Click);
            this.btnSimRight.Name = "btnSimRight";
            this.btnSimRight.Text = "RIGHT";
            this.btnSimRight.Location = new Point(465, 5);
            this.btnSimRight.Size = new Size(110, 28);
            this.btnSimRight.BackColor = Color.FromArgb(8, 145, 178);
            this.btnSimRight.ForeColor = Color.White;
            this.btnSimRight.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            this.btnSimRight.FlatStyle = FlatStyle.Flat;
            this.btnSimRight.FlatAppearance.BorderSize = 0;
            this.btnSimRight.Cursor = Cursors.Hand;
            this.btnSimRight.Click += new EventHandler(this.BtnSimRight_Click);
            this.btnSimStop.Name = "btnSimStop";
            this.btnSimStop.Text = "STOP";
            this.btnSimStop.Location = new Point(585, 5);
            this.btnSimStop.Size = new Size(110, 28);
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
            this.lblDetectedSign.Location = new Point(16, 392);
            this.lblDetectedSign.Size = new Size(356, 38);
            this.lblDetectedSign.BackColor = Color.FromArgb(51, 65, 85);
            this.lblDetectedSign.ForeColor = Color.White;
            this.lblDetectedSign.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            this.lblDetectedSign.TextAlign = ContentAlignment.MiddleCenter;

            this.lblRobotAction.Text = "Hành động: Xe dừng lại (S)";
            this.lblRobotAction.Location = new Point(388, 392);
            this.lblRobotAction.Size = new Size(356, 38);
            this.lblRobotAction.BackColor = Color.FromArgb(51, 65, 85);
            this.lblRobotAction.ForeColor = Color.FromArgb(252, 165, 165);
            this.lblRobotAction.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            this.lblRobotAction.TextAlign = ContentAlignment.MiddleCenter;

            this.pnlCameraCard.Controls.AddRange(new Control[] {
                lblCamHeader, lblCamStatus, picCameraFeed, pnlSimBar, lblDetectedSign, lblRobotAction
            });

            // ================= LEFT BOTTOM: SYSTEM LOG =================
            this.pnlLogCard.Location = new Point(20, 552);
            this.pnlLogCard.Size = new Size(760, 155);
            this.pnlLogCard.BackColor = Color.FromArgb(30, 41, 59);

            this.lblLogHeader.Text = "Nhật ký hệ thống (System Console Log)";
            this.lblLogHeader.ForeColor = Color.White;
            this.lblLogHeader.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            this.lblLogHeader.Location = new Point(16, 10);
            this.lblLogHeader.AutoSize = true;

            this.rtbConsoleLog.Location = new Point(16, 38);
            this.rtbConsoleLog.Size = new Size(728, 104);
            this.rtbConsoleLog.BackColor = Color.FromArgb(10, 15, 28);
            this.rtbConsoleLog.ForeColor = Color.FromArgb(74, 222, 128);
            this.rtbConsoleLog.Font = new Font("Consolas", 9.5F);
            this.rtbConsoleLog.BorderStyle = BorderStyle.None;
            this.rtbConsoleLog.ReadOnly = true;

            this.pnlLogCard.Controls.AddRange(new Control[] { lblLogHeader, rtbConsoleLog });

            // ================= RIGHT TOP: ULTRASONIC SENSOR =================
            this.pnlUltraCard.Location = new Point(798, 94);
            this.pnlUltraCard.Size = new Size(406, 225);
            this.pnlUltraCard.BackColor = Color.FromArgb(30, 41, 59);

            this.lblUltraHeader.Text = "Khoảng cách vật cản (Cảm biến siêu âm)";
            this.lblUltraHeader.ForeColor = Color.White;
            this.lblUltraHeader.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            this.lblUltraHeader.Location = new Point(16, 12);
            this.lblUltraHeader.AutoSize = true;

            this.lblDistanceValue.Text = "35 cm";
            this.lblDistanceValue.ForeColor = Color.FromArgb(74, 222, 128);
            this.lblDistanceValue.Font = new Font("Segoe UI", 32F, FontStyle.Bold);
            this.lblDistanceValue.Location = new Point(16, 44);
            this.lblDistanceValue.Size = new Size(374, 58);
            this.lblDistanceValue.TextAlign = ContentAlignment.MiddleCenter;

            this.prgDistance.Location = new Point(20, 110);
            this.prgDistance.Size = new Size(366, 18);
            this.prgDistance.Maximum = 100;
            this.prgDistance.Value = 35;

            this.trkSimDistance.Location = new Point(16, 134);
            this.trkSimDistance.Size = new Size(374, 32);
            this.trkSimDistance.Minimum = 2;
            this.trkSimDistance.Maximum = 100;
            this.trkSimDistance.Value = 35;
            this.trkSimDistance.TickStyle = TickStyle.None;
            this.trkSimDistance.Scroll += TrkSimDistance_Scroll;

            this.lblSafetyNote.Text = "An toàn: Cách xe ≤ 10cm sẽ tự động DỪNG KHẨN CẤP!";
            this.lblSafetyNote.Location = new Point(20, 174);
            this.lblSafetyNote.Size = new Size(366, 36);
            this.lblSafetyNote.BackColor = Color.FromArgb(20, 83, 45);
            this.lblSafetyNote.ForeColor = Color.FromArgb(187, 247, 208);
            this.lblSafetyNote.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            this.lblSafetyNote.TextAlign = ContentAlignment.MiddleCenter;

            this.pnlUltraCard.Controls.AddRange(new Control[] {
                lblUltraHeader, lblDistanceValue, prgDistance, trkSimDistance, lblSafetyNote
            });

            // ================= RIGHT BOTTOM: MODE & CONTROLS =================
            this.pnlControlCard.Location = new Point(798, 335);
            this.pnlControlCard.Size = new Size(406, 372);
            this.pnlControlCard.BackColor = Color.FromArgb(30, 41, 59);

            this.lblControlHeader.Text = "Chế độ & Điều khiển chuyển động";
            this.lblControlHeader.ForeColor = Color.White;
            this.lblControlHeader.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            this.lblControlHeader.Location = new Point(16, 12);
            this.lblControlHeader.AutoSize = true;

            this.btnModeAuto.Name = "btnModeAuto";
            this.btnModeAuto.Text = "AUTO (TỰ HÀNH)";
            this.btnModeAuto.Location = new Point(20, 46);
            this.btnModeAuto.Size = new Size(178, 38);
            this.btnModeAuto.FlatStyle = FlatStyle.Flat;
            this.btnModeAuto.FlatAppearance.BorderSize = 0;
            this.btnModeAuto.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.btnModeAuto.Cursor = Cursors.Hand;
            this.btnModeAuto.Click += new EventHandler(this.BtnModeAuto_Click);

            this.btnModeManual.Name = "btnModeManual";
            this.btnModeManual.Text = "MANUAL (LÁI TAY)";
            this.btnModeManual.Location = new Point(208, 46);
            this.btnModeManual.Size = new Size(178, 38);
            this.btnModeManual.FlatStyle = FlatStyle.Flat;
            this.btnModeManual.FlatAppearance.BorderSize = 0;
            this.btnModeManual.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.btnModeManual.Cursor = Cursors.Hand;
            this.btnModeManual.Click += new EventHandler(this.BtnModeManual_Click);

            this.btnForward.Name = "btnForward";
            this.btnForward.Text = "TIẾN (▲)";
            this.btnForward.Location = new Point(158, 102);
            this.btnForward.Size = new Size(90, 56);
            this.btnForward.BackColor = Color.FromArgb(71, 85, 105);
            this.btnForward.ForeColor = Color.White;
            this.btnForward.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.btnForward.FlatStyle = FlatStyle.Flat;
            this.btnForward.FlatAppearance.BorderSize = 0;
            this.btnForward.Cursor = Cursors.Hand;
            this.btnForward.Click += new EventHandler(this.BtnForward_Click);
            this.btnForward.MouseDown += new MouseEventHandler(this.BtnForward_MouseDown);
            this.btnForward.MouseUp += new MouseEventHandler(this.BtnForward_MouseUp);
            this.btnForward.MouseCaptureChanged += new EventHandler(this.BtnForward_MouseCaptureChanged);
            this.btnLeft.Name = "btnLeft";
            this.btnLeft.Text = "TRÁI (◀)";
            this.btnLeft.Location = new Point(62, 166);
            this.btnLeft.Size = new Size(90, 56);
            this.btnLeft.BackColor = Color.FromArgb(71, 85, 105);
            this.btnLeft.ForeColor = Color.White;
            this.btnLeft.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.btnLeft.FlatStyle = FlatStyle.Flat;
            this.btnLeft.FlatAppearance.BorderSize = 0;
            this.btnLeft.Cursor = Cursors.Hand;
            this.btnLeft.Click += new EventHandler(this.BtnLeft_Click);
            this.btnLeft.MouseDown += new MouseEventHandler(this.BtnLeft_MouseDown);
            this.btnLeft.MouseUp += new MouseEventHandler(this.BtnLeft_MouseUp);
            this.btnLeft.MouseCaptureChanged += new EventHandler(this.BtnLeft_MouseCaptureChanged);
            this.btnRight.Name = "btnRight";
            this.btnRight.Text = "PHẢI (▶)";
            this.btnRight.Location = new Point(254, 166);
            this.btnRight.Size = new Size(90, 56);
            this.btnRight.BackColor = Color.FromArgb(71, 85, 105);
            this.btnRight.ForeColor = Color.White;
            this.btnRight.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.btnRight.FlatStyle = FlatStyle.Flat;
            this.btnRight.FlatAppearance.BorderSize = 0;
            this.btnRight.Cursor = Cursors.Hand;
            this.btnRight.Click += new EventHandler(this.BtnRight_Click);
            this.btnRight.MouseDown += new MouseEventHandler(this.BtnRight_MouseDown);
            this.btnRight.MouseUp += new MouseEventHandler(this.BtnRight_MouseUp);
            this.btnRight.MouseCaptureChanged += new EventHandler(this.BtnRight_MouseCaptureChanged);
            this.btnBackward.Name = "btnBackward";
            this.btnBackward.Text = "LÙI (▼)";
            this.btnBackward.Location = new Point(158, 230);
            this.btnBackward.Size = new Size(90, 56);
            this.btnBackward.BackColor = Color.FromArgb(71, 85, 105);
            this.btnBackward.ForeColor = Color.White;
            this.btnBackward.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.btnBackward.FlatStyle = FlatStyle.Flat;
            this.btnBackward.FlatAppearance.BorderSize = 0;
            this.btnBackward.Cursor = Cursors.Hand;
            this.btnBackward.Click += new EventHandler(this.BtnBackward_Click);
            this.btnBackward.MouseDown += new MouseEventHandler(this.BtnBackward_MouseDown);
            this.btnBackward.MouseUp += new MouseEventHandler(this.BtnBackward_MouseUp);
            this.btnBackward.MouseCaptureChanged += new EventHandler(this.BtnBackward_MouseCaptureChanged);

            this.btnStop.Name = "btnStop";
            this.btnStop.Text = "DỪNG";
            this.btnStop.Location = new Point(158, 166);
            this.btnStop.Size = new Size(90, 56);
            this.btnStop.BackColor = Color.FromArgb(220, 38, 38);
            this.btnStop.ForeColor = Color.White;
            this.btnStop.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            this.btnStop.FlatStyle = FlatStyle.Flat;
            this.btnStop.FlatAppearance.BorderSize = 0;
            this.btnStop.Cursor = Cursors.Hand;
            this.btnStop.Click += new EventHandler(this.BtnStop_Click);

            this.lblPwmTitle.Text = "Tốc độ động cơ (PWM): 85%";
            this.lblPwmTitle.ForeColor = Color.FromArgb(203, 213, 225);
            this.lblPwmTitle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            this.lblPwmTitle.Location = new Point(20, 298);
            this.lblPwmTitle.Size = new Size(366, 22);
            this.lblPwmTitle.TextAlign = ContentAlignment.MiddleCenter;

            this.trkPwmSpeed.Location = new Point(20, 322);
            this.trkPwmSpeed.Size = new Size(366, 35);
            this.trkPwmSpeed.Minimum = 40;
            this.trkPwmSpeed.Maximum = 100;
            this.trkPwmSpeed.Value = 85;
            this.trkPwmSpeed.TickStyle = TickStyle.None;
            this.trkPwmSpeed.Scroll += TrkPwmSpeed_Scroll;

            this.pnlControlCard.Controls.AddRange(new Control[] {
                lblControlHeader, btnModeAuto, btnModeManual,
                btnForward, btnLeft, btnStop, btnRight, btnBackward,
                lblPwmTitle, trkPwmSpeed
            });

            this.Controls.AddRange(new Control[] {
                pnlHeader, pnlCameraCard, pnlLogCard, pnlUltraCard, pnlControlCard
            });
        }

    }
}
