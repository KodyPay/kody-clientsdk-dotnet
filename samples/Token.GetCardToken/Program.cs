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
        string tokenId = Environment.GetEnvironmentVariable("KODY_TOKEN_ID") ?? "TOKEN_ID";

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyEcomPaymentsService.KodyEcomPaymentsServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        try
        {
            var request = new GetCardTokenRequest
            {
                StoreId = storeId,
                TokenId = tokenId // Or set TokenReference instead
            };

            var response = await client.GetCardTokenAsync(request, metadata, deadline: DateTime.UtcNow.AddSeconds(30));

            if (response.ResultCase != GetCardTokenResponse.ResultOneofCase.Response)
            {
                Console.Error.WriteLine($"Error: {response.Error.Type} - {response.Error.Message}");
                return 1;
            }

            var token = response.Response;
            Console.WriteLine($"Token ID: {token.TokenId}");
            Console.WriteLine($"Status: {token.Status}");
            Console.WriteLine($"Payment token: {token.PaymentToken}"); // Use it with PayWithCardToken once the status is Ready
            Console.WriteLine($"Card last 4: {token.CardLast4Digits}");

            // VISA is the zero value: without this check, a missing payment method reads as VISA.
            if (token.HasPaymentMethod)
            {
                Console.WriteLine($"Payment method: {token.PaymentMethod}");
            }
            return 0;
        }
        catch (RpcException ex)
        {
            // Rejected requests, authentication errors, timeouts and network errors.
            Console.Error.WriteLine($"Request failed: {ex.StatusCode} - {ex.Status.Detail}");
            return 1;
        }
    }
}
