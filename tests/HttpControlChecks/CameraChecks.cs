using OpenCvSharp;
using XeTuHanh4WD_Nhom11;
using CvPoint = OpenCvSharp.Point;

internal static partial class Program
{
    private static void ManualCameraChecks()
    {
        using var form = new Form1();
        Check(Get<WebcamService?>(form, "webcam") == null, "Camera starts off in MANUAL");
        WaitUi((Task)Invoke(form, "ToggleCameraAsync", false)!);
        WaitUi((Task)Invoke(form, "ToggleCameraAsync", true)!);
        Check(Get<WebcamService?>(form, "webcam") == null, "Camera toggle and switch cannot open a camera in MANUAL");

        Set(form, "isAutoMode", true);
        Set(form, "webcam", new WebcamService());
        var preview = Get<System.Windows.Forms.PictureBox>(form, "picCameraFeed");
        preview.Image = new System.Drawing.Bitmap(2, 2);
        Invoke(form, "BtnModeManual_Click", null, EventArgs.Empty);
        Check(Get<WebcamService?>(form, "webcam") == null && preview.Image == null,
            "MANUAL clears the camera and its previous preview");
    }

    private static void CameraChecks()
    {
        ManualCameraChecks();
        using var detector = new TrafficSignDetector();
        if (detector.UsingAiModel)
        {
            Console.WriteLine("SKIP: classical template fixtures while ONNX is loaded. Validate YOLO separately on real images.");
            using var empty = new Mat();
            Check(detector.Detect(empty) == null, "YOLO rejects empty frames");
        }
        else
        {
            foreach (string turn in new[] { "LEFT", "RIGHT" })
            {
                using Mat phoneSign = RenderPhoneTurn(turn);
                SignDetection? phoneResult = detector.Detect(phoneSign);
                Console.WriteLine($"Phone-style {turn}: {phoneResult?.Sign ?? "none"} {phoneResult?.Match:F3}");
                Check(phoneResult?.Sign == turn, $"Recognize long-stem rounded {turn} arrow reaching circle edge");
                using Mat perspective = new Mat();
                using Mat transform = Cv2.GetPerspectiveTransform(
                    new[] { new Point2f(0, 0), new Point2f(639, 0), new Point2f(639, 479), new Point2f(0, 479) },
                    new[] { new Point2f(25, 15), new Point2f(630, 0), new Point2f(610, 475), new Point2f(0, 460) });
                Cv2.WarpPerspective(phoneSign, perspective, transform, new OpenCvSharp.Size(640, 480));
                Check(detector.Detect(perspective)?.Sign == turn, $"Recognize perspective-distorted phone {turn}");
                using Mat noHead = RenderPhoneTurn(turn, false);
                Check(detector.Detect(noHead) == null, $"Reject long bent line without {turn} arrowhead");
            }
            foreach (string sign in new[] { "STOP", "FORWARD", "BACK", "LEFT", "RIGHT" })
            foreach (int radius in new[] { 55, 85 })
            {
                using Mat image = RenderSign(sign, radius);
                SignDetection? actual = detector.Detect(image);
                Console.WriteLine($"Detection {sign}/{radius}: {actual?.Sign ?? "none"} {actual?.Match:F3}");
                Check(actual?.Sign == sign, $"Recognize {sign} at radius {radius}");
                using var dim = new Mat();
                image.ConvertTo(dim, -1, 0.65);
                Check(detector.Detect(dim)?.Sign == sign, $"Recognize dim {sign} at radius {radius}");
            }
            using var blank = new Mat(480, 640, MatType.CV_8UC3, new Scalar(32, 25, 15));
            Check(detector.Detect(blank) == null, "Blank image produces no sign");
            using Mat blueCircle = blank.Clone();
            Cv2.Circle(blueCircle, new CvPoint(220, 220), 70, new Scalar(210, 132, 0), -1);
            Check(detector.Detect(blueCircle) == null, "Blue circle without arrow is rejected");
            using Mat redCircle = blank.Clone();
            Cv2.Circle(redCircle, new CvPoint(220, 220), 70, new Scalar(0, 0, 225), -1);
            Cv2.PutText(redCircle, "STOP", new CvPoint(175, 225), HersheyFonts.HersheySimplex, 0.9, Scalar.White, 2);
            Check(detector.Detect(redCircle) == null, "Red circle is not mistaken for STOP octagon");
            using Mat redSquare = blank.Clone();
            Cv2.Rectangle(redSquare, new Rect(160, 160, 140, 140), new Scalar(0, 0, 225), -1);
            Check(detector.Detect(redSquare) == null, "Red square is rejected");
            using Mat forward = RenderSign("FORWARD", 60, 180);
            using Mat right = RenderSign("RIGHT", 60, 450);
            using var combined = new Mat();
            Cv2.Max(forward, right, combined);
            Check(detector.Detect(combined)?.IsConflict == true, "Conflicting arrow signs are explicitly marked for immediate stop");
            using Mat stop = RenderSign("STOP", 60, 450);
            Cv2.Max(forward, stop, combined);
            Check(detector.Detect(combined)?.Sign == "STOP", "STOP takes precedence over another sign");
        }
        var gate = new SignStabilityGate();
        DateTime t = DateTime.UtcNow;
        Check(gate.Observe("FORWARD", t) == null, "One arrow frame cannot start movement");
        Check(gate.Observe("FORWARD", t.AddMilliseconds(100)) == null, "Two arrow frames cannot start movement");
        Check(gate.Observe("FORWARD", t.AddMilliseconds(210)) == "FORWARD", "Stable arrow over 200 ms can be accepted");
        Check(gate.Observe(null, t.AddMilliseconds(220)) == "FORWARD" && gate.Observe(null, t.AddMilliseconds(500)) == null && gate.Observe("FORWARD", t.AddMilliseconds(510)) == null, "Missing sign uses bounded grace then resets temporal stability");
        Check(gate.Observe("STOP", t.AddMilliseconds(240)) == "STOP", "STOP is accepted immediately");
        using var form = new Form1();
        var handler = new FakeHandler();
        Set(form, "vehicle", new VehicleHttpService("127.0.0.1", handler));
        Set(form, "httpConnected", true);
        Set(form, "isAutoMode", true);
        Set(form, "cameraAutoArmed", true);
        Set(form, "nextStatusUtc", DateTime.UtcNow.AddHours(1));
        Set(form, "cameraAutoArmed", false);
        Invoke(form, "ApplyCameraFrame", new CameraFrame(new System.Drawing.Bitmap(2, 2), new SignDetection("RIGHT", 0.95, new Rect(0, 0, 1, 1)), DateTime.UtcNow), DateTime.UtcNow);
        Check(Get<System.Windows.Forms.Label>(form, "lblRobotAction").Text.Contains("tạm dừng") && !handler.Requests.Any(), "Detected sign cannot move disarmed AUTO and action label explains why");
        Set(form, "cameraAutoArmed", true);
        Invoke(form, "SimulateTrafficSign", "FORWARD");
        Check(!handler.Requests.Any(), "Simulation button cannot issue real AUTO movement");
        Invoke(form, "SendMotorCommand", 'F', "test camera loss");
        WaitUi(Get<Task>(form, "pumpTask"));
        Invoke(form, "CameraUnavailable", "test camera failure");
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(Get<char>(form, "lastSentCmd") == 'S' && !Get<bool>(form, "cameraAutoArmed"), "Camera error stops and disarms AUTO");
        Set(form, "cameraAutoArmed", true);
        Invoke(form, "SendMotorCommand", 'F', "test stale image");
        WaitUi(Get<Task>(form, "pumpTask"));
        Invoke(form, "ApplyCameraFrame", new CameraFrame(new System.Drawing.Bitmap(2, 2), new SignDetection("FORWARD", 1, new Rect(0, 0, 1, 1)), DateTime.UtcNow.AddSeconds(-2)), DateTime.UtcNow);
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(Get<char>(form, "lastSentCmd") == 'S' && !Get<bool>(form, "cameraAutoArmed"), "Stale camera frame stops and disarms AUTO");
        Set(form, "cameraAutoArmed", true);
        WaitUi((Task)Invoke(form, "DisconnectHttpAsync")!);
        Check(!Get<bool>(form, "cameraAutoArmed"), "Manual HTTP disconnect disarms camera AUTO before reconnect");
        Invoke(form, "SetOperationMode", true);
        Check(!Get<bool>(form, "cameraAutoArmed"), "Selecting AUTO while disconnected waits for successful HTTP");
    }

    // Independent rendering of the existing demonstration signs as camera fixtures.
    private static Mat RenderSign(string sign, int radius, int centerX = 270)
    {
        var image = new Mat(480, 640, MatType.CV_8UC3, new Scalar(32, 25, 15));
        var center = new CvPoint(centerX, 220);
        double scale = radius / 56.0;
        CvPoint P(int x, int y) => new(center.X + (int)Math.Round(x * scale), center.Y + (int)Math.Round(y * scale));
        if (sign == "STOP")
        {
            CvPoint[] polygon = Enumerable.Range(0, 8).Select(i =>
            {
                double a = Math.PI / 8 + i * Math.PI / 4;
                return new CvPoint(center.X + (int)Math.Round(radius * Math.Cos(a)), center.Y + (int)Math.Round(radius * Math.Sin(a)));
            }).ToArray();
            Cv2.FillConvexPoly(image, polygon, new Scalar(0, 6, 225));
            Cv2.PutText(image, "STOP", P(-36, 8), HersheyFonts.HersheySimplex, 0.85 * scale, Scalar.White, Math.Max(1, (int)(2 * scale)));
            return image;
        }
        Cv2.Circle(image, center, radius, new Scalar(209, 132, 0), -1);
        int stroke = Math.Max(1, (int)Math.Round(13 * scale));
        if (sign is "FORWARD" or "BACK")
        {
            int d = sign == "FORWARD" ? 1 : -1;
            Cv2.Line(image, P(0, 36 * d), P(0, -14 * d), Scalar.White, stroke);
            Cv2.FillConvexPoly(image, new[] { P(0, -38 * d), P(-22, -12 * d), P(22, -12 * d) }, Scalar.White);
        }
        else
        {
            int d = sign == "LEFT" ? 1 : -1;
            Cv2.Line(image, P(16 * d, 42), P(16 * d, -16), Scalar.White, stroke);
            Cv2.Line(image, P(16 * d, -16), P(-16 * d, -16), Scalar.White, stroke);
            Cv2.FillConvexPoly(image, new[] { P(-38 * d, -16), P(-14 * d, -34), P(-14 * d, 2) }, Scalar.White);
        }
        return image;
    }

    // Phone-displayed bent arrow: long stem, high elbow, white stem touching the blue boundary.
    private static Mat RenderPhoneTurn(string sign, bool arrowHead = true)
    {
        var image = new Mat(480, 640, MatType.CV_8UC3, new Scalar(32, 25, 15));
        var center = new CvPoint(270, 220);
        Cv2.Rectangle(image, new Rect(180, 125, 180, 195), Scalar.White, -1);
        Cv2.Circle(image, center, 76, new Scalar(235, 175, 35), -1);
        int d = sign == "RIGHT" ? 1 : -1;
        CvPoint P(int x, int y) => new(center.X + x * d, center.Y + y);
        Cv2.Line(image, P(-23, 76), P(-23, -40), Scalar.White, 18);
        Cv2.Ellipse(image, P(-12, -40), new OpenCvSharp.Size(11, 11), 0,
            sign == "RIGHT" ? 180 : 270, sign == "RIGHT" ? 270 : 360, Scalar.White, 18);
        Cv2.Line(image, P(-12, -51), P(22, -51), Scalar.White, 18);
        if (arrowHead) Cv2.FillConvexPoly(image, new[] { P(48, -51), P(17, -70), P(17, -32) }, Scalar.White);
        Cv2.GaussianBlur(image, image, new OpenCvSharp.Size(3, 3), 0.7);
        return image;
    }
    private static int CameraSmoke()
    {
        var webcam = new WebcamService();
        try
        {
            webcam.Start(0);
            DateTime deadline = DateTime.UtcNow.AddSeconds(12);
            while (DateTime.UtcNow < deadline)
            {
                if (webcam.Error is string error) throw new IOException(error);
                CameraFrame? frame = webcam.TakeLatest();
                if (frame != null)
                {
                    Console.WriteLine($"PASS: Real webcam frame {frame.Image.Width}x{frame.Image.Height}; no image saved or uploaded.");
                    frame.Image.Dispose();
                    return 0;
                }
                Thread.Sleep(50);
            }
            throw new TimeoutException("No frame from webcam 0 within 12 seconds.");
        }
        finally { webcam.StopAsync().GetAwaiter().GetResult(); }
    }
}