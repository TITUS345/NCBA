using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NCBA.API.DTOs
{
    public class PostedPaymentDTO
    {
        public Guid id { get; set; } // Changed to Guid to match PostingPaymentsDTO.id

        public string? erp_ref { get; set; }
        public DateTime? erp_date { get; set; }
        public string? reason { get; set; }
    }
}