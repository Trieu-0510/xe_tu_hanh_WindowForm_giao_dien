/*===========================
  Nhận diện 5 biển báo bằng mô hình AI YOLOv8 (.onnx) qua OpenCV DNN (không cần Python)
=============================*/
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenCvSharp;
using OpenCvSharp.Dnn;
using CvSize = OpenCvSharp.Size;

namespace XeTuHanh4WD_Nhom11;

public sealed class YoloSignDetector : IDisposable
{
    private static readonly string[] ClassNames = { "FORWARD", "BACK", "LEFT", "RIGHT", "STOP" };
    private const int InputSize = 320;
    private const float ConfThreshold = 0.52f;
    private const float NmsThreshold = 0.45f;

    private readonly Net? net;
    public bool IsLoaded => net != null;

    public static string DefaultModelPath => Path.Combine(AppContext.BaseDirectory, "models", "best.onnx");

    public YoloSignDetector(string? modelPath = null)
    {
        string path = modelPath ?? DefaultModelPath;
        if (!File.Exists(path)) return;
        Net loaded = CvDnn.ReadNetFromOnnx(path)
            ?? throw new InvalidDataException("OpenCV could not load the ONNX model: " + path);
        loaded.SetPreferableBackend(Backend.OPENCV);
        loaded.SetPreferableTarget(Target.CPU);
        net = loaded;
    }

    public SignDetection? Detect(Mat frame)
    {
        if (net == null || frame.Empty() || frame.Channels() != 3) return null;

        float scale = Math.Min((float)InputSize / frame.Width, (float)InputSize / frame.Height);
        int newW = Math.Max(1, (int)Math.Round(frame.Width * scale));
        int newH = Math.Max(1, (int)Math.Round(frame.Height * scale));
        int padX = (InputSize - newW) / 2;
        int padY = (InputSize - newH) / 2;

        using var resized = new Mat();
        Cv2.Resize(frame, resized, new CvSize(newW, newH));
        using var canvas = new Mat(InputSize, InputSize, MatType.CV_8UC3, new Scalar(114, 114, 114));
        using (var roi = new Mat(canvas, new Rect(padX, padY, newW, newH)))
            resized.CopyTo(roi);

        using Mat blob = CvDnn.BlobFromImage(canvas, 1.0 / 255.0, new CvSize(InputSize, InputSize), default, true, false);
        net.SetInput(blob);
        using Mat raw = net.Forward();

        int channels = raw.Size(1);
        int boxesCount = raw.Size(2);
        if (channels < 4 + ClassNames.Length || boxesCount <= 0) return null;

        using Mat reshaped = raw.Reshape(1, channels);
        using var rows = new Mat();
        Cv2.Transpose(reshaped, rows);

        var boxes = new List<Rect>();
        var scores = new List<float>();
        var classIds = new List<int>();

        int rowCount = rows.Rows;
        for (int i = 0; i < rowCount; i++)
        {
            int bestClass = -1;
            float bestScore = ConfThreshold;
            for (int c = 0; c < ClassNames.Length; c++)
            {
                float s = rows.At<float>(i, 4 + c);
                if (s > bestScore)
                {
                    bestScore = s;
                    bestClass = c;
                }
            }
            if (bestClass < 0) continue;

            float cx = rows.At<float>(i, 0);
            float cy = rows.At<float>(i, 1);
            float bw = rows.At<float>(i, 2);
            float bh = rows.At<float>(i, 3);

            int x = Math.Clamp((int)Math.Round((cx - bw / 2f - padX) / scale), 0, frame.Width - 1);
            int y = Math.Clamp((int)Math.Round((cy - bh / 2f - padY) / scale), 0, frame.Height - 1);
            int w = Math.Clamp((int)Math.Round(bw / scale), 1, frame.Width - x);
            int h = Math.Clamp((int)Math.Round(bh / scale), 1, frame.Height - y);

            boxes.Add(new Rect(x, y, w, h));
            scores.Add(bestScore);
            classIds.Add(bestClass);
        }

        if (boxes.Count == 0) return null;
        CvDnn.NMSBoxes(boxes, scores, ConfThreshold, NmsThreshold, out int[] indices);
        if (indices.Length == 0) return null;

        var detections = indices
            .Select(idx => new SignDetection(ClassNames[classIds[idx]], scores[idx], boxes[idx]))
            .ToList();

        SignDetection? stop = detections.Where(d => d.Sign == "STOP").OrderByDescending(d => d.Match).FirstOrDefault();
        if (stop != null) return stop;

        if (detections.Select(d => d.Sign).Distinct().Count() > 1)
            return new SignDetection("CONFLICT", 0, default, true);

        return detections.OrderByDescending(d => d.Match).FirstOrDefault();
    }

    public void Dispose() => net?.Dispose();
}
