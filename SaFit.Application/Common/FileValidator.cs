namespace SaFit.Application.Common;

// Проверки загружаемого файла: размер, whitelist расширений, имя, magic bytes.
// Возвращает список ошибок — пустой список значит «можно сохранять».
public static class FileValidator
{
    // Сигнатуры форматов — первые байты файла. Расширение и Content-Type клиент может подделать,
    // а эти байты — то, что реально лежит в файле.
    private static readonly Dictionary<string, byte[][]> MagicBytes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"]  = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
        [".jpeg"] = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
        [".png"]  = new[] { new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A } },
        [".gif"]  = new[] { "GIF87a"u8.ToArray(), "GIF89a"u8.ToArray() },
        [".webp"] = new[] { "RIFF"u8.ToArray() },            // RIFF....WEBP — проверяем RIFF + "WEBP" на смещении 8
        [".pdf"]  = new[] { "%PDF"u8.ToArray() },
        [".doc"]  = new[] { new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 } },   // OLE2
        [".xls"]  = new[] { new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 } },
        [".docx"] = new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } },                            // ZIP (OOXML)
        [".xlsx"] = new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } },
    };

    private static readonly Dictionary<string, string> ExpectedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png",
        [".gif"] = "image/gif", [".webp"] = "image/webp", [".pdf"] = "application/pdf",
        [".doc"] = "application/msword",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xls"] = "application/vnd.ms-excel",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    };

    public const int HeaderLength = 16;   // сколько байт нужно прочитать для проверки сигнатуры

    public static List<string> ValidateName(string fileName)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(fileName)) { errors.Add("Имя файла пустое."); return errors; }
        if (fileName.Length > 255) errors.Add("Имя файла длиннее 255 символов.");
        if (fileName.Contains("..") || fileName.Contains('/') || fileName.Contains('\\'))
            errors.Add("Имя файла содержит путь (path traversal).");          // ../../appsettings.json
        if (fileName.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0 || fileName.Any(char.IsControl))
            errors.Add("Имя файла содержит запрещённые символы.");
        return errors;
    }

    public static List<string> Validate(string fileName, string contentType, long length, ReadOnlySpan<byte> header, FileStorageOptions options)
    {
        var errors = ValidateName(fileName);
        if (errors.Count > 0) return errors;

        if (length <= 0) errors.Add("Файл пустой.");
        if (length > options.MaxFileSizeBytes) errors.Add($"Файл больше {options.MaxFileSizeMb} MB.");

        var ext = System.IO.Path.GetExtension(fileName).ToLowerInvariant();
        if (!options.AllowedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
        {
            errors.Add($"Расширение {ext} не разрешено.");
            return errors;   // дальше проверять нечего
        }

        if (!MatchesMagicBytes(ext, header))
            errors.Add("Содержимое файла не соответствует расширению (проверка magic bytes).");

        if (ExpectedContentTypes.TryGetValue(ext, out var expected) &&
            !string.Equals(contentType, expected, StringComparison.OrdinalIgnoreCase) &&
            !(ext == ".jpg" && contentType.Equals("image/jpg", StringComparison.OrdinalIgnoreCase)))
            errors.Add($"Content-Type {contentType} не соответствует расширению {ext}.");

        return errors;
    }

    public static bool MatchesMagicBytes(string extension, ReadOnlySpan<byte> header)
    {
        if (!MagicBytes.TryGetValue(extension, out var signatures)) return false;
        foreach (var sig in signatures)
        {
            if (header.Length < sig.Length) continue;
            if (header[..sig.Length].SequenceEqual(sig))
            {
                // WebP: RIFF <size> WEBP
                if (extension.Equals(".webp", StringComparison.OrdinalIgnoreCase))
                    return header.Length >= 12 && header.Slice(8, 4).SequenceEqual("WEBP"u8);
                return true;
            }
        }
        return false;
    }

    public static bool IsImageExtension(string extension) =>
        extension.ToLowerInvariant() is ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp";
}
