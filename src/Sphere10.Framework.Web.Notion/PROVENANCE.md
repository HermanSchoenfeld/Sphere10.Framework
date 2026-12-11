# Provenance

This project contains work derived from two open-source projects. Their licences are in [licenses](licenses) and apply to the
derived parts. Everything else is part of Sphere10 Framework under its own licence.

## Version 1: Notion SDK for .NET

| | |
|---|---|
| Project | [notion-dotnet/notion-sdk-net](https://github.com/notion-dotnet/notion-sdk-net) |
| Revision | `fbbf95c826ec34c4a6c9be47a20dd5948c8f6053` (main, November 2026) |
| Licence | MIT, Copyright (c) 2021 Vedant Koditkar ([licenses/notion-sdk-net.LICENSE.md](licenses/notion-sdk-net.LICENSE.md)) |
| Derived files | `V1/Api`, `V1/Models`, `V1/Serialization`, `V1/Extensions` and the error types in `V1` |

The source was moved to the namespace `Sphere10.Framework.Web.Notion.V1` and reformatted to the Framework's style. These parts were
replaced with Framework mechanisms:

- The SDK's `RestClient`, retry policy, logging and dependency-injection registration are replaced by the Framework's `RestClient`,
  `IRestRetryPolicy` and `ILogger`. `NotionClient`, which is itself that `RestClient`, `INotionClient` and `NotionClientOptions` are new.
- Each endpoint group is one client class in one folder with its requests and replies. The SDK's partial classes, its folder per
  call and its interfaces per part of a request (path, query and body) are gone, as is its table of endpoint paths.
- The configuration of a view is typed per view type (`TableViewConfiguration`, `BoardViewConfiguration` and the rest), written from
  Notion's API reference.
- The JsonSubTypes package is replaced by the Framework's `JsonSubTypeConverter`.
- Argument checks use the Framework's `Guard`. A blank text argument therefore raises `ArgumentException` where the SDK raised
  `ArgumentNullException`.
- `NotionWebhookSignature` is synchronous.
- The client's ID and secret of the OAuth calls travel in the `Authorization` header only.
- Requests that differed from Notion's API reference were corrected: moving a page, the transcript option of a page's Markdown, the
  trash state of a page update, and the body of a comment update.

Changes made to the SDK while it was part of Local Notion are kept: the page, data source and page-cover discriminators, string-valued
property configuration types, the `NotionIcon` model with extension data, and the native tab and paragraph icon blocks. The retry of
network errors and timeouts, now a part of the Framework's `RestRetryPolicy`, follows an idea of Urs Hanselmann
([komastudios/LocalNotion](https://github.com/komastudios/LocalNotion), commit `76e52c5`).

## Version 3: react-notion-x

| | |
|---|---|
| Project | [NotionX/react-notion-x](https://github.com/NotionX/react-notion-x), packages `notion-client`, `notion-types` and `notion-utils` |
| Revision | `dd4c891997f6c42413623f6ea836c3ba34e042fb` (October 2026) |
| Licence | MIT, Copyright (c) 2026 Travis Fischer ([licenses/react-notion-x.LICENSE.md](licenses/react-notion-x.LICENSE.md)) |
| Derived files | `V3` |

The TypeScript was ported to C# by hand. `NotionClient` follows `notion-client`, the record types follow `notion-types`, and
`NotionId`, `NotionFileUrl` and the page helpers of `RecordMap` follow `notion-utils`. The port differs where C# suggests another shape:

- Records are typed classes that keep unnamed members in `AdditionalData`, and both nestings of a record box read into one `RecordBox<T>`.
- Text runs are `Decoration` objects with their formats, and a block's properties are a `PropertyMap`.
- `ExtendedRecordMap.CollectionQueries` holds the whole result of each view's query, not only its reducer results.
- A failure to sign file addresses or to fetch relation pages is raised to the caller, where `notion-client` logs it and goes on.
- A search can cover a workspace and be ordered by edit or creation time.
- The custom emoji call is left out, because it belongs to the official API and `V1` has it.

The recorded reply `tests/Sphere10.Framework.Web.Notion.Tests/V3/Data/LoadPageChunkResponse.json` is a fixture of `notion-client`,
with its e-mail addresses replaced.
