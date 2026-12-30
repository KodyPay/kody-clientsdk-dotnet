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
        string paymentId = Environment.GetEnvironmentVariable("KODY_PAYMENT_ID") ?? "PAYMENT_ID";

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyEcomPaymentsService.KodyEcomPaymentsServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new PaymentDetailsRequest
        {
            StoreId = storeId,
            PaymentId = paymentId // Or set PaymentReference instead
        };

        try
        {
            // The server ends the stream after 300 seconds, even if the payment has no final status yet.
            // That does not mean that the payment failed.
            using var call = client.PaymentDetailsStream(request, metadata, deadline: DateTime.UtcNow.AddMinutes(6));

            var status = PaymentStatus.Pending;
            await foreach (var response in call.ResponseStream.ReadAllAsync())
            {
                if (response.ResultCase != PaymentDetailsResponse.ResultOneofCase.Response)
                {
                    Console.Error.WriteLine($"Error: {response.Error.Type} - {response.Error.Message}");
                    return 1;
                }

                status = response.Response.Status;
                Console.WriteLine($"Payment ID: {response.Response.PaymentId}, status: {status}");
            }

            Console.WriteLine($"Final status: {status}");
            return status == PaymentStatus.Success ? 0 : 1;
        }
        catch (RpcException ex)
        {
            // Rejected requests, authentication errors, timeouts and network errors.
            Console.Error.WriteLine($"Request failed: {ex.StatusCode} - {ex.Status.Detail}");
            // The stream can end before the payment does. Do not treat the payment as failed:
            // call PaymentDetails for the current status.
            return 1;
        }
    }
}
