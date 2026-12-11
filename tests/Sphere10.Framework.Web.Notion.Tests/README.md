# Sphere10.Framework.Web.Notion.Tests

NUnit tests for [Sphere10.Framework.Web.Notion](../../src/Sphere10.Framework.Web.Notion/README.md). They cover the clients of both Notion APIs: where each call of the official API is sent and how its recorded replies are read, the JSON that filters, dates, blocks and property updates are written as, and for the private API the request forms, the record model, text decorations, IDs, file addresses and the retry policy.

## Run the tests

Run these commands from the repository root. `dotnet test` restores and builds the referenced projects first. `BuildRevision=0` supplies an explicit local build revision. The project targets `net8.0`, `net9.0` and `net10.0`, plus `net11.0` when the building SDK supports .NET 11, and `dotnet test` runs every target. Add `-f net10.0` to run one.

```powershell
dotnet test tests/Sphere10.Framework.Web.Notion.Tests/Sphere10.Framework.Web.Notion.Tests.csproj -c Release -p:BuildRevision=0
```

Run one fixture while developing:

```powershell
dotnet test tests/Sphere10.Framework.Web.Notion.Tests/Sphere10.Framework.Web.Notion.Tests.csproj -c Release -p:BuildRevision=0 --filter "FullyQualifiedName~RecordMapTests"
```

Read public pages from Notion itself, which the default run leaves out:

```powershell
dotnet test tests/Sphere10.Framework.Web.Notion.Tests/Sphere10.Framework.Web.Notion.Tests.csproj -c Release -p:BuildRevision=0 -f net10.0 --filter "TestCategory=LiveNotion"
```

## Requirements

- The default run needs no network, token or Notion account. Each client sends through a `ScriptedHttpHandler`, which answers from a script and keeps what was sent, and the replies are recordings under `V1/Data` and `V3/Data` that the build copies beside the test assembly.
- `NotionClientLiveTests` is explicit and in the `LiveNotion` category. It calls the private API over the network without a session and reads public pages only, so it shows whether the client still matches what Notion serves.

## Contents

### Project root

The scripted HTTP handler that both clients are tested through.

| Fixture | Purpose |
| --- | --- |
| [ScriptedHttpHandler](ScriptedHttpHandler.cs) | An HTTP handler that answers from a script instead of the network and keeps what was sent. |
| [SentRequest](SentRequest.cs) | What one request held when a ScriptedHttpHandler received it. |

### V1

The official API. `ScriptedNotionRestClient` is its transport with the network replaced by a script.

| Fixture | Purpose |
| --- | --- |
| [RefreshTokenApiTests](V1/AuthenticationClientTest/RefreshTokenApiTests.cs) | AuthenticationClient.RefreshTokenAsync refuses a request without its refresh token or without the OAuth client's ID before anything is sent, and posts a complete request with basic authentication and reads the new tokens |
| [AuthenticationClientTests](V1/AuthenticationClientTests.cs) | AuthenticationClient.IntrospectTokenAsync refuses a request without its token or without the OAuth client's ID and secret before anything is sent, and posts a complete request signed with that ID and secret instead of th |
| [BlocksClientTests](V1/BlocksClientTests.cs) | BlocksClient sends each call to its block endpoint with the integration's token and the API version, and reads Notion's recorded replies as the block types they name. |
| [DataSourcesClientTests](V1/DataSourcesClientTests.cs) | DataSourcesClient refuses a request without a data source ID before anything is sent, fetches a data source and its templates from their endpoints, puts only the paging values that were given into the query, and hands th |
| [DateCustomConverterTests](V1/DateCustomConverterTests.cs) | DateCustomConverter writes a Date as Notion expects it, as plain dates or as UTC times with only the members that have a value, and reads Notion's dates back with the time flag set when either end carries a time. |
| [FileUploadsClientTests](V1/FileUploadsClientTests.cs) | FileUploadsClient refuses a request without what it needs before anything is sent, accepts only part numbers from 1 to 1000, creates, lists and fetches uploads at their endpoints, and sends a file as a form with its opti |
| [FilterTests](V1/FilterTests.cs) | The transport writes the filters of a data source query as the JSON Notion expects, with the condition under the name of the property type, the property name beside it, and only the members that were given. |
| [SyncedBlockBlockRequestTests](V1/Models/Blocks/SyncedBlockBlockRequestTests.cs) | The transport writes the source of a SyncedBlockBlockRequest in full. |
| [TabBlockRequestTests](V1/Models/Blocks/TabBlockRequestTests.cs) | A TabBlockRequest is written as Notion's native tabs: each child paragraph is one tab, whose text and icon are the label and whose own children are the panel. |
| [PagesClientTests](V1/PagesClientTests.cs) | PagesClient sends each call to its page endpoint with the integration's token and the API version, reads Notion's recorded replies as pages and property items, and refuses to create a page without its parameters, parent  |
| [PropertyTests](V1/PropertyTests.cs) | Each database property class states the type name Notion uses for it, by which a reply's properties are read as their classes. |
| [ScriptedNotionRestClient](V1/ScriptedNotionRestClient.cs) | The Notion transport with the network replaced by a script. |
| [SearchClientTests](V1/SearchClientTests.cs) | SearchClient posts a search to the search endpoint with the integration's token and the API version, and reads each result of Notion's recorded reply as the object it names. |
| [UpdatePropertyConfigurationRequestConverterFactoryTests](V1/UpdatePropertyConfigurationRequestConverterFactoryTests.cs) | A property update held as IUpdatePropertyConfigurationRequest is still written by the converter of its own property type, alone or as a value of a dictionary, so the name and the property's configuration land in one JSON |
| [UpdatePropertyConfigurationRequestSerializationTests](V1/UpdatePropertyConfigurationRequestSerializationTests.cs) | `UpdatePropertyConfigurationRequest<T>` is written as one flat JSON object, the new name beside the members of the property's configuration, with whatever is missing left out, and its converter only writes. |
| [UsersClientTests](V1/UsersClientTests.cs) | UsersClient fetches users from their endpoints with the integration's token and the API version, and reads Notion's recorded replies as people and bots, a bot with the owner its reply names. |

### V3

The private API. `ScriptedNotionRestClient` is its transport with the network replaced by a script.

| Fixture | Purpose |
| --- | --- |
| [DecorationTests](V3/DecorationTests.cs) | Text of the private API is arrays of runs, each its text and formats. |
| [NotionClientLiveTests](V3/NotionClientLiveTests.cs) | Reads public pages from Notion itself, without a session, to show that the client still matches the private API. |
| [NotionClientTests](V3/NotionClientTests.cs) | NotionClient sends each call of the private API in the form Notion's own applications use and reads the replies into records. |
| [NotionFileUrlTests](V3/NotionFileUrlTests.cs) | NotionFileUrl tells the files Notion hosts from everything else and recovers the stable source that Notion signs. |
| [NotionIdTests](V3/NotionIdTests.cs) | NotionId finds the ID in what a person copies from Notion and converts between its two forms. |
| [NotionRetryPolicyTests](V3/NotionRetryPolicyTests.cs) | NotionRetryPolicy repeats the calls of the private API, which are POSTs that only read, and waits out Notion's rate limit instead of backing off from a short delay. |
| [RecordMapTests](V3/RecordMapTests.cs) | A RecordMap reads the records of a recorded reply of Notion, whichever nesting Notion boxed them in, and answers the questions a caller has of a page: which blocks belong to it, which collection a database shows, and wha |
| [ScriptedNotionRestClient](V3/ScriptedNotionRestClient.cs) | The transport of the private API with the network replaced by a script. |
