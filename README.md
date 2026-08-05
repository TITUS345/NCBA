
# NCBA Bank Financial Notification Gateway (.NET 8 & Neon PostgreSQL)

A secure, real-time banking integration gateway built on ASP.NET Core (Web API)
designed to process automated XML/SOAP account-level push notifications natively from the NCBA Bank core network.

---

##  System Architecture & Workflow

This gateway acts as a secure listener perimeter between the banking network and internal accounting ledgers.
When a transaction clears at the bank, NCBA calls this API over a secure transport line.


The gateway enforces a hardened three-layer security protocol
before allowing any transactional data ingestion to ensure zero data tampering or spoofing.

---

## Key Technical Staging Features

* **XML/SOAP Ingestion Parsing:** Configured with custom serialization properties to process alternate-casing tags natively without data binding dropouts.
* **Cryptographic Ingestion Engine:** Reconstructs field strings in strict sequential order to validate SHA-256 signatures, converting lowercase hex strings directly to Base64 tokens.
* **Database-Level Idempotency Guard:** Implements unique indexing on banking Transaction IDs to prevent duplicate data mapping or double-entry loops.
* **Encapsulated Configuration Security:** Keeps production access tokens completely decoupled from repository branches using local environment variables (`.env`).

---

##  Project Directory Structure

```text
D:\NCBA\NCBA.API\
│
├── Controllers\
│   └── GatewayController.cs      # Main bank listener & test simulation routes
├── Data\
│   └── NotificationDbContext.cs  # Entity Framework Core Npgsql registry database map
├── DTOs\
│   └── PaymentNotificationDto.cs # Decoupled application audit mapping structures
├── Infrastructure\
│   └── NcbaSoapEnvelope.cs       # Multi-case XML SOAP node transformation contracts
├── Models\
│   └── PaymentNotificationModel.cs # Clean database ledger scheme definitions
├── Security\
│   └── NcbaCryptoEngine.cs       # SHA-256 Hex-Base64 verification logic engine
├── .env                          # Local infrastructure credential store (Gitignored)
├── .gitignore                    # Prevents tracking of environment parameters
└── Program.cs                    # Server bootstrap orchestrator (Npgsql XML formatters)
```

---

##  Local Installation & Deployment Setup

### 1. Prerequisites
* Install [.NET 8.0 SDK](https://microsoft.com)
* Install [PostgreSQL Local Client](https://postgresql.org) or set up a cloud account with [Neon DB](https://neon.tech)

### 2. Set Up Environment Variables
Create a file named `.env` in the root folder (`D:\NCBA\NCBA.API\.env`) and configure your connection strings:

```env
NCBA_EXPECTED_USER=Abc123!@#
NCBA_EXPECTED_PASSWORD=Abc123!@#
NCBA_SECRET_KEY=z#YUNq5b

# Formatted connection string for Neon Serverless PostgreSQL DB
CONNECTION_STRING="Host=your-neon-pooler-url.neon.tech;Database=neondb;Username=neondb_owner;Password=your_password;Port=5432;SSL Mode=Require;Trust Server Certificate=true"
```

### 3. Restore Packages and Update Database Schema
Open your terminal panel and run these commands to install components and push table definitions onto your Neon database:

```bash
# Add required PostgreSQL Entity Framework driver
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 8.0.4
dotnet add package DotNetEnv

# Apply database migration schema live to Neon Cloud
dotnet ef migrations add InitialNeonSetup
dotnet ef database update
```

### 4. Boot Up the Server Node
```bash
dotnet run
```
The application will spin up and start listening for webhooks on your local port: `http://localhost:5038`

---

## Interactive Client Presentation Workflow

To demonstrate the gateway to project stakeholders without affecting production data pipelines, use the built-in presentation routing layout:

### Step A: Generate the Test Payload
1. Open your browser to the Swagger UI page: `http://localhost:5038/swagger/index.html`
2. Navigate to **`POST /api/v1/gateway/test-listener`**.
3. Input any text values suggested by the client (e.g., set `<transAmount>` to `15000.00` or change the `<transID>` reference string).
4. Hit **Execute**. The system will intercept the values, run the cryptographic hash formula, and output a complete XML request body layout straight into your running VS Code terminal window panel.

### Step B: Run Ingestion In Front of the Client
1. Highlight and copy the full XML code block directly from your terminal console.
2. Scroll to the production route: **`POST /api/v1/gateway/listener`**.
3. Paste the entire block inside the request body text pane and click **Execute**.
4. Show the client the `200 OK` success acknowledgment response.
5. Open a new browser tab to **`GET /api/v1/gateway/logs`** to show them the freshly appended row stored inside your **Neon PostgreSQL cloud dashboard**,
    proving that sensitive authorization keys (`User` and `Password`) were automatically filtered out to ensure complete standard security compliance.

   ### local server publish
   cd PublishedSite=  dotnet publish -c Release -o D:\NCBA\PublishedSite

## XML BODY TO USE while testing the notification endpoint or the hashval generator endpoint
<!-- <?xml version="1.0" encoding="UTF-8"?>
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/">
    <soapenv:Header/>
    <soapenv:Body>
        <NCBAPaymentNotificationRequest>
            <User>NCBAGateway#</User>
            <Password>NCBAPassword#</Password>
            <HashVal>ZjIyMmI2MDdhYjU2ZmZkNTI2MjcwMTg2MTM3ZTI0MmYwOWFhOGE3YWNkN2Y5OWI2Zjk5OGEzZmJkYWFmNzU1NA==</HashVal>
            <TransType>PAYMENT</TransType>
            <TransID>TRN-45</TransID>
            <TransTime>2607241200</TransTime>
            <TransAmount>1000</TransAmount>
            <AccountNr>123456789</AccountNr>
            <Narrative>Test payment</Narrative>
            <PhoneNr>254700000000</PhoneNr>
            <CustomerName>John Doe</CustomerName>
            <Status>SUCCESS</Status>
            <FtCrNarration>Payment received</FtCrNarration>
        </NCBAPaymentNotificationRequest>
    </soapenv:Body>
</soapenv:Envelope> -->

