using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using XeTuHanh4WD_Nhom11;

internal static partial class Program
{
    private const string GoodStatus = "{\"cmd\":\"S\",\"failsafe\":false,\"wifiConnected\":true,\"timeoutMs\":800,\"sensorAvailable\":false,\"distanceCm\":null}";
    private static int passed;

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Contains("--camera-smoke")) return CameraSmoke();
            ServiceChecks().GetAwaiter().GetResult();
            Application.EnableVisualStyles();
            FormChecks();
            ObstacleScanChecks();
            RotationChecks();
            SpeedFormChecks();
            CameraChecks();
            ReconnectAutoChecks();
            HttpRecoveryChecks();
            ConfigurationAndButtonChecks();
            AutoContinuityChecks();
            Console.WriteLine($"PASS: {passed} checks");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAILED: " + name);
        passed++;
        Console.WriteLine("PASS: " + name);
    }

    private static void ObstacleScanChecks()
    {
        using var form = new Form1();
        foreach (string direction in new[] { "LEFT", "RIGHT", "BOTH", "BACK", "UNKNOWN" })
        {
            Invoke(form, "ApplyVehicleStatus", new VehicleStatus
            {
                SensorAvailable = true, DistanceCm = 150, ObstacleDetected = false,
                LeftDistanceCm = 32, RightDistanceCm = 7, ClearDirection = direction
            });
            Check(Get<Label>(form, "lblScanLeft").Text.Contains("32 cm") &&
                  Get<Label>(form, "lblScanRight").Text.Contains("7 cm"),
                  "Completed scan survives front obstacle clearing: " + direction);
        }
        Check(Get<Label>(form, "lblDistanceValue").Text == "150 cm", "Front distance above 100 cm is not truncated");
        Invoke(form, "ApplyVehicleStatus", new VehicleStatus
        {
            SensorAvailable = true, DistanceCm = 400,
            LeftDistanceCm = 32, RightDistanceCm = 7, ClearDirection = "LEFT"
        });
        Check(Get<Label>(form, "lblScanLeft").Text.Contains("32 cm"), "Missing front echo preserves completed side measurements");
        Invoke(form, "ApplyVehicleStatus", new VehicleStatus
        {
            SensorAvailable = true, DistanceCm = 5, ObstacleDetected = true,
            LeftDistanceCm = 400, RightDistanceCm = 7, ClearDirection = "LEFT"
        });
        Check(Get<Label>(form, "lblScanResult").Text.Contains((string)typeof(Form1).GetMethod("TranslateClearDirection", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, new object[] { "UNKNOWN" })!),
              "Missing side echo cannot advertise a safe direction");
        Invoke(form, "ApplyVehicleStatus", new VehicleStatus
        {
            SensorAvailable = true, DistanceCm = 5, Scanning = true,
            LeftDistanceCm = 32, RightDistanceCm = -1, ClearDirection = "SCANNING"
        });
        Check(Get<Label>(form, "lblScanLeft").Text.Contains("32 cm"), "Left measurement is shown while right side is scanning");
    }
    private static async Task ServiceChecks()
    {
        Check(VehicleHttpService.ParseAddress("192.168.111.50").AbsoluteUri == "http://192.168.111.50/", "IP becomes HTTP base URL");
        foreach (string bad in new[] { "", "https://192.168.111.50", "http://host/cmd", "http://user:pass@host/", "http://host/?cmd=F" })
        {
            try { VehicleHttpService.ParseAddress(bad); throw new Exception("Accepted invalid address: " + bad); }
            catch (ArgumentException) { Check(true, "Reject invalid address " + bad); }
        }
        var handler = new FakeHandler();
        using var service = new VehicleHttpService("http://127.0.0.1:12345", handler);
        foreach (char command in "FBLRS") await service.SendCommandAsync(command);
        await service.PingAsync();
        VehicleStatus status = await service.GetStatusAsync();
        Check(string.Join(",", handler.Requests) == "GET /cmd?c=F,GET /cmd?c=B,GET /cmd?c=L,GET /cmd?c=R,POST /api/stop,GET /api/ping,GET /api/status", "Exact firmware routes and methods");
        Check(status.Cmd == "S" && !status.SensorAvailable && status.DistanceCm == null, "Missing sensor remains unavailable");
        await ExpectFailure(() => service.SendCommandAsync('X'), "Reject unknown motor command");
        using var wrongReply = new VehicleHttpService("127.0.0.1", new FakeHandler { Reply = _ => Json("{\"ok\":true,\"cmd\":\"B\"}") });
        await ExpectFailure(() => wrongReply.SendCommandAsync('F'), "Reject mismatched command acknowledgement");
        using var wrongStop = new VehicleHttpService("127.0.0.1", new FakeHandler { Reply = _ => Json("{\"stopped\":false}") });
        await ExpectFailure(wrongStop.StopAsync, "Reject unconfirmed stop");
        using var malformed = new VehicleHttpService("127.0.0.1", new FakeHandler { Reply = _ => Json("{}") });
        await ExpectFailure(() => malformed.GetStatusAsync(), "Reject missing required telemetry fields");
        using var nullCommand = new VehicleHttpService("127.0.0.1", new FakeHandler { Reply = _ => Json(GoodStatus.Replace("\"S\"", "null")) });
        await ExpectFailure(() => nullCommand.GetStatusAsync(), "Reject null telemetry command");
        using var serverError = new VehicleHttpService("127.0.0.1", new FakeHandler { Reply = _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) });
        await ExpectFailure(serverError.PingAsync, "Propagate HTTP failure");
        using var slow = new VehicleHttpService("127.0.0.1", new FakeHandler { DelayForever = true });
        await ExpectFailure(slow.PingAsync, "Enforce HTTP request timeout");
        foreach (int percent in new[] { 40, 85, 100 }) await service.SetSpeedAsync(percent);
        Check(handler.SpeedRequests.SequenceEqual(new[] { 40, 85, 100 }), "PWM percent is posted as form data");
        await ExpectFailure(() => service.SetSpeedAsync(-1), "Reject negative PWM");
        await ExpectFailure(() => service.SetSpeedAsync(101), "Reject PWM above 100 percent");
        await ExpectFailure(() => wrongReply.SetSpeedAsync(40), "Reject missing PWM acknowledgement");
        using var speedStatus = new VehicleHttpService("127.0.0.1", new FakeHandler { SupportSpeed = true });
        VehicleStatus speedState = await speedStatus.GetStatusAsync();
        Check(speedState.SpeedSupported && speedState.SpeedPercent == 85, "Read PWM capability and current setting");
        Check(!status.SpeedSupported, "Old firmware remains compatible without PWM capability");
    }

    private static async Task ExpectFailure(Func<Task> action, string name)
    {
        bool failed = false;
        try { await action(); }
        catch { failed = true; }
        Check(failed, name);
    }

    private static void FormChecks()
    {
        using (var designForm = System.ComponentModel.LicenseManager.CreateWithContext(
            typeof(Form1), new System.ComponentModel.Design.DesigntimeLicenseContext()) as Form1 ?? throw new InvalidOperationException("Design-time creation failed"))
        {
            Check(Get<object?>(designForm, "httpTimer") == null, "Designer skips runtime HTTP initialization");
            Check(Get<Button>(designForm, "btnForward").Bounds == new System.Drawing.Rectangle(160, 104, 80, 68), "Drive button geometry exists correctly at design time");
        }
        Check(typeof(Form1).Assembly.GetManifestResourceNames().Count(n => n.EndsWith(".Form1.resources")) == 1, "Exactly one primary Form1 resource is embedded");
        using var form = new Form1();
        Check(Get<ComboBox>(form, "cmbComPorts").DropDownStyle == ComboBoxStyle.DropDownList && Get<ComboBox>(form, "cmbComPorts").Text == "http://xetuhanh-nhom11.local/", "Connection uses the vehicle hostname");
        Check(Get<Label>(form, "lblComText").Text == "Xe qua Wi-Fi:", "Wi-Fi connection label matches current UI");
        Check(Get<Button>(form, "btnForward").Text == "TIẾN", "Forward button matches current UI");
        Check(form.Width == 1540 && form.Height == 940, "Current form size is preserved");
        var gate = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new FakeHandler { PendingForward = gate };
        Set(form, "vehicle", new VehicleHttpService("127.0.0.1", handler));
        Set(form, "httpConnected", true);
        Set(form, "nextStatusUtc", DateTime.UtcNow.AddHours(1));
        Invoke(form, "SendMotorCommand", 'F', "test forward");
        Invoke(form, "SendMotorCommand", 'B', "test pending reverse");
        Invoke(form, "SendMotorCommand", 'S', "test release");
        Check(handler.Requests.SequenceEqual(new[] { "GET /cmd?c=F" }), "No overlapping HTTP motor requests");
        gate.SetResult(Json("{\"ok\":true,\"cmd\":\"F\"}"));
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(handler.Requests.SequenceEqual(new[] { "GET /cmd?c=F", "POST /api/stop" }), "Stop replaces queued movement after in-flight request");
        Invoke(form, "SendMotorCommand", 'F', "test heartbeat");
        WaitUi(Get<Task>(form, "pumpTask"));
        Invoke(form, "HttpTimer_Tick", null, EventArgs.Empty);
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(handler.Requests.Last() == "GET /api/ping", "Heartbeat pings without replaying movement");
        Invoke(form, "OnDeactivate", EventArgs.Empty);
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(Get<char>(form, "lastSentCmd") == 'S' && handler.Requests.Last() == "POST /api/stop", "Losing focus stops the vehicle");
        Set(form, "httpConnected", true);
        Invoke(form, "SendMotorCommand", 'F', "test failsafe");
        WaitUi(Get<Task>(form, "pumpTask"));
        Set(form, "nextStatusUtc", DateTime.MinValue);
        Invoke(form, "StartHttpPump");
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(Get<char>(form, "lastSentCmd") == 'S', "ESP32 stopped state cancels local movement intent");
        Check(Get<Label>(form, "lblDistanceValue").Text == "— cm", "Unavailable sensor is not displayed as fake distance");
        handler.Reply = _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        Invoke(form, "SendMotorCommand", 'F', "test network fault");
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(!Get<bool>(form, "httpConnected") && Get<char>(form, "lastSentCmd") == 'S', "HTTP failure disconnects and clears movement");
        int count = handler.Requests.Count;
        Invoke(form, "SendMotorCommand", 'R', "test disconnected input");
        Check(handler.Requests.Count == count, "Disconnected input cannot send movement");
        handler.Reply = null;
        Set(form, "httpConnected", true);
        Set(form, "sensorAvailable", true);
        Set(form, "currentDistance", 5);
        int obstacleRequestStart = handler.Requests.Count;
        Invoke(form, "SendMotorCommand", 'F', "test obstacle");
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(Get<char>(form, "lastSentCmd") == 'S' && handler.Requests.Skip(obstacleRequestStart).Contains("POST /api/stop") && !handler.Requests.Skip(obstacleRequestStart).Any(r => r.Contains("/cmd?")), "Real near-distance telemetry blocks movement");
        Set(form, "sensorAvailable", false);
        Invoke(form, "SendMotorCommand", 'L', "test key release");
        WaitUi(Get<Task>(form, "pumpTask"));
        Invoke(form, "OnKeyUp", new KeyEventArgs(Keys.Left));
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(Get<char>(form, "lastSentCmd") == 'S', "Arrow key release sends stop");
        Set(form, "isAutoMode", true);
        Invoke(form, "SendMotorCommand", 'R', "test auto stop");
        WaitUi(Get<Task>(form, "pumpTask"));
        Invoke(form, "ProcessCmdKey", new Message(), Keys.Space);
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(Get<char>(form, "lastSentCmd") == 'S', "Space stops even in AUTO mode");
        Set(form, "isAutoMode", false);
        Invoke(form, "SendMotorCommand", 'B', "test capture loss");
        WaitUi(Get<Task>(form, "pumpTask"));
        Invoke(form, "BtnBackward_MouseCaptureChanged", Get<Button>(form, "btnBackward"), EventArgs.Empty);
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(Get<char>(form, "lastSentCmd") == 'S', "Mouse capture loss sends stop");
        var connectionGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Set(form, "connectionTask", connectionGate.Task);
        var closingEvent = new FormClosingEventArgs(CloseReason.UserClosing, false);
        Invoke(form, "OnFormClosing", closingEvent);
        Check(closingEvent.Cancel && Get<bool>(form, "closing") && Get<object?>(form, "vehicle") != null, "Closing waits for connection operation before disposing client");
        connectionGate.SetResult();
        DateTime closeDeadline = DateTime.UtcNow.AddSeconds(5);
        while (!Get<bool>(form, "allowClose") && DateTime.UtcNow < closeDeadline)
        {
            Application.DoEvents();
            Thread.Sleep(1);
        }
        Check(Get<bool>(form, "allowClose") && Get<object?>(form, "vehicle") == null && handler.Requests.Last() == "POST /api/stop", "Closing sends stop before releasing HTTP client");
        WaitUi((Task)Invoke(form, "DisconnectHttpAsync")!);
        Check(handler.Requests.Last() == "POST /api/stop" && Get<object?>(form, "vehicle") == null, "Disconnect sends stop and disposes HTTP client");
    }

    private static void SpeedFormChecks()
    {
        using var form = new Form1();
        var gate = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new FakeHandler { SupportSpeed = true, PendingSpeed = gate };
        Set(form, "vehicle", new VehicleHttpService("127.0.0.1", handler));
        Set(form, "httpConnected", true);
        Set(form, "pwmSupported", true);
        Set(form, "nextStatusUtc", DateTime.UtcNow.AddHours(1));
        Invoke(form, "UpdateHttpConnectionControls");
        var slider = Get<TrackBar>(form, "trkPwmSpeed");
        Check(slider.Enabled && slider.Minimum == 40 && slider.Maximum == 100, "Existing 40-100 percent slider enabled for new firmware");
        slider.Value = 40;
        Invoke(form, "TrkPwmSpeed_Scroll", slider, EventArgs.Empty);
        slider.Value = 60;
        Invoke(form, "TrkPwmSpeed_Scroll", slider, EventArgs.Empty);
        slider.Value = 100;
        Invoke(form, "TrkPwmSpeed_Scroll", slider, EventArgs.Empty);
        Invoke(form, "SendMotorCommand", 'S', "stop during speed change");
        Check(handler.SpeedRequests.SequenceEqual(new[] { 40 }), "Dragging slider does not overlap speed requests");
        gate.SetResult(Json("{\"ok\":true,\"speedPercent\":40}"));
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(handler.Requests.SequenceEqual(new[] { "POST /api/speed", "POST /api/stop", "POST /api/speed" }), "Stop has priority over queued speed update");
        Check(handler.SpeedRequests.SequenceEqual(new[] { 40, 100 }), "Slider coalesces queued PWM values to latest value");
        Check(Get<char>(form, "lastSentCmd") == 'S' && !handler.Requests.Any(p => p.Contains("/cmd")), "Changing PWM while stopped never issues movement");
        Set(form, "pwmSupported", false);
        Invoke(form, "UpdateHttpConnectionControls");
        Check(!slider.Enabled, "Old firmware keeps PWM slider disabled");
        Set(form, "pwmSupported", true);
        Get<VehicleHttpService>(form, "vehicle").Dispose();
        var heartbeatGate = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var heartbeatHandler = new FakeHandler { SupportSpeed = true, PendingSpeed = heartbeatGate };
        Set(form, "vehicle", new VehicleHttpService("127.0.0.1", heartbeatHandler));
        Invoke(form, "SendMotorCommand", 'F', "drive before speed change");
        WaitUi(Get<Task>(form, "pumpTask"));
        slider.Value = 60;
        Invoke(form, "TrkPwmSpeed_Scroll", slider, EventArgs.Empty);
        Invoke(form, "HttpTimer_Tick", null, EventArgs.Empty);
        Check(Get<bool>(form, "heartbeatDue"), "Heartbeat becomes due while speed request is in flight");
        heartbeatGate.SetResult(Json("{\"ok\":true,\"speedPercent\":60}"));
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(heartbeatHandler.Requests.Last() == "GET /api/ping", "Heartbeat is serviced after a slow speed update");
        WaitUi((Task)Invoke(form, "DisconnectHttpAsync")!);
    }
    private static void WaitUi(Task task)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        while (!task.IsCompleted && DateTime.UtcNow < deadline)
        {
            Application.DoEvents();
            Thread.Sleep(1);
        }
        if (!task.IsCompleted) throw new TimeoutException("UI task did not finish");
        task.GetAwaiter().GetResult();
    }

    private static T Get<T>(Form1 form, string name) => (T)typeof(Form1).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(form)!;
    private static void Set(Form1 form, string name, object value) => typeof(Form1).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(form, value);
    private static object? Invoke(Form1 form, string name, params object?[] args) => typeof(Form1).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(form, args);
    private static HttpResponseMessage Json(string value) => new(HttpStatusCode.OK) { Content = new StringContent(value, Encoding.UTF8, "application/json") };

    private sealed class FakeHandler : HttpMessageHandler
    {
        public List<string> Requests { get; } = new();
        public List<int> SpeedRequests { get; } = new();
        public bool SupportSpeed { get; init; }
        public TaskCompletionSource<HttpResponseMessage>? PendingSpeed { get; init; }
        public Func<HttpRequestMessage, HttpResponseMessage>? Reply { get; set; }
        public TaskCompletionSource<HttpResponseMessage>? PendingForward { get; init; }
        public bool DelayForever { get; init; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.Method + " " + request.RequestUri!.PathAndQuery);
            if (DelayForever) await Task.Delay(Timeout.Infinite, cancellationToken);
            if (request.RequestUri.Query == "?c=F" && PendingForward != null && !PendingForward.Task.IsCompleted)
                return await PendingForward.Task.WaitAsync(cancellationToken);
            if (Reply != null) return Reply(request);
            if (request.RequestUri.AbsolutePath == "/api/speed")
            {
                string formBody = await request.Content!.ReadAsStringAsync(cancellationToken);
                int percent = int.Parse(formBody.Split('=')[1]);
                SpeedRequests.Add(percent);
                if (PendingSpeed != null && SpeedRequests.Count == 1 && !PendingSpeed.Task.IsCompleted)
                    return await PendingSpeed.Task.WaitAsync(cancellationToken);
                return Json("{\"ok\":true,\"speedPercent\":" + percent + "}");
            }            string body = request.RequestUri.AbsolutePath switch
            {
                "/api/status" => SupportSpeed ? GoodStatus.TrimEnd('}') + ",\"speedSupported\":true,\"speedPercent\":85}" : GoodStatus,
                "/api/stop" => "{\"stopped\":true}",
                "/api/ping" => "{\"ok\":true}",
                _ => "{\"ok\":true,\"cmd\":\"" + request.RequestUri.Query.Last() + "\"}"
            };
            return Json(body);
        }
    }
}