using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace XeTuHanh4WD_Nhom11;

// Network discovery is separate from the HTTP command protocol.
public sealed partial class VehicleHttpService
{
    internal static async Task<string?> FindLanVehicleAsync(string? savedAddress, int requestTimeoutMs)
    {
        foreach (string address in new[] { savedAddress, "http://xetuhanh-nhom11.local/" }
            .OfType<string>().Where(url => url.Length != 0).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                using var probe = new VehicleHttpService(address, requestTimeoutMs: requestTimeoutMs);
                if ((await probe.GetStatusAsync()).WifiConnected) return address;
            }
            catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or TaskCanceledException
                or InvalidDataException or ArgumentException or System.Text.Json.JsonException)
            {
                // The saved address may belong to a network the vehicle has left.
            }
        }
        return null;
    }

    internal static IPAddress? GetVehicleNetworkAddress()
    {
        return GetActiveLocalIpv4Addresses().Find(ip =>
        {
            byte[] bytes = ip.GetAddressBytes();
            return bytes[0] == 192 && bytes[1] == 168 && bytes[2] == 4 && bytes[3] is > 1 and < 255;
        });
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
}
