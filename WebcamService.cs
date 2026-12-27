/*===========================
  Đọc webcam ở luồng nền và chỉ giữ khung hình mới nhất
=============================*/
using System.Drawing;
using OpenCvSharp;

namespace XeTuHanh4WD_Nhom11;

public sealed record CameraFrame(Bitmap Image, SignDetection? Detection, DateTime CapturedUtc);

// Capture and detection run on one worker. Only the latest frame is retained.
public sealed class WebcamService
{
    private readonly CameraConfiguration configuration;
    public WebcamService(CameraConfiguration? configuration = null) => this.configuration = configuration ?? new CameraConfiguration();
    private readonly object sync = new();
    private readonly CancellationTokenSource cancellation = new();
    private CameraFrame? latest;
    private string? error;
    private DateTime lastFrameUtc;
    private Task? worker;
    public string? Error { get { lock (sync) return error; } }
    public DateTime LastFrameUtc { get { lock (sync) return lastFrameUtc; } }

    public void Start(int cameraIndex)
    {
        if (worker != null) throw new InvalidOperationException("Camera is already started.");
        worker = Task.Run(() => Capture(cameraIndex));
    }

    public CameraFrame? TakeLatest()
    {
        lock (sync) { CameraFrame? frame = latest; latest = null; return frame; }
    }

    /*===========================
      Lấy ảnh và nhận diện ở luồng nền, không tạo backlog khung hình
    =============================*/
    private void Capture(int cameraIndex)
    {
        try
        {
            using var camera = new VideoCapture();
            if (!camera.Open(cameraIndex, VideoCaptureAPIs.DSHOW))
                throw new IOException("Không mở được webcam. Kiểm tra quyền camera và ứng dụng đang sử dụng camera.");
            camera.Set(VideoCaptureProperties.FrameWidth, configuration.Width);
            camera.Set(VideoCaptureProperties.FrameHeight, configuration.Height);
            camera.Set(VideoCaptureProperties.Fps, configuration.Fps);
            using var detector = new TrafficSignDetector();
            using var image = new Mat();
            while (!cancellation.IsCancellationRequested)
            {
                if (!camera.Read(image) || image.Empty()) throw new IOException("Mất hình webcam.");
                if (cancellation.IsCancellationRequested) break;
                DateTime captured = DateTime.UtcNow;
                SignDetection? detection = detector.Detect(image);
                if (detection != null && !detection.IsConflict)
                {
                    Cv2.Rectangle(image, detection.Bounds, new Scalar(0, 220, 0), 2);
                    Cv2.PutText(image, $"{detection.Sign} match {detection.Match:P0}",
                        new OpenCvSharp.Point(detection.Bounds.X, Math.Max(20, detection.Bounds.Y - 8)),
                        HersheyFonts.HersheySimplex, 0.6, new Scalar(0, 220, 0), 2);
                }
                Publish(new CameraFrame(ToBitmap(image), detection, captured));
                cancellation.Token.WaitHandle.WaitOne(50);
            }
        }
        catch (Exception ex) { lock (sync) error = ex.Message; }
        finally { lock (sync) { latest?.Image.Dispose(); latest = null; } }
    }

    private static Bitmap ToBitmap(Mat frame)
    {
        Cv2.ImEncode(".bmp", frame, out byte[] bytes);
        using var stream = new MemoryStream(bytes);
        using var bitmap = new Bitmap(stream);
        return new Bitmap(bitmap);
    }

    /*===========================
      Thay hình đang chờ bằng khung mới nhất và giải phóng hình cũ
    =============================*/
    private void Publish(CameraFrame frame)
    {
        lock (sync)
        {
            if (cancellation.IsCancellationRequested) { frame.Image.Dispose(); return; }
            latest?.Image.Dispose();
            latest = frame;
            lastFrameUtc = frame.CapturedUtc;
        }
    }

    /*===========================
      Yêu cầu dừng camera và dọn khung chờ mà không treo giao diện
    =============================*/
    public async Task StopAsync()
    {
        cancellation.Cancel();
        if (worker != null) await Task.WhenAny(worker, Task.Delay(2000));
        lock (sync) { latest?.Image.Dispose(); latest = null; }
    }
}