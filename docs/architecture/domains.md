# Framework Domains

The Sphere10 Framework comprises a variety of interconnected projects and domains. A **domain** is a collection of code artifacts that are logically related in the abstraction they model. Domains can span multiple architectural tiers (UI, Business Logic, Data) and represent a vertical slice through the architecture.

For complete architecture overview, see [Sphere10 Framework Architecture](sphere10-framework.md).

---

## Sphere10 Framework Domains

The core framework provides **40+ domains** across system, processing, data, and presentation tiers.

### System Tier Domains (Sphere10.Framework)

Core utilities usable across any .NET application (desktop, web, mobile, server, embedded).

| Domain | Purpose | Tools | 
|--------|---------|-------|
| **Collections** | Advanced collection types: B-trees, merkle trees, paged collections, transactional, observable | Tools.Collection |
| **Cryptography** | Hashing, signatures, encryption, key derivation, post-quantum algorithms | Tools.Crypto |
| **Encoding** | Hex, Base32, Base62, endian conversion | HexEncoding, Base32Encoding, Base62Encoding, EndianBitConverter |
| **Extensions** | 200+ extension methods for .NET core types | Extension methods (no facade) |
| **Exceptions** | Custom exception types and exception handling utilities | Tools.Exceptions |
| **Functional** | Functional programming support: expressions, lambdas, operators | Tools.Expressions, Tools.Lambda, Tools.OperatorTool |
| **Introspection** | Fast reflection library, type discovery, member inspection | Tools.Reflection |
| **IO** | Endian-aware file I/O, stream tools, temporary file management | Tools.FileSystem |
| **Logging** | Multi-target logging framework with filtering and formatting | SystemLog, ILogger |
| **Math** | Mathematical utilities: RNG, bloom filters, fixed-point math | Tools.Maths |
| **Memory** | Buffer operations, memory allocation, unit conversion | Tools.Memory |
| **Network** | URL parsing, query strings and MIME types, with no networking | Tools.Url, Tools.FileSystem.GetMimeType |
| **Objects** | Clone, compare, merge, introspection tools | Tools.Objects |
| **ObjectSpaces** | Typed dimensions, tracked identity, indexes and transactional file storage | ObjectSpaceBuilder |
| **Serialization** | Object serialization across binary, JSON, XML formats | Tools.Serialization |
| **Streams** | Bit streams, blocking streams, bounded streams, stream pipelines | Tools.Streams |
| **Text** | String parsers, inflectors, regex builders, HTML utilities | Tools.Text |
| **TextWriters** | Console, debug, file-based, and custom TextWriter implementations | Tools.TextWriters |
| **Threading** | Multi-threading utilities, synchronization primitives | Tools.Threading |
| **Types** | Type activation, resolution, type-based switches | Tools.Types |
| **Values** | Futures, GUIDs, enums, results, value ranges | Tools.Values |
| **XML** | Deep XML serialization, XPath support | Tools.XML |

The core compiles against an allowlist of .NET assemblies (no drawing, HTTP, mail or sockets), as the [core README](../../src/Sphere10.Framework/README.md#allowed-net-assemblies) describes. Its domains share the `Sphere10.Framework` namespace, apart from the `Tools` facades and the opt-in `Sphere10.Framework.FastReflection` and `ExtensionProperties` extension namespaces.

### Communications Tier Domains (Sphere10.Framework.Communications)

Networking that the core library leaves out.

| Domain | Purpose | Tools |
|--------|---------|-------|
| **Protocol** | Typed commands, requests, responses and handshakes over a `ProtocolChannel` | ProtocolBuilder, ProtocolOrchestrator |
| **Channels** | Anonymous pipes, TCP, UDP and WebSockets | AnonymousPipe, UDPChannel, TCPChannel, ClientWebSocketsChannel |
| **RPC** | Attribute-driven JSON-RPC server and client over TCP | JsonRpcServer, JsonRpcClient |
| **Network** | DNS, ping, traceroute, WHOIS, port probes, protocol decoding, SMTP mail and downloads | Tools.Network, Tools.Mail, Tools.Web.Downloader |

### Processing Tier Domains (Sphere10.Framework.Application)

Application lifecycle, DI, configuration, plugin management, and UI-independent presentation logic.

| Domain | Purpose | Tools |
|--------|---------|-------|
| **Dependency Injection** | Service registrations, scopes and provider resolution | Microsoft.Extensions.DependencyInjection |
| **Configuration** | Settings management, environment-aware configuration | Tools.Config / SettingsObject |
| **Plugin System** | Named startup contributors, block contributions and application lifecycle tasks | ApplicationPluginBuilderBase |
| **Command-Line** | Declarative args, nested commands and positional values, with defaults, groups, validation, help and messages for the person | CommandLineArguments over System.CommandLine |
| **Encryption** | `[EncryptedString]` members encrypted with the application secret | ObjectEncryptor |
| **Environment** | Running processes as a data source, and process-tree helpers | ProcessDataSource, ProcessExtensions |
| **UI** | Application ownership, menus, definition-owned activation, screen hosts, lifecycle and guarded exit | ApplicationBase / IApplicationScreenHost |

The [shared UI framework](../../src/Sphere10.Framework.Application/README.md#shared-ui-framework) has no UI framework dependencies. WinForms and Blazor supply their control/component types, rendering, UI dispatch and resource ownership through platform adapters.

The runtime root is `IApplication`, exposing live blocks and successful `LoadedPlugins`. Blocks own menus and screen definitions; host selection and retained screen instances stay on `ScreenHost`. Parent/source links identify ownership, and commands execute through their runtime objects. The root runs name-keyed plugin tasks, exposes `Logger` and `Disposables`, and coordinates confirmed exit. With splash screens enabled, WinForms uses native lifecycle splashes and closes its form after shutdown; Blazor runs tasks once per interactive circuit. See [application lifecycle](../../src/Sphere10.Framework.Application/README.md#application-initialization-and-shutdown).

### Data Tier Domains (Sphere10.Framework.Data.*)

Multi-database abstraction layer with support for SQL Server, SQLite, Firebird, NHibernate.

| Domain | Purpose | Tools |
|--------|---------|-------|
| **Database Abstraction** | Unified ADO.NET abstraction across multiple databases | Tools.Data |
| **Query Building** | Fluent SQL query construction, parameter binding | Tools.Query |
| **SQL Server Provider** | Microsoft SQL Server-specific implementations | Tools.MSSQL |
| **SQLite Provider** | Embedded SQLite implementations | Tools.Sqlite |
| **Firebird Provider** | Firebird database-specific features | FirebirdDAC |
| **NHibernate Provider** | NHibernate ORM integration layer | Tools.NHibernate |
| **CSV Support** | CSV file reading/writing with type conversion | Tools.CSV |
| **Object Spaces** | Typed object storage with explicit save or dirty-flag autosave | ObjectSpaceBuilder |

### Presentation Tier Domains

UI frameworks for desktop, web, and cross-platform applications.

| Domain | Purpose | Tools |
|--------|---------|-------|
| **Windows Forms** | Data binding, validation, component library | Tools.WinForms |
| **Windows Forms + SQLite** | Windows Forms with SQLite data binding | Tools.WinForms.Sqlite |
| **Windows Forms + SQL Server** | Windows Forms with SQL Server data binding | Tools.WinForms.MSSQL |
| **Windows Forms + Firebird** | Windows Forms with Firebird data binding | Tools.WinForms.Firebird |
| **Web** | HTML formatting, sitemaps, presentation models | Tools.Web.Html |
| **ASP.NET Core** | HTTP, middleware, logging, lifecycle | Tools.Web.AspNetCore |
| **ASP.NET Core MVC** | Routing, forms, filters, action results | Tools.Web.Mvc |
| **ASP.NET Core Blazor** | Restored modals, tables, grids, wizards, application shells | Sphere10.Framework.Web.AspNetCore.Blazor |
| **Drawing** | Cross-platform graphics, image manipulation | Tools.Drawing |

### Windows Integration Domains (Sphere10.Framework.Windows.*)

Windows platform-specific functionality.

| Domain | Purpose | Tools |
|--------|---------|-------|
| **Registry** | Windows registry access and manipulation | Tools.WinTool |
| **Services** | Windows service management and queries | Tools.WinTool |
| **Event Logging** | Windows event log reading/writing | Tools.WinTool |
| **Privileges** | User privilege elevation and checking | Tools.WinTool |
| **LevelDB** | LevelDB key-value storage integration | Tools.LevelDB |

### Platform-Specific Domains

Native integration for mobile and alternative platforms.

| Domain | Purpose | Tools |
|--------|---------|-------|
| **iOS Integration** | Xamarin.iOS utilities and native API wrappers | Tools.iOSTool |
| **Android Integration** | Xamarin.Android utilities and native API wrappers | Tools.AndroidTool |
| **macOS Integration** | Xamarin.macOS utilities and native API wrappers | Tools.macOSTool |
| **.NET Framework** | .NET Framework 4.8 specific utilities | Tools.NETFramework |
| **.NET Core / Modern .NET** | .NET 5.0+ specific utilities | Tools.NETCore |

## Domain Relationships

### Dependency Hierarchy

```
System Tier (Sphere10.Framework)
├── Collections, Crypto, Serialization, URLs, etc.
│   ↑ (all depend on core utilities)
│
Communications Tier (Sphere10.Framework.Communications)
├── Protocols, channels, RPC, network tools
│   ↑ (depends on System Tier)
│
Processing Tier (Sphere10.Framework.Application)
├── Component Registry, Configuration, Plugins
│   ↑ (depends on System, Data and Communications Tiers)
│
Data Tier (Sphere10.Framework.Data.*)
├── Database Abstraction, Providers (SQLite, MSSQL, etc.)
│   ↑ (depends on System Tier)
│
Presentation Tier
├── Windows Forms, Web/Blazor, Drawing
│   ↑ (depends on System + Data Tiers)
│
Consensus Tier (Sphere10.Framework.Consensus)
├── Consensus rules, validation primitives
│   ↑ (depends on System + Data + Communications Tiers)
```

### Cross-Cutting Concerns

| Concern | Implemented Via | Tools |
|---------|-----------------|-------|
| **Logging** | System.Logging domain | SystemLog, ILogger |
| **Caching** | System.Cache domain | Tools.Cache |
| **Configuration** | Application.Configuration domain | Tools.Config / SettingsObject |
| **Dependency Injection** | Service registration and application scopes | Microsoft.Extensions.DependencyInjection |
| **Persistence** | Core ObjectSpaces domain, in the `Sphere10.Framework` namespace | ObjectSpaceBuilder |
| **Cryptography** | System.Cryptography domain | Tools.Crypto |

---

## When to Use Each Domain

### Building a Desktop Application (Windows Forms)

1. **System Tier**: Collections, Serialization, Logging, Threading
2. **Processing Tier**: Component Registry, Configuration
3. **Data Tier**: Database Abstraction + Provider (SQLite/MSSQL)
4. **Presentation Tier**: Windows Forms + Windows (for registry/services)

### Building a Web Application (ASP.NET Core + Blazor)

1. **System Tier**: All core utilities as needed
2. **Processing Tier**: Component Registry, Configuration, Plugins
3. **Data Tier**: Database Abstraction + Provider
4. **Presentation Tier**: Web/Blazor, Drawing (for charts/graphics)

### Building a Blockchain DApp

1. **System Tier**: All core utilities (Collections, Crypto, Serialization), with Communications for networking
2. **Processing Tier**: Component Registry, Configuration, Plugins
3. **Data Tier**: Database Abstraction, ObjectSpaces
4. **Presentation Tier**: Blazor components, Drawing
5. **DApp Tier**: Blocks, Wallets, Consensus, Node

### Building a Mobile App (iOS/Android)

1. **System Tier**: Core utilities (Collections, Crypto, Serialization)
2. **Processing Tier**: Component Registry, Configuration
3. **Data Tier**: Database Abstraction + Provider (SQLite)
4. **Platform Tier**: iOS/Android specific tools
5. **Communications**: Networking for remote APIs

---

## Related Documentation

- [Sphere10 Framework Architecture](sphere10-framework.md) — Complete architecture overview
- [Tools Reference](../tools-reference.md) — Complete Tools.* namespace catalog
- [3-Tier Architecture](../guidelines/3-tier-architecture.md) — Architecture pattern
- [Code Styling Guidelines](../guidelines/code-styling.md) — Coding conventions

