# Mô hình nhận diện biển báo

WinForms đọc mô hình YOLOv8n có sẵn tại `models/best.onnx` bằng OpenCV DNN. Khi build, dự án tự chép model sang thư mục `models/` cạnh file EXE. Quá trình build và nhận diện chạy không cần Python. Dự án sử dụng model đã huấn luyện và không có bước huấn luyện lại.

Thư mục `signs/` chứa ảnh mẫu của năm biển FORWARD, BACK, LEFT, RIGHT và STOP để thử nhận diện. Nếu ứng dụng không tìm thấy model, chương trình sẽ dùng bộ nhận diện hình và màu của OpenCV.

Khi thay một model tương thích, giữ đúng thứ tự năm lớp ở trên, kích thước đầu vào 320 × 320 và định dạng đầu ra mà `YoloSignDetector.cs` đọc. Đặt file tại `models/best.onnx` ở thư mục gốc rồi build lại ứng dụng.
