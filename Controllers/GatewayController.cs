using System;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NCBA.API.Data;
using NCBA.API.DTOs;
using NCBA.API.Infrastructure;
using NCBA.API.Models;
using NCBA.API.Security;

namespace NCBA.API.Controllers
{
    [ApiController]
    [Route("api/v1/tgateway")]
    public class GatewayController : ControllerBase
    {
        private readonly NotificationDbContext _context;

        // Inject the Entity Framework Neon DB Context via Dependency Injection
        public GatewayController(NotificationDbContext context)
        {
            _context = context;
        }


        /// Real-time Financial Notification Gateway Endpoint Listener.
        /// Processes XML/SOAP requests natively from NCBA Bank.
        /// api/v1/tgateway/NCBA-Notification
        /// https://4529-102-208-164-188.ngrok-free.app/api/v1/tgateway/NCBA-Notification
        [HttpPost("NCBA-Notification")]
        [Consumes("text/xml", "application/xml")]
        [Produces("text/xml")]
        public async Task<IActionResult> ReceiveBankNotification([FromBody] NcbaSoapEnvelope soapEnvelope)
        {
            // Extract the inner XML request payload body dynamically mapped by metadata bindings
            var rawData = soapEnvelope?.Body?.Request;
            if (rawData == null)
            {
                return BuildSoapResponse("FAIL: Empty or malformed SOAP envelope structure.");
            }

            // 1. Fetch system keys from the local secure environment storage (.env)
            string expectedUser = Environment.GetEnvironmentVariable("NCBA_EXPECTED_USER") ?? "";
            string expectedPass = Environment.GetEnvironmentVariable("NCBA_EXPECTED_PASSWORD") ?? "";
            string secretKey = Environment.GetEnvironmentVariable("NCBA_SECRET_KEY") ?? "";

            // 2. Validate Application-Level Credentials
            if (rawData.User != expectedUser || rawData.Password != expectedPass)
            {
                return BuildSoapResponse("FAIL: Invalid security application credentials provided.");
            }

            // 3. Execute Custom Hash Integrity Cryptographic Calculations (SHA-256 to Base64)
            bool isHashValid = NcbaCryptoEngine.VerifyTransactionIntegrity(rawData, secretKey);
            if (!isHashValid)
            {
                return BuildSoapResponse("FAIL: Cryptographic hash validation check mismatch.");
            }

            // 4. Safely parse and convert string values into strongly typed data formats
            decimal parsedAmount = decimal.TryParse(rawData.TransAmount, out var amt) ? amt : 0.00m;

            // First parse the raw string text token from the bank
            DateTime parsedTime = DateTime.TryParseExact(rawData.TransTime, "yyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) ? dt : DateTime.UtcNow;

            // CRUCIAL POSTGRES FIX: Explicitly specify DateTimeKind.Utc to prevent Npgsql conversion errors
            DateTime utcTransTime = DateTime.SpecifyKind(parsedTime, DateTimeKind.Utc);

            // 5. Map XML raw strings directly into  application DTO structure for safe handling
            var cleanDto = new PaymentNotificationDto
            {
                User = rawData.User,
                Password = rawData.Password,
                HashVal = rawData.HashVal,
                TransType = rawData.TransType,
                TransID = rawData.TransID,
                AccountNr = rawData.AccountNr,
                Narrative = rawData.Narrative,
                PhoneNr = rawData.PhoneNr,
                CustomerName = rawData.CustomerName,
                Status = rawData.Status,
                FtCrNarration = rawData.FtCrNarration,
                TransAmount = parsedAmount,
                TransTime = utcTransTime,
                ReceivedAt = DateTime.UtcNow,
                RawXml = $"System trace logs: Processed transaction entry {rawData.TransID}"
            };

            try
            {
                // 6. Idempotency Check: Verify against Neon DB to catch duplicate transaction entries
                bool transactionExists = await _context.PaymentNotifications
                    .AnyAsync(n => n.TransID == cleanDto.TransID);

                if (transactionExists)
                {
                    // Return "OK" to stop the bank's automated retry loop, but don't duplicate ledger data
                    return BuildSoapResponse("OK: Duplicate Notification");
                }

                // 7. Map the Clean DTO straight to the final Database Model (Secrets are filtered out)
                var databaseRecord = new PaymentNotificationModel
                {
                    User = string.Empty,     // Filter out from database storage for protection
                    Password = string.Empty, // Filter out from database storage for protection
                    HashVal = cleanDto.HashVal,
                    TransType = cleanDto.TransType,
                    TransID = cleanDto.TransID,
                    TransTime = cleanDto.TransTime, // Securely formatted with proper DateTimeKind constraints
                    TransAmount = cleanDto.TransAmount,
                    AccountNr = cleanDto.AccountNr,
                    Narrative = cleanDto.Narrative,
                    PhoneNr = cleanDto.PhoneNr,
                    CustomerName = cleanDto.CustomerName,
                    Status = cleanDto.Status,
                    FtCrNarration = cleanDto.FtCrNarration
                };

                // 8. Persist Transaction Data into the Neon PostgreSQL instance
                _context.PaymentNotifications.Add(databaseRecord);
                await _context.SaveChangesAsync();

                Console.WriteLine($" Transaction {cleanDto.TransID} successfully written to Neon DB for {cleanDto.CustomerName} ({cleanDto.TransAmount} KES).");
            }
            catch (Exception ex)
            {
                //System.Console.WriteLine(ex);
                return BuildSoapResponse("FAIL:Internal server error");
            }

            // 9. Return Two-Way Acknowledgment XML response to the banking core gateway
            return BuildSoapResponse("OK");
        }

        // Helper framework generating clean structural compliant responses matching specifications
        private static ContentResult BuildSoapResponse(string result)
        {
            var response = new NcbaSoapResponse
            {
                Body = new NcbaSoapResponseBody
                {
                    ResultData = new NcbaResult
                    {
                        Result = result
                    }
                }
            };

            var serializer = new XmlSerializer(typeof(NcbaSoapResponse));

            var namespaces = new XmlSerializerNamespaces();

            namespaces.Add("soapenv", "http://schemas.xmlsoap.org/soap/envelope/");

            var settings = new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = false,
                OmitXmlDeclaration = true
            };

            using var stringWriter = new Utf8StringWriter();

            using (var writer = XmlWriter.Create(stringWriter, settings))
            {
                serializer.Serialize(writer, response, namespaces);
            }

            return new ContentResult
            {
                StatusCode = 200,
                ContentType = "text/xml",
                Content = stringWriter.ToString()
            };
        }

        public sealed class Utf8StringWriter : StringWriter
        {
            public override Encoding Encoding => Encoding.UTF8;
        }

        /// AUDIT & SYNC UTILITY: Displays transaction notifications logged inside the database.
        /// Supports optional query filtering so external integration workers can pull only new items.
        /// ROUTE: GET /api/v1/gateway/logs?status=Pending
        /// ROUTE: GET /api/v1/tgateway/logs
        /// ngrok= https://3e7f-102-208-164-188.ngrok-free.app/api/v1/tgateway/logs
        /// 
        // [HttpGet("logs")]
        // [Produces("application/json")]
        // public async Task<IActionResult> GetAllLoggedTransactions([FromQuery] string? status)
        // {
        //     try
        //     {
        //         // Create a base query mapping onto  Neon PostgreSQL context
        //         var query = _context.PaymentNotifications.AsNoTracking();

        //         // If a status filter is passed (like "Pending" or "Success"), apply it to the database search
        //         if (!string.IsNullOrWhiteSpace(status))
        //         {
        //             // Safely parse the incoming text string into the strict C# data Enum structure
        //             if (Enum.TryParse<BcSyncStatus>(status, true, out var parsedStatus))
        //             {
        //                 query = query.Where(n => n.BcSyncStatus == parsedStatus);
        //             }
        //             else
        //             {
        //                 return BadRequest(new { success = false, message = $"Invalid status parameter filter value: '{status}'." });
        //             }
        //         }

        //         // Execute the pull, sorting records so the oldest entries clear out first
        //         var logs = await query
        //             .OrderBy(n => n.Id)
        //             .ToListAsync();

        //         return Ok(logs);
        //     }
        //     catch (Exception ex)
        //     {

        //         return StatusCode(500, new { success = false, error = ex.Message });
        //     }
        // }


        /// XML SIGNATURE GENERATOR: Key in transaction data using the standard XML structure.
        /// It concatenates fields, computes the exact hashVal, logs the complete XML to the terminal (DEV),
        /// and returns ONLY the raw copy-pasteable hashVal string token in the response window (PROD/IIS).
        /// api/v1/tgateway/NCBA-Notification-hashVal-generator
        ///ngrok= https://4529-102-208-164-188.ngrok-free.app/api/v1/tgateway/NCBA-Notification-hashVal-generator

        [HttpPost("NCBA-Notification-hashVal-generator")]
        [Consumes("text/xml", "application/xml")]
        [Produces("text/xml")]
        public IActionResult GenerateHashFromXmlFields([FromBody] NcbaSoapEnvelope soapEnvelope)
        {
            // Extract the fields directly from your incoming test XML body payload
            var rawData = soapEnvelope?.Body?.Request;
            if (rawData == null)
            {
                return BuildSoapResponse("FAIL: Empty or malformed SOAP envelope structure.");
            }

            // 1. Fetch system keys from the local secure environment storage (.env)
            string expectedUser = Environment.GetEnvironmentVariable("NCBA_EXPECTED_USER") ?? "Abc123!@#";
            string expectedPass = Environment.GetEnvironmentVariable("NCBA_EXPECTED_PASSWORD") ?? "Abc123!@#";
            string secretKey = Environment.GetEnvironmentVariable("NCBA_SECRET_KEY") ?? "z#YUNq5b";

            // 2. Reconstruct the strict concatenated string sequence mandated by the bank manual
            string rawConcatenatedString = string.Concat(
                secretKey,
                rawData.TransType ?? string.Empty,
                rawData.TransID ?? string.Empty,
                rawData.TransTime ?? string.Empty,
                rawData.TransAmount ?? string.Empty,
                rawData.AccountNr ?? string.Empty,
                rawData.Narrative ?? string.Empty,
                rawData.PhoneNr ?? string.Empty,
                rawData.CustomerName ?? string.Empty,
                rawData.Status ?? string.Empty
            );

            // 3. Compute the precise SHA256-Hex-Base64 hash string signature
            System.Text.StringBuilder hexBuilder = new System.Text.StringBuilder();
            using (System.Security.Cryptography.SHA256 sha256 = System.Security.Cryptography.SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawConcatenatedString));
                foreach (byte b in hashBytes)
                {
                    hexBuilder.Append(b.ToString("x2")); // Lowercase hex conversion matching page 10
                }
            }
            string calculatedBase64Hash = Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes(hexBuilder.ToString()));

            // 4. Build a spaced, multi-line readable XML block specifically formatted for Terminal Console Logging (DEV)
            string terminalXmlPayload = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
            <soapenv:Envelope xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/"">
                <soapenv:Header/>
                <soapenv:Body>
                    <NCBAPaymentNotificationRequest>
                        <User>{expectedUser}</User>
                        <Password>{expectedPass}</Password>
                        <HashVal>{calculatedBase64Hash}</HashVal>
                        <TransType>{rawData.TransType}</TransType>
                        <TransID>{rawData.TransID}</TransID>
                        <TransTime>{rawData.TransTime}</TransTime>
                        <TransAmount>{rawData.TransAmount}</TransAmount>
                        <AccountNr>{rawData.AccountNr}</AccountNr>
                        <Narrative>{rawData.Narrative}</Narrative>
                        <PhoneNr>{rawData.PhoneNr}</PhoneNr>
                        <CustomerName>{rawData.CustomerName}</CustomerName>
                        <Status>{rawData.Status}</Status>
                        <FtCrNarration>{rawData.FtCrNarration}</FtCrNarration>
                    </NCBAPaymentNotificationRequest>
                </soapenv:Body>
            </soapenv:Envelope>";

            // 5. DEVELOPMENT LOGGING: Console log all structural diagnostics straight onto your active local terminal
            Console.WriteLine("\n=======  LIVE PRESENTATION HASH GENERATION =======");
            Console.WriteLine($" Target TransID Reference : {rawData.TransID}");
            Console.WriteLine($" Concatenation Input Text : {rawConcatenatedString}");
            Console.WriteLine($" Computed HashVal Token   : {calculatedBase64Hash}");
            Console.WriteLine("\n PRE-PAIRED XML TEMPLATE (FOR LOCAL DOTNET RUN ENVIRONMENT):\n");
            Console.WriteLine(terminalXmlPayload);
            Console.WriteLine("=====================================================\n");

            // 6. PRODUCTION LOGGING: Returns strictly the clean computed token for easy copying inside Swagger / Postman
            return BuildSoapResponse(calculatedBase64Hash);
        }



        /// EXTERNAL ERP INTERFACE: Receives explicit state metrics from the external BC app environment.
        /// Handles automated retry increments, success locks, and 5-attempt failure email alerts.
        /// ROUTE: PUT /api/v1/gateway/logs/{transId}/sync-status

        // [HttpPut("logs/{transId}/sync-status")]
        // [Consumes("application/json")]
        // [Produces("application/json")]
        // public async Task<IActionResult> UpdateBusinessCentralSyncStatus(string transId, [FromBody] BcSyncUpdateDto updateDto)
        // {
        //     try
        //     {
        //         var transaction = await _context.PaymentNotifications.FirstOrDefaultAsync(n => n.TransID == transId);
        //         if (transaction == null)
        //         {
        //             return NotFound(new { success = false, message = "Transaction reference not found." });
        //         }

        //         if (transaction.BcSyncStatus == BcSyncStatus.Success)
        //         {
        //             return BadRequest(new { success = false, message = "Security Lockout: Already synced." });
        //         }

        //         transaction.BcRetryCount = updateDto.CurrentAttempt;
        //         transaction.BcLastError = updateDto.LastError;

        //         if (updateDto.Status == BcSyncStatus.Success)
        //         {
        //             transaction.BcSyncStatus = BcSyncStatus.Success;
        //             transaction.BcLastError = "Voucher successfully cleared and posted to General Ledger.";
        //         }
        //         else if (updateDto.Status == BcSyncStatus.Processing)
        //         {
        //             transaction.BcSyncStatus = BcSyncStatus.Processing;
        //         }
        //         else if (updateDto.Status == BcSyncStatus.Failed)
        //         {
        //             if (transaction.BcRetryCount >= 5)
        //             {
        //                 transaction.BcSyncStatus = BcSyncStatus.Failed;
        //                 Console.WriteLine($"\n= CRITICAL EMAIL ALERT =======================\nExternal App Given Up on Ref ID: {transaction.TransID}\n=================================\n");
        //             }
        //             else
        //             {
        //                 transaction.BcSyncStatus = BcSyncStatus.Pending;
        //             }
        //         }

        //         transaction.UpdatedAt = DateTime.UtcNow;
        //         _context.PaymentNotifications.Update(transaction);
        //         await _context.SaveChangesAsync();

        //         return Ok(new { success = true, recordedRetryCount = transaction.BcRetryCount });
        //     }
        //     catch (Exception ex)
        //     {
        //         return StatusCode(500, new { success = false, error = ex.Message });
        //     }
        // }






    }
}


