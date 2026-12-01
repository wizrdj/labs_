using SaFit.Application.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;

namespace SaFit.Infrastructure.Files;

// Обработка изображений через SixLabors.ImageSharp: размеры, превью, очистка EXIF.
public class ImageSharpProcessor : IImageProcessor
{
    public async Task<ImageDimensions?> IdentifyAsync(Stream content, CancellationToken ct = default)
    {
        try
        {
            content.Position = 0;
            var info = await Image.IdentifyAsync(content, ct);   // читает только заголовок, не декодирует пиксели
            content.Position = 0;
            return new ImageDimensions(info.Width, info.Height, info.Metadata.DecodedImageFormat?.Name ?? "unknown");
        }
        catch (Exception)
        {
            return null;   // не картинка / битый файл
        }
    }

    // Fit: вписать в width×height с сохранением пропорций (ResizeMode.Max), не увеличивая маленькие.
    public async Task<Stream> CreateThumbnailAsync(Stream content, int width, int height, CancellationToken ct = default)
    {
        content.Position = 0;
        using var image = await Image.LoadAsync(content, ct);

        image.Mutate(x => x.AutoOrient().Resize(new ResizeOptions
        {
            Size = new Size(width, height),
            Mode = ResizeMode.Max
        }));
        image.Metadata.ExifProfile = null;   // превью — без метаданных

        var output = new MemoryStream();
        await image.SaveAsync(output, new JpegEncoder { Quality = 85 }, ct);
        output.Position = 0;
        return output;
    }

    // Оригинал: применить ориентацию из EXIF, затем удалить EXIF/IPTC/XMP (там могут быть GPS и модель камеры),
    // JPEG пережать на quality 90. PNG/GIF/WebP — пересохранить в своём формате без метаданных.
    public async Task<Stream> OptimizeAsync(Stream content, string contentType, CancellationToken ct = default)
    {
        content.Position = 0;
        using var image = await Image.LoadAsync(content, ct);

        image.Mutate(x => x.AutoOrient());
        image.Metadata.ExifProfile = null;
        image.Metadata.IptcProfile = null;
        image.Metadata.XmpProfile = null;

        var output = new MemoryStream();
        switch (contentType.ToLowerInvariant())
        {
            case "image/jpeg":
            case "image/jpg":
                await image.SaveAsync(output, new JpegEncoder { Quality = 90 }, ct);
                break;
            case "image/png":
                await image.SaveAsync(output, new PngEncoder(), ct);
                break;
            case "image/gif":
                await image.SaveAsGifAsync(output, ct);
                break;
            case "image/webp":
                await image.SaveAsWebpAsync(output, ct);
                break;
            default:
                await image.SaveAsync(output, new JpegEncoder { Quality = 90 }, ct);
                break;
        }
        output.Position = 0;
        return output;
    }
}
