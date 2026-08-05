using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NCBA.API.DTOs
{
    public class PostingPaymentsDTO
    {
        public string account_no_or_student_ref { get; set; }=string.Empty;
        public decimal amount { get; set; }
        public string batch_ref { get; set; }=string.Empty;
        public string description { get; set; }=string.Empty;
        public string mode_of_payment { get; set; }=string.Empty;
        public DateTime transaction_date { get; set; }
        public string payee_name { get; set; }=string.Empty;
        public string transaction_reference { get; set; }=string.Empty;
        public string payee_phone_number { get; set; }=string.Empty;
        public string source { get; set; }=string.Empty;
        public Guid id { get; set; } // Our local DB ID to track the result
    }
}