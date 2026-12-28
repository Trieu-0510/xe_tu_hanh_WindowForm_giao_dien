using System.Drawing.Drawing2D;

namespace XeTuHanh4WD_Nhom11;

// Interactive replacement view, linked to the original TrackBar and Scroll handler.
public sealed class AngledTrackBar : Control
{
    private readonly TrackBar source;
    private readonly EventHandler onScroll;
    private float angle;
    [System.ComponentModel.DefaultValue(0f)]
    public float Angle { get => angle; set { angle = UiRotation.Normalize(value); Invalidate(); } }

    public AngledTrackBar(TrackBar source, EventHandler onScroll)
    {
        this.source = source;
        this.onScroll = onScroll;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        TabStop = true;
        BackColor = source.BackColor;
        Enabled = source.Enabled;
        AccessibleName = source.AccessibleName ?? "Tốc độ động cơ";
        AccessibleRole = AccessibleRole.Slider;
        source.ValueChanged += SourceValueChanged;
        source.EnabledChanged += SourceEnabledChanged;
    }

    private void SourceValueChanged(object? sender, EventArgs e) => Invalidate();
    private void SourceEnabledChanged(object? sender, EventArgs e) => Enabled = source.Enabled;

    private (float X, float Y, float Half) Axis()
    {
        double radians = angle * Math.PI / 180;
        float x = (float)Math.Cos(radians), y = (float)Math.Sin(radians);
        float half = Math.Min(Math.Abs(x) < .0001f ? float.MaxValue : Math.Max(1, Width - 28) / (2 * Math.Abs(x)),
                              Math.Abs(y) < .0001f ? float.MaxValue : Math.Max(1, Height - 28) / (2 * Math.Abs(y)));
        return (x, y, half);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var (x, y, half) = Axis();
        float fraction = source.Maximum == source.Minimum ? 0 :
            (float)(source.Value - source.Minimum) / (source.Maximum - source.Minimum);
        PointF start = new(Width / 2f - x * half, Height / 2f - y * half);
        PointF end = new(Width / 2f + x * half, Height / 2f + y * half);
        PointF thumb = new(start.X + x * half * 2 * fraction, start.Y + y * half * 2 * fraction);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var rail = new Pen(Color.FromArgb(220, 223, 228), 6) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var active = new Pen(Enabled ? Color.FromArgb(200, 20, 55) : SystemColors.GrayText, 6);
        using var fill = new SolidBrush(active.Color);
        e.Graphics.DrawLine(rail, start, end);
        e.Graphics.DrawLine(active, start, thumb);
        e.Graphics.FillEllipse(fill, thumb.X - 8, thumb.Y - 8, 16, 16);
        if (Focused) ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle);
    }

    private void SetFromPoint(Point point)
    {
        var (x, y, half) = Axis();
        float distance = (point.X - Width / 2f) * x + (point.Y - Height / 2f) * y;
        double fraction = Math.Clamp((distance + half) / (2 * half), 0, 1);
        SetValue(source.Minimum + (int)Math.Round(fraction * (source.Maximum - source.Minimum)));
    }

    private void SetValue(int value)
    {
        if (!Enabled) return;
        int next = Math.Clamp(value, source.Minimum, source.Maximum);
        if (next == source.Value) return;
        source.Value = next;
        onScroll(source, EventArgs.Empty);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Enabled || e.Button != MouseButtons.Left) return;
        Focus(); Capture = true; SetFromPoint(e.Location);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Enabled && Capture && e.Button == MouseButtons.Left) SetFromPoint(e.Location);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        if (Enabled && Capture) SetFromPoint(e.Location);
        Capture = false;
    }

    private static bool IsAdjustmentKey(Keys key) =>
        key is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown;

    protected override bool IsInputKey(Keys keyData) =>
        IsAdjustmentKey(keyData & Keys.KeyCode) || base.IsInputKey(keyData);

    // Consume slider keys before the Form can interpret arrows as driving commands.
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if ((keyData & Keys.Modifiers) == Keys.None && IsAdjustmentKey(keyData))
        {
            OnKeyDown(new KeyEventArgs(keyData));
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled) return;
        int next = e.KeyCode switch
        {
            Keys.Left or Keys.Down => source.Value - source.SmallChange,
            Keys.Right or Keys.Up => source.Value + source.SmallChange,
            Keys.PageDown => source.Value - source.LargeChange,
            Keys.PageUp => source.Value + source.LargeChange,
            Keys.Home => source.Minimum, Keys.End => source.Maximum, _ => source.Value
        };
        SetValue(next);
        if (IsAdjustmentKey(e.KeyCode)) { e.Handled = true; e.SuppressKeyPress = true; }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            source.ValueChanged -= SourceValueChanged;
            source.EnabledChanged -= SourceEnabledChanged;
        }
        base.Dispose(disposing);
    }
}