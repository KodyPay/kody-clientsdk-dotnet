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
        string paymentId = Environment.GetEnvironmentVariable("KODY_PAYMENT_ID") ?? "PAYMENT_ID";

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyPayTerminalService.KodyPayTerminalServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        try
        {
            var request = new PaymentDetailsRequest
            {
                StoreId = storeId,
                OrderId = paymentId // Despite its name, this field takes the payment_id returned by Pay
            };

            var response = await client.PaymentDetailsAsync(request, metadata, deadline: DateTime.UtcNow.AddSeconds(30));
            Console.WriteLine($"Payment ID: {response.PaymentId}");
            Console.WriteLine($"Status: {response.Status}");
            Console.WriteLine($"Created: {response.DateCreated?.ToDateTime():u}");

            // Message fields have no Has... property: compare them with null.
            if (response.PaymentData != null)
            {
                Console.WriteLine($"Total amount: {response.PaymentData.TotalAmount}");

                // CARD is the zero value: without this check, a missing type reads as CARD.
                if (response.PaymentData.HasPaymentMethodType)
                {
                    Console.WriteLine($"Payment method type: {response.PaymentData.PaymentMethodType}");
                }
            }

            // Present only once a void has been requested.
            if (response.VoidDetails != null)
            {
                Console.WriteLine($"Void status: {response.VoidDetails.Status}");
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
