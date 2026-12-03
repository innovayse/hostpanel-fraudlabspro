# FraudLabs Pro plugin for Hostpanel

Issue: innovayse/hostpanel#1126. A standalone plugin built on the public `Hostpanel.Sdk`; it is not part of the host.
It implements the fraud-scoring contract (`IFraudScoringPlugin`, capability `fraudScoring`), which **requires the next
SDK release** (see [Host requirement](#host-requirement)).

## What it does

An `App` plugin (`IPluginEndpoints`, `IPluginStatus`, `IFraudScoringPlugin`). The host asks it for a score before a
registration or an order is created; it also serves these admin routes:

| Route | What it does |
|---|---|
| `POST /orders/{orderRef}/screen` | Screens an order once with the Screen Order API and stores the verdict. A repeat answers the stored verdict without a second lookup. |
| `GET /orders/{orderRef}/verdict` | The stored verdict: decision, score, vendor status, cause, review. The admin page `views/order.json` shows it. |
| `POST /orders/{orderRef}/review` | `{"decision":"approve"|"reject"}` for an order held for review. Sent to the vendor with the Feedback API, then recorded. |
| `GET /connection` | Tests the saved key (Get Order Result for an id that does not exist; no screening, no credit). |

Decision mapping: the stricter of the vendor status (`APPROVE`/`REVIEW`/`REJECT`) and the operator thresholds
(`reviewScore`, default 50; `rejectScore`, default 80). A threshold can make a decision stricter, never more lenient.

Failing closed: an unreachable vendor, a timeout, an error answer, a redirect, an answer from another host, a body
over 64 KiB or any field that is missing or out of range gives `review`, never `approve`. The held verdict is stored,
so a retry does not call the vendor again. While one call screens an order, a parallel call answers `review`
(`inProgress`) without calling the vendor (`SetIfAbsentAsync` claim on the advanced store).

Pre-creation score (`IFraudScoringPlugin.ScoreAsync`, registration and checkout) is fail-open by contract: it sends
only the key, the IP address, the e-mail domain and the billing country, and any failure (no valid IP, vendor error,
timeout, host cancellation) answers no score (`null`), never a guess and never an exception, so the host's own
signals decide alone. Only the admin order screening above fails closed.

Security: the key is a `secret` setting (stored encrypted by the host), travels only to `https://api.fraudlabspro.com`,
and is never logged, returned or put in an exception; records print it and all personal data as `***`. Requests go
through the host `IPanelTransport` (outbound guard, no redirects). Only the fields in `docs/operator.md` are sent;
never a full card number. Admin order screening sends the client e-mail only as `email_hash`, computed with the
algorithm FraudLabs Pro documents (https://www.fraudlabspro.com/developer/reference/sha2-hash), never the plain address.
The order reference is never written to a log.

## What is not done, and why

> Since this was written the SDK gained `IFraudScoringPlugin` (next SDK release), which this plugin implements: the host
> asks it for a score before a registration or an order is created and decides itself. Item 1 below describes what the
> 3.18.0 contract lacked; holding an order in a review queue and an admin order slot are still open.

1. **Holding an order before activation is not wired.** The SDK (3.18.0) has no hook that runs when an order is
   placed and can hold it: `IFulfilmentPlugin` runs only after an invoice is paid and only for digital lines, and
   `IPluginHostApi` gives no order, billing address or order IP. The issue says to agree such a contract first and add
   it to the SDK in a separate change, so this plugin does not invent one. Until it exists, the host (or an operator)
   calls `POST /orders/{orderRef}/screen` with the order data, and the answer's `decision` is what the host must act
   on (`review` = do not activate). Proposed SDK contract, for the separate change:
   `IOrderScreeningPlugin.ScreenOrderAsync(OrderScreeningContext, ct) -> OrderScreeningResult(Decision, Score, Reference)`
   with the context carrying order id, client e-mail, billing address and country, order IP, amount, currency, payment
   method kind and card BIN; the host holds the order on `Review`, cancels on `Reject` and calls
   `OnOrderReviewedAsync(orderId, decision, ct)` after a manual decision; a capability `orderScreening` in
   `PluginCapabilities`. Until then there is also no admin *order* slot (`PluginSlots` offers client and service
   panels only), so the verdict lives on the plugin page `/orders/{orderRef}`.
2. **Storage limit.** Verdicts live in the plugin-wide store, which the host caps at 1000 keys. When it is full a
   verdict is answered as `review` (`storeUnavailable`) and logged, but not stored, so a later call screens again.
   The host-side contract above would store the verdict on the order and remove this limit.
3. **Older hosts without `IPluginStoreAdvanced`:** the claim falls back to read-then-write, so two parallel calls may
   both screen. A claim on such a store has no expiry; a crash mid-call leaves the order `inProgress` (held).
4. **The vendor's order status webhook** is not handled; the issue does not ask for it.
5. **Nothing was built or run** (by instruction). The tests are written, not executed; CI runs them.

## Unverified against the vendor documentation

Source: https://www.fraudlabspro.com/developer/api/screen-order, /feedback-order, /order-result and
/developer/reference/error-codes (read 2026-12-02).

- **Error answer shape.** The vendor reference lists error codes (10001 invalid key, 10006 expired key, 10011
  transaction not found, 10012/10013 already approved/rejected) but does not print the JSON shape. The plugin reads
  `{"error":{"error_code":N,"error_message":"..."}}`, the shape third-party integrations read. If it differs, a screen
  error still fails closed (any `error` member or non-2xx status), but the connection test may answer `unknown`
  instead of `valid`/`invalidKey`, and "already approved/rejected" feedback answers would surface as `feedback_failed`.
- **No complete sample response** is published; test bodies hold only the documented field names and values.
- **Request encoding.** The parameter tables give no content type; the vendor's cURL samples POST JSON, which the
  plugin does.
- **Connection test.** Get Order Result is documented as paid-plan only; on the Micro plan the test may answer
  `unknown`. Whether it uses credits is not documented. The response for an unknown id is assumed to be error 10011.
- **Score range** is documented as 1 to 100; anything else is treated as an invalid answer.

## Layout

- `src/Innovayse.Hostpanel.Plugins.FraudLabsPro/plugin.json`, `views/` (beside it) and `CHANGELOG.md`: the package
  files.
- `src/Innovayse.Hostpanel.Plugins.FraudLabsPro/`: `Domain` (decisions, thresholds, policy), `Settings`, `Vendor`
  (HTTP client and answer reader), `Screening` (validation, idempotent screening, review), `Endpoints` (route DTOs),
  `FraudLabsProPlugin.cs` (entry point).
- `tests/`: xUnit tests against `StubHttpServer` (a real loopback Kestrel server, as in the host).
- `docs/operator.md`: the operator page, including which personal data is sent.

## Host requirement

Built on `Hostpanel.Sdk` **3.19.0** (pinned in `Directory.Packages.props`, with `Hostpanel.Sdk.Packaging` for the
manifest tests), manifest version 2, for host **0.12.0** or later (`minHostVersion`).

**Requires the next SDK release.** `IFraudScoringPlugin` and the `fraudScoring` capability are on the SDK's unreleased
fraud-scoring branch; the latest released SDK, 3.18.0 (host 0.11.0), does not have them. Until the next SDK is on
nuget.org, restore needs a locally packed SDK through the commented `local` feed in `nuget.config` (never committed
enabled), and no release can be tagged. The SDK version 3.19.0 and the host version 0.12.0 are provisional: when the
SDK is released, set both from the SDK's `PluginSdkHostReleases` table and `PluginManifestTests`.

## Settings

Configured on the Integrations page after installing the plugin. The operator guide is
[docs/operator.md](docs/operator.md).

| Key | Type | Required | Meaning |
|---|---|---|---|
| `apiKey` | secret | yes | The FraudLabs Pro API key. |
| `reviewScore` | number 1-100 | no | Score from which an order is held for review; default 50. |
| `rejectScore` | number 1-100 | no | Score from which an order is rejected; default 80, not below the review score. |

## Testing status

Tested against vendor test environment: not yet.

The unit tests run the plugin against a local stub of the FraudLabs Pro API. Before the first live use, run through the
assumptions listed above and in the operator guide on a FraudLabs Pro account.

## Development

Rules for changing this repository are in [rules/](rules/README.md). Build and test in a container with the
repository's `.editorconfig`; warnings are errors. The plugin targets net8.0; the tests target net9.0 because
`Hostpanel.Sdk.Packaging` does, so both SDKs are needed:

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

CI (`.github/workflows/ci.yml`) builds, tests and stages the unsigned package (the assembly, `plugin.json`,
`CHANGELOG.md` and `views/`, never `Hostpanel.Sdk.dll`) on every pull request. Releases are made only by a maintainer by
pushing a `vX.Y.Z` tag: `.github/workflows/release.yml` builds, tests, packs, signs the package with the
`PLUGIN_SIGNING_KEY` secret of the protected `release` environment, attaches the zip to the GitHub release and uploads
it to the marketplace, as described in [rules/plugin.md](rules/plugin.md).

License: proprietary, all rights reserved by Innovayse (see `LICENSE`).
