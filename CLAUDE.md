# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

EasyMQTTnet is a small NuGet library (`EasyMQTTnet`) that wraps MQTTnet in an opinionated, type-based publish/subscribe API: messages are plain .NET DTO classes, routed by their type and serialized as JSON with Newtonsoft.Json. Targets `net10.0`.

## Commands

```bash
dotnet restore
dotnet build --configuration Release
dotnet test                                              # all tests
dotnet test --filter "FullyQualifiedName~PublishTest"    # single test
dotnet pack ./EasyMQTTnet/EasyMQTTnet.csproj --configuration Release
```

Tests (MSTest, `EasyMQTTnetTests/`) are integration tests against an **in-process MQTT broker** (`MQTTnet.Server`), started once per run in `TestBroker.cs` (`[AssemblyInitialize]`) on a free loopback port. No network, public broker or Docker needed. Use `TestBroker.ConnectionString` in tests.

## Architecture

Three files in `EasyMQTTnet/`:

- `EasyMqttFactory.CreateBus(connectionString)` parses a `key=value` string (`server=...`, `port=...`, separated by `,` or `;`; defaults `localhost`/`1883`) and returns an `IBus`.
- `IBus`: `IsConnected`, `Publish<T>`, `Subscribe<T>(Action<T>)`, `IDisposable`.
- `MessageBus` is the only implementation. Important behaviors:
  - The constructor connects synchronously (MQTT 3.1.1, clean session, random GUID client ID). Connection failure is logged to the console, not thrown — callers check `IsConnected`.
  - `Publish`/`Subscribe` are synchronous wrappers over async MQTTnet calls (`GetAwaiter().GetResult()`) and silently no-op / return `false` when not connected.
  - **Topic (routing key) = `{assembly manifest module name}/{type full name}`**, with `+` (nested types) replaced by `_`.
  - On receive, the topic is reversed: the assembly is loaded via `Assembly.LoadFrom` from the directory of the EasyMQTTnet assembly, the type resolved by name (`_` → `+`), and the payload deserialized to it. This means the message type's assembly must exist next to EasyMQTTnet.dll on the subscriber side, and type names containing `_` will not round-trip correctly.
  - Handlers are stored in a `Dictionary<topic, Action<object>>`, so only one subscription per message type per bus (a second `Subscribe<T>` throws on `Add`).
  - On disconnect, a reconnect is attempted (fire-and-forget).

## Versioning & release

- Version is computed by GitVersion.MsBuild from git tags (`tag-prefix: [vV]`); there is no version in the csproj.
- CI (`.github/workflows/build.yml`) builds and tests on pushes to `master` touching `EasyMQTTnet/**` and on PRs.
- Pushing a `v*` tag triggers `.github/workflows/publish.yml`, which packs and pushes to nuget.org.
- The root `README.md` is packed into the NuGet package (`PackageReadmeFile`).
