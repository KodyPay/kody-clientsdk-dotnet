using System;
using System.Threading.Tasks;
using Com.Kodypay.Grpc.Pay.V1;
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
        var client = new KodyTerminalTokenService.KodyTerminalTokenServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        try
        {
            var request = new GetCardTokenRequest
            {
                StoreId = storeId,
                TokenId = tokenId
            };

            var response = await client.GetCardTokenAsync(request, metadata, deadline: DateTime.UtcNow.AddSeconds(30));
            Console.WriteLine($"Token ID: {response.TokenId}");
            Console.WriteLine($"Status: {response.Status}");

            if (response.HasPaymentToken)
            {
                Console.WriteLine($"Payment token: {response.PaymentToken}");
            }

            // Absent until the card has been presented.
            if (response.CardInfo != null)
            {
                Console.WriteLine($"Card last 4: {response.CardInfo.CardLast4Digits}");
                Console.WriteLine($"Card expiry date: {response.CardInfo.CardExpiryDate}");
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
