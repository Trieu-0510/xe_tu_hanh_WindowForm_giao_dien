# Hướng dẫn train AI (YOLOv8n -> ONNX) từ 5 ảnh biển báo

Thư mục `signs/` đã chứa sẵn 5 ảnh biển báo của bạn:
- `FORWARD.jpg`
- `BACK.jpg`
- `LEFT.jpg`
- `RIGHT.jpg`
- `STOP.jpg`

## Bước 1: Train trên Google Colab (miễn phí GPU, ~4 phút)
1. Mở [Google Colab](https://colab.research.google.com/), chọn **Runtime -> Change runtime type -> T4 GPU**.
2. Nén thư mục `ai_training/` (gồm `signs/` và `train_yolo_signs.py`) upload lên Colab (hoặc giải nén vào `/content/`).
3. Chạy 2 dòng sau trên Colab:
   ```bash
   !pip install ultralytics onnx onnxslim -q
   !python train_yolo_signs.py
   ```
4. Tải file `runs_signs/yolov8n_signs/weights/best.onnx` về máy (kèm các ảnh biểu đồ `results.png`, `confusion_matrix.png` để đưa vào báo cáo nộp thầy!).

## Bước 2: Chạy AI trực tiếp trong WinForms (không cần Python)
1. Chép file `best.onnx` vào:
   `d:\XETUHANHNHOM12\models\best.onnx`
2. Build / chạy lại WinForms `XETUHANHNHOM12`: ứng dụng tự động nạp `models\best.onnx` qua `OpenCvSharp.Dnn` (`CvDnn.ReadNetFromOnnx`) để nhận diện bằng AI thật!
