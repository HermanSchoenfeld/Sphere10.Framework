# Product information and usage

Product identity read from assembly attributes or supplied in code, usage counters, running-instance counts, string-token resolvers and the records of support requests.

`IProductInformationProvider` supplies a `ProductInformation` object. By default `AssemblyAttributesProductInformationProvider` reads it once from the entry assembly's [product attributes](../Attributes/README.md). `Sphere10FrameworkBuilder.UseAssemblyInfo` and `WithProductInformation` select another assembly or a supplied object through `ProductServicesServiceCollectionExtensions`. `IProductServicesProvider` combines product information with `IProductUsageServices` and `IProductInstancesCounter`, and its default implementation, `ProductServicesProvider`, is in [Core application services](../Core/README.md).

`ProductUsageServices` keeps first-run dates and run counts for the current user and for the machine in two `UsageSettings` records, and it saves both on each increment. It also exposes per-user and per-machine dictionaries that are stored as an encrypted JSON string, so they need an application secret, as [Settings](../Settings/README.md#encryption) describes.

The usage record is opt-in. The application module registers no `IProductUsageServices`, so an application keeps no usage settings until its builder calls `UseProductUsageServices()` (the record and its tokens) or `UseUsageTracking()` (the record, its tokens and `IncrementUsageByOneInitializer`, which counts each start). `ProductUsageExtensions` also offers `AddProductUsageServices` and `AddUsageTracking` for a module's service collection. A record that the host or a module registered first stays, and repeated calls register each service once. Without a record, the usage members of `IProductServicesProvider` throw `InvalidOperationException`, and code that runs in either kind of application reads `GetService<IProductUsageServices>()` and treats null as unknown.

`BugReport` and `ProductComment` are records for the support transport in [Product support requests](../Support/README.md).

## Tokens

The application module registers two `ITokenResolver` services, and enabling the usage record adds `ProductUsageInformationTokenResolver`. When the framework starts, it plugs them into [`Tools.Text.FormatEx`](../../Sphere10.Framework/Text/README.md#token-formatting), after the built-in resolver, and it unplugs them when the framework ends. So while the framework runs, any text can name the product's details, and a later start answers for its own product. The first resolver that knows a token answers it:

| Token | Answered by | Value |
|---|---|---|
| `{ProductName}`, `{ProductDescription}`, `{CompanyName}`, `{CompanyNumber}`, `{CopyrightNotice}` | `ApplicationTokenResolver` | The `ProductInformation` field of that name |
| `{ProductVersion}` | `ApplicationTokenResolver` | `Major.Minor`, such as `1.8` |
| `{ProductLongVersion}` | `ApplicationTokenResolver` | `Major.Minor.Build.Revision`, such as `1.8.1.0` |
| `{ProductCode}` | `ApplicationTokenResolver` | The product code's 32 hexadecimal digits, without hyphens or braces |
| `{CompanyUrl}`, `{ProductUrl}`, `{ProductPurchaseUrl}` | `ApplicationTokenResolver` | The product's links |
| `{UserDataDir}`, `{SystemDataDir}` | `ApplicationTokenResolver` | The local application data folder, and the common one (the local one on Linux) |
| `{StartPath}`, `{CurrentYear}`, `{CurrentDate}` | The built-in resolver | The executable's folder, the year and the date and time |
| `{FirstUsedDateByUserUTC}`, `{DaysUsedByUser}`, `{NumberOfUsesByUser}` and their `BySystem` forms | `ProductUsageInformationTokenResolver`, in an application that enabled the usage record | The usage counters of `IProductUsageServices`. Other tokens never open the record |

`ProductInformationTokenResolver` knows the same product tokens, but `ApplicationTokenResolver` answers them first. A product field that is null counts as unknown and goes on to the next resolver, and a token that no resolver knows stays as written. A field's own value may hold tokens, such as an `[AssemblyCopyright]` of `"Copyright 2015 - {CurrentYear}"`, and is formatted in turn. A product that should be described whatever assembly hosts it names itself with `UseAssemblyInfo(typeof(Program).Assembly)`, so that a test runner or another host does not become the product.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`ApplicationTokenResolver`](ApplicationTokenResolver.cs) | class | Resolves `UserDataDir`, `SystemDataDir`, `StartPath`, `CurrentYear` and the product, company and URL tokens |
| [`AssemblyAttributesProductInformationProvider`](AssemblyAttributesProductInformationProvider.cs) | class | Reads `ProductInformation` once from an assembly's product attributes, defaulting to the entry assembly |
| [`AssemblyInfoProductServicesProvider`](AssemblyInfoProductServicesProvider.cs) | class | `ProductServicesProvider` whose product information comes from a chosen assembly's attributes |
| [`BugReport`](BugReport.cs) | class | Support request carrying the bug description, the exception's diagnostic text and log entries |
| [`ClientRequest`](ClientRequest.cs) | abstract class | Base support request with the sender, `UserType`, description, sender product information, service version and at most `MaxAttachments` (2) attachments |
| [`ClientRequestAttachment`](ClientRequestAttachment.cs) | class | A file attached to a support request, such as a screenshot: its `FileName` and at most `MaxBytes` (1 MiB) of `Data` |
| [`HelpType`](HelpType.cs) | enum | Help resource format: `None`, `PDF`, `CHM`, `RTF` or `URL` |
| [`IProductInformationProvider`](IProductInformationProvider.cs) | interface | Supplies the application's `ProductInformation` |
| [`IProductInstancesCounter`](IProductInstancesCounter.cs) | interface | Counts the running instances of the product |
| [`IProductServicesProvider`](IProductServicesProvider.cs) | interface | Combines product information, usage services and the instance counter in one service |
| [`IProductUsageServices`](IProductUsageServices.cs) | interface | Usage statistics, `IncrementUsageByOne` and encrypted per-user and per-machine property dictionaries |
| [`ProductComment`](ProductComment.cs) | class | Support request carrying a user's comment about the product |
| [`ProductInformation`](ProductInformation.cs) | class | `SettingsObject` with company, product, version, URL, author, publisher, copyright and help-resource details |
| [`ProductInformationTokenResolver`](ProductInformationTokenResolver.cs) | class | Resolves the company, product, version, copyright and URL tokens from `ProductInformation` |
| [`ProductUsageExtensions`](ProductUsageExtensions.cs) | static class | `UseProductUsageServices` and `UseUsageTracking` on the builder, and `AddProductUsageServices` and `AddUsageTracking` on a service collection, which enable the usage record and the count of starts |
| [`ProductUsageInformation`](ProductUsageInformation.cs) | class | First-use dates, days used and run counts for the machine and for the current user |
| [`ProductUsageInformationTokenResolver`](ProductUsageInformationTokenResolver.cs) | class | Resolves the usage tokens, such as `DaysUsedByUser`, through the framework's `IProductUsageServices` |
| [`ProductUsageServices`](ProductUsageServices.cs) | class | `IProductUsageServices` that stores usage counters and encrypted properties in user and global settings |
| [`StandardProductInstancesCounter`](StandardProductInstanceCounter.cs) | class | Counts processes with the same name as the current process |
| [`UserType`](UserType.cs) | enum | Kind of requester: `System`, `HomeUser`, `SmallBusiness`, `MediumBusiness` or `Corporation` |

### Extensions

| Type | Kind | Purpose |
|---|---|---|
| [`ProductServicesServiceCollectionExtensions`](Extensions/ProductServicesServiceCollectionExtensions.cs) | static class | `AddProductServices` and `AddAssemblyInfoProductServices`, which replace the product-services and product-information registrations |
