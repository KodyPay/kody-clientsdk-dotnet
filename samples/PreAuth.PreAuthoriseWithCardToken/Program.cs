using System;
using System.Threading.Tasks;
using Com.Kodypay.Grpc.Preauth.V1;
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
        string expiryDate = Environment.GetEnvironmentVariable("KODY_CARD_EXPIRY") ?? "MM/YY"; // Expiry date of the tokenised card, MM/YY
        string currency = Environment.GetEnvironmentVariable("KODY_CURRENCY") ?? "GBP"; // Must match the currency of your store

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyPreAuthTerminalService.KodyPreAuthTerminalServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new PreAuthoriseWithCardTokenRequest
        {
            IdempotencyUuid = Guid.NewGuid().ToString(), // Must be a valid UUID
            PreAuthReference = $"preauth_{Guid.NewGuid()}",
            StoreId = storeId,
            AmountMinorUnits = 15000, // 150.00
            Currency = currency,
            PaymentToken = paymentToken,
            ExpiryDate = expiryDate
        };

        string preAuthId = "";
        var status = AuthStatus.Unspecified;

        try
        {
            using var call = client.PreAuthoriseWithCardToken(request, metadata, deadline: DateTime.UtcNow.AddMinutes(2));

            // Read to the end of the stream for the final status.
            await foreach (var response in call.ResponseStream.ReadAllAsync())
            {
                preAuthId = response.PreAuthId;
                status = response.Status;
                Console.WriteLine($"Pre-auth ID: {preAuthId}, status: {status}");

                if (response.HasFailureReason)
                {
                    Console.WriteLine($"Failure reason: {response.FailureReason}");
                }

                if (status == AuthStatus.Authorised)
                {
                    Console.WriteLine($"Authorised amount (minor units): {response.AuthorisedAmountMinorUnits} {response.Currency}");
                }
            }

            return status == AuthStatus.Authorised ? 0 : 1;
        }
        catch (RpcException ex)
        {
            // Rejected requests, authentication errors, timeouts and network errors.
            Console.Error.WriteLine($"Request failed: {ex.StatusCode} - {ex.Status.Detail}");
            // The outcome is unknown after a timeout or a network error. Call GetPreAuthorisation with
            // this pre-auth ID to find out before you start another pre-authorisation.
            Console.Error.WriteLine($"Pre-auth ID: {preAuthId}, last status: {status}");
            Console.Error.WriteLine($"Idempotency UUID: {request.IdempotencyUuid}");
            return 1;
        }
    }
}
