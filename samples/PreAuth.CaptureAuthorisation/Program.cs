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
        string terminalId = Environment.GetEnvironmentVariable("KODY_TERMINAL_ID") ?? "TERMINAL_ID";
        string currency = Environment.GetEnvironmentVariable("KODY_CURRENCY") ?? "GBP"; // Must match the currency of your store

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyPreAuthTerminalService.KodyPreAuthTerminalServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new CaptureAuthorisationRequest
        {
            IdempotencyUuid = Guid.NewGuid().ToString(), // Must be a valid UUID
            CaptureReference = $"capture_{Guid.NewGuid()}",
            StoreId = storeId,
            PreAuthId = preAuthId,
            CaptureAmountMinorUnits = 10000, // 100.00, at most the total authorised amount
            Currency = currency,
            TerminalId = terminalId // Required for stores that settle in batches
        };

        try
        {
            var response = await client.CaptureAuthorisationAsync(request, metadata, deadline: DateTime.UtcNow.AddMinutes(1));
            Console.WriteLine($"Capture ID: {response.CaptureId}"); // Needed for RefundCapture
            Console.WriteLine($"Status: {response.Status}"); // PendingCapture until the capture is confirmed
            return response.Status == AuthStatus.CaptureFailed ? 1 : 0;
        }
        catch (RpcException ex)
        {
            // Rejected requests, authentication errors, timeouts and network errors.
            Console.Error.WriteLine($"Request failed: {ex.StatusCode} - {ex.Status.Detail}");
            // The outcome is unknown after a timeout or a network error. To retry, send the same
            // idempotency UUID again, so that the request is processed only once.
            Console.Error.WriteLine($"Idempotency UUID: {request.IdempotencyUuid}");
            return 1;
        }
    }
}
