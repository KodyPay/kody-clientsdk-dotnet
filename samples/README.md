# Kody .NET SDK samples

One small console project per example in the [API documentation](https://api-docs.kody.com). Each
`Program.cs` is complete: you can copy it into your own project as it is.

The release workflow compiles every sample against the package before publishing it.

## Requirements

- .NET SDK 8.0 or later
- A Kody test store ID and API key

## Run a sample

Set your values as environment variables, then run the project from the repository root:

```bash
export KODY_HOSTNAME=grpc-staging-eu.kodypay.com
export KODY_API_KEY=...
export KODY_STORE_ID=...

dotnet run --project samples/Ecom.GetPayments
```

Use the staging host of your store's region: `grpc-staging-eu.kodypay.com` (Europe) or
`grpc-staging-ap.kodypay.com` (Asia-Pacific). Do not commit your API key.

Some samples create, refund, cancel or void payments. Run them against a test store.

| Variable | Used for |
| --- | --- |
| `KODY_HOSTNAME`, `KODY_API_KEY`, `KODY_STORE_ID` | Every sample |
| `KODY_CURRENCY` | Currency of your store, `GBP` if not set |
| `KODY_TERMINAL_ID` | Serial number of the terminal |
| `KODY_PAYMENT_ID` | Payment to read, refund, cancel or void |
| `KODY_PAYER_REFERENCE` | Your identifier of the customer |
| `KODY_TOKEN_ID` | Token ID returned when a card token is created |
| `KODY_PAYMENT_TOKEN`, `KODY_CARD_EXPIRY` | Card token to charge, and the expiry date of its card (MM/YY) |
| `KODY_PRE_AUTH_ID`, `KODY_CAPTURE_ID` | Pre-authorisation and capture to act on |

A sample exits with `0` when the call had the expected result, and with `1` otherwise.

## Samples

| Service | Samples |
| --- | --- |
| Authentication | `Authentication` |
| Online payments | `Ecom.InitiatePayment`, `Ecom.InitiatePaymentStream`, `Ecom.PaymentDetails`, `Ecom.PaymentDetailsStream`, `Ecom.GetPayments`, `Ecom.Refund` |
| Terminal payments | `Terminal.Terminals`, `Terminal.Pay`, `Terminal.Cancel`, `Terminal.PaymentDetails`, `Terminal.Refund`, `Terminal.Void`, `Terminal.CloseBatch` |
| Token payments | `Token.CreateCardToken`, `Token.PayWithCardToken`, `Token.GetTokenPaymentDetails`, `Token.GetCardToken`, `Token.GetCardTokens`, `Token.DeleteCardToken` |
| Pre-authorisations | `PreAuth.PreAuthorise`, `PreAuth.TopUpAuthorisation`, `PreAuth.CaptureAuthorisation`, `PreAuth.ReleaseAuthorisation`, `PreAuth.GetPreAuthorisation`, `PreAuth.RefundCapture`, `PreAuth.CreateCardToken`, `PreAuth.GetCardToken`, `PreAuth.PreAuthoriseWithCardToken` |

## Build all samples

```bash
dotnet build samples
```

To build against a specific SDK version, add `-p:KodySdkVersion=1.8.22`.
