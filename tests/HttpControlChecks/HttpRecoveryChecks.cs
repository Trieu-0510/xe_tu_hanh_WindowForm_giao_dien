using System.Net.Http;
using System.Windows.Forms;
using XeTuHanh4WD_Nhom12;

internal static partial class Program
{
    private static void HttpRecoveryChecks()
    {
        using var form = new Form1();
        bool firstMovement = true, closeHeader = true;
        var handler = new FakeHandler
        {
            Reply = request =>
            {
                closeHeader &= request.Headers.ConnectionClose == true;
                if (request.RequestUri!.AbsolutePath == "/cmd" && firstMovement)
                {
                    firstMovement = false;
                    throw new TaskCanceledException("simulated radio hiccup");
                }
                return Json(request.RequestUri.AbsolutePath == "/api/status" ? GoodStatus : "{\"stopped\":true}");
            }
        };
        Set(form, "vehicle", new VehicleHttpService("127.0.0.1", handler));
        Set(form, "httpConnected", true);
        Set(form, "isAutoMode", true);
        Set(form, "cameraAutoArmed", true);
        Set(form, "nextStatusUtc", DateTime.UtcNow.AddHours(1));
        Invoke(form, "SendMotorCommand", 'F', "test transient network loss");
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(Get<bool>(form, "httpConnected"), "Transient HTTP timeout can recover connection without clicking Connect");
        Check(Get<char>(form, "lastSentCmd") == 'S' && !Get<bool>(form, "cameraAutoArmed"), "Recovery clears movement and keeps AUTO paused without window focus");
        Check(handler.Requests.SequenceEqual(new[] { "GET /cmd?c=F", "POST /api/stop", "GET /api/status" }), "Recovery only sends stop and status, never replays movement");
        Check(closeHeader, "HTTP requests explicitly close simple ESP32 server connections");
        Check(Get<Button>(form, "btnConnect").Enabled && Get<Button>(form, "btnConnect").Text == "Ngắt kết nối", "Recovered connection controls are restored");
        WaitUi((Task)Invoke(form, "DisconnectHttpAsync")!);

        int stopAttempts = 0;
        var delayedRecovery = new FakeHandler
        {
            Reply = request =>
            {
                if (request.RequestUri!.AbsolutePath == "/cmd") throw new HttpRequestException("temporary link loss");
                if (request.RequestUri.AbsolutePath == "/api/stop" && ++stopAttempts < 3) throw new TaskCanceledException("still delayed");
                return Json(request.RequestUri.AbsolutePath == "/api/status" ? GoodStatus : "{\"stopped\":true}");
            }
        };
        Set(form, "vehicle", new VehicleHttpService("127.0.0.1", delayedRecovery));
        Set(form, "httpConnected", true);
        Invoke(form, "SendMotorCommand", 'R', "test bounded retry");
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(stopAttempts == 3 && Get<bool>(form, "httpConnected"), "Several delayed stop acknowledgements recover within bounded attempts");
        Check(delayedRecovery.Requests.Count(r => r.Contains("/cmd?")) == 1, "Delayed recovery does not repeat old steering command");
        WaitUi((Task)Invoke(form, "DisconnectHttpAsync")!);

        var wrongState = new FakeHandler
        {
            Reply = request =>
            {
                if (request.RequestUri!.AbsolutePath == "/cmd") throw new TaskCanceledException("link delay");
                return Json(request.RequestUri.AbsolutePath == "/api/status" ? GoodStatus.Replace("\"cmd\":\"S\"", "\"cmd\":\"F\"") : "{\"stopped\":true}");
            }
        };
        Set(form, "vehicle", new VehicleHttpService("127.0.0.1", wrongState));
        Set(form, "httpConnected", true);
        Invoke(form, "SendMotorCommand", 'F', "test inconsistent recovery state");
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(!Get<bool>(form, "httpConnected"), "Recovery rejects telemetry that still reports movement");
        WaitUi((Task)Invoke(form, "DisconnectHttpAsync")!);
        int closingStops = 0;
        var closingHandler = new FakeHandler
        {
            Reply = request =>
            {
                if (request.RequestUri!.AbsolutePath == "/cmd") throw new TaskCanceledException("radio delay");
                if (request.RequestUri.AbsolutePath == "/api/stop" && ++closingStops == 1) throw new TaskCanceledException("delayed stop acknowledgement");
                return Json(request.RequestUri.AbsolutePath == "/api/status" ? GoodStatus : "{\"stopped\":true}");
            }
        };
        Set(form, "vehicle", new VehicleHttpService("127.0.0.1", closingHandler));
        Set(form, "httpConnected", true);
        Invoke(form, "SendMotorCommand", 'F', "close during recovery");
        Set(form, "closing", true);
        WaitUi(Get<Task>(form, "pumpTask"));
        Check(!Get<bool>(form, "httpConnected") && !Get<bool>(form, "cameraAutoArmed"), "Closing during recovery cannot restore the session or AUTO");
        Set(form, "closing", false);
        WaitUi((Task)Invoke(form, "DisconnectHttpAsync")!);
    }
}