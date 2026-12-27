using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using OpenCvSharp;
using XeTuHanh4WD_Nhom11;

internal static partial class Program
{
    private static void ReconnectAutoChecks()
    {
        using var server = new LoopbackVehicle();
        using var form = new Form1();
        string settingsPath = ConfigurationStore.DefaultPath;
        byte[]? originalSettings = File.Exists(settingsPath) ? File.ReadAllBytes(settingsPath) : null;
        try
        {
            var addresses = Get<ComboBox>(form, "cmbComPorts");
            addresses.Items.Add(server.Address);
            addresses.SelectedItem = server.Address;
            server.RejectNextRequest();
            Invoke(form, "SetOperationMode", true);
            Check(!Get<bool>(form, "cameraAutoArmed"), "AUTO selection waits for successful HTTP connection");
            var right = new SignDetection("RIGHT", 0.97, new Rect(0, 0, 50, 50));
            for (int cycle = 1; cycle <= 3; cycle++)
            {
                // Pretend an old direction was selected before the disconnect.
                Set(form, "lastSentCmd", 'F');
                WaitUi((Task)Invoke(form, "ConnectHttpAsync")!);
                if (cycle == 1)
                    Check(server.Requests.Take(2).All(request => request.StartsWith("POST /api/stop ")) && server.Requests.Count >= 3, "Initial connection retries STOP after a temporary failure");
                Check(Get<bool>(form, "httpConnected") && Get<bool>(form, "isAutoMode") && Get<bool>(form, "cameraAutoArmed"), $"AUTO remains ready after connection cycle {cycle}");
                Check(Get<char>(form, "lastSentCmd") == 'S', $"Connection cycle {cycle} starts stopped instead of replaying direction");
                DateTime barrier = Get<DateTime>(form, "cameraAutoNotBeforeUtc");
                for (int frame = 0; frame < 3; frame++)
                    Check(Invoke(form, "ObserveCameraSign", right, barrier.AddMilliseconds(-300 + frame * 100)) == null, $"Connection cycle {cycle} ignores pre-connection frame {frame + 1}");
                Check(Invoke(form, "ObserveCameraSign", right, barrier.AddMilliseconds(1)) == null &&
                    Invoke(form, "ObserveCameraSign", right, barrier.AddMilliseconds(101)) == null,
                    $"Connection cycle {cycle} waits for new stable camera frames");
                Check((string?)Invoke(form, "ObserveCameraSign", right, barrier.AddMilliseconds(211)) == "RIGHT", $"Connection cycle {cycle} accepts fresh stable recognition without mode toggle");
                WaitUi((Task)Invoke(form, "DisconnectHttpAsync")!);
                Check(!Get<bool>(form, "httpConnected") && !Get<bool>(form, "cameraAutoArmed") && Get<char>(form, "lastSentCmd") == 'S', $"Disconnect cycle {cycle} still disarms and stops");
            }
            Invoke(form, "SetOperationMode", false);
            WaitUi((Task)Invoke(form, "ConnectHttpAsync")!);
            Check(Get<bool>(form, "httpConnected") && !Get<bool>(form, "cameraAutoArmed"), "MANUAL mode does not become AUTO after reconnect");
            WaitUi((Task)Invoke(form, "DisconnectHttpAsync")!);
            Invoke(form, "SetOperationMode", true);
            server.FailRequests = true;
            WaitUi((Task)Invoke(form, "ToggleHttpConnectionAsync")!);
            Check(!Get<bool>(form, "httpConnected") && !Get<bool>(form, "cameraAutoArmed"), "Failed reconnect cannot arm AUTO");
            Check(!server.Requests.Any(r => r.Contains("/cmd?")), "Reconnect never emits an old movement command");
        }
        finally
        {
            server.FailRequests = false;
            WaitUi((Task)Invoke(form, "DisconnectHttpAsync")!);
            if (originalSettings != null) File.WriteAllBytes(settingsPath, originalSettings);
            else if (File.Exists(settingsPath)) File.Delete(settingsPath);
        }
    }

    // Real loopback HTTP exercises the production connection path; never contacts the car.
    private sealed class LoopbackVehicle : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource cancellation = new();
        private readonly Task worker;
        public ConcurrentQueue<string> Requests { get; } = new();
        public volatile bool FailRequests;
        private int rejectNextRequest;
        public void RejectNextRequest() => Interlocked.Exchange(ref rejectNextRequest, 1);
        public string Address { get; }

        public LoopbackVehicle()
        {
            listener.Start();
            Address = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/";
            worker = Task.Run(RunAsync);
        }

        private async Task RunAsync()
        {
            try
            {
                while (!cancellation.IsCancellationRequested)
                {
                    using TcpClient client = await listener.AcceptTcpClientAsync(cancellation.Token);
                    using NetworkStream stream = client.GetStream();
                    using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
                    string? request = await reader.ReadLineAsync(cancellation.Token);
                    if (request == null) continue;
                    Requests.Enqueue(request);
                    while (!string.IsNullOrEmpty(await reader.ReadLineAsync(cancellation.Token))) { }
                    bool fail = FailRequests || Interlocked.Exchange(ref rejectNextRequest, 0) == 1;
                    string body = request.Contains("/api/status") ? GoodStatus : "{\"stopped\":true}";
                    if (fail) body = "{\"error\":\"test_unavailable\"}";
                    byte[] bytes = Encoding.UTF8.GetBytes(body);
                    string header = $"HTTP/1.1 {(fail ? "503 Service Unavailable" : "200 OK")}\r\nContent-Type: application/json\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n";
                    await stream.WriteAsync(Encoding.ASCII.GetBytes(header), cancellation.Token);
                    await stream.WriteAsync(bytes, cancellation.Token);
                }
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
            catch (SocketException) when (cancellation.IsCancellationRequested) { }
        }

        public void Dispose()
        {
            cancellation.Cancel();
            listener.Stop();
            worker.GetAwaiter().GetResult();
            cancellation.Dispose();
        }
    }
}