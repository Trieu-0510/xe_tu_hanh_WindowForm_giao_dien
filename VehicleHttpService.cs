/*===========================
  Đóng gói giao thức HTTP và kiểm tra xác nhận từ ESP32
=============================*/
using System.Net.Http;
using System.Net.Http.Json;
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
      Gửi lệnh và kiểm tra ESP32 xác nhận đúng hướng
    =============================*/
    public async Task SendCommandAsync(char command)
    {
        if (!"FBLRS".Contains(command)) throw new ArgumentOutOfRangeException(nameof(command));
        if (command == 'S')
        {
            await StopAsync();
            return;
        }
        using HttpResponseMessage response = await client.GetAsync($"cmd?c={command}");
        response.EnsureSuccessStatusCode();
        CommandReply? reply = await response.Content.ReadFromJsonAsync<CommandReply>();
        if (reply?.Ok != true || reply.Cmd != command.ToString())
            throw new InvalidDataException("ESP32 không xác nhận đúng lệnh điều khiển.");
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
            !status.WifiConnected || status.TimeoutMs < 800 ||
            (status.SpeedSupported && (status.SpeedPercent == null || status.SpeedPercent < 0 || status.SpeedPercent > 100)))
            throw new InvalidDataException("Phản hồi không đúng API trạng thái ESP32.");
        return status;
    }

    public void Dispose() => client.Dispose();

    private sealed class CommandReply
    {
        [JsonPropertyName("ok")] public bool Ok { get; init; }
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
}