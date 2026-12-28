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

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyPreAuthTerminalService.KodyPreAuthTerminalServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new ReleaseAuthorisationRequest
        {
            IdempotencyUuid = Guid.NewGuid().ToString(), // Must be a valid UUID
            ReleaseReference = $"release_{Guid.NewGuid()}",
            StoreId = storeId,
            PreAuthId = preAuthId
        };

        try
        {
            var response = await client.ReleaseAuthorisationAsync(request, metadata, deadline: DateTime.UtcNow.AddMinutes(1));
            Console.WriteLine($"Status: {response.Status}"); // PendingRelease until the release is confirmed
            Console.WriteLine($"Released at: {response.ReleasedAt?.ToDateTime():u}");
            return response.Status == AuthStatus.ReleaseFailed ? 1 : 0;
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
