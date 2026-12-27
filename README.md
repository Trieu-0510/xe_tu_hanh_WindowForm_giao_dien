# Xe tự hành 4WD — WinForms | Nhóm 11, Đại học Bách khoa Hà Nội

Ứng dụng C# WinForms trên Windows, điều khiển ESP32 qua HTTP và nhận diện 5 biển báo bằng YOLOv8n ONNX từ webcam laptop/USB.

Repo firmware: [xe_tu_hanh_ESP32](https://github.com/Trieu-0510/xe_tu_hanh_ESP32).

## 1. Kiến trúc

Webcam → OpenCV DNN / YOLOv8n → WinForms (AUTO/MANUAL) → HTTP qua Wi-Fi riêng → ESP32 → L298N → động cơ. ESP32 đo HC-SR04, điều khiển servo quét vật cản và gửi trạng thái về giao diện.

## 2. Chạy ứng dụng

Cần Windows, .NET 10 SDK, webcam (cho AUTO), ESP32 có firmware tương thích. Cài gói NuGet khi có Internet trước khi chuyển sang Wi-Fi riêng của xe.

```powershell
dotnet restore .\XETUHANHNHOM11.csproj
dotnet build .\XETUHANHNHOM11.csproj
dotnet run --project .\XETUHANHNHOM11.csproj
```

Hoặc mở `XETUHANHNHOM11.slnx` trong Visual Studio. Dự án chính là C#, không dùng VB. File `models/best.onnx` được copy cạnh EXE theo cấu hình build. Không cần Python hoặc Internet để chạy inference.

## 3. Kết nối và điều khiển

1. Khi xe chưa có mạng, nối laptop vào XeTuHanh-Nhom11, mở WinForms, bấm TÌM XE, chọn Wi-Fi và nhập mật khẩu. Chờ app báo xe đã vào mạng.
2. Khi xe nối thành công, kết nối laptop vào cùng Wi-Fi.
3. Mở WinForms và bấm Kết nối xe. Tên nội bộ của xe là xetuhanh-nhom11.local. Chỉ sử dụng mạng riêng đáng tin cậy.
4. Kê bánh xe khỏi mặt đất, chọn PWM thấp nhất phù hợp, kiểm tra MANUAL và STOP trước AUTO.

| Chế độ | Cách sử dụng |
|---|---|
| MANUAL | Giữ nút hướng/phím mũi tên để chạy, nhả để dừng. SPACE hoặc nút DỪNG yêu cầu dừng ngay. |
| AUTO | Chọn AUTO để bật webcam và nhận diện. F6 bật/tắt webcam, F7 đổi camera trong AUTO. Chuyển sang MANUAL sẽ tắt webcam. |
| Test 5 biển | Hiển thị mẫu/tên biển; không gửi lệnh điều khiển thật. |

| Biển | Lệnh |
|---|---|
| FORWARD | F — tiến |
| BACK | B — lùi |
| LEFT | L — trái |
| RIGHT | R — phải |
| STOP | S — dừng |

YOLO nhận diện 5 lớp từ `models/best.onnx`, ảnh đầu vào 320×320. Khi model không tồn tại, chương trình vẫn có bộ nhận diện màu/hình dạng dự phòng trong `TrafficSignDetector.cs`. Chỉ số khớp là độ tin cậy của lần dự đoán hoặc điểm so khớp dự phòng, không phải độ chính xác tổng thể.

Biển hướng phải ổn định ít nhất 3 khung hình và 200 ms. Mất nhận diện ngắn có khoảng đệm mặc định 250 ms; STOP, hướng mâu thuẫn và lỗi camera yêu cầu dừng. Mất focus, lệnh dừng và lỗi kết nối có thể hủy quyền AUTO. Khi phục hồi HTTP, chỉ tiếp tục AUTO nếu điều kiện an toàn/phân quyền vẫn phù hợp và có biển mới ổn định; không phát lại lệnh di chuyển cũ.

## 4. Cấu hình

Sửa `config.yml` cạnh file EXE khi ứng dụng đã đóng (thư mục Debug thường là `bin/Debug/net10.0-windows/`). File ở thư mục gốc được copy lúc build. IP kết nối, PWM và camera có thể được lưu khi sử dụng ứng dụng.

| Tham số | Giá trị bản Wi-Fi hiện tại |
|---|---|
| Địa chỉ ESP32 | Do router cấp. App dùng địa chỉ đã lưu hoặc xetuhanh-nhom11.local |
| Request timeout | 450 ms |
| Heartbeat | 150 ms |
| Poll trạng thái | 1500 ms |
| Recovery | 3 lần, backoff 150 ms |
| Webcam | 640×480, 15 FPS |
| PWM | mặc định 85%, giới hạn giao diện 40–100% |

Giữ tổng timeout + heartbeat ≤ 750 ms; watchdog firmware hiện là 800 ms. Các thông số có thể cần điều chỉnh sau kiểm thử thực tế.

## 5. HTTP và cảm biến

| Method | Endpoint | Ý nghĩa |
|---|---|---|
| GET | /api/status | Trạng thái xe và cảm biến |
| GET | /cmd?c=F | Điều khiển F/B/L/R |
| POST | /api/stop | Dừng, xác nhận stopped |
| POST | /api/speed | Form percent=0..100 |
| GET | /api/ping | Heartbeat khi xe đang chạy |

ESP32 giám sát vật cản phía trước và quét trái/phải bằng servo khi có vật cản; trạng thái gồm distanceCm, sensorAvailable, obstacleDetected, scanning, leftDistanceCm, rightDistanceCm, clearDirection. Nếu dữ liệu cảm biến không sẵn sàng, giao diện hiển thị “— cm”. Không coi giá trị mô phỏng là đo thực tế; hệ thống không được kiểm định để vận hành trên đường giao thông.

## 6. Cấu trúc mã nguồn

- `Form1.cs`, `Form1.Designer.cs`: UI, nút bấm, bàn phím và logic chế độ.
- `Form1.Http.cs`, `VehicleHttpService.cs`: HTTP, hàng đợi lệnh, heartbeat, phục hồi.
- `Form1.Camera.cs`, `WebcamService.cs`: camera và điều kiện chạy AUTO.
- `YoloSignDetector.cs`: inference ONNX; `TrafficSignDetector.cs`: điều phối, phương án dự phòng và ổn định kết quả.
- `AppConfiguration.cs`, `ConfigurationStore.cs`, `Form1.Configuration.cs`: đọc/lưu YAML.
- `ai_training/`: 5 ảnh mẫu để thử nhận diện; `models/`: model dùng lúc chạy; `assets/signs/`: thẻ biển mẫu.
- `tests/HttpControlChecks/`: kiểm thử phần mềm, HTTP, camera, an toàn.

Handler nút trong Designer có tên riêng `Btn..._Click`; các nút lái dùng MouseDown/MouseUp/MouseCaptureChanged. Nút TÌM XE vẫn dùng tên nội bộ `BtnRefreshCom_Click` vì tương thích code hiện tại, không phải giao tiếp COM.

## 7. Kiểm thử và xử lý lỗi

```powershell
dotnet run --project .\tests\HttpControlChecks\HttpControlChecks.csproj
```

Bộ test có HTTP giả lập, kiểm tra giao diện, ổn định biển và cơ chế dừng. Các fixture ảnh cổ điển chỉ chạy khi bộ dự phòng hoạt động; khi ONNX được nạp, cần đánh giá YOLO riêng bằng ảnh/camera thực, không dùng kết quả fixture cổ điển làm độ chính xác YOLO.

Nếu mất kết nối, chạy `ping -t xetuhanh-nhom11.local`, mở Serial Monitor firmware 115200 baud và thử /api/status. Nếu uptimeMs trở về gần 0, kiểm tra nguyên nhân ESP32 reset. Nếu chỉ lỗi khi động cơ quay, kiểm tra nguồn và nhiễu. Thử trên xe kê bánh, xác minh STOP và dừng khi mất kết nối trước khi thử di chuyển.
