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

        using var channel = GrpcChannel.ForAddress($"https://{hostname}");
        var client = new KodyPayTerminalService.KodyPayTerminalServiceClient(channel);
        var metadata = new Metadata { { "X-API-Key", apiKey } };

        try
        {
            // Closes the batches of all terminals in the store.
            var request = new CloseBatchRequest { StoreId = storeId };

            // To close the batches of specific terminals only:
            // request.TerminalIds.Add("TERMINAL_ID");

            var response = await client.CloseBatchAsync(request, metadata, deadline: DateTime.UtcNow.AddMinutes(1));

            // SUCCESS is the zero value: without this check, a missing status reads as SUCCESS.
            Console.WriteLine($"Status: {(response.HasStatus ? response.Status.ToString() : "not reported")}");
            Console.WriteLine($"Message: {response.Message}");

            foreach (var result in response.Results)
            {
                Console.WriteLine($"Terminal ID: {result.TerminalId}, batch ID: {result.BatchId}, success: {result.Success}, message: {result.Message}");
            }

            return response.HasStatus && response.Status == CloseBatchResponse.Types.CloseBatchStatus.Success ? 0 : 1;
        }
        catch (RpcException ex)
        {
            // Rejected requests, authentication errors, timeouts and network errors.
            Console.Error.WriteLine($"Request failed: {ex.StatusCode} - {ex.Status.Detail}");
            return 1;
        }
    }
}
