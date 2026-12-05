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

- `SmtpNotificationService` - plain SMTP (`System.Net.Mail`). Reads `Email:Host`, `Email:Port`
  (default 587), `Email:From`, `Email:Username`, `Email:Password`, `Email:EnableSsl` (default
  true). With no `Email:Host`/`Email:From` configured (the local dev/test default), it logs the
  email instead of sending it, so a consuming app works out of the box without a real mail server.
- `FallbackNotificationService` - a generic composite: tries a primary `INotificationService`, and
  on any failure (including "not configured") falls through to a secondary one. Doesn't know or
  care what the two actually are - kept even though there's currently only one real
  implementation, so a future cloud-provider addition can plug in as the primary with
  `SmtpNotificationService` as its fallback without changing this package's shape.

No cloud-provider implementation exists right now: an Azure Communication Services Email package
and a SendGrid one were both tried and dropped (ACS is being retired as a standalone offering by
Microsoft on 2028-09-30, and SendGrid wasn't chosen as its replacement) - see this repo's git
history (`DgDevelopment.Notifications.Acs`/`DgDevelopment.Notifications.SendGrid`) if a future
provider decision wants to reuse that shape. Until then, every consumer should use
`SmtpNotificationService` directly, e.g. pointed at an Aruba mailbox.

## Using it

```bash
dotnet add package DgDevelopment.Notifications.Abstractions
```

```csharp
builder.Services.AddSingleton<INotificationService, SmtpNotificationService>();
```

Each app supplies its own `Email:*` configuration (`appsettings.json`, environment variables,
whatever it already uses) - there is no shared credentials, only the contract and the sending code
are shared.

## Versioning and publishing

Conventional Commits + [release-please](https://github.com/googleapis/release-please) on `main`
(see `release-please-config.json`). Merging a Release PR tags the release and triggers the
publish job in `.github/workflows/release-please.yml` (packs and pushes to this repo's own GitHub
Packages NuGet feed - in the same workflow run as release-please itself, not a separate
`on: push: tags` workflow, since GitHub Actions doesn't let a ref pushed with the run's own
`GITHUB_TOKEN` trigger further workflows).

GitHub Packages' NuGet feed requires authentication unconditionally, even though this repo and its
package are public - `dotnet restore`/`dotnet add package` needs a `packageSourceCredentials`
entry in the consumer's `nuget.config` (`Username` = your GitHub username, `ClearTextPassword` = a
classic PAT with the `read:packages` scope), not just an anonymous source. See
`DgDevelopment.Identity`'s or `DgDevelopment.PrintServer`'s own `nuget.config` for the exact shape.
