using ServiceDesk.Core.Common;
using ServiceDesk.Core.Interfaces;

namespace ServiceDesk.Infrastructure.Services
{

    /// <summary>
    /// Saves ticket attachments to a private folder outside wwwroot using randomized
    /// GUID filenames so uploaded files cannot be guessed or accessed anonymously.
    /// </summary>
    public class LocalFileStorageService : IFileStorageService
    {
        private readonly string _uploadsRootPath;

        private static readonly HashSet<string> PermittedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".gif",
            ".pdf", ".txt", ".log",
            ".docx", ".xlsx", ".csv"
        };

        public IReadOnlyCollection<string> AllowedExtensions => PermittedExtensions;

        // 5 MB maximum upload size per attachment
        public long MaxFileSizeBytes => 5 * 1024 * 1024;

        public LocalFileStorageService(string uploadsRootPath)
        {
            _uploadsRootPath = uploadsRootPath;
            Directory.CreateDirectory(_uploadsRootPath);
        }

        public async Task<ServiceResult<StoredFileResult>> SaveFileAsync(
            Stream fileStream,
            string originalFileName,
            string contentType,
            long fileSizeBytes,
            CancellationToken cancellationToken = default)
        {
            if (fileSizeBytes <= 0)
            {
                return ServiceResult<StoredFileResult>.Fail("Uploaded file is empty.");
            }

            if (fileSizeBytes > MaxFileSizeBytes)
            {
                return ServiceResult<StoredFileResult>.Fail("File exceeds the 5 MB maximum upload limit.");
            }

            // Strip any directory paths supplied by the browser
            var safeOriginalName = Path.GetFileName(originalFileName);
            var extension = Path.GetExtension(safeOriginalName);

            if (string.IsNullOrWhiteSpace(extension) || !PermittedExtensions.Contains(extension))
            {
                return ServiceResult<StoredFileResult>.Fail(
                    $"File type '{extension}' is not allowed. Permitted types: {string.Join(", ", PermittedExtensions)}.");
            }

            // Generate a random GUID filename to prevent overwrites and path-traversal issues
            var storedFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            var fullPath = Path.Combine(_uploadsRootPath, storedFileName);

            await using var destination = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true);

            await fileStream.CopyToAsync(destination, cancellationToken);

            var safeContentType = string.IsNullOrWhiteSpace(contentType)
                ? "application/octet-stream"
                : contentType;

            return ServiceResult<StoredFileResult>.Ok(
                new StoredFileResult(storedFileName, safeOriginalName, safeContentType, fileSizeBytes));
        }

        public Task<Stream?> OpenReadAsync(
            string storedFileName,
            CancellationToken cancellationToken = default)
        {
            // Prevent path traversal by forcing filename-only resolution
            var safeFileName = Path.GetFileName(storedFileName);
            var fullPath = Path.Combine(_uploadsRootPath, safeFileName);

            if (!File.Exists(fullPath))
            {
                return Task.FromResult<Stream?>(null);
            }

            Stream stream = new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                useAsync: true);

            return Task.FromResult<Stream?>(stream);
        }

        public Task DeleteFileAsync(
            string storedFileName,
            CancellationToken cancellationToken = default)
        {
            var safeFileName = Path.GetFileName(storedFileName);
            var fullPath = Path.Combine(_uploadsRootPath, safeFileName);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            return Task.CompletedTask;
        }
    }
}