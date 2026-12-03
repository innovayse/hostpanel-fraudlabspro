# FraudLabs Pro fraud check: operator guide

## Setting it up

1. Create an account at FraudLabs Pro and copy the API key.
2. In the admin panel, open Plugins, enable **FraudLabs Pro** and fill in:
   - **API key** (required). It is stored encrypted and never shown again or written to a log.
   - **Review from score** (default 50) and **Reject from score** (default 80), whole numbers from 1 to 100. The reject
     score must not be lower than the review score. FraudLabs Pro scores from 1 (low risk) to 100 (high risk).
3. Open **Fraud check** in the admin menu to test the connection. `valid` means FraudLabs Pro accepted the key;
   `invalidKey` means it refused it; `unknown` means it answered without saying (for example on the free plan).

## How a decision is made

The plugin takes the stricter of FraudLabs Pro's own status and your thresholds:

- below the review score and FraudLabs Pro says APPROVE: **approve**;
- at or above the review score, or FraudLabs Pro says REVIEW: **review**, the order is held for you;
- at or above the reject score, or FraudLabs Pro says REJECT: **reject**.

If FraudLabs Pro cannot be reached, does not answer within 15 seconds, or answers something unexpected, the order
goes to **review**. It is never approved automatically. Each order is screened once; the verdict is kept, so a retry
does not use a second credit.

On the order page you see the decision, the score, FraudLabs Pro's status and the reason. For an order held for
review, **Approve order** or **Reject order** records your decision and reports it to FraudLabs Pro (Feedback API),
which improves its future screening.

## Personal data sent to FraudLabs Pro

FraudLabs Pro receives, for each screened order, only:

| Data | Purpose |
|---|---|
| IP address the order was placed from | required by the vendor; location and proxy checks |
| Hash of the client e-mail address (`email_hash`, the vendor's documented SHA-1/SHA-256 hash); never the plain address | e-mail reputation and blacklist checks |
| Billing country, street address, city, state and postal code | address and location consistency |
| Order reference, amount and currency | transaction checks and matching feedback |
| Payment method kind (for example `creditcard`, `paypal`) | risk rules per method |
| First 6 or 8 digits of the card (BIN), when paid by card | issuing bank and country check |

The full card number, the card expiry and security code, the client's name, phone number and password are never
sent. After a review, only the FraudLabs Pro transaction id and the decision (approve or reject) are sent.

Mention FraudLabs Pro as a recipient of this data for fraud prevention in your privacy policy, and check the vendor's
own privacy policy and data processing terms for where and how long it keeps the data.

## Pre-creation scoring (host fraud check)

The plugin declares the `fraudScoring` capability (SDK `IFraudScoringPlugin`, unreleased at the time of writing). When it
is enabled, the host asks it for a score before a registration or an order is created and adds the answer to its own
fraud signals. This lookup sends only the caller's IP address, the domain of the e-mail address and the billing country.
No e-mail address (plain or hashed), name, street address or amount is sent, and nothing is stored by the plugin. If the
service fails, times out or the settings are unusable, no score is given and the host decides with its own signals.
Each lookup may be billed by the vendor.
