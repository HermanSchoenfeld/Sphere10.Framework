# Sphere10.Framework.Web.Notion

Clients for both of Notion's APIs, each with its own object model. `V1` is the official, documented API that integrations use.
`V3` is the private API behind Notion's own applications, which returns what the official one leaves out and many records per call.
Both are built on the Framework's `RestClient`, so they share its retry policies, time limits and logging.

## Installation

```bash
dotnet add package Sphere10.Framework.Web.Notion
```

The package depends only on `Sphere10.Framework.Application`.

## The two APIs

| | Version 1 | Version 3 |
|---|---|---|
| Namespace | `Sphere10.Framework.Web.Notion.V1` | `Sphere10.Framework.Web.Notion.V3` |
| Address | `https://api.notion.com/v1` | `https://app.notion.com/api/v3` |
| Status | Documented and versioned by Notion | Undocumented, and changed by Notion without notice |
| Signs in with | An integration token or an OAuth access token | The `token_v2` cookie of a signed-in user, or nothing for public pages |
| Reads and writes | Both | Reads only, in this library |
| Model | Typed objects per block, property and filter | Records of a few tables (`block`, `collection`, `collection_view`, `notion_user`) in a `RecordMap` |
| Strength | Stable contracts, writing, webhooks, file uploads | A whole page in one call, a version number and an exact edit time per record, page and block presentation, database views |

The two namespaces share type names such as `NotionClient` and `Block`. Import one of them per file, or alias both:

```csharp
using V1 = Sphere10.Framework.Web.Notion.V1;
using V3 = Sphere10.Framework.Web.Notion.V3;
```

## Both APIs through one object

`NotionApi` creates the client of each API the first time it is asked for, and ends both with itself. Take the client of the API a
call needs from it:

```csharp
using Sphere10.Framework.Web.Notion;

using var notion = new NotionApi(integrationToken, tokenV2);

var page = await notion.V1.Pages.RetrieveAsync(pageId);
if (notion.HasPrivateSession) {
	var records = await notion.V3.GetBlocksAsync(new[] { pageId });
	Console.WriteLine($"Version {records.RecordMap.GetBlock(pageId)?.Version}");
}
```

| Type | Kind | Purpose |
|---|---|---|
| [`INotionApi`](INotionApi.cs) | interface | The clients of both of Notion's APIs, and whether the private one is signed in |
| [`NotionApi`](NotionApi.cs) | class | Creates the client of each API on first use, from two tokens, from options, or around clients made elsewhere |
| [`NotionApiOptions`](NotionApiOptions.cs) | class | The options of the client of each API, for a retry policy, a time limit or another address |

`HasPrivateSession` says whether a `token_v2` cookie was given. Without one `V3` still reads public pages.

<!-- domains:begin -->
## Domains

Every folder of `Sphere10.Framework.Web.Notion` is a domain with its own README, which lists all of its public types.

| Domain | What it provides | Source |
|---|---|---|
| [V1](V1/README.md) | The official Notion API, which an integration signs in to with a token: the client, its endpoint groups, the request and reply models, serialization and webhook signatures. | [source](V1/) |
| [V3](V3/README.md) | Notion's private API, the one its own applications use: the client, the record model, text decorations and the ID and file address helpers. | [source](V3/) |
<!-- domains:end -->

## Version 1

Create a client with the token of an integration and call the endpoint groups it exposes: `Pages`, `Blocks`, `Databases`,
`DataSources`, `Search`, `Users`, `Comments`, `FileUploads`, `Views`, `Emojis` and `Authentication`.

```csharp
using Sphere10.Framework.Application;
using Sphere10.Framework.Web.Notion.V1;

using var notion = new NotionClient(new NotionClientOptions {
	AuthToken = integrationToken,
	RetryPolicy = new RestRetryPolicy(),
	RequestTimeout = TimeSpan.FromSeconds(100)
});

var page = await notion.Pages.RetrieveAsync(pageId);
var children = await notion.Blocks.RetrieveChildrenAsync(new BlockRetrieveChildrenRequest { BlockId = pageId });
foreach (var block in children.Results)
	Console.WriteLine($"{block.Type}: {block.Id}");
```

`NotionClientOptions.NotionVersion` is the value of the `Notion-Version` header and defaults to the version the model was written
for. A request is sent once unless `RetryPolicy` is set. An error reply is raised as `NotionApiException`, or as
`NotionApiRateLimitException` with the wait Notion asked for.

Verify the signature of a webhook delivery before trusting its body:

```csharp
if (!NotionWebhookSignature.VerifySignature(requestBody, request.Headers["X-Notion-Signature"], verificationToken))
	return Results.Unauthorized();
```

## Version 3

Create a client with the `token_v2` cookie of a signed-in browser session, or without one to read public pages. The cookie grants
everything its user can do in Notion, so treat it as a password.

```csharp
using Sphere10.Framework.Web.Notion.V3;

using var notion = new NotionClient(tokenV2);
var page = await notion.GetPageAsync("https://www.notion.so/My-page-0123456789abcdef0123456789abcdef");

foreach (var blockId in page.GetPageContentBlockIds()) {
	var block = page.GetBlock(blockId);
	if (block != null)
		Console.WriteLine($"{block.Type} v{block.Version}: {page.GetTitle(block)}");
}
```

`GetPageAsync` returns an `ExtendedRecordMap` with the page's blocks to any depth, the rows each database view on it shows
(`CollectionQueries`) and signed addresses of its files (`SignedUrls`). `GetPageOptions` turns each of those off.

One call returns the current state of many records, which is the cheapest way to learn what changed since a caller last looked:

```csharp
var state = await notion.GetBlocksAsync(knownPageIds);
var changed = knownPageIds.Where(id => state.RecordMap.GetBlock(id)?.Version != storedVersions[id]);
```

The block of a database names its views in the order of their tabs, and the record of a view tells what the official API
leaves out: its version, the order rows were dragged into (`PageSort`) and how its author arranged its groups.

```csharp
var database = (await notion.GetBlocksAsync(new[] { databaseId })).RecordMap.GetBlock(databaseId);
var views = (await notion.GetCollectionViewsAsync(database.ViewIds)).RecordMap;
foreach (var viewId in database.ViewIds) {
	var view = views.GetCollectionView(viewId);
	if (view is null)
		continue;
	var shown = view.GetGroups().Where(group => !group.Hidden).Select(group => group.Value?.Text ?? "(no value)");
	Console.WriteLine($"{view.Name} ({view.Type}) v{view.Version}: {string.Join(", ", shown)}");
}
```

| Call | Endpoint | Returns |
|---|---|---|
| `GetPageAsync` | several | A page with its content, database rows and signed files |
| `LoadPageChunkAsync` | `loadPageChunk` | The first part of a page as Notion returns it |
| `GetBlocksAsync`, `GetCollectionViewsAsync`, `SyncRecordValuesAsync` | `syncRecordValuesMain` | The current state of blocks, of database views, or of records of any table |
| `GetUsersAsync` | `getRecordValues` | Users by ID |
| `QueryCollectionAsync` | `queryCollection` | The rows a view of a database shows, with the view's filter, sort and grouping |
| `GetSignedFileUrlsAsync`, `AddSignedUrlsAsync` | `getSignedFileUrls` | Temporary addresses of files Notion hosts |
| `FetchRelationPagesAsync` | `syncRecordValuesMain` | The pages that relation columns point to |
| `SearchAsync` | `search` | Quick find below a page or across a workspace |

Text is arrays of `Decoration` runs, each its text and formats, and a block's `Properties` is a `PropertyMap` of them.
`NotionId` converts between the dashed and the compact form of an ID and finds the ID in a page's address. `NotionFileUrl`
recognises the files Notion hosts. Members of a record that the types do not name are kept in `AdditionalData`.

Because the private API is not a contract, expect a call to fail after a change at Notion and keep a path that works without it.
`NotionRetryPolicy`, the default, repeats rate-limited and failed calls, since every call only reads. An error reply is raised as a
`NotionApiException` of this namespace.

## Replacing the transport

Each `NotionClient` is itself a Framework `RestClient`. Derive from it and override `CreateHttpMessageHandler` to send through
another HTTP pipeline, as the tests of this package do to answer from a script.

## Provenance

Version 1 derives from the Notion SDK for .NET and version 3 from react-notion-x, both under the MIT licence. See
[PROVENANCE.md](PROVENANCE.md) and the [licences](licenses).
