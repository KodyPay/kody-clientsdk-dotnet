using System;
using System.Threading.Tasks;
using Com.Kodypay.Grpc.Preauth.V1;
using Grpc.Core;
using Grpc.Net.Client;

class Program
{
    static async Task<int> Main()
    {
        // Replace the placeholders with your own values, or set the environment variables.
        // HOSTNAME is the regional host without a scheme, e.g. grpc-staging-eu.kodypay.com.
        string hostname = Environment.GetEnvironmentVariable("KODY_HOSTNAME") ?? "HOSTNAME";
        string apiKey = Environment.GetEnvironmentVariable("KODY_API_KEY") ?? "API_KEY";
        string storeId = Environment.GetEnvironmentVariable("KODY_STORE_ID") ?? "STORE_ID";
        string preAuthId = Environment.GetEnvironmentVariable("KODY_PRE_AUTH_ID") ?? "PRE_AUTH_ID";
        string captureId = Environment.GetEnvironmentVariable("KODY_CAPTURE_ID") ?? "CAPTURE_ID";
        string currency = Environment.GetEnvironmentVariable("KODY_CURRENCY") ?? "GBP"; // Must match the currency of your store

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyPreAuthTerminalService.KodyPreAuthTerminalServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new RefundCaptureRequest
        {
            IdempotencyUuid = Guid.NewGuid().ToString(), // Must be a valid UUID
            RefundReference = $"refund_{Guid.NewGuid()}",
            StoreId = storeId,
            PreAuthId = preAuthId,
            CaptureId = captureId, // Returned by CaptureAuthorisation
            RefundAmountMinorUnits = 5000, // 50.00
            Currency = currency
        };

        try
        {
            var response = await client.RefundCaptureAsync(request, metadata, deadline: DateTime.UtcNow.AddMinutes(1));

            // RefundRequested means that the refund was accepted, not that it has completed.
            Console.WriteLine($"Refund status: {response.Status}");
            if (response.HasFailureReason)
            {
                Console.WriteLine($"Failure reason: {response.FailureReason}");
            }
            return response.Status == RefundStatus.RefundFailed ? 1 : 0;
        }
        catch (RpcException ex)
        {
            // Rejected requests, authentication errors, timeouts and network errors.
            Console.Error.WriteLine($"Request failed: {ex.StatusCode} - {ex.Status.Detail}");
            // The outcome is unknown after a timeout or a network error. To retry, send the same
            // idempotency UUID again: the capture is not refunded twice. Do not use a new UUID.
            // The retry can fail with Aborted, which means that the first request was received,
            // not that the refund succeeded. If in doubt, contact Kody Support.
            Console.Error.WriteLine($"Idempotency UUID: {request.IdempotencyUuid}");
            return 1;
        }
    }
}
