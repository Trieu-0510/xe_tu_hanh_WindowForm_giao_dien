using System.Text.Json.Serialization;

namespace XeTuHanh4WD_Nhom11;

// JSON contract shared with the ESP32 status endpoint.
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
