# DgDevelopment.Notifications.Abstractions

A tiny, dependency-free notification-sending contract plus a generic SMTP implementation, shared
by [`DgDevelopment.Identity`](https://github.com/dgastaldo/DgDevelopment.Identity) and
[`DgDevelopment.PrintServer`](https://github.com/dgastaldo/DgDevelopment.PrintServer) so both apps
send email through the same tested code instead of duplicating it, while each configures its own
SMTP host/credentials independently.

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

`SmtpNotificationService` implements it against plain SMTP (`System.Net.Mail`), reading
`Email:Host`, `Email:Port` (default 587), `Email:From`, `Email:Username`, `Email:Password` and
`Email:EnableSsl` (default true) from whatever `IConfiguration` the consuming app registers it
with. With no `Email:Host`/`Email:From` configured (the local dev/test default), it logs the email
instead of sending it, so a consuming app works out of the box without a real mail server.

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
(see `release-please-config.json`). Merging a Release PR tags the release, which
`.github/workflows/publish.yml` packs and pushes to this repo's own GitHub Packages NuGet feed.

While this repo is private, restoring the package (including in another repo's CI) needs a PAT
with `read:packages` added as a NuGet source:

```bash
dotnet nuget add source --username <github-username> --password <PAT> --store-password-in-clear-text \
  --name github "https://nuget.pkg.github.com/dgastaldo/index.json"
```

Once the repo is public, GitHub Packages serves it to anonymous `dotnet restore` with no
credentials needed at all.
