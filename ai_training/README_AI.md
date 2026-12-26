# Train YOLOv8n và xuất ONNX

Dự án đã có `models/best.onnx`; không cần train lại để chạy WinForms.

Nếu cần huấn luyện lại, giữ nguyên 5 ảnh trong `signs/`: FORWARD, BACK, LEFT, RIGHT, STOP. Script sinh 800 ảnh train + 200 ảnh validation từ 5 ảnh gốc, dùng 35 epochs, kích thước 320×320. Script tạo lại thư mục dataset; lưu bản dữ liệu cũ nếu cần trước khi train. Không lật ảnh ngang/dọc vì hướng biển có thể đổi nghĩa.

1. Kết nối GPU T4 trong Google Colab.
2. Mount Google Drive: `from google.colab import drive; drive.mount('/content/drive')`.
3. Upload `train_yolo_signs.py` và thư mục `signs/` cạnh nhau trong Google Drive, ví dụ `MyDrive/YOLO_XeTuHanh`.
4. Chạy:

```python
%cd /content/drive/MyDrive/YOLO_XeTuHanh
!pip install ultralytics onnx onnxslim -q
!python train_yolo_signs.py
```

5. Dùng đường dẫn ONNX thực tế được in khi xuất thành công (thư mục run có thể được đánh số). Lưu best.pt, best.onnx và kết quả đánh giá trên Drive.
6. Sau khi kiểm thử mô hình mới, sao lưu `models/best.onnx` cũ rồi copy bản mới vào đó và build lại WinForms.

Dữ liệu tổng hợp từ 5 ảnh không đủ chứng minh khả năng nhận diện ngoài thực tế. Kiểm thử đủ 5 hướng, STOP, hình không có biển, góc nhìn và ánh sáng bằng camera thật trước khi điều khiển xe.
