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

        var request = new RefundRequest
        {
            StoreId = storeId,
            PaymentId = paymentId,
            Amount = "5.00", // Decimal string, not minor units
            IdempotencyUuid = Guid.NewGuid().ToString()
            // Set TerminalId to also print a receipt from the terminal
        };

        try
        {
            using var call = client.Refund(request, metadata, deadline: DateTime.UtcNow.AddMinutes(1));

            var status = RefundResponse.Types.RefundStatus.Pending;
            await foreach (var response in call.ResponseStream.ReadAllAsync())
            {
                status = response.Status;
                Console.WriteLine($"Payment ID: {response.PaymentId}, refund status: {status}");
                if (status == RefundResponse.Types.RefundStatus.Failed)
                {
                    Console.WriteLine($"Failure reason: {response.FailureReason}");
                }
                else if (status == RefundResponse.Types.RefundStatus.Requested)
                {
                    Console.WriteLine($"Refund ID: {response.PaymentTransactionId}");
                    Console.WriteLine($"Total amount refunded: {response.TotalAmountRefunded}");
                }
            }

            // Requested means that the refund was accepted, not that it has completed.
            // Read the outcome from the refunds list returned by PaymentDetails.
            return status == RefundResponse.Types.RefundStatus.Requested ? 0 : 1;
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
