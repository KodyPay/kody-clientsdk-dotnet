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

        try
        {
            var request = new GetCardTokensRequest
            {
                StoreId = storeId,
                PayerReference = payerReference
            };

            var response = await client.GetCardTokensAsync(request, metadata, deadline: DateTime.UtcNow.AddSeconds(30));

            if (response.ResultCase != GetCardTokensResponse.ResultOneofCase.Response)
            {
                Console.Error.WriteLine($"Error: {response.Error.Type} - {response.Error.Message}");
                return 1;
            }

            Console.WriteLine($"Found {response.Response.Tokens.Count} tokens");
            foreach (var token in response.Response.Tokens)
            {
                // VISA is the zero value: without this check, a missing payment method reads as VISA.
                string paymentMethod = token.HasPaymentMethod ? token.PaymentMethod.ToString() : "unknown";
                Console.WriteLine($"Token ID: {token.TokenId}, status: {token.Status}, {paymentMethod} ending {token.CardLast4Digits}");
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
