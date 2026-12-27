using System.ComponentModel;
using System.Reflection;
using System.Windows.Forms;
using XeTuHanh4WD_Nhom11;

internal static partial class Program
{
    private static void ConfigurationAndButtonChecks()
    {
        string parent = Path.GetFullPath(Path.GetTempPath());
        string directory = Path.GetFullPath(Path.Combine(parent, "xetuhanh-config-" + Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(directory);
        string appPath = ConfigurationStore.DefaultPath;
        byte[]? original = File.Exists(appPath) ? File.ReadAllBytes(appPath) : null;
        try
        {
            YamlStoreChecks(directory);
            ConfigurationControlsChecks();
            DedicatedButtonChecks();
        }
        finally
        {
            if (original != null) File.WriteAllBytes(appPath, original);
            else if (File.Exists(appPath)) File.Delete(appPath);
            if (!directory.StartsWith(parent, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(directory).StartsWith("xetuhanh-config-"))
                throw new InvalidOperationException("Unexpected test cleanup path");
            Directory.Delete(directory, true);
        }
    }

    private static void YamlStoreChecks(string directory)
    {
        string path = Path.Combine(directory, "config.yml");
        var store = new ConfigurationStore(path);
        AppConfiguration data = store.LoadOrCreate();
        Check(File.Exists(path) && data.Motor.PwmPercent == 85, "Missing YAML file is created with valid defaults");
        data.Connection.Esp32Url = "http://10.197.59.123/";
        data.Connection.RequestTimeoutMs = 400;
        data.Connection.HeartbeatIntervalMs = 200;
        data.Camera.Index = 1;
        data.Motor.PwmPercent = 55;
        data.Recognition.StableFrames = 4;
        data.Recognition.StableDurationMs = 350;
        store.Save(data);
        AppConfiguration loaded = store.LoadOrCreate();
        Check(loaded.Connection.Esp32Url == data.Connection.Esp32Url && loaded.Camera.Index == 1 && loaded.Motor.PwmPercent == 55, "IP, camera and PWM round-trip through YAML");
        Check(loaded.Connection.RequestTimeoutMs == 400 && loaded.Recognition.StableFrames == 4, "HTTP and recognition settings round-trip through YAML");
        string valid = File.ReadAllText(path);
        data.Connection.RequestTimeoutMs = 700;
        ExpectSynchronousFailure(() => store.Save(data), "Reject timeout configuration beyond watchdog budget");
        Check(File.ReadAllText(path) == valid, "Invalid settings cannot overwrite existing valid YAML");
        foreach (string bad in new[] { "connection: [", "unknown_setting: 3", "camera:\n  index: 0\n  index: 1\n", "camera: null\n" })
        {
            File.WriteAllText(path, bad);
            ExpectSynchronousFailure(() => store.LoadOrCreate(), "Reject malformed, unknown, duplicate or null YAML settings");
            Check(File.ReadAllText(path) == bad, "Bad YAML is retained for user correction");
        }
        var gate = new SignStabilityGate(4, 350);
        DateTime now = DateTime.UtcNow;
        Check(gate.Observe("FORWARD", now) == null && gate.Observe("FORWARD", now.AddMilliseconds(100)) == null &&
            gate.Observe("FORWARD", now.AddMilliseconds(250)) == null && gate.Observe("FORWARD", now.AddMilliseconds(360)) == "FORWARD", "Configured recognition stability is applied");
    }

    private static void ConfigurationControlsChecks()
    {
        var settings = new AppConfiguration();
        settings.Connection.Esp32Url = "http://10.197.59.123/";
        settings.Connection.HeartbeatIntervalMs = 200;
        settings.Camera.Index = 1;
        settings.Camera.PollIntervalMs = 120;
        settings.Motor.PwmMinPercent = 30;
        settings.Motor.PwmMaxPercent = 90;
        settings.Motor.PwmPercent = 55;
        new ConfigurationStore(ConfigurationStore.DefaultPath).Save(settings);
        using var form = new Form1();
        Check(Get<ComboBox>(form, "cmbComPorts").Text == settings.Connection.Esp32Url, "Connection box restores the saved vehicle address");
        var slider = Get<TrackBar>(form, "trkPwmSpeed");
        Check(slider.Value == 55 && slider.Minimum == 30 && slider.Maximum == 90, "PWM slider loads value and limits from YAML");
        Check(Get<System.Windows.Forms.Timer>(form, "httpTimer").Interval == 200 && Get<System.Windows.Forms.Timer>(form, "cameraTimer").Interval == 120, "HTTP and camera timers load YAML intervals");
        Check(Get<int>(form, "cameraIndex") == 1, "Webcam index loads from YAML without opening camera in tests");
        slider.Value = 60;
        Invoke(form, "TrkPwmSpeed_Scroll", slider, EventArgs.Empty);
        Check(new ConfigurationStore(ConfigurationStore.DefaultPath).LoadOrCreate().Motor.PwmPercent == 60, "PWM changes persist back to config.yml");
        Invoke(form, "SaveVehicleAddress", "http://10.197.59.124/");
        Check(new ConfigurationStore(ConfigurationStore.DefaultPath).LoadOrCreate().Connection.Esp32Url == "http://10.197.59.124/", "Connected address persists to YAML instead of legacy text file");
        File.WriteAllText(ConfigurationStore.DefaultPath, "camera: [broken");
        using var invalidForm = new Form1();
        Invoke(invalidForm, "SaveVehicleAddress", "http://10.197.59.125/");
        Check(File.ReadAllText(ConfigurationStore.DefaultPath) == "camera: [broken", "Runtime fallback does not overwrite an invalid user config");
        new ConfigurationStore(ConfigurationStore.DefaultPath).Save(new AppConfiguration());
    }

    private static void DedicatedButtonChecks()
    {
        using var form = new Form1();
        var clickNames = new HashSet<string>();
        foreach (string field in new[] { "btnConnect", "btnRefreshCom", "btnModeAuto", "btnModeManual", "btnStop", "btnForward", "btnBackward", "btnLeft", "btnRight", "btnSimForward", "btnSimBack", "btnSimLeft", "btnSimRight", "btnSimStop" })
        {
            Button button = Get<Button>(form, field);
            Delegate[] callbacks = Subscriptions(button, "Click");
            string expected = "B" + field[1..] + "_Click";
            Check(TypeDescriptor.GetDefaultEvent(button)?.Name == "Click" && callbacks.Length == 1 && callbacks[0].Method.Name == expected && clickNames.Add(expected), $"Designer default Click resolves uniquely for {field}");
        }
        var handler = new FakeHandler();
        Set(form, "vehicle", new VehicleHttpService("127.0.0.1", handler));
        Set(form, "httpConnected", true);
        Set(form, "nextStatusUtc", DateTime.UtcNow.AddHours(1));
        foreach (var pair in new[] { ("Forward", 'F'), ("Backward", 'B'), ("Left", 'L'), ("Right", 'R') })
        {
            Button button = Get<Button>(form, "btn" + pair.Item1);
            Check(Subscriptions(button, "MouseDown").Single().Method.Name == "Btn" + pair.Item1 + "_MouseDown" && Subscriptions(button, "MouseUp").Single().Method.Name == "Btn" + pair.Item1 + "_MouseUp" && Subscriptions(button, "MouseCaptureChanged").Single().Method.Name == "Btn" + pair.Item1 + "_MouseCaptureChanged", $"Dedicated hold, release and capture wiring for {pair.Item1}");
            var mouse = new MouseEventArgs(MouseButtons.Left, 1, 5, 5, 0);
            Invoke(form, "Btn" + pair.Item1 + "_MouseDown", button, mouse);
            WaitUi(Get<Task>(form, "pumpTask"));
            Check(Get<char>(form, "lastSentCmd") == pair.Item2, $"Holding {pair.Item1} sends its own motor command");
            int count = handler.Requests.Count;
            RaiseClick(button, mouse);
            Check(handler.Requests.Count == count, $"Mouse Click cannot restart or duplicate {pair.Item1} movement");
            Invoke(form, "Btn" + pair.Item1 + "_MouseUp", button, mouse);
            WaitUi(Get<Task>(form, "pumpTask"));
            Check(Get<char>(form, "lastSentCmd") == 'S', $"Releasing {pair.Item1} stops the vehicle");
            RaiseClick(button, EventArgs.Empty);
            Check(Get<char>(form, "lastSentCmd") == pair.Item2, $"Keyboard Click activates {pair.Item1} handler");
            WaitForUi(() => Get<char>(form, "lastSentCmd") == 'S');
            Check(Get<char>(form, "lastSentCmd") == 'S', $"Keyboard activation of {pair.Item1} ends in stop");
        }
        RaiseClick(Get<Button>(form, "btnForward"), EventArgs.Empty);
        Invoke(form, "BtnRight_MouseDown", Get<Button>(form, "btnRight"), new MouseEventArgs(MouseButtons.Left, 1, 5, 5, 0));
        WaitUi(Get<Task>(form, "pumpTask"));
        DateTime afterOldPulse = DateTime.UtcNow.AddMilliseconds(220);
        WaitForUi(() => DateTime.UtcNow >= afterOldPulse);
        Check(Get<char>(form, "lastSentCmd") == 'R', "Old keyboard pulse cannot stop a newer button movement");
        Invoke(form, "BtnRight_MouseUp", Get<Button>(form, "btnRight"), new MouseEventArgs(MouseButtons.Left, 1, 5, 5, 0));
        WaitUi(Get<Task>(form, "pumpTask"));
        int beforeSimulation = handler.Requests.Count;
        foreach (var pair in new[] { ("Forward", "FORWARD"), ("Back", "BACK"), ("Left", "LEFT"), ("Right", "RIGHT"), ("Stop", "STOP") })
        {
            RaiseClick(Get<Button>(form, "btnSim" + pair.Item1), EventArgs.Empty);
            Check(Get<Label>(form, "lblDetectedSign").Text.Contains(pair.Item2), $"Simulation {pair.Item1} routes to its own sign");
        }
        Check(handler.Requests.Count == beforeSimulation, "Simulation handlers do not issue real movement");
        RaiseClick(Get<Button>(form, "btnModeAuto"), EventArgs.Empty);
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(Get<bool>(form, "isAutoMode") && Get<bool>(form, "cameraAutoArmed"), "AUTO button has its own working mode handler");
        RaiseClick(Get<Button>(form, "btnStop"), EventArgs.Empty);
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(Get<char>(form, "lastSentCmd") == 'S' && !Get<bool>(form, "cameraAutoArmed"), "STOP button independently stops and disarms AUTO");
        RaiseClick(Get<Button>(form, "btnModeManual"), EventArgs.Empty);
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(!Get<bool>(form, "isAutoMode"), "MANUAL button has its own working mode handler");
        WaitUi((Task)Invoke(form, "DisconnectHttpAsync")!);
    }

    private static Delegate[] Subscriptions(Control control, string eventName)
    {
        var events = (EventHandlerList)typeof(Component).GetProperty("Events", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(control)!;
        FieldInfo key = typeof(Control).GetFields(BindingFlags.Static | BindingFlags.NonPublic).Single(f =>
            f.Name.Equals("s_" + char.ToLowerInvariant(eventName[0]) + eventName[1..] + "Event", StringComparison.OrdinalIgnoreCase) ||
            f.Name.Equals("Event" + eventName, StringComparison.OrdinalIgnoreCase));
        return events[key.GetValue(null)!]?.GetInvocationList() ?? Array.Empty<Delegate>();
    }

    private static void RaiseClick(Button button, EventArgs args) => typeof(Control).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(button, new object[] { args });
    private static void WaitForUi(Func<bool> predicate)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(3);
        while (!predicate() && DateTime.UtcNow < deadline) { Application.DoEvents(); Thread.Sleep(1); }
        if (!predicate()) throw new TimeoutException("UI condition was not reached");
    }
    private static void ExpectSynchronousFailure(Action action, string name)
    {
        bool failed = false;
        try { action(); } catch { failed = true; }
        Check(failed, name);
    }
}