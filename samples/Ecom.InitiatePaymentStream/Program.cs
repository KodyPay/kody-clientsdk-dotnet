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
            // The server ends the stream after 300 seconds, although the payment page stays open longer
            // (30 minutes by default). The end of the stream does not mean that the payment failed.
            using var call = client.InitiatePaymentStream(request, metadata, deadline: DateTime.UtcNow.AddMinutes(6));

            var status = PaymentStatus.Pending;
            bool paymentUrlShown = false;
            await foreach (var response in call.ResponseStream.ReadAllAsync())
            {
                if (response.ResultCase != PaymentDetailsResponse.ResultOneofCase.Response)
                {
                    Console.Error.WriteLine($"Error: {response.Error.Type} - {response.Error.Message}");
                    return 1;
                }

                var details = response.Response;
                status = details.Status;
                Console.WriteLine($"Payment ID: {details.PaymentId}, status: {status}");

                // Only the first message carries the URL of the payment page, in payment_link_id.
                if (!paymentUrlShown && details.PaymentData?.PaymentWallet != null)
                {
                    Console.WriteLine($"Redirect the customer to: {details.PaymentData.PaymentWallet.PaymentLinkId}");
                    paymentUrlShown = true;
                }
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
            Console.Error.WriteLine($"Payment reference: {request.PaymentReference}");
            return 1;
        }
    }
}
