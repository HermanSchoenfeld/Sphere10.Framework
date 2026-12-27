# Named service registrations

Registration and lookup of several implementations of one service type by name, on top of Microsoft.Extensions.DependencyInjection.

`AddNamedTransient`, `AddNamedSingleton` and `AddNamed` register an implementation under its concrete type, record its name and register `INamedLookup<TService>` the first time a service type is named. `GetNamedService<T>`, `GetRequiredNamedService<T>` and `HasNamedService<T>` then resolve an implementation by name. Each registration also maps the service type itself to that implementation as a singleton, so resolving the unnamed service returns the last named registration. The name maps live in the static `NamedLookupInfo`, so they are shared by every service collection in the process, and adding a name twice throws.

The types are part of the `Sphere10.Framework.Data` package, whose [forms](../Forms/README.md) name their providers, sources, rule sets and evaluators with them, and they keep their namespaces. `INamedLookup<T>`, `NamedLookup<T>` and `NamedLookupInfo` are in `Sphere10.Framework.Application`, and both extension classes are in `Microsoft.Extensions.DependencyInjection`. Up to Framework 3.2.9 they were in the `Sphere10.Framework.Application` assembly, which forwards them, so an assembly built against it still loads. The other service-collection helpers are the [extension methods](../../Sphere10.Framework.Application/Extensions/README.md) of `Sphere10.Framework.Application`.

```csharp
services.AddNamedSingleton<IExporter, CsvExporter>("csv");
services.AddNamedSingleton<IExporter, JsonExporter>("json");

var exporter = provider.GetRequiredNamedService<IExporter>("json");
```

`AddNamedSingleton` and `AddNamedTransient` also take a factory. A factory has no concrete type to record, so it becomes a keyed registration of its own service collection under the name, which the lookup reads beside the name map. Such a name belongs to that collection only. Several factories may return the same concrete type under different names, another collection in the process may reuse the names, and the unnamed service is left as it was. A name that is already taken for the service type, by either kind of registration, throws.

```csharp
services.AddNamedSingleton<IExporter>("csv", provider => new CsvExporter(provider.GetRequiredService<ExportOptions>()));
services.AddNamedTransient<IExporter>("json", _ => new JsonExporter());

var exporter = provider.GetNamedService<IExporter>("csv");
```

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`INamedLookup<T>`](INamedLookup.cs) | interface | Indexer and `ContainsKey` over the named implementations of one service type |
| [`IServiceCollectionNamedRegistrationsExtensions`](NamedRegistrationsServiceCollectionExtensions.cs) | static class | `AddNamedTransient`, `AddNamedSingleton` (each by implementation type or by factory), `AddNamed` and `HasNamedImplementationFor` on `IServiceCollection` |
| [`IServiceProviderNamedRegistrationsExtensions`](IServiceProviderNamedRegistrationsExtensions.cs) | static class | `GetNamedService`, `GetRequiredNamedService` and `HasNamedService` on `IServiceProvider` |
| [`NamedLookup<T>`](NamedLookup.cs) | class | `INamedLookup<T>` that resolves a name through the process-wide name map or, for a factory, through the provider's keyed services |
| [`NamedLookupInfo`](NamedLookupInfo.cs) | static class | Process-wide maps from service type to its names and implementation types |
