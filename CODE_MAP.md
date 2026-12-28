# Hướng dẫn đọc mã nguồn

Luồng chính: WebcamService → TrafficSignDetector → SignStabilityGate → Form1.Camera → Form1.Http → VehicleHttpService → ESP32.

| File | Trách nhiệm |
|---|---|
| Program.cs, Form1.cs | Khởi động, nút bấm và phím điều khiển |
| Form1.Designer.cs | Khai báo và bố trí giao diện |
| AppConfiguration.cs, ConfigurationStore.cs | Kiểm tra, đọc và lưu cấu hình |
| Form1.Configuration.cs | Áp dụng cấu hình lên giao diện |
| VehicleStatus.cs | Cấu trúc JSON trạng thái xe |
| VehicleHttpService.cs | Gửi lệnh, tốc độ, heartbeat; kiểm tra phản hồi HTTP |
| VehicleHttpService.Discovery.cs | Dò địa chỉ xe, ưu tiên AP cố định khi được chọn |
| Form1.Http.cs | Hàng đợi gửi tuần tự, ưu tiên STOP, phục hồi kết nối, hiển thị cảm biến |
| WebcamService.cs | Lấy ảnh và chạy nhận diện trên luồng nền, chỉ giữ khung mới nhất |
| YoloSignDetector.cs | Chạy model ONNX qua OpenCV DNN |
| TrafficSignDetector.cs | Chọn YOLO hoặc bộ nhận diện hình/màu dự phòng |
| SignStabilityGate.cs | Lọc biển ổn định qua nhiều khung hình |
| Form1.Camera.cs | Hiển thị ảnh và quản lý quyền điều khiển AUTO |
| models/best.onnx, ai_training/signs/ | Mô hình nhận diện có sẵn và ảnh mẫu của 5 biển báo |

Firmware nằm ở repo ESP32 riêng: main.cpp khởi tạo các service; HttpControlService nhận yêu cầu; SafetyService quản lý motor/timeout và chia sẻ trạng thái qua mutex; ObstacleService đo khoảng cách và điều phối các bước quét servo.

## Các nguyên tắc cần giữ khi sửa

- HTTP gửi tuần tự, ưu tiên STOP và không phát lại lệnh chạy cũ sau lỗi mạng.
- Phản hồi ESP32 phải được kiểm tra trước khi coi lệnh thành công.
- AUTO chỉ chạy khi đã được cho phép và biển báo ổn định, còn mới.
- Giải phóng Bitmap/Mat cũ; không tạo hàng đợi khung hình camera.
- Tách theo trách nhiệm; không thêm lớp trung gian chỉ để giảm số dòng.

Kiểm tra hồi quy phần mềm:

```powershell
dotnet run --project tests/HttpControlChecks/HttpControlChecks.csproj
```

Kiểm tra này không xác nhận độ ổn định Wi-Fi, số đo siêu âm, servo hoặc độ chính xác YOLO trên xe. Cần thử phần cứng và ảnh thực tế riêng.
## Xoay giao diện khi thi

Mở Form1.Rotation.cs để đổi góc camera, logo, chữ và thanh tốc độ. Xem ROTATION_GUIDE.md để copy mẫu. UiRotation.cs và AngledTrackBar.cs là các hàm thực hiện.
