using System;
using System.Globalization;
using System.Threading.Tasks;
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
    [Route("api/v1/gateway")]
    public class GatewayController : ControllerBase
    {
        private readonly NotificationDbContext _context;

        // Inject the Entity Framework Neon DB Context via Dependency Injection
        public GatewayController(NotificationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Real-time Financial Notification Gateway Endpoint Listener.
        /// Processes XML/SOAP requests natively from NCBA Bank.
        /// </summary>
        [HttpPost("listener")]
        [Consumes("text/xml", "application/xml")]
        [Produces("text/xml")]
        public async Task<IActionResult> ReceiveBankNotification([FromBody] NcbaSoapEnvelope soapEnvelope)
        {
            // Extract the inner XML request payload body dynamically mapped by metadata bindings
            var rawData = soapEnvelope?.Body?.Request;
            if (rawData == null)
            {
                return BadRequest(BuildSoapResponse("FAIL: Empty or malformed SOAP envelope structure."));
            }

            // 1. Fetch system keys from the local secure environment storage (.env)
            string expectedUser = Environment.GetEnvironmentVariable("NCBA_EXPECTED_USER") ?? "";
            string expectedPass = Environment.GetEnvironmentVariable("NCBA_EXPECTED_PASSWORD") ?? "";
            string secretKey = Environment.GetEnvironmentVariable("NCBA_SECRET_KEY") ?? "";

            // 2. Validate Application-Level Credentials
            if (rawData.User != expectedUser || rawData.Password != expectedPass)
            {
                return Unauthorized(BuildSoapResponse("FAIL: Invalid security application credentials provided."));
            }

            // 3. Execute Custom Hash Integrity Cryptographic Calculations (SHA-256 to Base64)
            bool isHashValid = NcbaCryptoEngine.VerifyTransactionIntegrity(rawData, secretKey);
            if (!isHashValid)
            {
                return BadRequest(BuildSoapResponse("FAIL: Cryptographic hash validation check mismatch."));
            }

            // 4. Safely parse and convert string values into strongly typed data formats
            decimal parsedAmount = decimal.TryParse(rawData.TransAmount, out var amt) ? amt : 0.00m;

            // First parse the raw string text token from the bank
            DateTime parsedTime = DateTime.TryParseExact(rawData.TransTime, "yyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) ? dt : DateTime.UtcNow;

            // CRUCIAL POSTGRES FIX: Explicitly specify DateTimeKind.Utc to prevent Npgsql conversion errors
            DateTime utcTransTime = DateTime.SpecifyKind(parsedTime, DateTimeKind.Utc);

            // 5. Map XML raw strings directly into your application DTO structure for safe handling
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
                    return Ok(BuildSoapResponse("OK: Duplicate Notification Ignored Safely."));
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

                // 8. Persist Transaction Data into your Neon PostgreSQL instance
                _context.PaymentNotifications.Add(databaseRecord);
                await _context.SaveChangesAsync();

                Console.WriteLine($" Transaction {cleanDto.TransID} successfully written to Neon DB for {cleanDto.CustomerName} ({cleanDto.TransAmount} KES).");
            }
            catch (Exception ex)
            {
                // Internal database failure logging logic
                Console.WriteLine($" Critical Error saving notification payload to Neon DB: {ex.Message}");
                return StatusCode(500, BuildSoapResponse("FAIL: Core database storage processing exception occurred."));
            }

            // 9. Return Two-Way Acknowledgment XML response to the banking core gateway
            return Ok(BuildSoapResponse("OK"));
        }

        // Helper framework generating clean structural compliant responses matching specifications
        private static NcbaSoapResponse BuildSoapResponse(string responseStatusText)
        {
            return new NcbaSoapResponse
            {
                Body = new NcbaSoapResponseBody
                {
                    ResultData = new NcbaResult { Result = responseStatusText }
                }
            };
        }





        /// ROUTE: GET /api/v1/gateway/logs
        [HttpGet("logs")]
        [Produces("application/json")] // Output database array records in standard clean JSON format
        public async Task<IActionResult> GetAllLoggedTransactions()
        {
            try
            {
                // Query Neon to pull the entire table, sorted with newest entries first
                var logs = await _context.PaymentNotifications
                    .AsNoTracking()
                    .OrderByDescending(n => n.Id)
                    .ToListAsync();

                return Ok(logs);
            }
            catch (Exception ex)
            {
                Console.WriteLine($" Error retrieving transaction logs: {ex.Message}");
                return StatusCode(500, new { success = false, message = "Could not fetch database records." });
            }
        }

        /// <summary>
        /// XML SIGNATURE GENERATOR: Key in transaction data using the standard XML structure.
        /// It concatenates your fields, reuses your cryptographic formulas, and prints a complete, 
        /// ready-to-use XML block in your terminal with the correct hashVal already inserted.
        /// </summary>
        [HttpPost("test-listener")]
        [Consumes("text/xml", "application/xml")]
        [Produces("text/xml")]
        public IActionResult GenerateHashFromXmlFields([FromBody] NcbaSoapEnvelope soapEnvelope)
        {
            // Extract the fields directly from your incoming test XML body payload
            var rawData = soapEnvelope?.Body?.Request;
            if (rawData == null)
            {
                return BadRequest(BuildSoapResponse("FAIL: Empty or malformed SOAP envelope structure."));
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

            // 4. Build a perfectly paired production-ready XML string block using the exact values sent
            string productionReadyXmlPayload = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
            <NcbaSoapEnvelope xmlns=""http://xmlsoap.org"">
                <body>
                    <request>
                        <user>{expectedUser}</user>
                        <password>{expectedPass}</password>
                        <hashVal>{calculatedBase64Hash}</hashVal>
                        <transType>{rawData.TransType}</transType>
                        <transID>{rawData.TransID}</transID>
                        <transTime>{rawData.TransTime}</transTime>
                        <transAmount>{rawData.TransAmount}</transAmount>
                        <accountNr>{rawData.AccountNr}</accountNr>
                        <narrative>{rawData.Narrative}</narrative>
                        <phoneNr>{rawData.PhoneNr}</phoneNr>
                        <customerName>{rawData.CustomerName}</customerName>
                        <status>{rawData.Status}</status>
                        <ftCrNarration>{rawData.FtCrNarration}</ftCrNarration>
                    </request>
                </body>
            </NcbaSoapEnvelope>";

            // 5. Console log all structural diagnostics straight onto the running VS Code terminal window panel
            Console.WriteLine("\n=======  LIVE PRESENTATION HASH GENERATION =======");
            Console.WriteLine($" Target TransID Reference : {rawData.TransID}");
            Console.WriteLine($" Concatenation Input Text : {rawConcatenatedString}");
            Console.WriteLine($" Computed HashVal Token   : {calculatedBase64Hash}");
            Console.WriteLine("\nCOPY THIS COMPLETE XML BLOCK FOR YOUR PRODUCTION TEST LISTENER:\n");
            Console.WriteLine(productionReadyXmlPayload);
            Console.WriteLine("=====================================================\n");

            // 6. Return a clean confirmation text string inside the XML response envelope
            string successfulResponseText = $"SUCCESS: Hash computed for ID [{rawData.TransID}]. Copy the compiled XML from your VS Code terminal window.";
            return Ok(BuildSoapResponse(successfulResponseText));
        }




    }
}
