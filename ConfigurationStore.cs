/*===========================
  Đọc/lưu YAML bằng YamlDotNet; ghi file tạm trước khi thay cấu hình đang có
=============================*/
using System.Text;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace XeTuHanh4WD_Nhom12;

public sealed class ConfigurationStore
{
    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "config.yml");
    public string FilePath { get; }
    private static readonly IDeserializer Reader = new DeserializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance).WithDuplicateKeyChecking().Build();
    private static readonly ISerializer Writer = new SerializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance).Build();

    public ConfigurationStore(string path) => FilePath = Path.GetFullPath(path);

    public AppConfiguration LoadOrCreate()
    {
        if (!File.Exists(FilePath))
        {
            var defaults = new AppConfiguration();
            Save(defaults);
            return defaults;
        }
        AppConfiguration result = Reader.Deserialize<AppConfiguration>(File.ReadAllText(FilePath, Encoding.UTF8))
            ?? throw new InvalidDataException("config.yml đang trống.");
        result.Validate();
        return result;
    }

    public void Save(AppConfiguration configuration)
    {
        configuration.Validate();
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string temporary = FilePath + ".tmp";
        string yaml = "# Cau hinh WinForms. Sua file roi khoi dong lai ung dung.\n" + Writer.Serialize(configuration);
        File.WriteAllText(temporary, yaml, new UTF8Encoding(false));
        File.Move(temporary, FilePath, true);
    }
}