using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;

namespace XeTuHanh4WD_Nhom11;

// Helpers affect display only. Camera images given to YOLO remain unchanged.
public static class UiRotation
{
    private static readonly ConditionalWeakTable<PictureBox, PictureState> pictures = new();
    private static readonly ConditionalWeakTable<Control, TextState> texts = new();
    private static readonly ConditionalWeakTable<TrackBar, AngledTrackBar> sliders = new();

    public static float Normalize(float degrees)
    {
        if (!float.IsFinite(degrees)) throw new ArgumentOutOfRangeException(nameof(degrees));
        return degrees % 360f;
    }

    // One call also applies to all subsequent webcam frames. Image ownership stays unchanged.
    public static void Picture(PictureBox picture, float degrees)
    {
        float angle = Normalize(degrees);
        if (angle == 0 && !pictures.TryGetValue(picture, out _)) return;
        pictures.GetValue(picture, p => new PictureState(p)).Angle = angle;
        picture.Invalidate();
    }

    // Rotate the caption; the rectangular button and its existing events stay in place.
    public static void Text(Control control, float degrees)
    {
        if (control is not Button && control is not Label)
            throw new ArgumentException("Text rotation supports Button and Label.", nameof(control));
        float angle = Normalize(degrees);
        if (angle == 0 && !texts.TryGetValue(control, out _)) return;
        texts.GetValue(control, c => new TextState(c)).SetAngle(angle);
    }

    // Keep the original TrackBar as the value source. Pass its existing Scroll handler.
    public static Control Slider(TrackBar source, float degrees, EventHandler onScroll)
    {
        float angle = Normalize(degrees);
        if (angle == 0)
        {
            if (sliders.TryGetValue(source, out var old)) old.Visible = false;
            source.Visible = true;
            return source;
        }
        if (source.Parent == null) throw new InvalidOperationException("Add the TrackBar to a panel first.");
        var slider = sliders.GetValue(source, s =>
        {
            var view = new AngledTrackBar(s, onScroll) { Bounds = s.Bounds, TabIndex = s.TabIndex };
            s.Parent!.Controls.Add(view);
            return view;
        });
        slider.Angle = angle;
        source.Visible = false;
        slider.Visible = true;
        slider.BringToFront();
        return slider;
    }

    // Fit the rotated bounding box into the available rectangle without cutting corners.
    internal static void DrawFitted(Graphics graphics, Image image, Rectangle bounds, float angle)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;
        double radians = angle * Math.PI / 180;
        double width = image.Width * Math.Abs(Math.Cos(radians)) + image.Height * Math.Abs(Math.Sin(radians));
        double height = image.Width * Math.Abs(Math.Sin(radians)) + image.Height * Math.Abs(Math.Cos(radians));
        float scale = (float)Math.Min(bounds.Width / width, bounds.Height / height);
        GraphicsState saved = graphics.Save();
        try
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.TranslateTransform(bounds.Left + bounds.Width / 2f, bounds.Top + bounds.Height / 2f);
            graphics.RotateTransform(angle);
            graphics.ScaleTransform(scale, scale);
            graphics.DrawImage(image, -image.Width / 2f, -image.Height / 2f, image.Width, image.Height);
        }
        finally { graphics.Restore(saved); }
    }

    private sealed class PictureState
    {
        public float Angle;
        public PictureState(PictureBox picture) => picture.Paint += (_, e) =>
        {
            if (Angle == 0 || picture.Image == null) return;
            Color background = picture.BackColor.A == 255 ? picture.BackColor : picture.Parent?.BackColor ?? Color.White;
            using var brush = new SolidBrush(background);
            e.Graphics.FillRectangle(brush, picture.ClientRectangle);
            DrawFitted(e.Graphics, picture.Image, picture.ClientRectangle, Angle);
        };
    }

    private sealed class TextState
    {
        private readonly Control control;
        private readonly Image? originalImage;
        private readonly ContentAlignment originalAlignment;
        private readonly bool originalAutoSize;
        private readonly string? originalAccessibleName;
        private string caption;
        private float angle;
        private bool updating;
        private Bitmap? rendered;
        private Image? ControlImage { get => control is Button b ? b.Image : ((Label)control).Image;
            set { if (control is Button b) b.Image = value; else ((Label)control).Image = value; } }
        private ContentAlignment Alignment { get => control is Button b ? b.ImageAlign : ((Label)control).ImageAlign;
            set { if (control is Button b) b.ImageAlign = value; else ((Label)control).ImageAlign = value; } }

        public TextState(Control control)
        {
            this.control = control;
            caption = control.Text;
            originalImage = ControlImage;
            originalAlignment = Alignment;
            originalAutoSize = control.AutoSize;
            originalAccessibleName = control.AccessibleName;
            control.TextChanged += (_, _) =>
            {
                if (updating) return;
                caption = control.Text;
                Refresh();
            };
            control.SizeChanged += (_, _) => Refresh();
            control.FontChanged += (_, _) => Refresh();
            control.ForeColorChanged += (_, _) => Refresh();
            control.Disposed += (_, _) => { ControlImage = null; rendered?.Dispose(); rendered = null; };
        }

        public void SetAngle(float value) { angle = value; Refresh(); }

        private void Refresh()
        {
            if (updating || control.IsDisposed) return;
            updating = true;
            try
            {
                control.AutoSize = angle == 0 && originalAutoSize;
                control.Text = angle == 0 ? caption : "";
                control.AccessibleName = angle == 0 ? originalAccessibleName : originalAccessibleName ?? caption;
                Alignment = angle == 0 ? originalAlignment : ContentAlignment.MiddleCenter;
                Bitmap? next = angle == 0 ? null : RenderCaption();
                ControlImage = angle == 0 ? originalImage : next;
                rendered?.Dispose();
                rendered = next;
            }
            finally { updating = false; }
        }

        private Bitmap RenderCaption()
        {
            Size size = TextRenderer.MeasureText(caption.Length == 0 ? " " : caption, control.Font);
            using var text = new Bitmap(Math.Max(1, size.Width), Math.Max(1, size.Height));
            using (var graphics = Graphics.FromImage(text))
            using (var brush = new SolidBrush(control.ForeColor))
            {
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                graphics.DrawString(caption, control.Font, brush, PointF.Empty);
            }
            var result = new Bitmap(Math.Max(1, control.ClientSize.Width), Math.Max(1, control.ClientSize.Height));
            using (var graphics = Graphics.FromImage(result))
                DrawFitted(graphics, text, Rectangle.Inflate(new Rectangle(Point.Empty, result.Size), -6, -6), angle);
            return result;
        }
    }
}