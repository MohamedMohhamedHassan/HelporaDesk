using System;

namespace ServiceCore.Models
{
    public class ContractPaymentTransaction
    {
        public int ContractId { get; set; }
        public string ContractName { get; set; } = string.Empty;
        public string ContractNumber { get; set; } = string.Empty;
        public string? VendorName { get; set; }
        public string TransactionType { get; set; } = string.Empty; // "Renewal Subscription", "Extra Subscription", "Contract Installment", "Initial Subscription"
        public string Title { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "EGP";
        public decimal EgpAmount { get; set; }
        public string Status { get; set; } = "Pending"; // "Paid", "Pending", "Overdue"
        public string? PaymentType { get; set; } // "Visa", "Mastercard", "Cash", "Bank Transfer", etc.
        public string? Reference { get; set; }
        public int? AttachmentId { get; set; }
        public string? InvoiceFileName { get; set; }
    }
}
