using SaFit.Application.Common;
using SaFit.Application.DTOs;
using SaFit.Domain;

namespace SaFit.Application.Interfaces;

public record FileDownload(FileMetadata Metadata, Stream Content);

public interface IFileService
{
    Task<FileMetadataDto> UploadAsync(FileUploadRequest file, bool isPublic, DateTime? expiresAt, CancellationToken ct = default);
    Task<List<FileMetadataDto>> UploadMultipleAsync(IReadOnlyList<FileUploadRequest> files, bool isPublic, CancellationToken ct = default);

    Task<PagedResult<FileMetadataDto>> GetPagedAsync(FileQueryParameters query, CancellationToken ct = default);
    Task<FileMetadataDto?> GetInfoAsync(Guid id, CancellationToken ct = default);

    // Открывает файл на чтение с проверкой прав и срока. countDownload — инкрементировать DownloadCount.
    Task<FileDownload> OpenAsync(Guid id, bool countDownload, CancellationToken ct = default);
    Task<FileDownload> OpenThumbnailAsync(Guid id, string size, CancellationToken ct = default);

    Task DeleteAsync(Guid id, CancellationToken ct = default);

    Task<ChunkUploadResultDto> UploadChunkAsync(FileUploadRequest chunk, string uploadId, int chunkIndex, int totalChunks, string fileName, CancellationToken ct = default);
    Task<ChunkUploadResultDto> GetChunkProgressAsync(string uploadId, CancellationToken ct = default);

    FileMetadataDto ToDto(FileMetadata file);
}
