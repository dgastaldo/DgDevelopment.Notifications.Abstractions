# DgDevelopment.Notifications.Abstractions

A notification-sending contract plus a plain-SMTP implementation, shared by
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

One package, no cloud-provider dependency:

- `SmtpNotificationService` - plain SMTP (`System.Net.Mail`). Reads `Email:Host`, `Email:Port`
  (default 587), `Email:From`, `Email:Username`, `Email:Password`, `Email:EnableSsl` (default
  true). With no `Email:Host`/`Email:From` configured (the local dev/test default), it logs the
  email instead of sending it, so a consuming app works out of the box without a real mail
  server.
- `FallbackNotificationService` - a generic composite: tries a primary `INotificationService`,
  and on any failure (including "not configured") falls through to a secondary one. Doesn't know
  or care what the two actually are - kept even with only one real implementation, since it's
  provider-agnostic and costs nothing to keep around for a future second provider.

### Azure Communication Services and SendGrid were tried, then removed

Two earlier cloud-provider packages, `DgDevelopment.Notifications.Acs` (Azure Communication
Services) and `DgDevelopment.Notifications.SendGrid`, were deprecated and then removed outright -
not just marked `[Obsolete]`. ACS because Microsoft is retiring it as a standalone offering
(**2028-09-30**, Azure Message Center notice AZ557117) and had already stopped accepting new
ACS customers/resources since **2026-10-23**; SendGrid because it was only ever a stop-gap
replacement and was never the provider actually going forward with. Plain SMTP
(`SmtpNotificationService`, e.g. an Aruba mailbox) is the only supported path for now. Their
source, tests, and `release-please`/publish wiring are still in this repo's git history
(see the commits removing `src/DgDevelopment.Notifications.Acs/` and
`src/DgDevelopment.Notifications.SendGrid/`) if a future provider decision wants the same
split-package shape again.

## Using it

```bash
dotnet add package DgDevelopment.Notifications.Abstractions
```

```csharp
builder.Services.AddSingleton<INotificationService, SmtpNotificationService>();
```

Each app supplies its own `Email:*` configuration (`appsettings.json`, environment variables,
whatever it already uses) - there is no shared Azure resource or shared credentials, only the
contract and the sending code are shared.

## Versioning and publishing

Conventional Commits + [release-please](https://github.com/googleapis/release-please) on `main`
(see `release-please-config.json`). Merging a Release PR tags the release and triggers the
publish job in `.github/workflows/release-please.yml` (packs and pushes to this repo's own GitHub
Packages NuGet feed - in the same workflow run as release-please itself, not a separate
`on: push: tags` workflow, since GitHub Actions doesn't let a ref pushed with the run's own
`GITHUB_TOKEN` trigger further workflows).

GitHub Packages' NuGet feed requires authentication unconditionally, even though this repo and its
packages are public - `dotnet restore`/`dotnet add package` needs a `packageSourceCredentials`
entry in the consumer's `nuget.config` (`Username` = your GitHub username, `ClearTextPassword` = a
classic PAT with the `read:packages` scope), not just an anonymous source. See
`DgDevelopment.Identity`'s or `DgDevelopment.PrintServer`'s own `nuget.config` for the exact shape.
