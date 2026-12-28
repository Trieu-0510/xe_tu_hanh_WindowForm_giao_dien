using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using XeTuHanh4WD_Nhom11;

internal static partial class Program
{
    private static void RotationChecks()
    {
        using var host = new Form { ShowInTaskbar = false, Opacity = 0 };
        host.Show();
        using var image = new Bitmap(60, 20);
        using (var graphics = Graphics.FromImage(image)) graphics.Clear(Color.Red);
        using var picture = new PictureBox { Size = new Size(120, 120), BackColor = Color.White, Image = image, SizeMode = PictureBoxSizeMode.Zoom };
        host.Controls.Add(picture);
        host.CreateControl(); picture.CreateControl();
        foreach (float angle in new[] { 45f, 90f, -45f, 180f, 0f })
        {
            UiRotation.Picture(picture, angle);
            using var painted = new Bitmap(120, 120);
            picture.DrawToBitmap(painted, picture.ClientRectangle);
            Check(ReferenceEquals(picture.Image, image) && image.Width == 60 && image.Height == 20,
                  "Preview rotation preserves source image for recognition: " + angle);
            Check(painted.GetPixel(60, 60).R > 180 && painted.GetPixel(60, 60).G < 100,
                  "Rotated image remains visible and centered: " + angle);
            if (angle == 90)
                Check(painted.GetPixel(60, 15).G < 100 && painted.GetPixel(15, 60).G > 200,
                      "90 degree picture painting actually turns the long axis vertical");
        }
        using var nextFrame = new Bitmap(30, 10);
        picture.Image = nextFrame;
        UiRotation.Picture(picture, 45);
        Check(ReferenceEquals(picture.Image, nextFrame), "Future webcam frames keep their own image ownership");
        picture.Image = null;

        using var button = new Button { Text = "Tiến", Size = new Size(90, 90) };
        host.Controls.Add(button);
        int clicks = 0;
        button.Click += (_, _) => clicks++;
        UiRotation.Text(button, 45);
        Check(button.Image != null && button.AccessibleName == "Tiến", "Button renders rotated caption with accessible name");
        button.PerformClick();
        Check(clicks == 1, "Rotated button retains its existing Click handler");
        UiRotation.Text(button, 90);
        UiRotation.Text(button, 0);
        Check(button.Text == "Tiến" && button.Image == null, "Resetting button angle restores original caption");
        using var label = new Label { Text = "60%", Size = new Size(80, 80) };
        UiRotation.Text(label, 45);
        label.Text = "85%";
        Check(label.Image != null && label.AccessibleName == "85%", "Rotated dynamic label redraws after text updates");
        UiRotation.Text(label, 0);
        Check(label.Text == "85%", "Resetting dynamic label preserves latest caption");

        using var source = new TrackBar { Minimum = 40, Maximum = 100, Value = 70 };
        host.Controls.Add(source);
        int scrolls = 0;
        object? callbackSender = null;
        var slider = (AngledTrackBar)UiRotation.Slider(source, 45, (sender, _) => { scrolls++; callbackSender = sender; });
        slider.Size = new Size(200, 200);
        var setPoint = typeof(AngledTrackBar).GetMethod("SetFromPoint", BindingFlags.NonPublic | BindingFlags.Instance)!;
        setPoint.Invoke(slider, new object[] { new Point(0, 0) });
        Check(source.Value == 40 && scrolls == 1 && ReferenceEquals(callbackSender, source),
              "45 degree slider inverse mapping reaches minimum and invokes original speed callback");
        setPoint.Invoke(slider, new object[] { new Point(200, 200) });
        Check(source.Value == 100 && scrolls == 2, "45 degree slider reaches maximum without changing range");
        slider.Angle = -45;
        setPoint.Invoke(slider, new object[] { new Point(0, 200) });
        Check(source.Value == 40, "Negative angle slider maps drag direction correctly");
        typeof(AngledTrackBar).GetMethod("OnKeyDown", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(slider, new object[] { new KeyEventArgs(Keys.Right) });
        Check(source.Value == 41, "Angled slider keyboard uses original SmallChange");
        var keyArguments = new object[] { new Message(), Keys.Right };
        bool consumed = (bool)typeof(AngledTrackBar).GetMethod("ProcessCmdKey", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(slider, keyArguments)!;
        Check(consumed && source.Value == 42, "Slider consumes arrow keys before Form driving shortcuts");
        var stopArguments = new object[] { new Message(), Keys.Space };
        bool consumedStop = (bool)typeof(AngledTrackBar).GetMethod("ProcessCmdKey", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(slider, stopArguments)!;
        Check(!consumedStop, "Slider does not intercept emergency stop Space key");
        source.Enabled = false;
        Check(!slider.Enabled, "Angled slider follows disabled state of original speed control");
        UiRotation.Slider(source, 0, (_, _) => { });
        Check(!slider.Visible, "Zero angle hides replacement and restores native slider");
        try { UiRotation.Picture(picture, float.NaN); throw new Exception("Accepted NaN angle"); }
        catch (ArgumentOutOfRangeException) { Check(true, "Reject nonfinite rotation angle"); }
    }
}