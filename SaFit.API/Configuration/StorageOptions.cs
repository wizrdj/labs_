namespace SaFit.API.Configuration;

// Options Pattern: настройки хранилища, читаются из секции "Storage" в appsettings.json.
public class StorageOptions
{
    public const string SectionName = "Storage";

    // Папка, куда FileStorageRepository кладёт json-файлы сущностей.
    public string DataDirectory { get; set; } = "data";
}
