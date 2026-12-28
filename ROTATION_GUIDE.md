# Xoay giao diện khi thi

## File cần mở

Mở **Form1.Rotation.cs** bằng View Code/F7 (không mở Designer).
Đổi số ở bốn dòng đầu, Ctrl+Shift+S, Shift+F5 dừng app, F5 chạy lại.
Giữ 0 nếu chưa cần xoay. Mặc định giao diện vẫn như trước.

```csharp
private const float CameraAngle = 45;      // Ảnh webcam.
private const float LogoAngle = 90;        // Logo Bách khoa.
private const float ForwardTextAngle = 45; // CHỮ trên nút TIẾN.
private const float SpeedAngle = 45;       // Thanh tốc độ nghiêng, vẫn kéo được.
```

0: bình thường. Số dương: theo chiều kim đồng hồ; số âm: ngược chiều.
180: lật ngược. 360: như 0. Bạn có thể dùng 30, 45, 60, 90…
Đây là giá trị trong mã; cần dừng và chạy lại, không chỉ chuyển về tab Designer.

## Copy một dòng cho đối tượng khác

Thêm dòng vào **bên trong InitializeUiRotation()**, sau các dòng có sẵn.
Tên đối tượng lấy ở (Name) trong Properties của Designer.

```csharp
UiRotation.Picture(pictureBox1, 45); // Ảnh mới, cờ Việt Nam…
UiRotation.Picture(picLogo, 45);     // Logo.
UiRotation.Picture(picCameraFeed, 45); // Mọi khung hình camera sau đó cũng xoay.
UiRotation.Text(btnLeft, 45);        // Chữ trên nút TRÁI; nút vẫn bấm/giữ/nhả.
UiRotation.Text(lblPwmTitle, 45);     // Nhãn; nội dung mới vẫn cập nhật.
```

Chỉ để MỘT dòng cho cùng một đối tượng: lời gọi sau cùng sẽ quyết định góc.
Đổi góc về 0 để trả lại cách vẽ gốc. Có thể gọi các dòng trên trong sự kiện
Click của một nút để đổi góc ngay khi app đang chạy.

Ảnh tự thu vừa khung, không cắt góc, không xoay cộng dồn.
PictureBox vẫn giữ nguyên Image gốc; chỉ phần hiển thị xoay, YOLO không bị xoay theo.
Nút/nhãn xoay CHỮ, khung chữ nhật vẫn nằm nguyên. Khi xoay chữ, helper dùng Image
để vẽ và để Text rỗng; vẫn có thể gán Text mới. Trả góc 0 sẽ phục hồi chữ mới nhất.
Trong thời gian xoay, hình Image cũ của nút/nhãn tạm được thay bằng ảnh chữ.
Khung quá thấp làm chữ nghiêng nhỏ đi: tăng Size.Height trong Designer nếu cần.

## Thanh tốc độ ngang/dọc kiểu gốc

Giữ SpeedAngle = 0, thêm vào cuối InitializeUiRotation():

```csharp
trkPwmSpeed.Orientation = Orientation.Vertical;
trkPwmSpeed.AutoSize = false;
trkPwmSpeed.SetBounds(170, 300, 45, 170); // X, Y, rộng, cao; dời tránh các ô khác.
```

Nếu chỉ làm bài ngang/dọc có thể đổi Orientation trực tiếp trong Designer.
Không dùng RotateTransform trực tiếp cho TrackBar gốc.

## Thanh tốc độ nghiêng 45 độ

Chỉ đổi **SpeedAngle = 45**. App dùng AngledTrackBar, vẫn lấy Minimum/Maximum/Value
của trkPwmSpeed và gọi TrkPwmSpeed_Scroll khi kéo nên vẫn cập nhật nhãn, lưu cấu hình,
gửi PWM như trước. 0 trả về thanh gốc.

Thanh nghiêng được đặt trong ô 180x180 bên dưới nhãn PWM. Khung điều khiển bật
thanh cuộn để không che nút lái/kết quả cảm biến; cuộn xuống để xem toàn bộ thanh.
Muốn đổi vị trí/kích thước, sửa speedView.SetBounds(...) trong Form1.Rotation.cs.
Mũi tên/Home/End/PageUp/PageDown điều chỉnh khi thanh được chọn; Space vẫn dành
cho dừng xe. Khi thanh chưa được chọn, phím mũi tên trên form vẫn là lệnh lái.

## Các file thực hiện

- Form1.Rotation.cs: góc và các dòng áp dụng; nơi cần nhớ khi thi.
- UiRotation.cs: xoay ảnh/chữ, co vừa khung, không cộng dồn góc.
- AngledTrackBar.cs: vẽ thanh nghiêng, đổi tọa độ chuột thành giá trị tốc độ.
- Form1.cs: gọi InitializeUiRotation() sau khi nạp logo.

Bộ này hỗ trợ PictureBox, chữ của Button/Label và thanh tốc độ. Không xoay nguyên
Form/Panel/TextBox hay đổi vùng bấm của cả nút thành hình nghiêng. Các trường hợp
đó cần control chuyên biệt; không thay bằng ảnh chụp giao diện vì sẽ mất tương tác.