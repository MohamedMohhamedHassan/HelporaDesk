using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ServiceCore.Models
{
    public class ContractRenewal
    {
        public int Id { get; set; }

        public int ContractId { get; set; }
        public Contract? Contract { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Details { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PreviousTotalCost { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal NewTotalCost { get; set; }

        [StringLength(10)]
        public string Currency { get; set; } = "EGP";

        public DateTime PreviousStartDate { get; set; }
        public DateTime PreviousEndDate { get; set; }

        public DateTime NewStartDate { get; set; }
        public DateTime NewEndDate { get; set; }

        public DateTime? NewRenewalDate { get; set; }

        [StringLength(255)]
        public string? InvoiceFileName { get; set; }

        [StringLength(500)]
        public string? InvoiceFilePath { get; set; }

        public long? InvoiceFileSize { get; set; }

        public int? AttachmentId { get; set; }
        public ContractAttachment? Attachment { get; set; }

        public int? RenewedById { get; set; }
        public User? RenewedBy { get; set; }

        public DateTime RenewedAt { get; set; } = ServiceCore.Helpers.CairoTime.Now;

        public bool IsPaid { get; set; } = false;

        [Column(TypeName = "decimal(18,2)")]
        public decimal PaidAmount { get; set; } = 0;

        public DateTime? PaidDate { get; set; }

        [StringLength(100)]
        public string? PaidReference { get; set; }

        [StringLength(100)]
        public string? PaymentType { get; set; }

        public ICollection<ContractExtraLimit> ExtraLimits { get; set; } = new List<ContractExtraLimit>();
    }
}

