/*===========================
  Đóng gói giao thức HTTP và kiểm tra xác nhận từ ESP32
=============================*/
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace XeTuHanh4WD_Nhom12;

public sealed class VehicleHttpService : IDisposable
{
    private readonly HttpClient client;
    public Uri Address => client.BaseAddress!;

    public VehicleHttpService(string address, HttpMessageHandler? handler = null, int requestTimeoutMs = 450)
    {
        if (requestTimeoutMs < 100 || requestTimeoutMs > 500) throw new ArgumentOutOfRangeException(nameof(requestTimeoutMs));
        Uri baseAddress = ParseAddress(address);
        client = new HttpClient(handler ?? new HttpClientHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false
        });
        client.BaseAddress = baseAddress;
        client.Timeout = TimeSpan.FromMilliseconds(requestTimeoutMs);
        client.DefaultRequestHeaders.ConnectionClose = true;
    }

    /*===========================
      Chuẩn hóa địa chỉ ESP32 và loại URL có đường dẫn hoặc thông tin đăng nhập
    =============================*/
    public static Uri ParseAddress(string address)
    {
        string value = address.Trim();
        if (!value.Contains("://")) value = "http://" + value;
        if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) ||
            uri.Scheme != Uri.UriSchemeHttp || string.IsNullOrEmpty(uri.Host) ||
            uri.AbsolutePath != "/" || uri.Query.Length != 0 ||
            uri.Fragment.Length != 0 || uri.UserInfo.Length != 0)
            throw new ArgumentException("Nhập IP ESP32 hoặc http://IP:port, không kèm đường dẫn.");
        return uri;
    }

    /*===========================
      Gửi lệnh và kiểm tra ESP32 xác nhận đúng hướng hoặc báo chặn vật cản
    =============================*/
    public async Task<bool> SendCommandAsync(char command)
    {
        if (!"FBLRS".Contains(command)) throw new ArgumentOutOfRangeException(nameof(command));
        if (command == 'S')
        {
            await StopAsync();
            return true;
        }
        using HttpResponseMessage response = await client.GetAsync($"cmd?c={command}");
        response.EnsureSuccessStatusCode();
        CommandReply? reply = await response.Content.ReadFromJsonAsync<CommandReply>();
        if (reply?.Blocked == true && reply.Cmd == "S")
            return false;
        if (reply?.Ok != true || reply.Cmd != command.ToString())
            throw new InvalidDataException("ESP32 không xác nhận đúng lệnh điều khiển.");
        return true;
    }

    /*===========================
      Gửi phần trăm PWM và xác nhận mức đã áp dụng
    =============================*/
    public async Task SetSpeedAsync(int percent)
    {
        if (percent < 0 || percent > 100) throw new ArgumentOutOfRangeException(nameof(percent));
        using var body = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("percent", percent.ToString(System.Globalization.CultureInfo.InvariantCulture)) });
        using HttpResponseMessage response = await client.PostAsync("api/speed", body);
        response.EnsureSuccessStatusCode();
        using JsonDocument json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        if (!json.RootElement.TryGetProperty("ok", out JsonElement ok) || ok.ValueKind != JsonValueKind.True ||
            !json.RootElement.TryGetProperty("speedPercent", out JsonElement speed) ||
            !speed.TryGetInt32(out int actual) || actual != percent)
            throw new InvalidDataException("ESP32 không xác nhận đúng mức PWM.");
    }
    /*===========================
      Giữ kết nối mà không làm động cơ tự khởi động lại
    =============================*/
    public async Task PingAsync()
    {
        using HttpResponseMessage response = await client.GetAsync("api/ping");
        response.EnsureSuccessStatusCode();
        using JsonDocument json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        if (!json.RootElement.TryGetProperty("ok", out JsonElement ok) || ok.ValueKind != JsonValueKind.True)
            throw new InvalidDataException("ESP32 không xác nhận heartbeat.");
    }

    public async Task StopAsync()
    {
        using HttpResponseMessage response = await client.PostAsync("api/stop", null);
        response.EnsureSuccessStatusCode();
        using JsonDocument json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        if (!json.RootElement.TryGetProperty("stopped", out JsonElement stopped) ||
            stopped.ValueKind != JsonValueKind.True)
            throw new InvalidDataException("ESP32 chưa xác nhận dừng xe.");
    }

    /*===========================
      Đọc JSON và kiểm tra các trường trạng thái bắt buộc
    =============================*/
    public async Task<VehicleStatus> GetStatusAsync()
    {
        VehicleStatus? status = await client.GetFromJsonAsync<VehicleStatus>("api/status");
        if (status == null || string.IsNullOrEmpty(status.Cmd) || status.Cmd.Length != 1 || !"FBLRS".Contains(status.Cmd[0]) ||
            status.TimeoutMs < 800 ||
            (status.SpeedSupported && (status.SpeedPercent == null || status.SpeedPercent < 0 || status.SpeedPercent > 100)))
            throw new InvalidDataException("Phản hồi không đúng API trạng thái ESP32.");
        return status;
    }

    public void Dispose() => client.Dispose();

    /*===========================
      Quét mDNS và dải Wi-Fi hiện tại để tự tìm địa chỉ HTTP của ESP32
    =============================*/
    public static async Task<(string? FoundUrl, List<string> ScannedSubnets)> DiscoverAsync(int port = 80, int connectTimeoutMs = 450, bool accessPointOnly = false)
    {
        // Firmware SoftAP uses a static IP; do not scan other networks in AP mode.
        if (accessPointOnly)
        {
            string apUrl = $"http://192.168.4.1:{port}/";
            bool found = await VerifyEsp32StatusAsync(apUrl, connectTimeoutMs);
            return (found ? apUrl : null, new List<string> { "192.168.4.0/24" });
        }

        string[] preferredUrls = { "http://192.168.4.1/", "http://xetuhanh.local/" };
        foreach (string preferredUrl in preferredUrls)
            if (await VerifyEsp32StatusAsync(preferredUrl)) return (preferredUrl, new List<string>());

        var scannedSubnets = new List<string>();
        var candidates = new List<string>();

        foreach (IPAddress localIp in GetActiveLocalIpv4Addresses())
        {
            byte[] b = localIp.GetAddressBytes();
            string prefix = $"{b[0]}.{b[1]}.{b[2]}";
            if (!scannedSubnets.Contains(prefix + ".0/24"))
                scannedSubnets.Add(prefix + ".0/24");

            for (int host = 1; host <= 254; host++)
            {
                if (host == b[3]) continue;
                candidates.Add($"{prefix}.{host}");
            }
        }

        // Thử song song tất cả IP mở cổng 80 trong dải mạng nội bộ
        using var probeLimit = new SemaphoreSlim(16);
        var probeTasks = candidates.Select(ip => ProbeTcpPortAsync(ip, port, connectTimeoutMs, probeLimit)).ToArray();
        string?[] reachable = await Task.WhenAll(probeTasks);

        var urlsToVerify = new List<string> { "http://xetuhanh.local/" };
        foreach (string? ip in reachable)
        {
            if (ip != null) urlsToVerify.Add($"http://{ip}/");
        }

        foreach (string url in urlsToVerify.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (await VerifyEsp32StatusAsync(url))
                return (url, scannedSubnets);
        }

        return (null, scannedSubnets);
    }

    private static List<IPAddress> GetActiveLocalIpv4Addresses()
    {
        var results = new List<(int Priority, IPAddress Address)>();
        foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up) continue;
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

            string desc = (nic.Name + " " + nic.Description).ToLowerInvariant();
            if (desc.Contains("cloudflare") || desc.Contains("warp") || desc.Contains("vpn") ||
                desc.Contains("virtual") || desc.Contains("bluetooth")) continue;

            int priority = nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 0 : 1;
            foreach (UnicastIPAddressInformation uni in nic.GetIPProperties().UnicastAddresses)
            {
                if (uni.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                byte[] b = uni.Address.GetAddressBytes();
                if (b[0] == 127 || (b[0] == 169 && b[1] == 254)) continue;
                results.Add((priority, uni.Address));
            }
        }
        return results.OrderBy(r => r.Priority).Select(r => r.Address).ToList();
    }

    private static async Task<string?> ProbeTcpPortAsync(string ip, int port, int timeoutMs, SemaphoreSlim probeLimit)
    {
        await probeLimit.WaitAsync();
        try
        {
            using var tcp = new TcpClient();
            using var cts = new CancellationTokenSource(timeoutMs);
            await tcp.ConnectAsync(ip, port, cts.Token);
            return tcp.Connected ? ip : null;
        }
        catch
        {
            return null;
        }
        finally
        {
            probeLimit.Release();
        }
    }

    private static async Task<bool> VerifyEsp32StatusAsync(string url, int requestTimeoutMs = 450)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                using var probe = new VehicleHttpService(url, requestTimeoutMs: requestTimeoutMs);
                VehicleStatus status = await probe.GetStatusAsync();
                return status.TimeoutMs >= 800;
            }
            catch
            {
                if (attempt < 2) await Task.Delay(200);
            }
        }
        return false;
    }

    /*===========================
      Đọc trạng thái từ ESP32 để xác nhận kết nối
    =============================*/
    private sealed class CommandReply
    {
        [JsonPropertyName("ok")] public bool Ok { get; init; }
        [JsonPropertyName("blocked")] public bool Blocked { get; init; }
        [JsonPropertyName("cmd")] public string? Cmd { get; init; }
    }
}

public sealed class VehicleStatus
{
    [JsonRequired, JsonPropertyName("cmd")] public string Cmd { get; init; } = "";
    [JsonRequired, JsonPropertyName("failsafe")] public bool Failsafe { get; init; }
    [JsonRequired, JsonPropertyName("wifiConnected")] public bool WifiConnected { get; init; }
    [JsonRequired, JsonPropertyName("timeoutMs")] public int TimeoutMs { get; init; }
    [JsonPropertyName("speedSupported")] public bool SpeedSupported { get; init; }
    [JsonPropertyName("speedPercent")] public int? SpeedPercent { get; init; }
    [JsonPropertyName("sensorAvailable")] public bool SensorAvailable { get; init; }
    [JsonPropertyName("distanceCm")] public int? DistanceCm { get; init; }
    [JsonPropertyName("ip")] public string? Ip { get; init; }
    [JsonPropertyName("rssi")] public int? Rssi { get; init; }
    [JsonPropertyName("obstacleDetected")] public bool ObstacleDetected { get; init; }
    [JsonPropertyName("scanning")] public bool Scanning { get; init; }
    [JsonPropertyName("servoAngle")] public int ServoAngle { get; init; }
    [JsonPropertyName("leftDistanceCm")] public int LeftDistanceCm { get; init; } = -1;
    [JsonPropertyName("rightDistanceCm")] public int RightDistanceCm { get; init; } = -1;
    [JsonPropertyName("clearDirection")] public string? ClearDirection { get; init; }
}
