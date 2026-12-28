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
        string terminalId = Environment.GetEnvironmentVariable("KODY_TERMINAL_ID") ?? "TERMINAL_ID";
        string paymentId = Environment.GetEnvironmentVariable("KODY_PAYMENT_ID") ?? "PAYMENT_ID";

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyPayTerminalService.KodyPayTerminalServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        try
        {
            var request = new CancelRequest
            {
                StoreId = storeId,
                TerminalId = terminalId,
                Amount = "10.00", // The amount of the payment to cancel
                PaymentId = paymentId
            };

            var response = await client.CancelAsync(request, metadata, deadline: DateTime.UtcNow.AddSeconds(30));
            Console.WriteLine($"Status: {response.Status}");
            return response.Status == PaymentStatus.Cancelled ? 0 : 1;
        }
        catch (RpcException ex)
        {
            // Rejected requests, authentication errors, timeouts and network errors.
            Console.Error.WriteLine($"Request failed: {ex.StatusCode} - {ex.Status.Detail}");
            return 1;
        }
    }
}
