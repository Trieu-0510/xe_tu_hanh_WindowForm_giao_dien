# Script sinh dữ liệu + train YOLOv8n cho 5 biển báo (chạy 1 lần trên Google Colab GPU)
# Sau khi chạy xong, tải file best.onnx về đặt vào: d:\XETUHANHNHOM12\models\best.onnx

import os
import random
import shutil
from pathlib import Path
import cv2
import numpy as np

CLASSES = ["FORWARD", "BACK", "LEFT", "RIGHT", "STOP"]
SIGNS_DIR = Path("signs")
DATASET_DIR = Path("dataset")
IMG_SIZE = 320
TRAIN_PER_CLASS = 160
VAL_PER_CLASS = 40


def make_background(size: int) -> np.ndarray:
    base = np.random.randint(35, 220, (size, size, 3), dtype=np.uint8)
    bg = cv2.GaussianBlur(base, (31, 31), 0)
    for _ in range(6):
        c = tuple(int(x) for x in np.random.randint(20, 235, 3))
        p1 = (random.randint(0, size), random.randint(0, size))
        p2 = (random.randint(0, size), random.randint(0, size))
        cv2.line(bg, p1, p2, c, random.randint(2, 14))
    return bg


def augment_and_place(sign_bgr: np.ndarray, size: int):
    h, w = sign_bgr.shape[:2]
    # Tạo mask bỏ nền trắng xung quanh biển
    gray = cv2.cvtColor(sign_bgr, cv2.COLOR_BGR2GRAY)
    _, mask = cv2.threshold(gray, 242, 255, cv2.THRESH_BINARY_INV)
    mask = cv2.morphologyEx(mask, cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))

    # Thay đổi phối cảnh nhẹ
    src = np.float32([[0, 0], [w, 0], [w, h], [0, h]])
    pad = 0.08
    dst = np.float32([
        [random.uniform(0, w * pad), random.uniform(0, h * pad)],
        [w - random.uniform(0, w * pad), random.uniform(0, h * pad)],
        [w - random.uniform(0, w * pad), h - random.uniform(0, h * pad)],
        [random.uniform(0, w * pad), h - random.uniform(0, h * pad)],
    ])
    M = cv2.getPerspectiveTransform(src, dst)
    warped = cv2.warpPerspective(sign_bgr, M, (w, h), borderValue=(255, 255, 255))
    wmask = cv2.warpPerspective(mask, M, (w, h), borderValue=0)

    # Co giãn kích thước ngẫu nhiên trên khung hình
    target_w = random.randint(int(size * 0.28), int(size * 0.78))
    target_h = int(target_w * (h / w))
    if target_h >= size - 8:
        target_h = size - 8
        target_w = int(target_h * (w / h))

    sw = cv2.resize(warped, (target_w, target_h), interpolation=cv2.INTER_AREA)
    sm = cv2.resize(wmask, (target_w, target_h), interpolation=cv2.INTER_NEAREST)

    bg = make_background(size)
    x0 = random.randint(4, size - target_w - 4)
    y0 = random.randint(4, size - target_h - 4)

    roi = bg[y0:y0 + target_h, x0:x0 + target_w]
    alpha = (sm > 127)[..., None]
    bg[y0:y0 + target_h, x0:x0 + target_w] = np.where(alpha, sw, roi)

    # Thay đổi ánh sáng & độ mờ nhẹ giống webcam thật
    gain = random.uniform(0.65, 1.30)
    bias = random.randint(-20, 20)
    bg = np.clip(bg.astype(np.float32) * gain + bias, 0, 255).astype(np.uint8)
    if random.random() < 0.35:
        bg = cv2.GaussianBlur(bg, (3, 3), 0)

    cx = (x0 + target_w / 2.0) / size
    cy = (y0 + target_h / 2.0) / size
    bw = target_w / size
    bh = target_h / size
    return bg, (cx, cy, bw, bh)


def build_dataset():
    if DATASET_DIR.exists():
        shutil.rmtree(DATASET_DIR)
    for split in ["train", "val"]:
        (DATASET_DIR / "images" / split).mkdir(parents=True, exist_ok=True)
        (DATASET_DIR / "labels" / split).mkdir(parents=True, exist_ok=True)

    for cls_id, cls_name in enumerate(CLASSES):
        img = cv2.imread(str(SIGNS_DIR / f"{cls_name}.jpg"))
        assert img is not None, f"Không tìm thấy {SIGNS_DIR / f'{cls_name}.jpg'}"
        total = TRAIN_PER_CLASS + VAL_PER_CLASS
        for i in range(total):
            split = "train" if i < TRAIN_PER_CLASS else "val"
            out_img, (cx, cy, bw, bh) = augment_and_place(img, IMG_SIZE)
            stem = f"{cls_name}_{i:04d}"
            cv2.imwrite(str(DATASET_DIR / "images" / split / f"{stem}.jpg"), out_img)
            (DATASET_DIR / "labels" / split / f"{stem}.txt").write_text(
                f"{cls_id} {cx:.6f} {cy:.6f} {bw:.6f} {bh:.6f}\n", encoding="utf-8"
            )

    yaml_text = (
        f"path: {DATASET_DIR.resolve()}\n"
        "train: images/train\n"
        "val: images/val\n"
        "names:\n" +
        "\n".join(f"  {i}: {name}" for i, name in enumerate(CLASSES)) + "\n"
    )
    (DATASET_DIR / "data.yaml").write_text(yaml_text, encoding="utf-8")
    print(f"Đã tạo dataset {len(CLASSES) * (TRAIN_PER_CLASS + VAL_PER_CLASS)} ảnh tại {DATASET_DIR}")


def train_and_export():
    from ultralytics import YOLO
    model = YOLO("yolov8n.pt")
    model.train(
        data=str(DATASET_DIR / "data.yaml"),
        epochs=35,
        imgsz=IMG_SIZE,
        batch=32,
        project=str(Path("runs_signs").resolve()),
        fliplr=0.0,
        flipud=0.0,
        name="yolov8n_signs",
    )
    best = YOLO(str(model.trainer.best))
    onnx_path = best.export(format="onnx", imgsz=IMG_SIZE, opset=12, simplify=True)
    print("Xuất model ONNX thành công:", onnx_path)


if __name__ == "__main__":
    build_dataset()
    train_and_export()
