namespace NCBA.API.DTOs
{
   public class PaymentNotificationDto
   {
      //     public int Id { get; set; } // Primary key

      public string User { get; set; } = string.Empty;
      public string Password { get; set; } = string.Empty;
      public string HashVal { get; set; } = string.Empty;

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


      // Audit fields
      public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
      public string RawXml { get; set; } = string.Empty;
      // Store full SOAP body for compliance
   }

}

