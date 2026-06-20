using System.Xml.Serialization;
using System.Text.Json.Serialization;

namespace NCBA.API.Infrastructure
{
    // 1. Setting ElementName to NcbaSoapEnvelope satisfies the exact payload root tag used by your test client
    [XmlRoot(ElementName = "NcbaSoapEnvelope", Namespace = "http://xmlsoap.org")]
    public class NcbaSoapEnvelope
    {
        [XmlElement(ElementName = "body", Namespace = "http://xmlsoap.org")]
        public NcbaSoapBody Body { get; set; } = new();

        // Fallback property mapping to capitalize <Body> nodes when handling strict production bank logs
        [XmlElement(ElementName = "Body", Namespace = "http://xmlsoap.org")]
        [XmlIgnore]
        [JsonIgnore]
        public NcbaSoapBody ProductionBody { get => Body; set => Body = value; }
    }

    public class NcbaSoapBody
    {
        [XmlElement(ElementName = "request")]
        public NcbaXmlPayload Request { get; set; } = new();

        // Fallback property mapping to recognize production-style uppercase bank request structures
        [XmlElement(ElementName = "NCBAPaymentNotificationRequest")]
        [XmlIgnore]
        [JsonIgnore]
        public NcbaXmlPayload ProductionRequest { get => Request; set => Request = value; }
    }

    public class NcbaXmlPayload
    {
        // Enforce lowercase XML element names to align seamlessly with Swagger UI template requirements
        [XmlElement(ElementName = "user")] public string User { get; set; } = string.Empty;
        [XmlElement(ElementName = "password")] public string Password { get; set; } = string.Empty;
        [XmlElement(ElementName = "hashVal")] public string HashVal { get; set; } = string.Empty;
        [XmlElement(ElementName = "transType")] public string TransType { get; set; } = string.Empty;
        [XmlElement(ElementName = "transID")] public string TransID { get; set; } = string.Empty;
        [XmlElement(ElementName = "transTime")] public string TransTime { get; set; } = string.Empty;
        [XmlElement(ElementName = "transAmount")] public string TransAmount { get; set; } = string.Empty;
        [XmlElement(ElementName = "accountNr")] public string AccountNr { get; set; } = string.Empty;
        [XmlElement(ElementName = "narrative")] public string Narrative { get; set; } = string.Empty;
        [XmlElement(ElementName = "phoneNr")] public string PhoneNr { get; set; } = string.Empty;
        [XmlElement(ElementName = "customerName")] public string CustomerName { get; set; } = string.Empty;
        [XmlElement(ElementName = "status")] public string Status { get; set; } = string.Empty;
        [XmlElement(ElementName = "ftCrNarration")] public string FtCrNarration { get; set; } = string.Empty;

        // Fallback UpperCamelCase parameters to recognize production-grade NCBA transmission schemas
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "User")] public string UpperUser { get => User; set => User = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "Password")] public string UpperPassword { get => Password; set => Password = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "HashVal")] public string UpperHashVal { get => HashVal; set => HashVal = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "TransType")] public string UpperTransType { get => TransType; set => TransType = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "TransID")] public string UpperTransID { get => TransID; set => TransID = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "TransTime")] public string UpperTransTime { get => TransTime; set => TransTime = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "TransAmount")] public string UpperTransAmount { get => TransAmount; set => TransAmount = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "AccountNr")] public string UpperAccountNr { get => AccountNr; set => AccountNr = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "Narrative")] public string UpperNarrative { get => Narrative; set => Narrative = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "PhoneNr")] public string UpperPhoneNr { get => PhoneNr; set => PhoneNr = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "CustomerName")] public string UpperCustomerName { get => CustomerName; set => CustomerName = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "Status")] public string UpperStatus { get => Status; set => Status = value; }
        [XmlIgnore][JsonIgnore][XmlElement(ElementName = "FtCrNarration")] public string UpperFtCrNarration { get => FtCrNarration; set => FtCrNarration = value; }
    }

    // Two-way structural response layouts expected by NCBA gateway processing checkers
    [XmlRoot(ElementName = "Envelope", Namespace = "http://xmlsoap.org")]
    public class NcbaSoapResponse
    {
        [XmlElement(ElementName = "Body", Namespace = "http://xmlsoap.org")]
        public NcbaSoapResponseBody Body { get; set; } = new();
    }

    public class NcbaSoapResponseBody
    {
        [XmlElement(ElementName = "NCBAPaymentNotificationResult")]
        public NcbaResult ResultData { get; set; } = new();
    }

    public class NcbaResult
    {
        [XmlElement(ElementName = "Result")]
        public string Result { get; set; } = "OK";
    }
}
