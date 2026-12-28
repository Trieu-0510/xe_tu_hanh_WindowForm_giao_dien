namespace XeTuHanh4WD_Nhom11;

public partial class Form1
{
    /*===========================
      BÀI THI XOAY GIAO DIỆN: đổi số tại đây, lưu rồi dừng/chạy lại bằng F5.
      0 = bình thường; 45 = nghiêng; 90/180/270 = góc vuông.
      Góc dương quay theo chiều kim đồng hồ.
    =============================*/
    private const float CameraAngle = 0;
    private const float LogoAngle = 0;
    private const float ForwardTextAngle = 0;
    private const float SpeedAngle = 0;

    private void InitializeUiRotation()
    {
        UiRotation.Picture(picCameraFeed, CameraAngle);
        UiRotation.Picture(picLogo, LogoAngle);
        UiRotation.Text(btnForward, ForwardTextAngle);

        // Thanh nghiêng cần ô vuông; bật cuộn để không đè lên nút và kết quả quét.
        var speedView = UiRotation.Slider(trkPwmSpeed, SpeedAngle, TrkPwmSpeed_Scroll);
        if (!ReferenceEquals(speedView, trkPwmSpeed))
        {
            speedView.SetBounds(trkPwmSpeed.Left, trkPwmSpeed.Top, 180, 180);
            pnlControlCard.AutoScroll = true;
        }

        // COPY MẪU, đổi tên đối tượng và góc. Chỉ bỏ // ở dòng muốn dùng:
        // UiRotation.Picture(pictureBox1, 45);  // Ảnh mới thêm bằng Designer.
        // UiRotation.Text(btnLeft, 45);        // Xoay CHỮ; nút vẫn bấm được.
        // UiRotation.Text(lblPwmTitle, -45);   // Nhãn động vẫn cập nhật được.
        // trkPwmSpeed.Orientation = Orientation.Vertical; // Dọc kiểu gốc.
        // trkPwmSpeed.Size = new Size(45, 160); // Nhớ bố trí đủ chỗ.
    }
}