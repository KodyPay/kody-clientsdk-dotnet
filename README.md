# Kody API – .NET SDK

This guide provides an overview of using the Kody .NET gRPC Client SDK and its reference documentation.

- [Client Libraries](#client-libraries)
- [.NET Installation](#net-installation)
- [Authentication](#authentication)
- [Documentation](#documentation)
- [Sample Code](#sample-code)

## Client Libraries

Kody provides client libraries for many popular languages to access the APIs. If your desired programming language is supported by the client libraries, we recommend that you use this option.

Available languages:
- .NET: https://github.com/KodyPay/kody-clientsdk-dotnet/
- Java: https://github.com/KodyPay/kody-clientsdk-java/
- Python: https://github.com/KodyPay/kody-clientsdk-python/
- PHP: https://github.com/KodyPay/kody-clientsdk-php/

The advantages of using the Kody Client library instead of a REST API are:
- Maintained by Kody.
- Built-in authentication and increased security.
- Idiomatic for each language.
- Quicker development.
- Backwards compatibility with new versions.

If your coding language is not listed, please let the Kody team know and we will be able to create it for you.

## .NET Installation

### Requirements

- .NET 8.0 or later
  *(Contact the Kody team if support for another version is needed)*

### Step 1: Install via NuGet

Add the SDK to your `.csproj` file:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="kody-dotnet8-client" Version="1.8.22" />
  </ItemGroup>

</Project>
```

See [NuGet](https://www.nuget.org/packages/kody-dotnet8-client) for the latest version. Then restore the dependencies:

```bash
dotnet restore
```

The API types are in `Com.Kodypay.Grpc.*` namespaces:

| Namespace | Services |
| --- | --- |
| `Com.Kodypay.Grpc.Ecom.V1` | Online payments and token payments |
| `Com.Kodypay.Grpc.Pay.V1` | Terminal payments and terminal card tokens |
| `Com.Kodypay.Grpc.Preauth.V1` | Pre-authorisations |

## Authentication

The client library uses a combination of a `Store ID` and an `API key`.

These credentials will be provided during onboarding. You will receive a **test Store ID** and **API key** for development, and **live credentials** for production access.

### Host names

Use the endpoint of your store's region:

| Region | Development and test | Live |
| --- | --- | --- |
| Asia-Pacific | `https://grpc-staging-ap.kodypay.com` | `https://grpc-ap.kodypay.com` |
| Europe | `https://grpc-staging-eu.kodypay.com` | `https://grpc-eu.kodypay.com` |

## Documentation

For complete API documentation, examples, and integration guides, please visit:
📚 https://api-docs.kody.com

## Sample Code

### Example – List the terminals of a store

```csharp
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
            var request = new TerminalsRequest { StoreId = storeId };
            var response = await client.TerminalsAsync(request, metadata, deadline: DateTime.UtcNow.AddSeconds(30));

            foreach (var terminal in response.Terminals)
            {
                Console.WriteLine($"Terminal ID: {terminal.TerminalId}, online: {terminal.Online}");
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
```

The [samples](https://github.com/KodyPay/kody-clientsdk-dotnet/tree/main/samples) folder has a runnable project for each API call.

### Things to know

- **Errors:** a rejected request, an authentication error or a timeout throws `RpcException`. Read `StatusCode` and `Status.Detail`. The result of a payment is in the response: always check its `Status`.
- **Deadlines:** calls have no time limit by default. Pass a `deadline` on every call, and allow several minutes when a customer pays on a terminal.
- **Retries:** after a timeout the outcome is unknown. Read the payment's status first, or retry with the same `IdempotencyUuid`.
- **Streams:** read a stream to its end. The first message is usually `Pending`.
- **Optional fields:** optional enums, strings and numbers have a `Has...` property. Check `HasPaymentMethod` before reading `PaymentMethod`, because a missing value reads as `Visa`. For message fields such as `PaymentData`, compare with `null`.

## Sample Code Repositories

- .NET: https://github.com/KodyPay/kody-clientsdk-dotnet/tree/main/samples
- Java: https://github.com/KodyPay/kody-clientsdk-java/tree/main/samples
- Python: https://github.com/KodyPay/kody-clientsdk-python/tree/main/versions/3_12/samples
- PHP: https://github.com/KodyPay/kody-clientsdk-php/tree/main/samples

## Troubleshooting

If you encounter issues, ensure:
- All required NuGet packages are installed.
- Your `.csproj` file is correctly set up.
- The gRPC server is reachable.
- Contact Kody support or the tech team if further assistance is needed.

## License

This project is licensed under the MIT License.
