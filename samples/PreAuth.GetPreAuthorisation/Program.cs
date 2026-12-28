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
        string preAuthId = Environment.GetEnvironmentVariable("KODY_PRE_AUTH_ID") ?? "PRE_AUTH_ID";

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyPreAuthTerminalService.KodyPreAuthTerminalServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        try
        {
            var request = new GetPreAuthorisationRequest
            {
                StoreId = storeId,
                PreAuthId = preAuthId
            };

            var response = await client.GetPreAuthorisationAsync(request, metadata, deadline: DateTime.UtcNow.AddSeconds(30));
            Console.WriteLine($"Status: {response.Status}");
            Console.WriteLine($"Total authorised amount (minor units): {response.TotalAuthorisedAmountMinorUnits} {response.StoreCurrency}");

            if (response.HasFailureReason)
            {
                Console.WriteLine($"Failure reason: {response.FailureReason}");
            }

            // VISA is the zero value: without this check, a missing payment method reads as VISA.
            if (response.CardDetails != null && response.CardDetails.HasPaymentMethod)
            {
                Console.WriteLine($"Payment method: {response.CardDetails.PaymentMethod}");
            }

            foreach (var capture in response.Captures)
            {
                Console.WriteLine($"Capture ID: {capture.CaptureId}, status: {capture.Status}, amount (minor units): {capture.AmountMinorUnits}");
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
