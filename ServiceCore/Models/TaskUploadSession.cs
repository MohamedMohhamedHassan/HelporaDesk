using System;
using System.ComponentModel.DataAnnotations;

namespace ServiceCore.Models
{
    /// <summary>
    /// Tracks the lifecycle of a chunked file upload before it is moved
    /// to shared storage (\\FS-SERVER\WData).
    /// </summary>
    public class TaskUploadSession
    {
        /// <summary>Upload session GUID, also the temp folder name.</summary>
        [Key]
        [MaxLength(36)]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        [MaxLength(512)]
        public string FileName { get; set; } = string.Empty;

        /// <summary>Original extension without dot, e.g. "mp4".</summary>
        [MaxLength(20)]
        public string FileExtension { get; set; } = string.Empty;

        public long TotalSize { get; set; }

        public int TotalChunks { get; set; }

        public int ReceivedChunks { get; set; }

        /// <summary>
        /// Uploading → Merging → Moving → Ready | Error | Cancelled
        /// </summary>
        [MaxLength(20)]
        public string Status { get; set; } = "Uploading";

        /// <summary>Absolute path to the temp session folder on the web server.</summary>
        [MaxLength(1024)]
        public string TempPath { get; set; } = string.Empty;

        /// <summary>Absolute UNC path after successful transfer (e.g. \\FS-SERVER\WData\abc.mp4).</summary>
        [MaxLength(1024)]
        public string? FinalPath { get; set; }

        /// <summary>SHA-256 hex of the merged source file (set during transfer).</summary>
        [MaxLength(64)]
        public string? Sha256Source { get; set; }

        /// <summary>SHA-256 hex of the destination file (set after copy, must match source).</summary>
        [MaxLength(64)]
        public string? Sha256Destination { get; set; }

        [MaxLength(500)]
        public string? ErrorMessage { get; set; }

        /// <summary>FK → ProjectTasks</summary>
        public int ProjectTaskId { get; set; }
        public ProjectTask? ProjectTask { get; set; }

        /// <summary>FK → Users (uploader)</summary>
        public int UserId { get; set; }
        public User? User { get; set; }

        public DateTime CreatedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;
        public DateTime? UpdatedAt { get; set; }

        /// <summary>How many transfer retries have been attempted.</summary>
        public int RetryCount { get; set; }
    }
}
