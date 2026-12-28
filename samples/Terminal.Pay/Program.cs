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

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyPayTerminalService.KodyPayTerminalServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new PayRequest
        {
            StoreId = storeId,
            TerminalId = terminalId,
            Amount = "10.00", // Decimal string, not minor units
            ShowTips = true,
            IdempotencyUuid = Guid.NewGuid().ToString()
            // Optional: PaymentMethod, PaymentReference, OrderId, AcceptsOnly
        };

        string paymentId = "";
        var status = PaymentStatus.Pending;

        try
        {
            // Allow enough time for the customer to pay on the terminal.
            using var call = client.Pay(request, metadata, deadline: DateTime.UtcNow.AddMinutes(5));

            // The first message is normally Pending. Read to the end of the stream for the final status.
            await foreach (var response in call.ResponseStream.ReadAllAsync())
            {
                paymentId = response.PaymentId;
                status = response.Status;
                Console.WriteLine($"Payment ID: {paymentId}, status: {status}");

                if (response.HasFailureReason)
                {
                    Console.WriteLine($"Failure reason: {response.FailureReason}");
                }

                if (status == PaymentStatus.Success && response.PaymentData != null)
                {
                    Console.WriteLine($"Total amount: {response.PaymentData.TotalAmount}");
                    Console.WriteLine($"Payment method: {response.PaymentData.PaymentMethod}");
                }
            }

            return status == PaymentStatus.Success ? 0 : 1;
        }
        catch (RpcException ex)
        {
            // Rejected requests, authentication errors, timeouts and network errors.
            Console.Error.WriteLine($"Request failed: {ex.StatusCode} - {ex.Status.Detail}");
            // The customer may still have paid. Call PaymentDetails with this payment ID to find out
            // before you start another payment.
            Console.Error.WriteLine($"Payment ID: {paymentId}, last status: {status}");
            Console.Error.WriteLine($"Idempotency UUID: {request.IdempotencyUuid}");
            return 1;
        }
    }
}
