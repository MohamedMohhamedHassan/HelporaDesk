using System;

namespace ServiceCore.Models
{
    public class Attachment
    {
        public int Id { get; set; }
        public string? FileName { get; set; }

        /// <summary>
        /// Relative web path (/uploads/...) for legacy files, or
        /// an absolute path under configured shared storage for files stored via the new pipeline.
        /// </summary>
        public string? FilePath { get; set; }

        /// <summary>File size in bytes. 0 for legacy records.</summary>
        public long FileSize { get; set; }

        /// <summary>
        /// Ready (default / legacy), Uploading, Merging, Moving, Error
        /// </summary>
        public string Status { get; set; } = "Ready";

        /// <summary>
        /// Links to the upload session while the file is in transit.
        /// NULL once the file has reached shared storage (Status = Ready).
        /// </summary>
        public string? UploadSessionId { get; set; }

        public DateTime UploadedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;

        public int ProjectTaskId { get; set; }
        public ProjectTask? ProjectTask { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }
    }
}
