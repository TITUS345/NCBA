using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NCBA.API.Data;
using NCBA.API.DTOs;
using NCBA.API.Models;

namespace NCBA.API.Services
{
    public class PostingService : BackgroundService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<PostingService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _postingUrl;
        private readonly TimeSpan _interval;
        private readonly int _batchSize;
        private readonly int _maxRetries;
        private readonly bool _postingEnabled;
        private int _isRunning;

        public PostingService(
            IServiceProvider services,
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory,
            ILogger<PostingService> logger)
        {
            _services = services;
            _logger = logger;
            _httpClientFactory = httpClientFactory;

            _postingUrl = configuration.GetValue<string>("BC_ENDPOINT")
                ?? configuration.GetValue<string>("postingUrl")
                ?? Environment.GetEnvironmentVariable("BC_ENDPOINT")
                ?? string.Empty;

            _interval = TimeSpan.FromSeconds(configuration.GetValue<double?>("postingIntervalInSeconds") ?? 10);
            _batchSize = configuration.GetValue<int?>("maxPostedTransactions") ?? 50;
            _maxRetries = configuration.GetValue<int?>("postingMaxRetries") ?? 5;
            _postingEnabled = configuration.GetValue<bool?>("postingEnabled") ?? true;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (string.IsNullOrWhiteSpace(_postingUrl))
            {
                _logger.LogWarning("NCBA PostingService is disabled because postingUrl is not configured.");
                return;
            }

            _logger.LogInformation("NCBA PostingService started. Interval={IntervalSeconds}s BatchSize={BatchSize} MaxRetries={MaxRetries} PostingEnabled={PostingEnabled}",
                _interval.TotalSeconds, _batchSize, _maxRetries, _postingEnabled);

            while (!stoppingToken.IsCancellationRequested)
            {
                if (!_postingEnabled)
                {
                    _logger.LogDebug("NCBA PostingService is disabled by configuration.");
                }
                else
                {
                    try
                    {
                        await ProcessPendingNotificationsAsync(stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Unexpected error while processing NCBA posting batch.");
                    }
                }

                await Task.Delay(_interval, stoppingToken);
            }
        }

        private async Task ProcessPendingNotificationsAsync(CancellationToken cancellationToken)
        {
            if (Interlocked.Exchange(ref _isRunning, 1) == 1)
            {
                _logger.LogDebug("NCBA PostingService is already running.");
                return;
            }

            try
            {
                using var scope = _services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();

                var pendingNotifications = await db.PaymentNotifications
                    .Where(n => string.IsNullOrEmpty(n.ErpRef) && n.BcRetryCount < _maxRetries)
                    .OrderBy(n => n.CreatedAt)
                    .Take(_batchSize)
                    .ToListAsync(cancellationToken);

                _logger.LogInformation("Fetched {Count} pending NCBA notifications where ErpRef is empty and BcRetryCount < {MaxRetries}.", pendingNotifications.Count, _maxRetries);

                if (!pendingNotifications.Any())
                {
                    _logger.LogInformation("No pending NCBA notifications found.");
                    return;
                }

                foreach (var item in pendingNotifications)
                {
                    if (item.PostingRequestId == Guid.Empty)
                    {
                        item.PostingRequestId = Guid.NewGuid();
                    }
                }

                await db.SaveChangesAsync(cancellationToken);

                var payload = pendingNotifications.Select(item => new PostingPaymentsDTO
                {
                    account_no_or_student_ref = item.AccountNr,
                    amount = item.TransAmount,
                    batch_ref = item.TransID,
                    description = string.IsNullOrWhiteSpace(item.Narrative) ? item.FtCrNarration : item.Narrative,
                    mode_of_payment = "NCBA",
                    transaction_date = item.TransTime,
                    payee_name = item.CustomerName,
                    transaction_reference = item.TransID,
                    payee_phone_number = item.PhoneNr,
                    source = "NCBA",
                    id = item.PostingRequestId
                }).ToList();

                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(60);

                HttpResponseMessage response;
                try
                {
                    response = await client.PostAsJsonAsync(_postingUrl, payload, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "NCBA posting request failed before receiving a response.");
                    await MarkNotificationsFailedAsync(db, pendingNotifications, $"Request error: {ex.Message}");
                    return;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await SafeReadContentAsync(response);
                    _logger.LogWarning("NCBA posting request failed with status {StatusCode}: {ErrorContent}", response.StatusCode, errorContent);
                    await MarkNotificationsFailedAsync(db, pendingNotifications, $"HTTP {response.StatusCode}: {errorContent}");
                    return;
                }

                var responseBody = await SafeReadContentAsync(response);
                _logger.LogInformation("NCBA posting response body: {ResponseBody}", responseBody);

                List<PostedPaymentDTO>? results = null;
                try
                {
                    results = JsonSerializer.Deserialize<List<PostedPaymentDTO>>(responseBody, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to deserialize BC response body.");
                    await MarkNotificationsFailedAsync(db, pendingNotifications, $"Deserialization failed: {ex.Message}");
                    return;
                }

                if (results == null)
                {
                    _logger.LogWarning("NCBA posting request returned an empty payload.");
                    await MarkNotificationsFailedAsync(db, pendingNotifications, "Empty response payload");
                    return;
                }

                await UpdateNotificationResultsAsync(db, pendingNotifications, results);
            }
            finally
            {
                Interlocked.Exchange(ref _isRunning, 0);
            }
        }

        private async Task UpdateNotificationResultsAsync(
            NotificationDbContext db,
            List<PaymentNotificationModel> pendingNotifications,
            List<PostedPaymentDTO> postedResults)
        {
            var resultsById = postedResults
                .GroupBy(result => result.id)
                .ToDictionary(group => group.Key, group => group.First());

            var now = DateTime.UtcNow;
            var updatedCount = 0;

            foreach (var item in pendingNotifications)
            {
                if (!resultsById.TryGetValue(item.PostingRequestId, out var result))
                {
                    item.BcRetryCount++;
                    item.BcLastError = "No matching BC response for this request.";
                    item.UpdatedAt = now;
                }
                else if (!string.IsNullOrWhiteSpace(result.erp_ref))
                {
                    item.ErpRef = result.erp_ref;
                    item.ErpDate = result.erp_date ?? now;
                    item.BcLastError = string.Empty;
                    item.UpdatedAt = now;
                }
                else
                {
                    item.BcRetryCount++;
                    item.BcLastError = string.IsNullOrWhiteSpace(result.reason)
                        ? "BC returned empty erp_ref."
                        : result.reason;
                    item.UpdatedAt = now;
                }

                if (item.ErpRef == null && item.BcRetryCount >= _maxRetries)
                {
                    item.BcLastError = string.IsNullOrWhiteSpace(item.BcLastError)
                        ? "Max retry count reached."
                        : item.BcLastError;
                }

                db.Entry(item).State = EntityState.Modified;
                updatedCount++;
            }

            await db.SaveChangesAsync();
            _logger.LogInformation("NCBA posting batch updated {Count} records.", updatedCount);
        }

        private static async Task MarkNotificationsFailedAsync(
            NotificationDbContext db,
            List<PaymentNotificationModel> pendingNotifications,
            string errorMessage)
        {
            var now = DateTime.UtcNow;

            foreach (var item in pendingNotifications)
            {
                item.BcRetryCount++;
                item.BcLastError = errorMessage;
                item.UpdatedAt = now;
                db.Entry(item).State = EntityState.Modified;
            }

            await db.SaveChangesAsync();
        }

        private static async Task<string> SafeReadContentAsync(HttpResponseMessage response)
        {
            try
            {
                return await response.Content.ReadAsStringAsync();
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
