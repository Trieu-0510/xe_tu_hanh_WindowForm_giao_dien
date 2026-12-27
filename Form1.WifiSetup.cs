using System.Drawing;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Windows.Forms;

namespace XeTuHanh4WD_Nhom11;

public partial class Form1
{
    private async Task ConfigureVehicleWifiAsync()
    {
        using var client = new HttpClient(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false })
        {
            BaseAddress = new Uri("http://192.168.4.1/"),
            Timeout = TimeSpan.FromSeconds(4)
        };
        AppendLog("Xe đang quét Wi-Fi gần đó...");
        string[] networks = await ScanVehicleWifiAsync(client);
        if (closing) return;
        using var dialog = new Form
        {
            Text = "Chọn Wi-Fi cho xe", ClientSize = new Size(390, 145),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false
        };
        using var ssid = new ComboBox { Left = 16, Top = 16, Width = 358, AccessibleName = "Tên Wi-Fi" };
        ssid.Items.AddRange(networks);
        if (networks.Length > 0) ssid.SelectedIndex = 0;
        using var password = new TextBox
        {
            Left = 16, Top = 54, Width = 358, UseSystemPasswordChar = true, PlaceholderText = "Mật khẩu Wi-Fi"
        };
        using var connect = new Button
        {
            Left = 250, Top = 100, Width = 124, Text = "Kết nối xe", DialogResult = DialogResult.OK
        };
        dialog.Controls.AddRange([ssid, password, connect]);
        dialog.AcceptButton = connect;
        if (dialog.ShowDialog(this) != DialogResult.OK || closing) return;
        if (Encoding.UTF8.GetByteCount(ssid.Text) is < 1 or > 32 ||
            Encoding.UTF8.GetByteCount(password.Text) is < 8 or > 63)
        {
            AppendLog("Tên Wi-Fi hoặc mật khẩu không hợp lệ. Bấm TÌM XE để chọn lại.");
            return;
        }

        using var details = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["ssid"] = ssid.Text, ["password"] = password.Text
        });
        using var response = await client.PostAsync("wifi", details);
        response.EnsureSuccessStatusCode();
        AppendLog($"Xe đang thử vào Wi-Fi {ssid.Text}. Chờ xe báo kết quả...");
        await ReadWifiSetupResultAsync(client, ssid.Text);
    }

    private async Task ReadWifiSetupResultAsync(HttpClient client, string ssid)
    {
        for (int attempt = 0; attempt < 12 && !closing; attempt++)
        {
            await Task.Delay(1500);
            if (closing) return;
            try
            {
                using var response = await client.GetAsync("wifi/result");
                if (response.StatusCode == HttpStatusCode.Accepted) continue;
                if (response.StatusCode == HttpStatusCode.Conflict)
                {
                    AppendLog($"Xe chưa vào được {ssid}. Kiểm tra mật khẩu rồi bấm TÌM XE để thử lại.");
                    return;
                }
                response.EnsureSuccessStatusCode();
                string text = (await response.Content.ReadAsStringAsync()).Trim();
                if (IPAddress.TryParse(text, out var address) &&
                    address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
                    !address.Equals(IPAddress.Any))
                {
                    SaveVehicleAddress($"http://{address}/");
                    AppendLog($"Xe đã vào {ssid} với IP {address}. Chuyển laptop sang {ssid} rồi bấm Kết nối xe.");
                    return;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                // The setup link may briefly drop when the ESP32 changes Wi-Fi channel.
            }
        }
        if (!closing)
            AppendLog("Chưa nhận được kết quả từ xe. Nếu Wi-Fi cài đặt đã tắt, chuyển laptop sang mạng vừa chọn và bấm TÌM XE.");
    }

    private static async Task<string[]> ScanVehicleWifiAsync(HttpClient client)
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            using var response = await client.GetAsync("wifi/networks");
            response.EnsureSuccessStatusCode();
            if (response.StatusCode == HttpStatusCode.Accepted)
            {
                await Task.Delay(500);
                continue;
            }
            string result = await response.Content.ReadAsStringAsync();
            return result.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => Encoding.UTF8.GetString(Convert.FromHexString(line.Trim())))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.Ordinal).Order().ToArray();
        }
        throw new TimeoutException("Xe chưa quét xong Wi-Fi. Hãy bấm TÌM XE để thử lại.");
    }
}