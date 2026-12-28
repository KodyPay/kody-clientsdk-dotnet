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
            // Check every 2 seconds, for up to 2 minutes, until the payment reaches a final status.
            var stopAt = DateTime.UtcNow.AddMinutes(2);
            while (true)
            {
                var response = await client.GetTokenPaymentDetailsAsync(request, metadata, deadline: DateTime.UtcNow.AddSeconds(30));
                // A failed token payment is returned as an error, not as payment details.
                if (response.ResultCase != PaymentDetailsResponse.ResultOneofCase.Response)
                {
                    Console.Error.WriteLine($"Error: {response.Error.Type} - {response.Error.Message}");
                    return 1;
                }

                var details = response.Response;
                Console.WriteLine($"Status: {details.Status}");

                if (details.Status != PaymentStatus.Pending)
                {
                    PrintPaymentDetails(details);
                    return 0;
                }

                if (DateTime.UtcNow >= stopAt)
                {
                    Console.WriteLine("The payment is still pending. Check again later.");
                    return 1;
                }

                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }
        catch (RpcException ex)
        {
            // Rejected requests, authentication errors, timeouts and network errors.
            Console.Error.WriteLine($"Request failed: {ex.StatusCode} - {ex.Status.Detail}");
            return 1;
        }
    }

    static void PrintPaymentDetails(PaymentDetailsResponse.Types.PaymentDetails details)
    {
        // Message fields have no Has... property: compare them with null.
        if (details.PaymentData != null)
        {
            var data = details.PaymentData;
            Console.WriteLine($"PSP reference: {data.PspReference}");
            Console.WriteLine($"Auth status: {data.AuthStatus}");

            // VISA is the zero value: without this check, a missing payment method reads as VISA.
            if (data.HasPaymentMethod)
            {
                Console.WriteLine($"Payment method: {data.PaymentMethod}");
            }

            switch (data.PaymentMethodDetailsCase)
            {
                case PaymentDetailsResponse.Types.PaymentData.PaymentMethodDetailsOneofCase.PaymentCard:
                    Console.WriteLine($"Card last 4: {data.PaymentCard.CardLast4Digits}");
                    Console.WriteLine($"Auth code: {data.PaymentCard.AuthCode}");
                    break;

                case PaymentDetailsResponse.Types.PaymentData.PaymentMethodDetailsOneofCase.PaymentWallet:
                    if (data.PaymentWallet.HasCardLast4Digits)
                    {
                        Console.WriteLine($"Wallet card last 4: {data.PaymentWallet.CardLast4Digits}");
                    }
                    break;
            }
        }

        if (details.SaleData != null)
        {
            Console.WriteLine($"Amount (minor units): {details.SaleData.AmountMinorUnits} {details.SaleData.Currency}");
            Console.WriteLine($"Order ID: {details.SaleData.OrderId}");
            Console.WriteLine($"Payment reference: {details.SaleData.PaymentReference}");
        }
    }
}
