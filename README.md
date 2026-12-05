# DgDevelopment.Notifications.Abstractions

A notification-sending contract plus several interchangeable implementations, shared by
[`DgDevelopment.Identity`](https://github.com/dgastaldo/DgDevelopment.Identity) and
[`DgDevelopment.PrintServer`](https://github.com/dgastaldo/DgDevelopment.PrintServer) so both apps
send email through the same tested code instead of duplicating it, while each configures its own
credentials independently.

MIT-licensed on purpose: neither consumer's own license (Identity is closed-source, PrintServer is
AGPL-3.0 and meant to be reusable by third parties on its own) is affected by depending on this
package, in either direction.

## What's here

```csharp
public interface INotificationService
{
    Task SendEmailAsync(string recipient, string subject, string body, CancellationToken ct = default);
}
```

Three packages, split so a consumer that only wants plain SMTP (e.g. PrintServer) doesn't pull in
the Azure or SendGrid SDKs:

- **`DgDevelopment.Notifications.Abstractions`** (core, no cloud-provider dependency):
  - `SmtpNotificationService` - plain SMTP (`System.Net.Mail`). Reads `Email:Host`, `Email:Port`
    (default 587), `Email:From`, `Email:Username`, `Email:Password`, `Email:EnableSsl` (default
    true). With no `Email:Host`/`Email:From` configured (the local dev/test default), it logs the
    email instead of sending it, so a consuming app works out of the box without a real mail
    server.
  - `FallbackNotificationService` - a generic composite: tries a primary `INotificationService`,
    and on any failure (including "not configured") falls through to a secondary one. Doesn't know
    or care what the two actually are.
- **`DgDevelopment.Notifications.SendGrid`** (depends on the core package + `SendGrid`)
  **- deprecated, see below**:
  - `SendGridEmailNotificationService` - SendGrid. Reads `Email:SendGrid:ApiKey`,
    `Email:SendGrid:SenderAddress` (must be a verified sender/domain in that SendGrid account) and
    `Email:SendGrid:SenderName`. Same throw-on-failure behavior as `AcsEmailNotificationService`
    below.
- **`DgDevelopment.Notifications.Acs`** (depends on the core package + `Azure.Communication.Email`)
  **- deprecated, see below**:
  - `AcsEmailNotificationService` - Azure Communication Services Email. Reads
    `Email:Acs:ConnectionString` and `Email:Acs:SenderAddress` (must be a verified sender in that
    ACS Email domain). Throws (rather than silently logging) when unconfigured, or - for
    `SendGridEmailNotificationService` - when the provider itself answers with a non-success
    status - that's what lets `FallbackNotificationService` fall through to a secondary
    implementation instead of the failure being swallowed.

### Both cloud-provider packages are deprecated - use plain SMTP for now

`DgDevelopment.Notifications.Acs` is deprecated because Microsoft is retiring Azure Communication
Services as a standalone offering on **2028-09-30** (Azure Message Center notice AZ557117), and
has already stopped accepting new ACS customers/resources since **2026-10-23**.
`DgDevelopment.Notifications.SendGrid` was added as its planned replacement but is *also*
deprecated - it isn't the provider actually going forward with. Both existing SDKs keep working
(the `AcsEmailNotificationService`/`SendGridEmailNotificationService` classes are only marked
`[Obsolete]`, a compiler warning rather than an error, and both packages stay published), but
**until a real replacement provider is chosen, use `SmtpNotificationService` directly** (e.g.
pointed at an Aruba mailbox) rather than either cloud package.

## Using it

Plain SMTP (the currently-recommended path - e.g. PrintServer, or Identity until a cloud provider
is chosen):

```bash
dotnet add package DgDevelopment.Notifications.Abstractions
```

```csharp
builder.Services.AddSingleton<INotificationService, SmtpNotificationService>();
```

Either deprecated cloud package still works the same way, as the normal relay with a plain SMTP
account as a fallback when it's unreachable or not configured - swap in
`SendGridEmailNotificationService`/`AcsEmailNotificationService` for the primary:

```csharp
builder.Services.AddSingleton<SmtpNotificationService>();
// + the cloud provider's own singleton registration
builder.Services.AddSingleton<INotificationService>(sp => new FallbackNotificationService(
    sp.GetRequiredService<SendGridEmailNotificationService>(), // or AcsEmailNotificationService
    sp.GetRequiredService<SmtpNotificationService>(),
    sp.GetRequiredService<ILogger<FallbackNotificationService>>()));
```

Each app supplies its own `Email:*` configuration (`appsettings.json`, environment variables,
whatever it already uses) - there is no shared Azure resource or shared credentials, only the
contract and the sending code are shared.

## Versioning and publishing

Conventional Commits + [release-please](https://github.com/googleapis/release-please) on `main`,
one component per package (see `release-please-config.json`) - a commit touching only
`src/DgDevelopment.Notifications.Acs/**` or `src/DgDevelopment.Notifications.SendGrid/**` versions
and tags just that package (`acs-vX.Y.Z`/`sendgrid-vX.Y.Z`), the root package keeps plain `vX.Y.Z`
tags. Merging a Release PR tags the release and triggers that package's own publish job in
`.github/workflows/release-please.yml` (packs and pushes to this repo's own GitHub Packages NuGet
feed - in the same workflow run as release-please itself, not a separate `on: push: tags`
workflow, since GitHub Actions doesn't let a ref pushed with the run's own `GITHUB_TOKEN` trigger
further workflows).

GitHub Packages' NuGet feed requires authentication unconditionally, even though this repo and its
packages are public - `dotnet restore`/`dotnet add package` needs a `packageSourceCredentials`
entry in the consumer's `nuget.config` (`Username` = your GitHub username, `ClearTextPassword` = a
classic PAT with the `read:packages` scope), not just an anonymous source. See
`DgDevelopment.Identity`'s or `DgDevelopment.PrintServer`'s own `nuget.config` for the exact shape.
