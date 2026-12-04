# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.2] - 2026-12-04

### Added

- The listing icon: the official FraudLabs Pro logo from the vendor's website, shipped as `assets/icon.svg` and named
  by `icon` in `plugin.json`, so the marketplace and the admin show it instead of the colour block.

## [1.0.1] - 2026-12-03

### Fixed

- The documentation, support and repository links point to the plugin's real repository
  (`innovayse/hostpanel-fraudlabspro`); they led to a repository that does not exist.

### Changed

- Admin order screening sends the client e-mail as `email_hash` (the vendor's documented hash: `fraudlabspro_` prefix,
  65,536 SHA-1 rounds, then SHA-256, lower-case hex) instead of the plain address.

### Security

- The order reference, which the SDK treats as masked data, is no longer written to the screening, review and store
  failure logs.

## [1.0.0]

The first release; the version in `plugin.json` and the project is 1.0.0, and the release tag is `v1.0.0`.

### Added

- Fraud scoring for the host (`IFraudScoringPlugin`): rates a registration or an order before it is created with the
  FraudLabs Pro Screen Order API, and answers no score (never an exception) when the plugin is not set up or the
  service fails.
- Screening of an order with the Screen Order API, mapped to approve, review or reject with operator thresholds,
  stored once per order, failing closed to review; the verdict and score on an admin page; a connection test; the
  review outcome sent back with the Feedback API.
- Built on `Hostpanel.Sdk` 3.19.0, manifest version 2, for host 0.12.0 or later. **Requires the next SDK release:**
  `IFraudScoringPlugin` (capability `fraudScoring`) is not in any released SDK yet (3.18.0 is the latest), so this
  version cannot be built from nuget.org or released until that SDK and the host release that ships it are out. The SDK
  version 3.19.0 and the host version 0.12.0 are provisional; confirm both against the SDK's `PluginSdkHostReleases`
  table before tagging. Not yet tested against the vendor's test environment.
