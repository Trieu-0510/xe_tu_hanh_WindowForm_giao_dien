/*===========================
  Áp dụng config.yml vào giao diện và lưu thay đổi IP, PWM, camera
=============================*/
namespace XeTuHanh4WD_Nhom11;

public partial class Form1
{
    private AppConfiguration configuration = new();
    private readonly ConfigurationStore configurationStore = new(ConfigurationStore.DefaultPath);
    private bool configurationWritable = true;

    private void LoadApplicationConfiguration()
    {
        try
        {
            bool newFile = !File.Exists(configurationStore.FilePath);
            configuration = configurationStore.LoadOrCreate();
            if (newFile && File.Exists(AddressFile))
            {
                configuration.Connection.Esp32Url = File.ReadAllText(AddressFile).Trim();
                configurationStore.Save(configuration);
            }
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is YamlDotNet.Core.YamlException)
        {
            configuration = new AppConfiguration();
            configurationWritable = false;
            AppendLog("Không đọc được config.yml; dùng giá trị mặc định và giữ nguyên file lỗi: " + ex.Message);
        }
        ApplyConfigurationToControls();
    }

    private void ApplyConfigurationToControls()
    {
        trkPwmSpeed.Minimum = 0;
        trkPwmSpeed.Maximum = 100;
        trkPwmSpeed.Value = configuration.Motor.PwmPercent;
        trkPwmSpeed.Minimum = configuration.Motor.PwmMinPercent;
        trkPwmSpeed.Maximum = configuration.Motor.PwmMaxPercent;
        desiredSpeedPercent = configuration.Motor.PwmPercent;
        lblPwmTitle.Text = $"Tốc độ động cơ (PWM): {trkPwmSpeed.Value}%";
        cameraGate = new SignStabilityGate(configuration.Recognition.StableFrames, configuration.Recognition.StableDurationMs, configuration.Recognition.MissingDetectionGraceMs);
    }

    private void SaveApplicationConfiguration()
    {
        if (!configurationWritable) return;
        try { configurationStore.Save(configuration); }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
        { AppendLog("Không lưu được config.yml: " + ex.Message); }
    }
}