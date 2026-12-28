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
        string paymentToken = Environment.GetEnvironmentVariable("KODY_PAYMENT_TOKEN") ?? "PAYMENT_TOKEN";
        string currency = Environment.GetEnvironmentVariable("KODY_CURRENCY") ?? "GBP"; // Must match the currency of your store

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyEcomPaymentsService.KodyEcomPaymentsServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new PayWithCardTokenRequest
        {
            StoreId = storeId,
            IdempotencyUuid = Guid.NewGuid().ToString(),
            PaymentToken = paymentToken,
            AmountMinorUnits = 2500, // 25.00
            Currency = currency,
            PaymentReference = $"token_pay_{Guid.NewGuid()}",
            OrderId = $"order_{Guid.NewGuid()}", // Optional
            PayerStatement = "Online Purchase" // Optional
        };

        try
        {
            var response = await client.PayWithCardTokenAsync(request, metadata, deadline: DateTime.UtcNow.AddMinutes(1));

            if (response.ResultCase != PaymentDetailsResponse.ResultOneofCase.Response)
            {
                Console.Error.WriteLine($"Error: {response.Error.Type} - {response.Error.Message}");
                return 1;
            }

            var details = response.Response;
            Console.WriteLine($"Payment ID: {details.PaymentId}");
            Console.WriteLine($"Status: {details.Status}");

            if (details.HasFailureReason)
            {
                Console.WriteLine($"Failure reason: {details.FailureReason}");
            }

            // Message fields have no Has... property: compare them with null.
            if (details.PaymentData != null)
            {
                Console.WriteLine($"Auth status: {details.PaymentData.AuthStatus}");
                if (details.PaymentData.PaymentCard != null)
                {
                    Console.WriteLine($"Card last 4: {details.PaymentData.PaymentCard.CardLast4Digits}");
                }
            }

            // If the status is Pending, call GetTokenPaymentDetails until it is final.
            return details.Status == PaymentStatus.Success ? 0 : 1;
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
