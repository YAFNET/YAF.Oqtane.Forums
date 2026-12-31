# YAF.NET Forums for Oqtane (preview)

[![Build](https://img.shields.io/github/actions/workflow/status/YAFNET/YAF.Oqtane.Forums/build.yml?branch=main&label=build)](https://github.com/YAFNET/YAF.Oqtane.Forums/actions/workflows/build.yml)
[![License](https://img.shields.io/github/license/YAFNET/YAF.Oqtane.Forums)](https://github.com/YAFNET/YAF.Oqtane.Forums/blob/main/LICENSE.md)

> [!WARNING]
> This is a preview to try out, **not for production sites**. There is no NuGet package yet, see [Limitations](#limitations).

Runs the [YAF.NET](https://yetanotherforum.net) forum inside an [Oqtane](https://www.oqtane.org) site at `/Forums`.
The Oqtane users are the accounts of the forum. Built with Oqtane 10.3.3 and YAF.NET 4.2.3 (.NET 10).

## Try it

```cmd
cd samples/YAF.Oqtane.TestSite
dotnet run
```

Oqtane and the forum install themselves at the first start (SQLite). Open <http://localhost:44358> and log in as
`host` with the password `Oqtane-Test-1234!` (from `appsettings.template.json`, **only for this local test site, never use it for a real site**). To start again,
stop the site and delete `Data` and `appsettings.json` in the folder of the test site.

End-to-end check of the running site, for a **fresh** installation (it creates a user, a topic and a module):

```cmd
dotnet run tests/smoke.cs
node tests/errors.mjs
```

## Use it in an Oqtane application

One line in `Program.cs`, after `AddOqtane`:

```csharp
builder.Services.AddOqtane(configuration, builder.Environment);
builder.AddYafForums();
```

and the sections `ConnectionStrings:YafForums`, `YafForums`, `BoardConfiguration`, `MailConfiguration` and
`VapidConfiguration` in `appsettings.json`, see `samples/YAF.Oqtane.TestSite/appsettings.template.json`.

### Security: the forum admin

**The Oqtane user with the name in `BoardConfiguration:Install:AdminUserName` is the forum admin.** The forum finds its
users only by the user name. If there is no Oqtane user with that name, anyone who registers it on the site gets the
administration of the forum. Use the name of the Oqtane host user (`host`), or create the user before you install the
forum, and don't delete it later. The same applies to every other forum user with special rights.

## How it works

- `AddYafForums` switches the service provider to Autofac and adds the services of YAF.
- `ForumsServerStartup` (an `IServerStartup`, found by Oqtane) adds the pipeline of the forum for the forum requests.
- `OqtaneBridgeSignInManager` and `UserProvisioningMiddleware`: the login cookie of Oqtane is the login of the forum,
  the forum user is created at the first visit. Logging out of the forum logs out of the site.
- The project `YAFNET.Oqtane.Forums.Client` has the Oqtane module "YAF.NET Forum", for now only a link to the forum.

## Limitations

- It can't be installed with the module upload of Oqtane, because of the line in `Program.cs` (Autofac).
- One forum per installation. Sites in a subfolder and several tenants are not supported or tested.
- The forum has its own layout, not the theme of the Oqtane site.
- Oqtane roles are not synchronized. Changes of the email address or user name in Oqtane are not taken over, a new user
  name is a new forum user.
- Only tested with SQLite and the default (static) render mode.

## Workarounds for YAF 4.2.3

Can be removed with YAF 4.2.4, except the last one:

- `YAFNET.Core` does not list its OpenTelemetry dependencies.
- `RoutedBranchApplicationBuilder`: `UseYafCoreForArea` with an area does not route the category urls (404).
- `UseYafCoreForArea` always adds the output cache, it fails in an application that has it already.
- `ForumImageStartupFilter`: images are linked without the area.
