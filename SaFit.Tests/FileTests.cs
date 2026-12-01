using AutoMapper;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SaFit.API.Files;
using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Application.Interfaces;
using SaFit.Application.Mapping;
using SaFit.Application.Services;
using SaFit.Domain;
using SaFit.Infrastructure.Files;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;

namespace SaFit.Tests;

// Генерация тестовых файлов в памяти — настоящие PNG/JPEG, а не заглушки.
internal static class TestFiles
{
    public static byte[] Png(int w = 300, int h = 200)
    {
        using var img = new Image<Rgba32>(w, h, new Rgba32(200, 30, 60));
        using var ms = new MemoryStream();
        img.SaveAsPng(ms);
        return ms.ToArray();
    }

    public static byte[] JpegWithExif()
    {
        using var img = new Image<Rgba32>(640, 480, new Rgba32(10, 120, 200));
        img.Metadata.ExifProfile = new ExifProfile();
        img.Metadata.ExifProfile.SetValue(ExifTag.Make, "SecretCamera");
        img.Metadata.ExifProfile.SetValue(ExifTag.Model, "Model-X");
        using var ms = new MemoryStream();
        img.Save(ms, new JpegEncoder { Quality = 95 });
        return ms.ToArray();
    }

    public static byte[] Pdf() => "%PDF-1.4\n% test document\n"u8.ToArray();

    public static FileUploadRequest Request(byte[] bytes, string name, string contentType) =>
        new(new MemoryStream(bytes), name, contentType, bytes.Length);
}

public class FileValidatorTests
{
    private static readonly FileStorageOptions Options = new() { MaxFileSizeMb = 1 };

    [Fact]
    public void Real_png_passes()
    {
        var png = TestFiles.Png();
        FileValidator.Validate("photo.png", "image/png", png.Length, png.AsSpan(0, 16), Options).Should().BeEmpty();
    }

    [Fact]
    public void Pdf_renamed_to_jpg_is_caught_by_magic_bytes()
    {
        var pdf = TestFiles.Pdf();
        var errors = FileValidator.Validate("photo.jpg", "image/jpeg", pdf.Length, pdf, Options);
        errors.Should().Contain(e => e.Contains("magic bytes"));
    }

    [Theory]
    [InlineData("../../appsettings.json")]
    [InlineData("..\\secret.png")]
    [InlineData("dir/photo.png")]
    public void Path_traversal_in_name_is_rejected(string name)
    {
        FileValidator.ValidateName(name).Should().NotBeEmpty();
    }

    [Fact]
    public void Too_big_and_forbidden_extension_are_rejected()
    {
        var png = TestFiles.Png();
        FileValidator.Validate("a.png", "image/png", 2 * 1024 * 1024, png, Options).Should().Contain(e => e.Contains("больше"));
        FileValidator.Validate("a.exe", "application/octet-stream", 10, new byte[] { 0x4D, 0x5A }, Options)
            .Should().Contain(e => e.Contains("не разрешено"));
    }

    [Fact]
    public void Content_type_mismatch_is_rejected()
    {
        var png = TestFiles.Png();
        FileValidator.Validate("a.png", "application/pdf", png.Length, png, Options).Should().Contain(e => e.Contains("Content-Type"));
    }
}

public class RangeParserTests
{
    [Theory]
    [InlineData("bytes=0-99", 1000, 0, 99)]
    [InlineData("bytes=900-", 1000, 900, 999)]
    [InlineData("bytes=-100", 1000, 900, 999)]
    [InlineData("bytes=950-5000", 1000, 950, 999)]   // конец обрезается до размера файла
    public void Valid_ranges(string header, long total, long expStart, long expEnd)
    {
        RangeParser.TryParse(header, total, out var s, out var e).Should().BeTrue();
        s.Should().Be(expStart);
        e.Should().Be(expEnd);
    }

    [Theory]
    [InlineData("bytes=2000-")]   // начало за концом файла → 416
    [InlineData("bytes=50-10")]   // конец раньше начала
    [InlineData("items=0-10")]    // не bytes
    public void Invalid_ranges(string header)
    {
        RangeParser.TryParse(header, 1000, out _, out _).Should().BeFalse();
    }
}

public class LocalFileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "***REMOVED***-test-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    [Fact]
    public async Task Save_then_read_roundtrip()
    {
        var storage = new LocalFileStorage(_root);
        await storage.SaveAsync("2026/12/01/a.bin", new MemoryStream(new byte[] { 1, 2, 3 }));

        await using var s = await storage.OpenReadAsync("2026/12/01/a.bin");
        var buf = new byte[3];
        await s.ReadExactlyAsync(buf);
        buf.Should().Equal(1, 2, 3);
    }

    [Theory]
    [InlineData("../outside.txt")]
    [InlineData("a/../../outside.txt")]
    [InlineData("/etc/passwd")]
    public async Task Paths_outside_root_are_forbidden(string path)
    {
        var storage = new LocalFileStorage(_root);
        var act = async () => await storage.SaveAsync(path, new MemoryStream(new byte[] { 1 }));
        await act.Should().ThrowAsync<ForbiddenAccessException>();
    }
}

public class FileServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "***REMOVED***-files-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    private FileService Sut(SqliteTestDb db, ICurrentUser user, int maxMb = 5) =>
        new(db.Context, new LocalFileStorage(_root), new ImageSharpProcessor(), user,
            Microsoft.Extensions.Options.Options.Create(new FileStorageOptions { MaxFileSizeMb = maxMb, MaxFilesPerBatch = 3 }),
            NullLogger<FileService>.Instance);

    private string Abs(string rel) => Path.Combine(_root, rel);

    [Fact]
    public async Task Upload_png_stores_file_metadata_dimensions_and_thumbnails()
    {
        using var db = new SqliteTestDb();
        var dto = await Sut(db, FakeCurrentUser.Den()).UploadAsync(TestFiles.Request(TestFiles.Png(300, 200), "look.png", "image/png"), false, null);

        var meta = await db.Context.Files.FindAsync(dto.Id);
        meta!.UploadedBy.Should().Be(SqliteTestDb.DenId);
        meta.OriginalFileName.Should().Be("look.png");
        meta.FileName.Should().NotBe("look.png");                        // своё безопасное имя
        meta.Path.Should().MatchRegex(@"^\d{4}/\d{2}/\d{2}/");           // структура по дате
        meta.Hash.Should().HaveLength(64);
        meta.Width.Should().Be(300);
        meta.Height.Should().Be(200);
        File.Exists(Abs(meta.Path)).Should().BeTrue();
        File.Exists(Abs(meta.ThumbnailPath("small"))).Should().BeTrue();
        File.Exists(Abs(meta.ThumbnailPath("medium"))).Should().BeTrue();
        dto.ThumbnailUrl.Should().Contain("/thumbnail");
    }

    [Fact]
    public async Task Upload_removes_exif_from_jpeg()
    {
        using var db = new SqliteTestDb();
        var dto = await Sut(db, FakeCurrentUser.Den()).UploadAsync(TestFiles.Request(TestFiles.JpegWithExif(), "cam.jpg", "image/jpeg"), true, null);
        var meta = await db.Context.Files.FindAsync(dto.Id);

        using var stored = await Image.LoadAsync(Abs(meta!.Path));
        stored.Metadata.ExifProfile.Should().BeNull();   // модель камеры, GPS и т.п. удалены
    }

    [Fact]
    public async Task Fake_extension_is_rejected_and_nothing_saved()
    {
        using var db = new SqliteTestDb();
        var act = async () => await Sut(db, FakeCurrentUser.Den()).UploadAsync(TestFiles.Request(TestFiles.Pdf(), "photo.jpg", "image/jpeg"), false, null);

        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
        db.Context.Files.Count().Should().Be(0);
        (Directory.Exists(_root) ? Directory.GetFiles(_root, "*", SearchOption.AllDirectories) : Array.Empty<string>()).Should().BeEmpty();
    }

    [Fact]
    public async Task Upload_multiple_is_all_or_nothing()
    {
        using var db = new SqliteTestDb();
        var files = new List<FileUploadRequest>
        {
            TestFiles.Request(TestFiles.Png(), "a.png", "image/png"),
            TestFiles.Request(TestFiles.Pdf(), "b.png", "image/png"),   // подделка
        };

        var act = async () => await Sut(db, FakeCurrentUser.Den()).UploadMultipleAsync(files, false);

        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
        db.Context.Files.Count().Should().Be(0);   // первый, валидный, тоже не сохранился
    }

    [Fact]
    public async Task Upload_multiple_respects_count_limit()
    {
        using var db = new SqliteTestDb();
        var files = Enumerable.Range(0, 4).Select(i => TestFiles.Request(TestFiles.Pdf(), $"{i}.pdf", "application/pdf")).ToList();

        var act = async () => await Sut(db, FakeCurrentUser.Den()).UploadMultipleAsync(files, false);
        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
    }

    [Fact]
    public async Task Private_file_is_visible_to_owner_and_admin_only_public_to_all()
    {
        using var db = new SqliteTestDb();
        // Разный контент — иначе сработает дедупликация по хешу и это будет один файл.
        var priv = await Sut(db, FakeCurrentUser.Admin()).UploadAsync(TestFiles.Request(TestFiles.Pdf(), "secret.pdf", "application/pdf"), false, null);
        var pub = await Sut(db, FakeCurrentUser.Admin()).UploadAsync(TestFiles.Request(TestFiles.Png(), "open.png", "image/png"), true, null);

        var den = Sut(db, FakeCurrentUser.Den());
        var act = async () => await den.GetInfoAsync(priv.Id);
        await act.Should().ThrowAsync<ForbiddenAccessException>();
        (await den.GetInfoAsync(pub.Id)).Should().NotBeNull();
    }

    [Fact]
    public async Task Download_increments_counter()
    {
        using var db = new SqliteTestDb();
        var svc = Sut(db, FakeCurrentUser.Den());
        var dto = await svc.UploadAsync(TestFiles.Request(TestFiles.Pdf(), "doc.pdf", "application/pdf"), false, null);

        await (await svc.OpenAsync(dto.Id, countDownload: true)).Content.DisposeAsync();
        await (await svc.OpenAsync(dto.Id, countDownload: true)).Content.DisposeAsync();

        (await db.Context.Files.FindAsync(dto.Id))!.DownloadCount.Should().Be(2);
    }

    [Fact]
    public async Task Expired_file_is_not_downloadable()
    {
        using var db = new SqliteTestDb();
        var svc = Sut(db, FakeCurrentUser.Den());
        var dto = await svc.UploadAsync(TestFiles.Request(TestFiles.Pdf(), "tmp.pdf", "application/pdf"), false, DateTime.UtcNow.AddMinutes(-1));

        var act = async () => await svc.OpenAsync(dto.Id, countDownload: true);
        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task Delete_by_stranger_is_forbidden_owner_delete_removes_from_disk()
    {
        using var db = new SqliteTestDb();
        var dto = await Sut(db, FakeCurrentUser.Admin()).UploadAsync(TestFiles.Request(TestFiles.Png(), "a.png", "image/png"), true, null);
        var path = (await db.Context.Files.FindAsync(dto.Id))!.Path;

        var act = async () => await Sut(db, FakeCurrentUser.Den()).DeleteAsync(dto.Id);
        await act.Should().ThrowAsync<ForbiddenAccessException>();

        await Sut(db, FakeCurrentUser.Admin()).DeleteAsync(dto.Id);
        File.Exists(Abs(path)).Should().BeFalse();
        db.Context.Files.Count().Should().Be(0);   // soft delete + query filter
    }

    [Fact]
    public async Task Paged_list_shows_only_own_files_and_filters_by_kind()
    {
        using var db = new SqliteTestDb();
        await Sut(db, FakeCurrentUser.Den()).UploadAsync(TestFiles.Request(TestFiles.Png(), "mine.png", "image/png"), false, null);
        await Sut(db, FakeCurrentUser.Den()).UploadAsync(TestFiles.Request(TestFiles.Pdf(), "mine.pdf", "application/pdf"), false, null);
        await Sut(db, FakeCurrentUser.Admin()).UploadAsync(TestFiles.Request(TestFiles.Png(), "admin.png", "image/png"), false, null);

        var den = Sut(db, FakeCurrentUser.Den());
        (await den.GetPagedAsync(new FileQueryParameters())).TotalCount.Should().Be(2);
        (await den.GetPagedAsync(new FileQueryParameters { Kind = "image" })).TotalCount.Should().Be(1);
        (await Sut(db, FakeCurrentUser.Admin()).GetPagedAsync(new FileQueryParameters())).TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task Chunked_upload_assembles_file_after_last_chunk()
    {
        using var db = new SqliteTestDb();
        var svc = Sut(db, FakeCurrentUser.Den());
        var png = TestFiles.Png(120, 80);
        var third = png.Length / 3;
        var parts = new[] { png[..third], png[third..(2 * third)], png[(2 * third)..] };

        // части приходят не по порядку — собираются всё равно по индексу
        var r1 = await svc.UploadChunkAsync(TestFiles.Request(parts[2], "blob", "application/octet-stream"), "up-1", 2, 3, "big.png");
        var r2 = await svc.UploadChunkAsync(TestFiles.Request(parts[0], "blob", "application/octet-stream"), "up-1", 0, 3, "big.png");
        r1.Completed.Should().BeFalse();
        r2.ReceivedChunks.Should().Be(2);

        var r3 = await svc.UploadChunkAsync(TestFiles.Request(parts[1], "blob", "application/octet-stream"), "up-1", 1, 3, "big.png");

        r3.Completed.Should().BeTrue();
        r3.File!.Width.Should().Be(120);
        Directory.Exists(Abs($"_chunks/{SqliteTestDb.DenId}/up-1")).Should().BeFalse();   // временные части убраны
    }

    [Fact]
    public async Task Same_content_uploaded_twice_is_deduplicated_for_one_user()
    {
        using var db = new SqliteTestDb();
        var svc = Sut(db, FakeCurrentUser.Den());
        var bytes = TestFiles.Png(150, 100);

        var first = await svc.UploadAsync(TestFiles.Request(bytes, "a.png", "image/png"), false, null);
        var second = await svc.UploadAsync(TestFiles.Request(bytes, "b.png", "image/png"), false, null);

        second.Id.Should().Be(first.Id);                 // вернулась та же запись
        db.Context.Files.Count().Should().Be(1);         // копия на диск/в БД не создана
    }

    [Fact]
    public async Task Same_content_from_different_users_is_not_deduplicated()
    {
        using var db = new SqliteTestDb();
        var bytes = TestFiles.Png(150, 100);

        var den = await Sut(db, FakeCurrentUser.Den()).UploadAsync(TestFiles.Request(bytes, "a.png", "image/png"), false, null);
        var admin = await Sut(db, FakeCurrentUser.Admin()).UploadAsync(TestFiles.Request(bytes, "a.png", "image/png"), false, null);

        admin.Id.Should().NotBe(den.Id);                 // у каждого пользователя своя запись (иначе 403 при скачивании)
        db.Context.Files.Count().Should().Be(2);
    }

    [Fact]
    public async Task Chunk_progress_reports_total_and_percent()
    {
        using var db = new SqliteTestDb();
        var svc = Sut(db, FakeCurrentUser.Den());
        var png = TestFiles.Png(120, 80);
        var third = png.Length / 3;

        await svc.UploadChunkAsync(TestFiles.Request(png[..third], "blob", "application/octet-stream"), "up-9", 0, 3, "big.png");

        var progress = await svc.GetChunkProgressAsync("up-9");
        progress.TotalChunks.Should().Be(3);
        progress.ReceivedChunks.Should().Be(1);
        progress.Progress.Should().BeApproximately(33.3, 0.1);
        progress.Completed.Should().BeFalse();
    }

    [Fact]
    public async Task Thumbnail_is_generated_on_the_fly_if_missing()
    {
        using var db = new SqliteTestDb();
        var svc = Sut(db, FakeCurrentUser.Den());
        var dto = await svc.UploadAsync(TestFiles.Request(TestFiles.Png(1200, 900), "big.png", "image/png"), false, null);
        var meta = (await db.Context.Files.FindAsync(dto.Id))!;
        File.Delete(Abs(meta.ThumbnailPath("medium")));

        await using var thumb = (await svc.OpenThumbnailAsync(dto.Id, "medium")).Content;
        using var img = await Image.LoadAsync(thumb);

        img.Width.Should().BeLessThanOrEqualTo(800);
        img.Height.Should().BeLessThanOrEqualTo(600);
        File.Exists(Abs(meta.ThumbnailPath("medium"))).Should().BeTrue();   // и сохранён на будущее
    }
}

public class GalleryServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "***REMOVED***-gallery-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    private static IMapper Mapper() =>
        new MapperConfiguration(cfg => cfg.AddMaps(typeof(WardrobeItemProfile).Assembly), new LoggerFactory()).CreateMapper();

    private (GalleryService Gallery, FileService Files) Sut(SqliteTestDb db, ICurrentUser user)
    {
        var options = Microsoft.Extensions.Options.Options.Create(new FileStorageOptions());
        var files = new FileService(db.Context, new LocalFileStorage(_root), new ImageSharpProcessor(), user, options, NullLogger<FileService>.Instance);
        return (new GalleryService(db.Context, user, files, Mapper(), options), files);
    }

    [Fact]
    public async Task Attach_own_images_and_list_in_order()
    {
        using var db = new SqliteTestDb();
        var (gallery, files) = Sut(db, FakeCurrentUser.Den());
        var outfit = new Outfit(SqliteTestDb.DenId, null, "лук");
        db.Context.Outfits.Add(outfit);
        await db.Context.SaveChangesAsync();

        // Разные размеры → разный контент → два разных файла (иначе дедуп по хешу вернёт один).
        var a = await files.UploadAsync(TestFiles.Request(TestFiles.Png(300, 200), "a.png", "image/png"), false, null);
        var b = await files.UploadAsync(TestFiles.Request(TestFiles.Png(120, 80), "b.png", "image/png"), false, null);

        await gallery.AttachToOutfitAsync(outfit.Id, new AttachImageDto { FileId = b.Id, Order = 2 });
        await gallery.AttachToOutfitAsync(outfit.Id, new AttachImageDto { FileId = a.Id, Order = 1 });

        var images = await gallery.GetOutfitImagesAsync(outfit.Id);
        images.Select(i => i.FileId).Should().ContainInOrder(a.Id, b.Id);
        images.Should().OnlyContain(i => i.ThumbnailUrl != null);
    }

    [Fact]
    public async Task Cannot_attach_foreign_file()
    {
        using var db = new SqliteTestDb();
        var (_, adminFiles) = Sut(db, FakeCurrentUser.Admin());
        var adminFile = await adminFiles.UploadAsync(TestFiles.Request(TestFiles.Png(), "x.png", "image/png"), true, null);

        var (gallery, _) = Sut(db, FakeCurrentUser.Den());
        var outfit = new Outfit(SqliteTestDb.DenId, null, "лук");
        db.Context.Outfits.Add(outfit);
        await db.Context.SaveChangesAsync();

        var act = async () => await gallery.AttachToOutfitAsync(outfit.Id, new AttachImageDto { FileId = adminFile.Id });
        await act.Should().ThrowAsync<ForbiddenAccessException>();
    }

    [Fact]
    public async Task Set_wardrobe_photo_links_file_and_returns_thumbnail_url()
    {
        using var db = new SqliteTestDb();
        var (gallery, files) = Sut(db, FakeCurrentUser.Den());
        var item = new WardrobeItem(SqliteTestDb.DenId, "x", "red", Category.Top, Season.Summer, Formality.Casual);
        db.Context.WardrobeItems.Add(item);
        await db.Context.SaveChangesAsync();
        var photo = await files.UploadAsync(TestFiles.Request(TestFiles.Png(), "shirt.png", "image/png"), false, null);

        var dto = await gallery.SetWardrobePhotoAsync(item.Id, photo.Id);

        dto.PhotoFileId.Should().Be(photo.Id);
        dto.PhotoThumbnailUrl.Should().Contain(photo.Id.ToString());
    }
}
