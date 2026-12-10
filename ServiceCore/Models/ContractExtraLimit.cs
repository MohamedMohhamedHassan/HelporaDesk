using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ServiceCore.Models
{
    public class ContractExtraLimit
    {
        public int Id { get; set; }

        public int ContractId { get; set; }
        public Contract? Contract { get; set; }

        // Nullable: if null, applies to Current Subscription.
        // If set, applies to an Old Subscription (ContractRenewal).
        public int? ContractRenewalId { get; set; }
        public ContractRenewal? ContractRenewal { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Details { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [StringLength(10)]
        public string Currency { get; set; } = "EGP";

        public DateTime DateAdded { get; set; } = ServiceCore.Helpers.CairoTime.Now;

        [StringLength(255)]
        public string? InvoiceFileName { get; set; }

        [StringLength(500)]
        public string? InvoiceFilePath { get; set; }

        public long? InvoiceFileSize { get; set; }

        public int? AttachmentId { get; set; }
        public ContractAttachment? Attachment { get; set; }

        public bool IsPaid { get; set; } = false;

        [Column(TypeName = "decimal(18,2)")]
        public decimal? PaidAmount { get; set; }

        public DateTime? PaidDate { get; set; }

        [StringLength(100)]
        public string? PaymentType { get; set; }

        [StringLength(100)]
        public string? PaidReference { get; set; }

        public int? CreatedById { get; set; }
        public User? CreatedBy { get; set; }
    }
}

