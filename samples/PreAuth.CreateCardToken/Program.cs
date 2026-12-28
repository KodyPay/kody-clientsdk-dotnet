using System;
using System.Threading.Tasks;
using Com.Kodypay.Grpc.Common;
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
        string payerReference = Environment.GetEnvironmentVariable("KODY_PAYER_REFERENCE") ?? "PAYER_REFERENCE";

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyTerminalTokenService.KodyTerminalTokenServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        var request = new CreateCardTokenRequest
        {
            StoreId = storeId,
            TerminalId = terminalId,
            IdempotencyUuid = Guid.NewGuid().ToString(), // Must be a valid UUID
            TokenReference = $"token_ref_{Guid.NewGuid()}",
            PayerReference = payerReference
        };

        string tokenId = "";
        var status = CardTokenStatus.Pending;

        try
        {
            // Allow enough time for the customer to present the card on the terminal.
            using var call = client.CreateCardToken(request, metadata, deadline: DateTime.UtcNow.AddMinutes(5));

            // Read to the end of the stream for the final status.
            await foreach (var response in call.ResponseStream.ReadAllAsync())
            {
                tokenId = response.TokenId;
                status = response.Status;
                Console.WriteLine($"Token ID: {tokenId}, status: {status}");

                if (response.HasPaymentToken)
                {
                    Console.WriteLine($"Payment token: {response.PaymentToken}");
                }
            }

            return status == CardTokenStatus.Ready ? 0 : 1;
        }
        catch (RpcException ex)
        {
            // Rejected requests, authentication errors, timeouts and network errors.
            Console.Error.WriteLine($"Request failed: {ex.StatusCode} - {ex.Status.Detail}");
            // The outcome is unknown after a timeout or a network error. Call GetCardToken with this
            // token ID to find out before you create another token.
            Console.Error.WriteLine($"Token ID: {tokenId}, last status: {status}");
            Console.Error.WriteLine($"Idempotency UUID: {request.IdempotencyUuid}");
            return 1;
        }
    }
}
