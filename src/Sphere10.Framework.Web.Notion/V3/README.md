# Notion API version 3

Notion's private API, the one its own applications use: the client, the record model, text decorations and the ID and file address helpers.

The private API answers with records of a few tables, `block`, `collection`, `collection_view` and `notion_user`, keyed by ID in a `RecordMap`. A page, a database and every piece of content is a `Block` record, a database's schema is a `Collection` and each of its views a `CollectionView`. Every record carries a `Version` that Notion raises with each change, which makes one `SyncRecordValuesAsync` call the cheapest way to learn which of many objects changed. The API is undocumented and Notion changes it without notice, so the model keeps the members it does not name in `AdditionalData` and a caller should keep a path that works without it. Every type is in the `Sphere10.Framework.Web.Notion.V3` namespace, whatever its folder.

```csharp
using Sphere10.Framework.Web.Notion.V3;

using var notion = new NotionClient(tokenV2);

// The current version of each known page, a hundred per request
var pointers = knownPageIds.Select(id => new RecordPointer(RecordPointer.BlockTable, id));
var state = await notion.SyncRecordValuesAsync(pointers);
foreach (var id in knownPageIds) {
	var block = state.RecordMap.GetBlock(id);
	if (block != null)
		Console.WriteLine($"{id} is at version {block.Version}{(block.Alive ? "" : ", in the trash")}");
}
```

The model derives from [react-notion-x](https://github.com/NotionX/react-notion-x) and reads only. See the [package README](../README.md) for a whole page in one call and for the list of calls.

## Contents

### Client

The client, its options, errors and retry policy, and the helpers for IDs and file addresses.

| Type | Kind | Purpose |
|---|---|---|
| [`INotionClient`](INotionClient.cs) | interface | Notion's private API, the one its own applications use |
| [`NotionApiException`](NotionApiException.cs) | class | An error reply of Notion's private API |
| [`NotionClient`](NotionClient.cs) | class | A client of Notion's private API |
| [`NotionClientOptions`](NotionClientOptions.cs) | class | What a NotionClient needs to reach Notion's private API |
| [`NotionFileUrl`](NotionFileUrl.cs) | class | Recognises the addresses of files that Notion hosts |
| [`NotionId`](NotionId.cs) | class | Converts between the forms of a Notion ID |
| [`NotionRetryPolicy`](NotionRetryPolicy.cs) | class | The repetition rules of Notion's private API |

### Requests and replies

What the calls of the client take and return.

| Type | Kind | Purpose |
|---|---|---|
| [`CollectionInstance`](Api/CollectionInstance.cs) | class | The reply of a collection query: which rows the view shows, and the records of those rows |
| [`CollectionQueryResult`](Api/CollectionQueryResult.cs) | class | Which rows a view of a database shows |
| [`GetPageOptions`](Api/GetPageOptions.cs) | class | What NotionClient.GetPageAsync gathers besides the page's own blocks |
| [`PageChunk`](Api/PageChunk.cs) | class | The reply of the calls that return records: the records, and for a page loaded in parts, where the next part starts |
| [`PageChunkCursor`](Api/PageChunkCursor.cs) | class | The position in a page that is loaded in parts, which Notion returns and expects back unchanged |
| [`QueryCollectionOptions`](Api/QueryCollectionOptions.cs) | class | How NotionClient.QueryCollectionAsync queries a view of a database |
| [`RecordValues<T>`](Api/RecordValues.cs) | class | The reply of a call that fetches records of one table by ID, in the order they were asked for |
| [`ReducerResult`](Api/ReducerResult.cs) | class | The outcome of one reducer of a collection query: the rows it selected, or the number it counted |
| [`SearchFilters`](Api/SearchFilters.cs) | class | What search results must match besides the text |
| [`SearchHighlight`](Api/SearchHighlight.cs) | class | The text of a search match, with the matching words wrapped in &lt;gzkNfoUU&gt; markers as Notion sends them |
| [`SearchRequest`](Api/SearchRequest.cs) | class | A search of the workspace as Notion's own quick find runs it |
| [`SearchResult`](Api/SearchResult.cs) | class | One match of a search |
| [`SearchResults`](Api/SearchResults.cs) | class | The reply of a search: the matches in order, and the records of the blocks they are |
| [`SearchSort`](Api/SearchSort.cs) | class | The order of search results |
| [`SignedUrlRequest`](Api/SignedUrlRequest.cs) | class | Asks Notion to sign the address of one file, naming the record that gives the caller the right to read it |
| [`SignedUrlResponse`](Api/SignedUrlResponse.cs) | class | The reply to a request for signed file addresses |

### Record model

The records of the tables and the maps that hold them.

| Type | Kind | Purpose |
|---|---|---|
| [`Block`](Model/Block.cs) | class | A block as the private API stores it |
| [`BlockFormat`](Model/BlockFormat.cs) | class | How a block is presented |
| [`BlockPermission`](Model/BlockPermission.cs) | class | One rule of a page's sharing: who it applies to and what they may do |
| [`BlockType`](Model/BlockType.cs) | class | The kinds of block the private API knows, as the values of Block.Type |
| [`Collection`](Model/Collection.cs) | class | The schema of a database: its name, its columns and which of them a page shows |
| [`CollectionCardCover`](Model/CollectionCardCover.cs) | class | What the cards of a gallery or board view show as their image |
| [`CollectionFormat`](Model/CollectionFormat.cs) | class | How the pages of a database present their properties, which the official API does not expose |
| [`CollectionPropertySchema`](Model/CollectionPropertySchema.cs) | class | One column of a database: its name, its type and what the type needs |
| [`CollectionView`](Model/CollectionView.cs) | class | One view of a database: a table, gallery, list, board, calendar or timeline with its own columns, filter, sort and grouping |
| [`CollectionViewFormat`](Model/CollectionViewFormat.cs) | class | How a view presents the rows of a database |
| [`CollectionViewGroup`](Model/CollectionViewGroup.cs) | class | One group of a grouped view, or one column of a board, as its author arranged it |
| [`CollectionViewGroupValue`](Model/CollectionViewGroupValue.cs) | class | The value that the rows of one group of a view share |
| [`CollectionViewProperty`](Model/CollectionViewProperty.cs) | class | One column as a view or a page presents it: whether it shows and, in a table, how wide |
| [`Decoration`](Model/Decoration.cs) | class | A run of text with its formatting, the unit all text of the private API is made of |
| [`DecorationConverter`](Model/DecorationConverter.cs) | class | Reads and writes a Decoration in Notion's array form |
| [`DecorationFormat`](Model/DecorationFormat.cs) | class | One piece of formatting of a Decoration: its kind and, for kinds that need one, a value |
| [`DecorationType`](Model/DecorationType.cs) | class | The kinds of formatting a DecorationFormat can be, as the values of DecorationFormat.Type |
| [`ExtendedRecordMap`](Model/ExtendedRecordMap.cs) | class | A RecordMap with everything a page needs gathered into it: the rows each collection view shows and the signed addresses of its files |
| [`FormattedDate`](Model/FormattedDate.cs) | class | A date, a date with a time, or a range of either, as the value of a date mention or a date column |
| [`PropertyMap`](Model/PropertyMap.cs) | class | The properties of a block: each a name with the runs of text that are its value |
| [`PropertyMapConverter`](Model/PropertyMapConverter.cs) | class | Reads and writes a PropertyMap |
| [`PropertyVisibility`](Model/PropertyVisibility.cs) | class | When a page of a database shows one of its properties |
| [`RecordBox<T>`](Model/RecordBox.cs) | class | A record as the private API returns it: the record itself with the access the caller has to it |
| [`RecordBoxConverter`](Model/RecordBoxConverter.cs) | class | Reads and writes a `RecordBox<T>` |
| [`RecordMap`](Model/RecordMap.cs) | class | The records a call of the private API returned, each table keyed by record ID |
| [`RecordPointer`](Model/RecordPointer.cs) | class | Names one record of a workspace by the table that holds it and its ID, as the private API addresses records |
| [`SelectOption`](Model/SelectOption.cs) | class | One choice of a select, multi-select or status column |
| [`TableColumnFormat`](Model/TableColumnFormat.cs) | class | The presentation of one column of a simple table |
| [`User`](Model/User.cs) | class | A user of a workspace as the private API returns it |
