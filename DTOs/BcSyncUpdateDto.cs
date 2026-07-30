using NCBA.API.Models;

namespace NCBA.API.DTOs
{
    public class BcSyncUpdateDto
    {
        // Acceptable JSON values matching Enum: "Pending", "Processing", "Success", "Failed"
        public BcSyncStatus Status { get; set; }

        // Stores the error string if Business Central rejects the posting
        public string LastError { get; set; } = string.Empty;

        public int CurrentAttempt { get; set; }
    }
}
