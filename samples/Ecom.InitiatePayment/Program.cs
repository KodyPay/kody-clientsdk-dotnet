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
        string currency = Environment.GetEnvironmentVariable("KODY_CURRENCY") ?? "GBP"; // Must match the currency of your store

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyEcomPaymentsService.KodyEcomPaymentsServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new PaymentInitiationRequest
        {
            StoreId = storeId,
            PaymentReference = $"pay_{Guid.NewGuid()}",
            AmountMinorUnits = 1000, // 10.00
            Currency = currency,
            OrderId = $"order_{Guid.NewGuid()}",
            ReturnUrl = "https://your-return-url.com",
            PayerEmailAddress = "customer@example.com" // Optional
        };

        try
        {
            var response = await client.InitiatePaymentAsync(request, metadata, deadline: DateTime.UtcNow.AddSeconds(30));

            if (response.ResultCase != PaymentInitiationResponse.ResultOneofCase.Response)
            {
                Console.Error.WriteLine($"Error: {response.Error.Type} - {response.Error.Message}");
                return 1;
            }

            Console.WriteLine($"Payment ID: {response.Response.PaymentId}");
            Console.WriteLine($"Redirect the customer to: {response.Response.PaymentUrl}");
            return 0;
        }
        catch (RpcException ex)
        {
            // Rejected requests, authentication errors, timeouts and network errors.
            Console.Error.WriteLine($"Request failed: {ex.StatusCode} - {ex.Status.Detail}");
            // After a timeout or a network error, look the payment up by its payment reference.
            Console.Error.WriteLine($"Payment reference: {request.PaymentReference}");
            return 1;
        }
    }
}
