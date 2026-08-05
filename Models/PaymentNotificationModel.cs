namespace NCBA.API.Models
{
    public class PaymentNotificationModel
    {
        public int Id { get; set; }
        // Credentials (validated against env/config, not stored in DB)
        public string User { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        // Security fields
        public string HashVal { get; set; } = string.Empty;
        // Transaction fields
        public string TransType { get; set; } = string.Empty;
        public string TransID { get; set; } = string.Empty;
        public DateTime TransTime { get; set; }
        public decimal TransAmount { get; set; }
        public string AccountNr { get; set; } = string.Empty;
        public string Narrative { get; set; } = string.Empty;
        public string PhoneNr { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string FtCrNarration { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // BUSINESS CENTRAL (BC) OUTBOX AUDIT FIELDS        
        // public BcSyncStatus BcSyncStatus { get; set; } = BcSyncStatus.Pending;
        public Guid PostingRequestId { get; set; } = Guid.NewGuid();
        public string? ErpRef { get; set; }
        public DateTime? ErpDate { get; set; }
        public int BcRetryCount { get; set; } = 0;
        public string BcLastError { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    }

}

