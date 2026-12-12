namespace ServiceDesk.Core.Entities
{
    /// <summary>
    /// Metadata for a file uploaded to a ticket (e.g.. screenshots or log files).
    /// The binary file itself is stored on disk/blob storage rather  than in SQL Server.
    /// </summary>
    public class TicketAttachment
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public Ticket Ticket { get; set; } = null!;

        public string UploadedById { get; set; } = string.Empty;

        //Original filename shown to the user on download
        public string OriginalFileName { get; set; } = string.Empty;

        //Randomize GUID  filename used on disk to prevent path travelsal and name collisions
        public string StoredFileName { get; set; } = string.Empty;

        public string ContentType { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;


    }
}
