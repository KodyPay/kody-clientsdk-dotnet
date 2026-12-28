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

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyEcomPaymentsService.KodyEcomPaymentsServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new GetPaymentsRequest
        {
            StoreId = storeId,
            PageCursor = new GetPaymentsRequest.Types.PageCursor { Page = 0, PageSize = 10 } // The first page is 0
        };

        try
        {
            var response = await client.GetPaymentsAsync(request, metadata, deadline: DateTime.UtcNow.AddSeconds(30));

            if (response.ResultCase != GetPaymentsResponse.ResultOneofCase.Response)
            {
                Console.Error.WriteLine($"Error: {response.Error.Type} - {response.Error.Message}");
                return 1;
            }

            Console.WriteLine($"Total payments: {response.Response.Total}");
            foreach (var payment in response.Response.Payments)
            {
                Console.WriteLine($"Payment ID: {payment.PaymentId}, status: {payment.Status}");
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
