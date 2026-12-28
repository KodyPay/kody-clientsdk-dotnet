using System;
using System.Threading.Tasks;
using Com.Kodypay.Grpc.Ecom.V1;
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
        string payerReference = Environment.GetEnvironmentVariable("KODY_PAYER_REFERENCE") ?? "PAYER_REFERENCE";

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyEcomPaymentsService.KodyEcomPaymentsServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new CreateTokenRequest
        {
            StoreId = storeId,
            IdempotencyUuid = Guid.NewGuid().ToString(),
            TokenReference = $"token_ref_{Guid.NewGuid()}",
            PayerReference = payerReference,
            ReturnUrl = "https://your-website.com/token-complete",
            PayerEmailAddress = "customer@example.com",
            RecurringProcessingModel = RecurringProcessingModel.CardOnFile
        };

        try
        {
            var response = await client.CreateCardTokenAsync(request, metadata, deadline: DateTime.UtcNow.AddSeconds(30));

            if (response.ResultCase != CreateTokenResponse.ResultOneofCase.Response)
            {
                Console.Error.WriteLine($"Error: {response.Error.Type} - {response.Error.Message}");
                return 1;
            }

            Console.WriteLine($"Token ID: {response.Response.TokenId}");
            Console.WriteLine($"Redirect the customer to: {response.Response.CreateTokenUrl}");
            return 0;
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
