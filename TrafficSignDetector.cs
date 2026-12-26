/*===========================
  Nhận diện biển mẫu cục bộ và lọc kết quả ổn định qua nhiều khung hình
=============================*/
using OpenCvSharp;
using CvPoint = OpenCvSharp.Point;
using CvSize = OpenCvSharp.Size;

namespace XeTuHanh4WD_Nhom12;

public sealed record SignDetection(string Sign, double Match, Rect Bounds, bool IsConflict = false);

// Classical vision for the five demonstration signs; Match is not an AI probability.
public sealed class TrafficSignDetector : IDisposable
{
    private readonly YoloSignDetector? yoloDetector;
    private readonly List<(string Sign, Mat Mask)> templates = new();
    private readonly Mat octagon;
    private readonly List<Mat> nonArrowTemplates = new();

    public bool UsingAiModel => yoloDetector?.IsLoaded == true;

    public TrafficSignDetector()
    {
        var ai = new YoloSignDetector();
        if (ai.IsLoaded) yoloDetector = ai;
        else ai.Dispose();
        foreach (string sign in new[] { "FORWARD", "BACK", "LEFT", "RIGHT" })
        {
            using Mat symbol = DrawSymbol(sign);
            templates.Add((sign, NormalizeSymbol(symbol)!));
        }
        using Mat forward = DrawSymbol("FORWARD");
        using var left = new Mat();
        using var right = new Mat();
        Cv2.Rotate(forward, left, RotateFlags.Rotate90Counterclockwise);
        Cv2.Rotate(forward, right, RotateFlags.Rotate90Clockwise);
        templates.Add(("LEFT", NormalizeSymbol(left)!));
        templates.Add(("RIGHT", NormalizeSymbol(right)!));
        foreach (string turn in new[] { "LEFT", "RIGHT" })
        foreach (int elbow in new[] { -28, -38 })
        {
            using Mat symbol = DrawLongTurn(turn, elbow);
            templates.Add((turn, NormalizeSymbol(symbol)!));
            using Mat plainBend = DrawLongTurn(turn, elbow, false);
            nonArrowTemplates.Add(NormalizeSymbol(plainBend)!);
        }        octagon = new Mat(128, 128, MatType.CV_8UC1, Scalar.Black);
        Cv2.FillConvexPoly(octagon, new[] { new CvPoint(37, 0), new(90, 0), new(127, 37), new(127, 90), new(90, 127), new(37, 127), new(0, 90), new(0, 37) }, Scalar.White);
    }

    /*===========================
      Tách màu, ưu tiên STOP và từ chối các hướng mâu thuẫn
    =============================*/
    public SignDetection? Detect(Mat frame)
    {
        if (yoloDetector != null) return yoloDetector.Detect(frame);
        if (frame.Empty() || frame.Channels() != 3) return null;
        using var hsv = new Mat();
        Cv2.CvtColor(frame, hsv, ColorConversionCodes.BGR2HSV);
        using var red = new Mat();
        using var redHigh = new Mat();
        using var blue = new Mat();
        Cv2.InRange(hsv, new Scalar(0, 90, 50), new Scalar(12, 255, 255), red);
        Cv2.InRange(hsv, new Scalar(168, 90, 50), new Scalar(180, 255, 255), redHigh);
        Cv2.BitwiseOr(red, redHigh, red);
        Cv2.InRange(hsv, new Scalar(80, 75, 45), new Scalar(135, 255, 255), blue);
        var arrows = new List<SignDetection>();
        foreach (CvPoint[] contour in Contours(red))
        {
            SignDetection? stop = DetectStop(hsv, contour);
            if (stop != null) return stop;
        }
        foreach (CvPoint[] contour in Contours(blue))
        {
            SignDetection? arrow = DetectArrow(hsv, contour);
            if (arrow != null) arrows.Add(arrow);
        }
        if (arrows.Select(a => a.Sign).Distinct().Count() > 1) return new SignDetection("CONFLICT", 0, default, true);
        return arrows.OrderByDescending(a => a.Match).FirstOrDefault();
    }

    private static IEnumerable<CvPoint[]> Contours(Mat mask)
    {
        using Mat kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new CvSize(3, 3));
        Cv2.MorphologyEx(mask, mask, MorphTypes.Close, kernel);
        Cv2.FindContours(mask, out CvPoint[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
        return contours.Where(c => Cv2.ContourArea(c) >= 900).OrderByDescending(c => Cv2.ContourArea(c)).Take(8);
    }

    /*===========================
      Kiểm tra biển đỏ bát giác; điểm hình dạng không phải xác suất AI
    =============================*/
    private SignDetection? DetectStop(Mat hsv, CvPoint[] contour)
    {
        Rect box = Cv2.BoundingRect(contour);
        if (!Proportional(box)) return null;
        CvPoint[] polygon = Cv2.ApproxPolyDP(contour, Cv2.ArcLength(contour, true) * 0.02, true);
        if (polygon.Length != 8 || !Cv2.IsContourConvex(polygon)) return null;
        using var shape = new Mat(box.Height, box.Width, MatType.CV_8UC1, Scalar.Black);
        Cv2.FillPoly(shape, new[] { contour.Select(p => new CvPoint(p.X - box.X, p.Y - box.Y)).ToArray() }, Scalar.White);
        using var scaled = new Mat();
        Cv2.Resize(shape, scaled, new CvSize(128, 128), 0, 0, InterpolationFlags.Nearest);
        using var intersection = new Mat();
        using var union = new Mat();
        Cv2.BitwiseAnd(scaled, octagon, intersection);
        Cv2.BitwiseOr(scaled, octagon, union);
        double score = (double)Cv2.CountNonZero(intersection) / Math.Max(1, Cv2.CountNonZero(union));
        using Mat white = ExtractWhite(hsv, contour, box);
        if (score < 0.965 || Cv2.CountNonZero(white) < box.Width * box.Height * 0.012) return null;
        return new SignDetection("STOP", score, box);
    }

    /*===========================
      Phân biệt mũi tên thật với nét gấp khúc không có đầu mũi tên
    =============================*/
    private SignDetection? DetectArrow(Mat hsv, CvPoint[] contour)
    {
        Rect box = Cv2.BoundingRect(contour);
        if (!Proportional(box)) return null;
        // A white stem can open into the rim. Recover the sign outline instead of masking out the arrow.
        CvPoint[] boundary = Cv2.ConvexHull(contour);
        double fill = Cv2.ContourArea(boundary) / (box.Width * box.Height);
        if (fill < 0.62 || fill > 0.88) return null;
        using Mat white = ExtractWhite(hsv, boundary, box);
        double whiteRatio = (double)Cv2.CountNonZero(white) / (box.Width * box.Height);
        if (whiteRatio < 0.06 || whiteRatio > 0.5) return null;
        using Mat? normalized = NormalizeSymbol(white);
        if (normalized == null) return null;
        var scores = new Dictionary<string, double>();
        foreach (var template in templates)
        {
            double score = TemplateScore(normalized, template.Mask);
            if (!scores.ContainsKey(template.Sign) || score > scores[template.Sign]) scores[template.Sign] = score;
        }
        var ranked = scores.OrderByDescending(p => p.Value).ToArray();
        if (ranked[0].Value < 0.80 || ranked[0].Value - ranked[1].Value < 0.10) return null;
        double plainBendScore = nonArrowTemplates.Max(template => TemplateScore(normalized, template));
        if (ranked[0].Value - plainBendScore < 0.03) return null;
        return new SignDetection(ranked[0].Key, Math.Clamp(ranked[0].Value, 0, 1), box);
    }

    private static double TemplateScore(Mat symbol, Mat template)
    {
        using var padded = new Mat();
        using var result = new Mat();
        Cv2.CopyMakeBorder(template, padded, 4, 4, 4, 4, BorderTypes.Constant, Scalar.Black);
        Cv2.MatchTemplate(padded, symbol, result, TemplateMatchModes.CCoeffNormed);
        Cv2.MinMaxLoc(result, out _, out double score);
        return score;
    }
    private static bool Proportional(Rect box) => box.Width >= 35 && box.Height >= 35 &&
        (double)box.Width / box.Height is >= 0.78 and <= 1.28;

    /*===========================
      Giới hạn vùng trắng trong biển để giảm nền và viền sáng
    =============================*/
    private static Mat ExtractWhite(Mat hsv, CvPoint[] contour, Rect box)
    {
        using var roi = new Mat(hsv, box);
        var white = new Mat();
        Cv2.InRange(roi, new Scalar(0, 0, 145), new Scalar(180, 85, 255), white);
        using var inside = new Mat(box.Height, box.Width, MatType.CV_8UC1, Scalar.Black);
        Cv2.FillPoly(inside, new[] { contour.Select(p => new CvPoint(p.X - box.X, p.Y - box.Y)).ToArray() }, Scalar.White);
        int width = Math.Max(3, (Math.Min(box.Width, box.Height) / 15) | 1);
        using Mat kernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new CvSize(width, width));
        Cv2.Erode(inside, inside, kernel);
        Cv2.BitwiseAnd(white, inside, white);
        return white;
    }

    /*===========================
      Chuẩn hóa ký hiệu trước khi so khớp các mẫu khác kích thước
    =============================*/
    private static Mat? NormalizeSymbol(Mat mask)
    {
        Cv2.FindContours(mask, out CvPoint[][] contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
        CvPoint[]? contour = contours.OrderByDescending(c => Cv2.ContourArea(c)).FirstOrDefault();
        if (contour == null || Cv2.ContourArea(contour) < 20) return null;
        using var clean = new Mat(mask.Rows, mask.Cols, MatType.CV_8UC1, Scalar.Black);
        Cv2.FillPoly(clean, new[] { contour }, Scalar.White);
        using var crop = new Mat(clean, Cv2.BoundingRect(contour));
        var result = new Mat();
        Cv2.Resize(crop, result, new CvSize(64, 64), 0, 0, InterpolationFlags.Nearest);
        return result;
    }

    private static Mat DrawSymbol(string sign)
    {
        var mask = new Mat(128, 128, MatType.CV_8UC1, Scalar.Black);
        CvPoint P(int x, int y) => new(64 + x, 64 + y);
        if (sign is "FORWARD" or "BACK")
        {
            int d = sign == "FORWARD" ? 1 : -1;
            Cv2.Line(mask, P(0, 36 * d), P(0, -14 * d), Scalar.White, 13);
            Cv2.FillConvexPoly(mask, new[] { P(0, -38 * d), P(-22, -12 * d), P(22, -12 * d) }, Scalar.White);
        }
        else
        {
            int d = sign == "LEFT" ? 1 : -1;
            Cv2.Polylines(mask, new[] { new[] { P(16 * d, 42), P(16 * d, -16), P(-16 * d, -16) } }, false, Scalar.White, 13);
            Cv2.FillConvexPoly(mask, new[] { P(-38 * d, -16), P(-14 * d, -34), P(-14 * d, 2) }, Scalar.White);
        }
        return mask;
    }

    /*===========================
      Tạo mẫu mũi tên bo góc, thân dài thường gặp trên điện thoại
    =============================*/
    private static Mat DrawLongTurn(string sign, int elbow, bool arrowHead = true)
    {
        var mask = new Mat(128, 128, MatType.CV_8UC1, Scalar.Black);
        int d = sign == "RIGHT" ? 1 : -1;
        CvPoint P(int x, int y) => new(64 + x * d, 64 + y);
        Cv2.Line(mask, P(-17, 56), P(-17, elbow + 8), Scalar.White, 13);
        Cv2.Ellipse(mask, P(-9, elbow + 8), new CvSize(8, 8), 0,
            d == 1 ? 180 : 270, d == 1 ? 270 : 360, Scalar.White, 13);
        Cv2.Line(mask, P(-9, elbow), P(16, elbow), Scalar.White, 13);
        if (arrowHead) Cv2.FillConvexPoly(mask, new[] { P(35, elbow), P(13, elbow - 14), P(13, elbow + 14) }, Scalar.White);
        using var inside = new Mat(128, 128, MatType.CV_8UC1, Scalar.Black);
        Cv2.Circle(inside, new CvPoint(64, 64), 53, Scalar.White, -1);
        Cv2.BitwiseAnd(mask, inside, mask);
        return mask;
    }
    public void Dispose()
    {
        yoloDetector?.Dispose();
        foreach (var template in templates) template.Mask.Dispose();
        foreach (Mat template in nonArrowTemplates) template.Dispose();
        octagon.Dispose();
    }
}

public sealed class SignStabilityGate
{
    private readonly int minimumFrames;
    private readonly TimeSpan minimumDuration, missingGrace;
    private string? candidate, accepted;
    private int frames;
    private DateTime first, lastAccepted;

    public SignStabilityGate(int minimumFrames = 3, int minimumDurationMs = 200, int missingDetectionGraceMs = 250)
    {
        if (minimumFrames < 3 || minimumDurationMs < 200) throw new ArgumentOutOfRangeException(nameof(minimumFrames));
        if (missingDetectionGraceMs < 0 || missingDetectionGraceMs > 300) throw new ArgumentOutOfRangeException(nameof(missingDetectionGraceMs));
        this.minimumFrames = minimumFrames;
        minimumDuration = TimeSpan.FromMilliseconds(minimumDurationMs);
        missingGrace = TimeSpan.FromMilliseconds(missingDetectionGraceMs);
    }

    public void Reset() { candidate = accepted = null; frames = 0; }

    /*===========================
      Giữ hướng đã xác nhận qua mất nhận diện ngắn; không giữ qua STOP hoặc hướng mâu thuẫn
    =============================*/
    public string? Observe(string? sign, DateTime timestamp)
    {
        if (sign == "STOP") { Reset(); return sign; }
        if (sign == null)
        {
            if (accepted != null && timestamp >= lastAccepted && timestamp - lastAccepted <= missingGrace) return accepted;
            Reset();
            return null;
        }
        if (sign == accepted) { lastAccepted = timestamp; return accepted; }
        if (accepted != null) Reset();
        if (sign != candidate) { candidate = sign; frames = 0; first = timestamp; }
        frames++;
        if (frames < minimumFrames || timestamp - first < minimumDuration) return null;
        accepted = sign;
        lastAccepted = timestamp;
        return accepted;
    }
}
