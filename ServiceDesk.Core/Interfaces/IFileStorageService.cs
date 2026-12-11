using ServiceDesk.Core.Common;

namespace ServiceDesk.Core.Interfaces
{

    /// <summary>
    /// Metadata returned after a file attachment is validated and written to private storage.
    /// </summary>
    public record StoredFileResult(
        string StoredFileName,
        string OriginalFileName,
        string ContentType,
        long FileSizeBytes);

    /// <summary>
    /// Abstracts private file storage (outside wwwroot) using plain Streams
    /// so ServiceDesk.Core stays independent of ASP.NET Core web packages.
    /// </summary>
    public interface IFileStorageService
    {
        IReadOnlyCollection<string> AllowedExtensions { get; }
        long MaxFileSizeBytes { get; }

        Task<ServiceResult<StoredFileResult>> SaveFileAsync(
            Stream fileStream,
            string originalFileName,
            string contentType,
            long fileSizeBytes,
            CancellationToken cancellationToken = default);

        Task<Stream?> OpenReadAsync(
            string storedFileName,
            CancellationToken cancellationToken = default);

        Task DeleteFileAsync(
            string storedFileName,
            CancellationToken cancellationToken = default);
    }
}