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
        string currency = Environment.GetEnvironmentVariable("KODY_CURRENCY") ?? "GBP"; // Must match the currency of your store

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyPreAuthTerminalService.KodyPreAuthTerminalServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new TopUpAuthorisationRequest
        {
            IdempotencyUuid = Guid.NewGuid().ToString(), // Must be a valid UUID
            TopUpReference = $"topup_{Guid.NewGuid()}",
            StoreId = storeId,
            PreAuthId = preAuthId,
            TopUpAmountMinorUnits = 2000, // Adds 20.00 to the authorised amount
            Currency = currency
        };

        try
        {
            using var call = client.TopUpAuthorisation(request, metadata, deadline: DateTime.UtcNow.AddMinutes(2));

            // Read to the end of the stream for the final status.
            var status = AuthStatus.Unspecified;
            await foreach (var response in call.ResponseStream.ReadAllAsync())
            {
                status = response.Status;
                Console.WriteLine($"Top-up ID: {response.TopupId}, status: {status}");

                if (response.HasTotalAuthorisedAmountMinorUnits)
                {
                    Console.WriteLine($"Total authorised amount (minor units): {response.TotalAuthorisedAmountMinorUnits}");
                }
            }

            return status == AuthStatus.Authorised ? 0 : 1;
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
