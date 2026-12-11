# Notion API version 1

The official Notion API, which an integration signs in to with a token: the client, its endpoint groups, the request and reply models, serialization and webhook signatures.

`NotionClient` is a Framework `RestClient` with one property per endpoint group, such as `Pages`, `Blocks` and `DataSources`. Each group is an interface with one client class behind it, and its folder under `Api` holds that client beside the requests and replies of its calls. A call takes a request object and returns a typed model. An object whose shape depends on its `type` or `object` member, such as a block, a property value, a parent, a view configuration or a webhook event, is read as the subtype that member names by the Framework's `JsonSubTypeConverter`. One that the model does not name is read as a fallback type such as `UnknownObject`, `UnsupportedBlock`, `UnknownViewConfiguration` or `UnknownWebhookPayload` instead of failing the call. Every type is in the `Sphere10.Framework.Web.Notion.V1` namespace, whatever its folder.

```csharp
using Sphere10.Framework.Web.Notion.V1;

using var notion = new NotionClient(integrationToken);

// The published rows of a data source, a hundred per request
var request = new QueryDataSourceRequest {
	DataSourceId = dataSourceId,
	Filter = new CheckboxFilter("Published", true),
	PageSize = 100
};
QueryDataSourceResponse reply;
do {
	reply = await notion.DataSources.QueryAsync(request);
	foreach (var row in reply.Results.OfType<Page>())
		Console.WriteLine($"{row.Id} edited {row.LastEditedTime:u}");
	request.StartCursor = reply.NextCursor;
} while (reply.HasMore);
```

The [package README](../README.md) shows how to create the client with a retry policy and a time limit, and how to verify a webhook delivery.

## Contents

### Client

The client, its options and errors, and the helpers beside them.

| Type | Kind | Purpose |
|---|---|---|
| [`EnumExtensions`](Extensions/EnumExtensions.cs) | class | Returns the wire value that an enumeration member declares with `EnumMember` |
| [`ExtensibleEnumConverter<T>`](Serialization/ExtensibleEnumConverter.cs) | class | A Newtonsoft.Json converter for extensible enum structs |
| [`INotionClient`](INotionClient.cs) | interface | The Notion API version 1, the official API of integrations |
| [`NotionAPIErrorCode`](NotionAPIErrorCode.cs) | struct | Represents a Notion API error code |
| [`NotionApiException`](NotionApiException.cs) | class | An error reply of the API, with the HTTP status and Notion's error code |
| [`NotionApiRateLimitException`](NotionApiRateLimitException.cs) | class | The error reply to a rate-limited request, with the wait that Notion asks for |
| [`NotionClient`](NotionClient.cs) | class | A client of the Notion API version 1 |
| [`NotionClientOptions`](NotionClientOptions.cs) | class | What a NotionClient needs to reach the Notion API version 1: the integration's token, and optionally another address, API version, retry policy and time limit |
| [`NotionIdHelper`](Extensions/NotionIdHelper.cs) | class | Helper utilities for extracting and normalising Notion UUIDs from URLs or raw ID strings |
| [`NotionPaginationHelper`](Extensions/PaginationHelper.cs) | class | Helper utilities for consuming Notion paginated list endpoints |
| [`NotionWebhookSignature`](Webhooks/NotionWebhookSignature.cs) | class | Verifies and creates the signature Notion sends with a webhook in the X-Notion-Signature header |

### Authentication endpoints

OAuth tokens: create, introspect, refresh and revoke.

| Type | Kind | Purpose |
|---|---|---|
| [`AuthenticationClient`](Api/Authentication/AuthenticationClient.cs) | class | Sends the OAuth token calls of the Notion API through a REST client |
| [`CreateTokenRequest`](Api/Authentication/CreateTokenRequest.cs) | class | Describes the access token that IAuthenticationClient.CreateTokenAsync creates from the code of a completed OAuth authorization |
| [`CreateTokenResponse`](Api/Authentication/CreateTokenResponse.cs) | class | The tokens that Notion creates for an OAuth authorization, with the bot and the workspace they are for |
| [`ExternalAccount`](Api/Authentication/ExternalAccount.cs) | class | An account outside Notion that a CreateTokenRequest names, by its key and its name |
| [`IAuthenticationClient`](Api/Authentication/IAuthenticationClient.cs) | interface | The OAuth tokens of a public integration, which are created from an authorization and then refreshed, inspected and revoked |
| [`IntrospectTokenRequest`](Api/Authentication/IntrospectTokenRequest.cs) | class | Names the token whose state IAuthenticationClient.IntrospectTokenAsync reads |
| [`IntrospectTokenResponse`](Api/Authentication/IntrospectTokenResponse.cs) | class | The state of a token as Notion reports it |
| [`Owner`](Api/Authentication/Owner.cs) | class | The owner of an integration as a RefreshTokenResponse reports it, which is always the workspace |
| [`RefreshTokenRequest`](Api/Authentication/RefreshTokenRequest.cs) | class | Names the refresh token that IAuthenticationClient.RefreshTokenAsync exchanges for new tokens |
| [`RefreshTokenResponse`](Api/Authentication/RefreshTokenResponse.cs) | class | The new tokens that Notion returns for a refresh token, with the bot and the workspace they are for |
| [`RevokeTokenRequest`](Api/Authentication/RevokeTokenRequest.cs) | class | Names the token that IAuthenticationClient.RevokeTokenAsync revokes |

### Block endpoints

Retrieve, update and delete a block, list and append its children, and query meeting notes.

| Type | Kind | Purpose |
|---|---|---|
| [`AppendChildrenResponse`](Api/Blocks/AppendChildrenResponse.cs) | class | The first-level children that an append created under a block |
| [`AudioUpdateBlock`](Api/Blocks/AudioUpdateBlock.cs) | class | The new content of an audio block |
| [`BlockAppendChildrenRequest`](Api/Blocks/BlockAppendChildrenRequest.cs) | class | Names a parent block and the new blocks to create as its children |
| [`BlockRetrieveChildrenRequest`](Api/Blocks/BlockRetrieveChildrenRequest.cs) | class | Names a parent block and chooses a page of its children |
| [`BlocksClient`](Api/Blocks/BlocksClient.cs) | class | Sends the block calls of the Notion API through a REST client |
| [`BookmarkUpdateBlock`](Api/Blocks/BookmarkUpdateBlock.cs) | class | The new content of a bookmark block |
| [`BreadcrumbUpdateBlock`](Api/Blocks/BreadcrumbUpdateBlock.cs) | class | The update of a breadcrumb block |
| [`BulletedListItemUpdateBlock`](Api/Blocks/BulletedListItemUpdateBlock.cs) | class | The new content of a bulleted list item block |
| [`CalloutUpdateBlock`](Api/Blocks/CalloutUpdateBlock.cs) | class | The new content of a callout block |
| [`CodeUpdateBlock`](Api/Blocks/CodeUpdateBlock.cs) | class | The new content of a code block |
| [`DividerUpdateBlock`](Api/Blocks/DividerUpdateBlock.cs) | class | The update of a divider block |
| [`EmbedUpdateBlock`](Api/Blocks/EmbedUpdateBlock.cs) | class | The new content of an embed block |
| [`EquationUpdateBlock`](Api/Blocks/EquationUpdateBlock.cs) | class | The new content of an equation block |
| [`FileUpdateBlock`](Api/Blocks/FileUpdateBlock.cs) | class | The new content of a file block |
| [`HeadingFourUpdateBlock`](Api/Blocks/HeadingFourUpdateBlock.cs) | class | The new content of a fourth-level heading block |
| [`HeadingOneUpdateBlock`](Api/Blocks/HeadingOneUpdateBlock.cs) | class | The new content of a first-level heading block |
| [`HeadingThreeUpdateBlock`](Api/Blocks/HeadingThreeUpdateBlock.cs) | class | The new content of a third-level heading block |
| [`HeadingTwoUpdateBlock`](Api/Blocks/HeadingTwoUpdateBlock.cs) | class | The new content of a second-level heading block |
| [`IBlocksClient`](Api/Blocks/IBlocksClient.cs) | interface | Blocks, the content of pages |
| [`ImageUpdateBlock`](Api/Blocks/ImageUpdateBlock.cs) | class | The new content of an image block |
| [`IUpdateBlock`](Api/Blocks/IUpdateBlock.cs) | interface | The new content of a block, sent as the body of a block update |
| [`LinkToPageUpdateBlock`](Api/Blocks/LinkToPageUpdateBlock.cs) | class | The new content of a link-to-page block |
| [`NumberedListItemUpdateBlock`](Api/Blocks/NumberedListItemUpdateBlock.cs) | class | The new content of a numbered list item block |
| [`ParagraphUpdateBlock`](Api/Blocks/ParagraphUpdateBlock.cs) | class | The new content of a paragraph block |
| [`PDFUpdateBlock`](Api/Blocks/PDFUpdateBlock.cs) | class | The new content of a PDF block |
| [`QueryMeetingNotesRequest`](Api/Blocks/QueryMeetingNotesRequest.cs) | class | A query over the meeting notes blocks of the workspace, sent as the body |
| [`QueryMeetingNotesResponse`](Api/Blocks/QueryMeetingNotesResponse.cs) | class | A page of the meeting notes blocks that a query found |
| [`QuoteUpdateBlock`](Api/Blocks/QuoteUpdateBlock.cs) | class | The new content of a quote block |
| [`RetrieveChildrenResponse`](Api/Blocks/RetrieveChildrenResponse.cs) | class | A page of the first-level children of a block |
| [`SyncedBlockUpdateBlock`](Api/Blocks/SyncedBlockUpdateBlock.cs) | class | The new content of a synced block |
| [`TableOfContentsUpdateBlock`](Api/Blocks/TableOfContentsUpdateBlock.cs) | class | The update of a table of contents block |
| [`TableRowUpdateBlock`](Api/Blocks/TableRowUpdateBlock.cs) | class | The new content of a table row block |
| [`TableUpdateBlock`](Api/Blocks/TableUpdateBlock.cs) | class | The new settings of a table block |
| [`TemplateUpdateBlock`](Api/Blocks/TemplateUpdateBlock.cs) | class | The new content of a template block |
| [`ToDoUpdateBlock`](Api/Blocks/ToDoUpdateBlock.cs) | class | The new content of a to-do block |
| [`ToggleUpdateBlock`](Api/Blocks/ToggleUpdateBlock.cs) | class | The new content of a toggle block |
| [`UpdateBlock`](Api/Blocks/UpdateBlock.cs) | class | The base of most block updates, which holds the trash flag they all send |
| [`VideoUpdateBlock`](Api/Blocks/VideoUpdateBlock.cs) | class | The new content of a video block |

### Comment endpoints

Create, list, retrieve, update and delete comments.

| Type | Kind | Purpose |
|---|---|---|
| [`CommentsClient`](Api/Comments/CommentsClient.cs) | class | Sends the comment calls of the Notion API through a REST client |
| [`CreateCommentRequest`](Api/Comments/CreateCommentRequest.cs) | class | A new comment, sent as the body |
| [`ICommentsClient`](Api/Comments/ICommentsClient.cs) | interface | Comments on pages and blocks |
| [`RetrieveCommentsRequest`](Api/Comments/RetrieveCommentsRequest.cs) | class | Names a page or block and chooses a page of its comments |
| [`RetrieveCommentsResponse`](Api/Comments/RetrieveCommentsResponse.cs) | class | A page of the comments of a page or block |
| [`RetrieveSingleCommentRequest`](Api/Comments/RetrieveSingleCommentRequest.cs) | class | Names the comment to fetch |
| [`UpdateCommentRequest`](Api/Comments/UpdateCommentRequest.cs) | class | Names a comment and gives its new text |

### Data source endpoints

Create, retrieve, update and query a data source, and list its page templates.

| Type | Kind | Purpose |
|---|---|---|
| [`CreateDataSourceRequest`](Api/DataSources/CreateDataSourceRequest.cs) | class | Describes a data source to add to a database |
| [`DataSourcesClient`](Api/DataSources/DataSourcesClient.cs) | class | Sends the data source calls of the Notion API through a REST client |
| [`DataSourceTemplate`](Api/DataSources/DataSourceTemplate.cs) | class | A page template of a data source, from which new pages of the data source can be made |
| [`IDataSourcesClient`](Api/DataSources/IDataSourcesClient.cs) | interface | The data sources of the workspace's databases, with their property schema, their page templates and the pages they hold |
| [`IQueryDataSourceResponseObject`](Api/DataSources/IQueryDataSourceResponseObject.cs) | interface | A result of a data source query |
| [`IUpdatePropertyConfigurationRequest`](Api/DataSources/IUpdatePropertyConfigurationRequest.cs) | interface | The update of one property of a data source's schema, whatever the type of the property |
| [`ListDataSourceTemplatesRequest`](Api/DataSources/ListDataSourceTemplatesRequest.cs) | class | Chooses a page of the page templates of a data source |
| [`ListDataSourceTemplatesResponse`](Api/DataSources/ListDataSourceTemplatesResponse.cs) | class | A page of the page templates of a data source |
| [`QueryDataSourceRequest`](Api/DataSources/QueryDataSourceRequest.cs) | class | Names a data source and chooses which of its pages to list, in what order, with which properties, and which page of the results |
| [`QueryDataSourceResponse`](Api/DataSources/QueryDataSourceResponse.cs) | class | A page of the results of a data source query |
| [`QueryResultType`](Api/DataSources/QueryResultType.cs) | enum | The kind of object a data source query is limited to |
| [`RetrieveDataSourceRequest`](Api/DataSources/RetrieveDataSourceRequest.cs) | class | Names the data source to fetch |
| [`UpdateDataSourceRequest`](Api/DataSources/UpdateDataSourceRequest.cs) | class | Names a data source and holds the changes to make to it |
| [`UpdatePropertyConfigurationRequest<T>`](Api/DataSources/UpdatePropertyConfigurationRequest.cs) | class | The update of one property of a data source's schema, which gives the property a new name, a new configuration or both |
| [`UpdatePropertyConfigurationRequestConverter<T>`](Api/DataSources/UpdatePropertyConfigurationRequestConverter.cs) | class | Writes an UpdatePropertyConfigurationRequest{T} as one flat JSON object, with the members of the property's configuration beside the new name |
| [`UpdatePropertyConfigurationRequestConverterFactory`](Api/DataSources/UpdatePropertyConfigurationRequestConverterFactory.cs) | class | Writes any UpdatePropertyConfigurationRequest{T} through the UpdatePropertyConfigurationRequestConverter{T} of its own property type |

### Database endpoints

Create, retrieve and update a database.

| Type | Kind | Purpose |
|---|---|---|
| [`DatabasesClient`](Api/Databases/DatabasesClient.cs) | class | Sends the database calls of the Notion API through a REST client |
| [`DatabasesCreateRequest`](Api/Databases/DatabasesCreateRequest.cs) | class | Describes a database to create |
| [`DatabasesUpdateRequest`](Api/Databases/DatabasesUpdateRequest.cs) | class | Names a database and holds the changes to make to it |
| [`Direction`](Api/Databases/Direction.cs) | enum | The direction of a sort |
| [`IDatabasesClient`](Api/Databases/IDatabasesClient.cs) | interface | The databases of the workspace |
| [`InitialDataSourceRequest`](Api/Databases/InitialDataSourceRequest.cs) | class | The first data source of a database that is being created |
| [`IParentOfDatabaseRequest`](Api/Databases/IParentOfDatabaseRequest.cs) | interface | The parent a database is created under or moved to, which is a page or the workspace |
| [`MentionInput`](Api/Databases/MentionInput.cs) | class | What a mention in rich text sent to Notion refers to |
| [`PageParentOfDatabaseRequest`](Api/Databases/PageParentOfDatabaseRequest.cs) | class | Names a page as the parent of a database |
| [`ParentPageInput`](Api/Databases/ParentPageInput.cs) | class | Names a page as the parent of what a request creates |
| [`RichTextBaseInput`](Api/Databases/RichTextBaseInput.cs) | class | A piece of rich text as it is sent to Notion |
| [`RichTextEquationInput`](Api/Databases/RichTextEquationInput.cs) | class | An inline equation in rich text sent to Notion |
| [`RichTextMentionInput`](Api/Databases/RichTextMentionInput.cs) | class | A mention of a user, page, database or date in rich text sent to Notion |
| [`RichTextTextInput`](Api/Databases/RichTextTextInput.cs) | class | A piece of plain or linked text in rich text sent to Notion |
| [`Sort`](Api/Databases/Sort.cs) | class | One sort of a data source query, which orders the results by a property or by a timestamp of the pages |
| [`Timestamp`](Api/Databases/Timestamp.cs) | enum | A timestamp of a page that a sort can order by |
| [`WorkspaceParentOfDatabaseRequest`](Api/Databases/WorkspaceParentOfDatabaseRequest.cs) | class | Names the workspace as the parent of a database, which puts the database at the top level |

### Emoji endpoints

List the custom emojis of a workspace.

| Type | Kind | Purpose |
|---|---|---|
| [`EmojisClient`](Api/Emojis/EmojisClient.cs) | class | Sends the custom emoji calls of the Notion API through a REST client |
| [`IEmojisClient`](Api/Emojis/IEmojisClient.cs) | interface | The custom emojis of the workspace |
| [`ListEmojisRequest`](Api/Emojis/ListEmojisRequest.cs) | class | Chooses a page of the workspace's custom emojis |
| [`ListEmojisResponse`](Api/Emojis/ListEmojisResponse.cs) | class | A page of the workspace's custom emojis |

### File upload endpoints

Create a file upload, send its content, complete it, and retrieve and list uploads.

| Type | Kind | Purpose |
|---|---|---|
| [`CompleteFileUploadRequest`](Api/FileUploads/CompleteFileUploadRequest.cs) | class | Names the upload in several parts that IFileUploadsClient.CompleteAsync completes |
| [`CreateFileUploadRequest`](Api/FileUploads/CreateFileUploadRequest.cs) | class | Describes the file upload that IFileUploadsClient.CreateAsync starts |
| [`FileData`](Api/FileUploads/FileData.cs) | class | A file, or one part of a file, as it is sent to a file upload |
| [`FileUploadMode`](Api/FileUploads/FileUploadMode.cs) | enum | How the content of a file upload reaches Notion |
| [`FileUploadsClient`](Api/FileUploads/FileUploadsClient.cs) | class | Sends the file upload calls of the Notion API through a REST client |
| [`IFileUploadsClient`](Api/FileUploads/IFileUploadsClient.cs) | interface | The file uploads of the integration, which bring a file into the workspace |
| [`ListFileUploadsRequest`](Api/FileUploads/ListFileUploadsRequest.cs) | class | Chooses a page of the integration's file uploads, optionally only those of one status |
| [`ListFileUploadsResponse`](Api/FileUploads/ListFileUploadsResponse.cs) | class | A page of the integration's file uploads |
| [`RetrieveFileUploadRequest`](Api/FileUploads/RetrieveFileUploadRequest.cs) | class | Names the file upload that IFileUploadsClient.RetrieveAsync fetches |
| [`SendFileUploadRequest`](Api/FileUploads/SendFileUploadRequest.cs) | class | The content that IFileUploadsClient.SendAsync sends to a file upload, which is a whole file or one numbered part of a file that is sent in several parts |

### Page endpoints

Create, retrieve, update and move a page, read a property item, and read and write its content as Markdown.

| Type | Kind | Purpose |
|---|---|---|
| [`ContentUpdate`](Api/Pages/ContentUpdate.cs) | class | One replacement of an UpdateContentMarkdownBody, with the text to find in a page and the text that replaces it |
| [`EndMarkdownInsertPosition`](Api/Pages/EndMarkdownInsertPosition.cs) | class | Places inserted Markdown at the end of the page |
| [`InsertContentData`](Api/Pages/InsertContentData.cs) | class | The Markdown that an InsertContentMarkdownBody inserts into a page, and where it goes |
| [`InsertContentMarkdownBody`](Api/Pages/InsertContentMarkdownBody.cs) | class | Inserts Markdown into a page at a chosen place, or at its end |
| [`IPagesClient`](Api/Pages/IPagesClient.cs) | interface | The pages of the workspace, with their property values and their content as Markdown |
| [`MarkdownInsertPosition`](Api/Pages/MarkdownInsertPosition.cs) | class | A place in a page where inserted Markdown goes, which is a StartMarkdownInsertPosition or an EndMarkdownInsertPosition |
| [`MovePageParent`](Api/Pages/MovePageParent.cs) | class | The new parent of a page that IPagesClient.MoveAsync moves: a page, or the data source of a database |
| [`MovePageRequest`](Api/Pages/MovePageRequest.cs) | class | Names the page that IPagesClient.MoveAsync moves and the parent it moves under |
| [`PagesClient`](Api/Pages/PagesClient.cs) | class | Sends the page calls of the Notion API through a REST client |
| [`PagesCreateParameters`](Api/Pages/PagesCreateParameters.cs) | class | Describes the page that IPagesClient.CreateAsync creates, with its parent, its property values and optionally its content, icon, cover, template and position |
| [`PagesCreateParametersBuilder`](Api/Pages/PagesCreateParametersBuilder.cs) | class | Builds the PagesCreateParameters of a new page step by step |
| [`PagesUpdateParameters`](Api/Pages/PagesUpdateParameters.cs) | class | Describes what IPagesClient.UpdateAsync changes on a page |
| [`ReplaceContentData`](Api/Pages/ReplaceContentData.cs) | class | The Markdown that a ReplaceContentMarkdownBody puts in place of all content of a page |
| [`ReplaceContentMarkdownBody`](Api/Pages/ReplaceContentMarkdownBody.cs) | class | Replaces all content of a page with new Markdown |
| [`ReplaceContentRangeData`](Api/Pages/ReplaceContentRangeData.cs) | class | The range of a page's content that a ReplaceContentRangeMarkdownBody replaces, and the Markdown that replaces it |
| [`ReplaceContentRangeMarkdownBody`](Api/Pages/ReplaceContentRangeMarkdownBody.cs) | class | Replaces a range of the content of a page with new Markdown |
| [`RetrievePageAsMarkdownRequest`](Api/Pages/RetrievePageAsMarkdownRequest.cs) | class | Chooses the page whose content IPagesClient.RetrieveAsMarkdownAsync fetches as Markdown |
| [`RetrievePropertyItemParameters`](Api/Pages/RetrievePropertyItemParameters.cs) | class | Chooses the property of a page that IPagesClient.RetrievePagePropertyItemAsync fetches, and a page of its values when the property holds a list of them |
| [`StartMarkdownInsertPosition`](Api/Pages/StartMarkdownInsertPosition.cs) | class | Places inserted Markdown at the start of the page |
| [`UpdateContentData`](Api/Pages/UpdateContentData.cs) | class | The replacements that an UpdateContentMarkdownBody makes in the content of a page |
| [`UpdateContentMarkdownBody`](Api/Pages/UpdateContentMarkdownBody.cs) | class | Changes chosen pieces of the content of a page by searching for text and replacing it |
| [`UpdatePageMarkdownBody`](Api/Pages/UpdatePageMarkdownBody.cs) | class | One change to the content of a page that IPagesClient.UpdateMarkdownAsync sends |

### Search endpoint

Search the pages and data sources shared with the integration.

| Type | Kind | Purpose |
|---|---|---|
| [`ISearchClient`](Api/Search/ISearchClient.cs) | interface | The search over the pages and data sources shared with the integration |
| [`ISearchResponseObject`](Api/Search/ISearchResponseObject.cs) | interface | A result of a search, which is a Page or a DataSource |
| [`SearchClient`](Api/Search/SearchClient.cs) | class | Sends the search call of the Notion API through a REST client |
| [`SearchDirection`](Api/Search/SearchDirection.cs) | enum | The direction search results are ordered in |
| [`SearchFilter`](Api/Search/SearchFilter.cs) | class | Limits a search to one kind of object |
| [`SearchObjectType`](Api/Search/SearchObjectType.cs) | enum | The kinds of object a search can be limited to |
| [`SearchRequest`](Api/Search/SearchRequest.cs) | class | A search over the pages and data sources shared with the integration, sent as the body |
| [`SearchResponse`](Api/Search/SearchResponse.cs) | class | A page of the pages and data sources that a search found |
| [`SearchSort`](Api/Search/SearchSort.cs) | class | The order of search results, by a time of the results and a direction |

### User endpoints

Retrieve a user, list users and retrieve the bot of the token.

| Type | Kind | Purpose |
|---|---|---|
| [`IUsersClient`](Api/Users/IUsersClient.cs) | interface | The users of the workspace and the integration's own bot user |
| [`ListUsersRequest`](Api/Users/ListUsersRequest.cs) | class | Chooses a page of the workspace's users |
| [`ListUsersResponse`](Api/Users/ListUsersResponse.cs) | class | A page of the workspace's users |
| [`UsersClient`](Api/Users/UsersClient.cs) | class | Sends the user calls of the Notion API through a REST client |

### View endpoints

Create, retrieve, update, delete and list views, and run their queries.

| Type | Kind | Purpose |
|---|---|---|
| [`CreateViewQueryRequest`](Api/Views/CreateViewQueryRequest.cs) | class | Names the view to query and sizes the first page of results |
| [`CreateViewRequest`](Api/Views/CreateViewRequest.cs) | class | Describes a view to create |
| [`DeletedViewQueryResponse`](Api/Views/DeletedViewQueryResponse.cs) | class | Notion's confirmation that a view query is deleted |
| [`DeleteViewQueryRequest`](Api/Views/DeleteViewQueryRequest.cs) | class | Names the view query to delete |
| [`GetViewQueryResultsRequest`](Api/Views/GetViewQueryResultsRequest.cs) | class | Chooses a page of the results of a view query that was created before |
| [`IViewsClient`](Api/Views/IViewsClient.cs) | interface | The views of the workspace's databases and the queries made through them |
| [`ListViewsRequest`](Api/Views/ListViewsRequest.cs) | class | Chooses a page of the views of a database or of a data source |
| [`UpdateViewRequest`](Api/Views/UpdateViewRequest.cs) | class | Names a view and holds the changes to make to it |
| [`UpdateViewSort`](Api/Views/UpdateViewSort.cs) | class | One sort of a view as it is sent when the view is changed, which orders the view by a property |
| [`ViewQueryResponse`](Api/Views/ViewQueryResponse.cs) | class | A query of a view as Notion returns it when the query is created, with the first page of its results |
| [`ViewsClient`](Api/Views/ViewsClient.cs) | class | Sends the view and view query calls of the Notion API through a REST client |

### Objects and paging

What every object and every paged reply has.

| Type | Kind | Purpose |
|---|---|---|
| [`IObject`](Models/IObject.cs) | interface | An object of the API, with its ID and object type |
| [`IObjectModificationData`](Models/Common/IObjectModificationData.cs) | interface | The times and users of the creation and last edit of an object |
| [`IPaginationParameters`](Models/PaginatedList.cs) | interface | The start cursor and page size of a paged request |
| [`ObjectType`](Models/ObjectType.cs) | struct | Represents the Notion object type discriminator |
| [`PaginatedList<T>`](Models/PaginatedList.cs) | class | One page of results, with the cursor of the next page |
| [`UnknownObject`](Models/UnknownObject.cs) | class | Fallback deserialization target for IObject responses whose "object" discriminator is not yet recognised by the library |

### Blocks

The blocks as the API returns them.

| Type | Kind | Purpose |
|---|---|---|
| [`AfterBlockContentPosition`](Models/Blocks/ContentPosition.cs) | class | Places the new blocks immediately after the specified existing block |
| [`AudioBlock`](Models/Blocks/AudioBlock.cs) | class | An audio block |
| [`Block`](Models/Blocks/Block.cs) | class | The base of the blocks, with the members that every block has |
| [`BlockType`](Models/Blocks/BlockType.cs) | struct | Represents the type of a Notion block |
| [`BookmarkBlock`](Models/Blocks/BookmarkBlock.cs) | class | A bookmark block |
| [`BreadcrumbBlock`](Models/Blocks/BreadcrumbBlock.cs) | class | A breadcrumb block |
| [`BulletedListItemBlock`](Models/Blocks/BulletedListItemBlock.cs) | class | A bulleted list item block |
| [`CalloutBlock`](Models/Blocks/CalloutBlock.cs) | class | A callout block |
| [`ChildDatabaseBlock`](Models/Blocks/ChildDatabaseBlock.cs) | class | A child database block |
| [`ChildPageBlock`](Models/Blocks/ChildPageBlock.cs) | class | A child page block |
| [`CodeBlock`](Models/Blocks/CodeBlock.cs) | class | A code block |
| [`Color`](Models/Blocks/Color.cs) | struct | Represents a Notion color value |
| [`ColumnBlock`](Models/Blocks/ColumnBlock.cs) | class | A column block |
| [`ColumnListBlock`](Models/Blocks/ColumnListBlock.cs) | class | A column list block |
| [`ContentPosition`](Models/Blocks/ContentPosition.cs) | class | Controls where appended block children are placed within the parent block |
| [`DividerBlock`](Models/Blocks/DividerBlock.cs) | class | A divider block |
| [`EmbedBlock`](Models/Blocks/EmbedBlock.cs) | class | An embed block |
| [`EndContentPosition`](Models/Blocks/ContentPosition.cs) | class | Places the new blocks at the end of the parent block's children (default behaviour) |
| [`EquationBlock`](Models/Blocks/EquationBlock.cs) | class | An equation block |
| [`FileBlock`](Models/Blocks/FileBlock.cs) | class | A file block |
| [`HeadingFourBlock`](Models/Blocks/HeadingFourBlock.cs) | class | A level 4 heading block |
| [`HeadingOneBlock`](Models/Blocks/HeadingOneBlock.cs) | class | A level 1 heading block |
| [`HeadingThreeBlock`](Models/Blocks/HeadingThreeBlock.cs) | class | A level 3 heading block |
| [`HeadingTwoBlock`](Models/Blocks/HeadingTwoBlock.cs) | class | A level 2 heading block |
| [`IBlock`](Models/Blocks/IBlock.cs) | interface | A block of a page |
| [`IColumnChildrenBlock`](Models/Blocks/IColumnChildrenBlock.cs) | interface | Marks the blocks that a column may contain |
| [`ImageBlock`](Models/Blocks/ImageBlock.cs) | class | An image block |
| [`INonColumnBlock`](Models/Blocks/IColumnChildrenBlock.cs) | interface | Marks the blocks other than columns |
| [`ISyncedBlockChildren`](Models/Blocks/IColumnChildrenBlock.cs) | interface | Marks the blocks that a synced block may contain |
| [`ITemplateChildrenBlock`](Models/Blocks/IColumnChildrenBlock.cs) | interface | Marks the blocks that a template may contain |
| [`LinkPreviewBlock`](Models/Blocks/LinkPreviewBlock.cs) | class | A link preview block |
| [`LinkToPageBlock`](Models/Blocks/LinkToPageBlock.cs) | class | A link to page block |
| [`MeetingNotesBlock`](Models/Blocks/MeetingNotesBlock.cs) | class | A meeting notes block |
| [`MeetingNotesBlockData`](Models/Blocks/MeetingNotesBlock.cs) | class | The content of a meeting notes block: title, status, child blocks, calendar event and recording |
| [`MeetingNotesCalendarEventData`](Models/Blocks/MeetingNotesBlock.cs) | class | The calendar event of meeting notes, with its times and attendees |
| [`MeetingNotesChildrenData`](Models/Blocks/MeetingNotesBlock.cs) | class | The IDs of the summary, notes and transcript blocks of meeting notes |
| [`MeetingNotesRecordingData`](Models/Blocks/MeetingNotesBlock.cs) | class | The start and end of the recording of meeting notes |
| [`NumberedListFormat`](Models/Blocks/NumberedListFormat.cs) | struct | The numbering style for a numbered list item block |
| [`NumberedListItemBlock`](Models/Blocks/NumberedListItemBlock.cs) | class | A numbered list item block |
| [`ParagraphBlock`](Models/Blocks/ParagraphBlock.cs) | class | A paragraph block |
| [`PDFBlock`](Models/Blocks/PDFBlock.cs) | class | A pdf block |
| [`QuoteBlock`](Models/Blocks/QuoteBlock.cs) | class | A quote block |
| [`StartContentPosition`](Models/Blocks/ContentPosition.cs) | class | Places the new blocks at the start of the parent block's children |
| [`SyncedBlockBlock`](Models/Blocks/SyncedBlockBlock.cs) | class | A synced block |
| [`TabBlock`](Models/Blocks/TabBlock.cs) | class | A tab block |
| [`TableBlock`](Models/Blocks/TableBlock.cs) | class | A table block |
| [`TableOfContentsBlock`](Models/Blocks/TableOfContentsBlock.cs) | class | A table of contents block |
| [`TableRowBlock`](Models/Blocks/TableRowBlock.cs) | class | A table row block |
| [`TemplateBlock`](Models/Blocks/TemplateBlock.cs) | class | A template block |
| [`ToDoBlock`](Models/Blocks/ToDoBlock.cs) | class | A to-do block |
| [`ToggleBlock`](Models/Blocks/ToggleBlock.cs) | class | A toggle block |
| [`TranscriptionBlock`](Models/Blocks/TranscriptionBlock.cs) | class | A transcription block |
| [`TranscriptionBlockResponse`](Models/Blocks/TranscriptionBlock.cs) | class | The content of a transcription block |
| [`TranscriptionCalendarEventResponse`](Models/Blocks/TranscriptionBlock.cs) | class | The calendar event of a transcription |
| [`TranscriptionChildrenResponse`](Models/Blocks/TranscriptionBlock.cs) | class | The IDs of the child blocks of a transcription |
| [`TranscriptionRecordingResponse`](Models/Blocks/TranscriptionBlock.cs) | class | The recording of a transcription |
| [`UnsupportedBlock`](Models/Blocks/UnsupportedBlock.cs) | class | A block of a type that the API does not return, and the fallback for a type the model does not name |
| [`UnsupportedBlockResponse`](Models/Blocks/UnsupportedBlock.cs) | class | The type name of an unsupported block |
| [`VideoBlock`](Models/Blocks/VideoBlock.cs) | class | A video block |

### Blocks to write

The blocks as a request sends them.

| Type | Kind | Purpose |
|---|---|---|
| [`AudioBlockRequest`](Models/Blocks/Request/AudioBlockRequest.cs) | class | An audio block to write |
| [`BlockObjectRequest`](Models/Blocks/Request/BlockObjectRequest.cs) | class | The base of the blocks to write |
| [`BookmarkBlockRequest`](Models/Blocks/Request/BookmarkBlockRequest.cs) | class | A bookmark block to write |
| [`BreadcrumbBlockRequest`](Models/Blocks/Request/BreadcrumbBlockRequest.cs) | class | A breadcrumb block to write |
| [`BulletedListItemBlockRequest`](Models/Blocks/Request/BulletedListItemBlockRequest.cs) | class | A bulleted list item block to write |
| [`CalloutBlockRequest`](Models/Blocks/Request/CalloutBlockRequest.cs) | class | A callout block to write |
| [`ChildDatabaseBlockRequest`](Models/Blocks/Request/ChildDatabaseBlockRequest.cs) | class | A child database block to write |
| [`ChildPageBlockRequest`](Models/Blocks/Request/ChildPageBlockRequest.cs) | class | A child page block to write |
| [`CodeBlockRequest`](Models/Blocks/Request/CodeBlockRequest.cs) | class | A code block to write |
| [`ColumnBlockRequest`](Models/Blocks/Request/ColumnBlockRequest.cs) | class | A column block to write |
| [`ColumnListBlockRequest`](Models/Blocks/Request/ColumnListBlockRequest.cs) | class | A column list block to write |
| [`DividerBlockRequest`](Models/Blocks/Request/DividerBlockRequest.cs) | class | A divider block to write |
| [`EmbedBlockRequest`](Models/Blocks/Request/EmbedBlockRequest.cs) | class | An embed block to write |
| [`EquationBlockRequest`](Models/Blocks/Request/EquationBlockRequest.cs) | class | An equation block to write |
| [`FileBlockRequest`](Models/Blocks/Request/FileBlockRequest.cs) | class | A file block to write |
| [`HeadingFourBlockRequest`](Models/Blocks/Request/HeadingFourBlockRequest.cs) | class | A level 4 heading block to write |
| [`HeadingOneBlockRequest`](Models/Blocks/Request/HeadingOneBlockRequest.cs) | class | A level 1 heading block to write |
| [`HeadingThreeBlockRequest`](Models/Blocks/Request/HeadingThreeBlockRequest.cs) | class | A level 3 heading block to write |
| [`HeadingTwoBlockRequest`](Models/Blocks/Request/HeadingTwoBlockRequest.cs) | class | A level 2 heading block to write |
| [`IBlockObjectRequest`](Models/Blocks/Request/IBlockObjectRequest.cs) | interface | A block to write |
| [`IColumnChildrenBlockRequest`](Models/Blocks/Request/IColumnChildrenBlockRequest.cs) | interface | Marks the blocks to write that a column may contain |
| [`ILinkToPage`](Models/Blocks/Request/LinkToPageBlock/ILinkToPage.cs) | interface | The target of a link to page block |
| [`ImageBlockRequest`](Models/Blocks/Request/ImageBlockRequest.cs) | class | An image block to write |
| [`INonColumnBlockRequest`](Models/Blocks/Request/IColumnChildrenBlockRequest.cs) | interface | Marks the blocks to write other than columns |
| [`ISyncedBlockChildrenRequest`](Models/Blocks/Request/IColumnChildrenBlockRequest.cs) | interface | Marks the blocks to write that a synced block may contain |
| [`ITemplateChildrenBlockRequest`](Models/Blocks/Request/IColumnChildrenBlockRequest.cs) | interface | Marks the blocks to write that a template may contain |
| [`LinkCommentToPage`](Models/Blocks/Request/LinkToPageBlock/LinkCommentToPage.cs) | class | A comment as the target of a link to page block |
| [`LinkDatabaseToPage`](Models/Blocks/Request/LinkToPageBlock/LinkDatabaseToPage.cs) | class | A database as the target of a link to page block |
| [`LinkPageToPage`](Models/Blocks/Request/LinkToPageBlock/LinkPageToPage.cs) | class | A page as the target of a link to page block |
| [`LinkPreviewBlockRequest`](Models/Blocks/Request/LinkPreviewBlockRequest.cs) | class | A link preview block to write |
| [`LinkToPageBlockRequest`](Models/Blocks/Request/LinkToPageBlock/LinkToPageBlockRequest.cs) | class | A link to page block to write |
| [`NumberedListItemBlockRequest`](Models/Blocks/Request/NumberedListItemBlockRequest.cs) | class | A numbered list item block to write |
| [`ParagraphBlockRequest`](Models/Blocks/Request/ParagraphBlockRequest.cs) | class | A paragraph block to write |
| [`PDFBlockRequest`](Models/Blocks/Request/PDFBlockRequest.cs) | class | A pdf block to write |
| [`QuoteBlockRequest`](Models/Blocks/Request/QuoteBlockRequest.cs) | class | A quote block to write |
| [`SyncedBlockBlockRequest`](Models/Blocks/Request/SyncedBlockBlockRequest.cs) | class | A synced block to write |
| [`TabBlockRequest`](Models/Blocks/Request/TabBlockRequest.cs) | class | A tab block to write |
| [`TableBlockRequest`](Models/Blocks/Request/TableBlockRequest.cs) | class | A table block to write |
| [`TableOfContentsBlockRequest`](Models/Blocks/Request/TableOfContentsBlockRequest.cs) | class | A table of contents block to write |
| [`TableRowBlockRequest`](Models/Blocks/Request/TableRowBlockRequest.cs) | class | A table row block to write |
| [`TemplateBlockRequest`](Models/Blocks/Request/TemplateBlockRequest.cs) | class | A template block to write |
| [`ToDoBlockRequest`](Models/Blocks/Request/ToDoBlockRequest.cs) | class | A to-do block to write |
| [`ToggleBlockRequest`](Models/Blocks/Request/ToggleBlockRequest.cs) | class | A toggle block to write |
| [`VideoBlockRequest`](Models/Blocks/Request/VideoBlockRequest.cs) | class | A video block to write |

### Comments

| Type | Kind | Purpose |
|---|---|---|
| [`Comment`](Models/Comment/Comment.cs) | class | A comment on a page or block, with its discussion, text and author |

### Data sources

A data source and the schema of each of its property types, as returned and as written.

| Type | Kind | Purpose |
|---|---|---|
| [`ButtonDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/ButtonDataSourcePropertyConfig.cs) | class | The schema of a button property of a data source |
| [`ButtonDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/ButtonDataSourcePropertyConfigRequest.cs) | class | The schema of a button property to write |
| [`CheckboxDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/CheckboxDataSourcePropertyConfig.cs) | class | The schema of a checkbox property of a data source |
| [`CheckboxDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/CheckboxDataSourcePropertyConfigRequest.cs) | class | The schema of a checkbox property to write |
| [`CreatedByDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/CreatedByDataSourcePropertyConfig.cs) | class | The schema of a created-by property of a data source |
| [`CreatedByDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/CreatedByDataSourcePropertyConfigRequest.cs) | class | The schema of a created-by property to write |
| [`CreatedTimeDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/CreatedTimeDataSourcePropertyConfig.cs) | class | The schema of a created-time property of a data source |
| [`CreatedTimeDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/CreatedTimeDataSourcePropertyConfigRequest.cs) | class | The schema of a created-time property to write |
| [`DataSource`](Models/DataSource/DataSource.cs) | class | A data source, the table of a database with its title, parent and property schema |
| [`DataSourcePropertyConfig`](Models/DataSource/PropertyConfig/DataSourcePropertyConfig.cs) | class | The base of the property schemas of a data source, and the fallback for a type the model does not name |
| [`DataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/DataSourcePropertyConfigRequest.cs) | class | The base of the property schemas to write |
| [`DataSourcePropertyTypes`](Models/DataSource/PropertyConfig/DataSourcePropertyTypes.cs) | class | The names of the property types of a data source |
| [`DateDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/DateDataSourcePropertyConfig.cs) | class | The schema of a date property of a data source |
| [`DateDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/DateDataSourcePropertyConfigRequest.cs) | class | The schema of a date property to write |
| [`DualPropertyRelationInfo`](Models/DataSource/PropertyConfig/RelationProperty/DualPropertyRelationInfo.cs) | class | A relation that has a matching property on the related data source |
| [`DualPropertyRelationInfoRequest`](Models/DataSource/Request/PropertyConfig/RelationPropertyConfig/DualPropertyRelationInfoRequest.cs) | class | A two-way relation to write |
| [`EmailDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/EmailDataSourcePropertyConfig.cs) | class | The schema of an email property of a data source |
| [`EmailDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/EmailDataSourcePropertyConfigRequest.cs) | class | The schema of an email property to write |
| [`FilesDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/FilesDataSourcePropertyConfig.cs) | class | The schema of a files property of a data source |
| [`FilesDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/FilesDataSourcePropertyConfigRequest.cs) | class | The schema of a files property to write |
| [`FormulaDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/FormulaDataSourcePropertyConfig.cs) | class | The schema of a formula property of a data source |
| [`FormulaDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/FormulaDataSourcePropertyConfigRequest.cs) | class | The schema of a formula property to write |
| [`FormulaResponse`](Models/DataSource/PropertyConfig/FormulaDataSourcePropertyConfig.cs) | class | The expression of a formula property |
| [`IRelationInfoRequest`](Models/DataSource/Request/PropertyConfig/RelationPropertyConfig/IRelationInfoRequest.cs) | interface | The related data source and kind of a relation to write |
| [`LastEditedByDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/LastEditedByDataSourcePropertyConfig.cs) | class | The schema of a last-edited-by property of a data source |
| [`LastEditedByDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/LastEditedByDataSourcePropertyConfigRequest.cs) | class | The schema of a last-edited-by property to write |
| [`LastEditedTimeDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/LastEditedTimeDataSourcePropertyConfig.cs) | class | The schema of a last-edited-time property of a data source |
| [`LastEditedTimeDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/LastEditedTimeDataSourcePropertyConfigRequest.cs) | class | The schema of a last-edited-time property to write |
| [`LastVisitedTimeDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/LastVisitedTimeDataSourcePropertyConfigRequest.cs) | class | The schema of a last-visited-time property to write |
| [`LocationDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/LocationDataSourcePropertyConfigRequest.cs) | class | The schema of a location property to write |
| [`MultiSelectDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/MultiSelectDataSourcePropertyConfig.cs) | class | The schema of a multi-select property of a data source |
| [`MultiSelectDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/MultiSelectDataSourcePropertyConfigRequest.cs) | class | The schema of a multi-select property to write |
| [`NumberDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/NumberDataSourcePropertyConfig.cs) | class | The schema of a number property of a data source |
| [`NumberDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/NumberDataSourcePropertyConfigRequest.cs) | class | The schema of a number property to write |
| [`NumberResponse`](Models/DataSource/PropertyConfig/NumberDataSourcePropertyConfig.cs) | class | The number format of a number property |
| [`PeopleDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/PeopleDataSourcePropertyConfig.cs) | class | The schema of a people property of a data source |
| [`PeopleDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/PeopleDataSourcePropertyConfigRequest.cs) | class | The schema of a people property to write |
| [`PhoneNumberDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/PhoneNumberDataSourcePropertyConfig.cs) | class | The schema of a phone number property of a data source |
| [`PhoneNumberDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/PhoneNumberDataSourcePropertyConfigRequest.cs) | class | The schema of a phone number property to write |
| [`PlaceDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/PlaceDataSourcePropertyConfig.cs) | class | The schema of a place property of a data source |
| [`PlaceDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/PlaceDataSourcePropertyConfigRequest.cs) | class | The schema of a place property to write |
| [`RelationDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/RelationProperty/RelationDataSourcePropertyConfig.cs) | class | The schema of a relation property of a data source |
| [`RelationDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/RelationPropertyConfig/RelationDataSourcePropertyConfigRequest.cs) | class | The schema of a relation property to write |
| [`RelationInfo`](Models/DataSource/PropertyConfig/RelationProperty/RelationInfo.cs) | class | The related data source of a relation property and the kind of relation |
| [`RichTextDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/RichTextDataSourcePropertyConfig.cs) | class | The schema of a rich text property of a data source |
| [`RichTextDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/RichTextDataSourcePropertyConfigRequest.cs) | class | The schema of a rich text property to write |
| [`RollupDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/RollupDataSourcePropertyConfig.cs) | class | The schema of a rollup property of a data source |
| [`RollupDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/RollupDataSourcePropertyConfigRequest.cs) | class | The schema of a rollup property to write |
| [`RollupResponse`](Models/DataSource/PropertyConfig/RollupDataSourcePropertyConfig.cs) | class | The relation, the rolled-up property and the function of a rollup property |
| [`SelectDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/SelectDataSourcePropertyConfig.cs) | class | The schema of a select property of a data source |
| [`SelectDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/SelectDataSourcePropertyConfigRequest.cs) | class | The schema of a select property to write |
| [`SelectOptionRequest`](Models/DataSource/Request/PropertyConfig/SelectOptionRequest.cs) | class | An option of a select or multi-select property to write |
| [`SelectOptionResponse`](Models/DataSource/PropertyConfig/SelectDataSourcePropertyConfig.cs) | class | An option of a select or multi-select property |
| [`SinglePropertyRelationInfo`](Models/DataSource/PropertyConfig/RelationProperty/SinglePropertyRelationInfo.cs) | class | A one-way relation |
| [`SinglePropertyRelationInfoRequest`](Models/DataSource/Request/PropertyConfig/RelationPropertyConfig/SinglePropertyRelationInfoRequest.cs) | class | A one-way relation to write |
| [`StatusConfig`](Models/DataSource/PropertyConfig/StatusDataSourcePropertyConfig.cs) | class | The options and groups of a status property |
| [`StatusConfigRequest`](Models/DataSource/Request/PropertyConfig/StatusDataSourcePropertyConfigRequest.cs) | class | The options and groups of a status property to write |
| [`StatusDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/StatusDataSourcePropertyConfig.cs) | class | The schema of a status property of a data source |
| [`StatusDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/StatusDataSourcePropertyConfigRequest.cs) | class | The schema of a status property to write |
| [`StatusGroup`](Models/DataSource/PropertyConfig/StatusDataSourcePropertyConfig.cs) | class | A group of options of a status property |
| [`StatusGroupRequest`](Models/DataSource/Request/PropertyConfig/StatusDataSourcePropertyConfigRequest.cs) | class | A group of options of a status property to write |
| [`StatusOption`](Models/DataSource/PropertyConfig/StatusDataSourcePropertyConfig.cs) | class | An option of a status property |
| [`StatusOptionRequest`](Models/DataSource/Request/PropertyConfig/StatusDataSourcePropertyConfigRequest.cs) | class | An option of a status property to write |
| [`TitleDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/TitleDataSourcePropertyConfig.cs) | class | The schema of a title property of a data source |
| [`TitleDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/TitleDataSourcePropertyConfigRequest.cs) | class | The schema of a title property to write |
| [`UniqueIdDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/UniqueIdDataSourcePropertyConfig.cs) | class | The schema of a unique ID property of a data source |
| [`UniqueIdDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/UniqueIdDataSourcePropertyConfigRequest.cs) | class | The schema of a unique ID property to write |
| [`UrlDataSourcePropertyConfig`](Models/DataSource/PropertyConfig/UrlDataSourcePropertyConfig.cs) | class | The schema of a URL property of a data source |
| [`UrlDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/UrlDataSourcePropertyConfigRequest.cs) | class | The schema of a URL property to write |
| [`VerificationDataSourcePropertyConfigRequest`](Models/DataSource/Request/PropertyConfig/VerificationDataSourcePropertyConfigRequest.cs) | class | The schema of a verification property to write |

### Databases

A database and the property schema objects of the earlier database model.

| Type | Kind | Purpose |
|---|---|---|
| [`ButtonProperty`](Models/Database/Properties/ButtonProperty.cs) | class | The schema of a button property of a database |
| [`CheckboxProperty`](Models/Database/Properties/CheckboxProperty.cs) | class | The schema of a checkbox property of a database |
| [`CreatedByProperty`](Models/Database/Properties/CreatedByProperty.cs) | class | The schema of a created-by property of a database |
| [`CreatedTimeProperty`](Models/Database/Properties/CreatedTimeProperty.cs) | class | The schema of a created-time property of a database |
| [`Database`](Models/Database/Database.cs) | class | A database, the container of one or more data sources, with its title, parent, icon and cover |
| [`DataSourceReferenceResponse`](Models/Database/DataSourceReferenceResponse.cs) | class | A data source of a database, by its ID and name |
| [`DateProperty`](Models/Database/Properties/DateProperty.cs) | class | The schema of a date property of a database |
| [`DualPropertyRelation`](Models/Database/Properties/RelationProperty/DualPropertyRelation.cs) | class | A relation that has a matching property on the related database |
| [`EmailProperty`](Models/Database/Properties/EmailProperty.cs) | class | The schema of an email property of a database |
| [`FilesProperty`](Models/Database/Properties/FilesProperty.cs) | class | The schema of a files property of a database |
| [`Formula`](Models/Database/Properties/FormulaProperty.cs) | class | The expression of a formula property |
| [`FormulaProperty`](Models/Database/Properties/FormulaProperty.cs) | class | The schema of a formula property of a database |
| [`LastEditedByProperty`](Models/Database/Properties/LastEditedByProperty.cs) | class | The schema of a last-edited-by property of a database |
| [`LastEditedTimeProperty`](Models/Database/Properties/LastEditedTimeProperty.cs) | class | The schema of a last-edited-time property of a database |
| [`MultiSelectProperty`](Models/Database/Properties/SelectProperty.cs) | class | The schema of a multi-select property of a database |
| [`Number`](Models/Database/Properties/NumberProperty.cs) | class | The number format of a number property |
| [`NumberProperty`](Models/Database/Properties/NumberProperty.cs) | class | The schema of a number property of a database |
| [`OptionWrapper<T>`](Models/Database/Properties/SelectProperty.cs) | class | The list of options of a select, multi-select or status property |
| [`PeopleProperty`](Models/Database/Properties/PeopleProperty.cs) | class | The schema of a people property of a database |
| [`PhoneNumberProperty`](Models/Database/Properties/PhoneNumberProperty.cs) | class | The schema of a phone number property of a database |
| [`PlaceProperty`](Models/Database/Properties/PlaceProperty.cs) | class | The schema of a place property of a database |
| [`Property`](Models/Database/Properties/Property.cs) | class | The base of the property schemas of a database, and the fallback for a type the model does not name |
| [`PropertyType`](Models/Database/Properties/PropertyType.cs) | struct | Represents the type of a Notion database property |
| [`RelationData`](Models/Database/Properties/RelationProperty/RelationData.cs) | class | The related database of a relation property and the kind of relation |
| [`RelationProperty`](Models/Database/Properties/RelationProperty/RelationProperty.cs) | class | The schema of a relation property of a database |
| [`RelationType`](Models/Database/Properties/RelationProperty/RelationType.cs) | enum | Whether a relation is one-way or has a matching property |
| [`RichTextProperty`](Models/Database/Properties/RichTextProperty.cs) | class | The schema of a rich text property of a database |
| [`Rollup`](Models/Database/Properties/RollupProperty.cs) | class | The relation, the rolled-up property and the function of a rollup property |
| [`RollupProperty`](Models/Database/Properties/RollupProperty.cs) | class | The schema of a rollup property of a database |
| [`SelectOption`](Models/Database/Properties/SelectProperty.cs) | class | An option of a select or multi-select property, with its ID, name and color |
| [`SelectProperty`](Models/Database/Properties/SelectProperty.cs) | class | The schema of a select property of a database |
| [`SinglePropertyRelation`](Models/Database/Properties/RelationProperty/SinglePropertyRelation.cs) | class | A one-way relation |
| [`StatusProperty`](Models/Database/Properties/StatusProperty.cs) | class | The schema of a status property of a database |
| [`TitleProperty`](Models/Database/Properties/TitleProperty.cs) | class | The schema of a title property of a database |
| [`UniqueIdProperty`](Models/Database/Properties/UniqueIdProperty.cs) | class | The schema of a unique ID property of a database |
| [`UrlProperty`](Models/Database/Properties/UrlProperty.cs) | class | The schema of a URL property of a database |
| [`VerificationProperty`](Models/Database/Properties/VerificationProperty.cs) | class | The schema of a verification property of a database |

### Rich text

| Type | Kind | Purpose |
|---|---|---|
| [`Annotations`](Models/Database/RichText/RichTextBase.cs) | class | The styling of a rich text run: bold, italic, strikethrough, underline, code and color |
| [`Equation`](Models/Database/RichText/RichTextEquation.cs) | class | The expression of an inline equation |
| [`Link`](Models/Database/RichText/RichTextText.cs) | class | The address of a link |
| [`Mention`](Models/Database/RichText/RichTextMention.cs) | class | What a mention refers to |
| [`ObjectId`](Models/Database/RichText/RichTextMention.cs) | class | The ID of a mentioned page or database |
| [`RichTextBase`](Models/Database/RichText/RichTextBase.cs) | class | The base of the rich text runs, with their plain text, link and annotations |
| [`RichTextEquation`](Models/Database/RichText/RichTextEquation.cs) | class | A rich text run that is an inline equation |
| [`RichTextMention`](Models/Database/RichText/RichTextMention.cs) | class | A rich text run that mentions a user, page, database or date |
| [`RichTextText`](Models/Database/RichText/RichTextText.cs) | class | A rich text run of text |
| [`RichTextType`](Models/Database/RichText/RichTextType.cs) | struct | Represents the type of a Notion rich text object |
| [`Text`](Models/Database/RichText/RichTextText.cs) | class | The content and link of a text run |

### Files and file uploads

| Type | Kind | Purpose |
|---|---|---|
| [`ExternalFile`](Models/File/ExternalFile.cs) | class | A file hosted outside Notion, with its address |
| [`ExternalFileInput`](Models/File/FIleInput/ExternalFileInput.cs) | class | A file hosted outside Notion, to write |
| [`ExternalFileWithName`](Models/File/ExternalFileWithName.cs) | class | A named file hosted outside Notion, with its address |
| [`FileImportError`](Models/FileUpload/FileImportError.cs) | class | The error of a file import that failed |
| [`FileImportErrorResult`](Models/FileUpload/FileImportErrorResult.cs) | class | The result of a file import that failed |
| [`FileImportResult`](Models/FileUpload/FileImportResult.cs) | class | The base of the results of a file import, with the time of the import |
| [`FileImportSuccessResult`](Models/FileUpload/FileImportSuccessResult.cs) | class | The result of a file import that succeeded |
| [`FileObject`](Models/File/FileObject.cs) | class | The base of the files of blocks, with caption and name |
| [`FileObjectWithName`](Models/File/FileObjectWithName.cs) | class | The base of the named files of a files property |
| [`FileUpload`](Models/FileUpload/FileUpload.cs) | class | A file upload, with its status, expiry and file details |
| [`IFileObjectInput`](Models/File/FIleInput/IFileObjectInput.cs) | interface | A file to write, with its name and caption |
| [`NewFileUpload`](Models/File/NewFileUpload.cs) | class | A file that refers to a file upload by its ID |
| [`UploadedFile`](Models/File/UploadedFile.cs) | class | A file hosted by Notion, with its temporary address and when that expires |
| [`UploadedFileInput`](Models/File/FIleInput/UploadedFileInput.cs) | class | A file hosted by Notion, to write |
| [`UploadedFileWithId`](Models/File/UploadedFileWithId.cs) | class | A named file that refers to a file upload by its ID |
| [`UploadedFileWithName`](Models/File/UploadedFileWithName.cs) | class | A named file hosted by Notion, with its temporary address and when that expires |

### Filters

The filters of a data source query.

| Type | Kind | Purpose |
|---|---|---|
| [`CheckboxFilter`](Models/Filters/CheckboxFilter.cs) | class | Filters a query by a checkbox property |
| [`CompoundFilter`](Models/Filters/Filter.cs) | class | Combines filters with `and` and `or` |
| [`CreatedByFilter`](Models/Filters/CreatedByFilter.cs) | class | Filters a query by a created-by property |
| [`CreatedTimeFilter`](Models/Filters/CreatedTimeFilter.cs) | class | Filters a query by a created-time property |
| [`DateFilter`](Models/Filters/DateFilter.cs) | class | Filters a query by a date property |
| [`EmailFilter`](Models/Filters/EmailFilter.cs) | class | Filters a query by an email property |
| [`FilesFilter`](Models/Filters/FilesFilter.cs) | class | Filters a query by a files property |
| [`Filter`](Models/Filters/Filter.cs) | class | The base of the filters of a query |
| [`FormulaFilter`](Models/Filters/FormulaFilter.cs) | class | Filters a query by a formula property |
| [`IRollupSubPropertyFilter`](Models/Filters/Rollup/IRollupSubPropertyFilter.cs) | interface | Marks the filters that a rollup filter can apply to the rolled-up values |
| [`LastEditedByFilter`](Models/Filters/LastEditedByFilter.cs) | class | Filters a query by a last-edited-by property |
| [`LastEditedTimeFilter`](Models/Filters/LastEditedTimeFilter.cs) | class | Filters a query by a last-edited-time property |
| [`MultiSelectFilter`](Models/Filters/MultiSelectFilter.cs) | class | Filters a query by a multi-select property |
| [`NumberFilter`](Models/Filters/NumberFilter.cs) | class | Filters a query by a number property |
| [`PeopleFilter`](Models/Filters/PeopleFilter.cs) | class | Filters a query by a people property |
| [`PhoneNumberFilter`](Models/Filters/PhoneNumberFilter.cs) | class | Filters a query by a phone number property |
| [`RelationFilter`](Models/Filters/RelationFilter.cs) | class | Filters a query by a relation property |
| [`RelativeDateValue`](Models/Filters/RelativeDateValue.cs) | struct | Represents a date filter value that can be either an ISO 8601 date string or a relative date keyword |
| [`RichTextFilter`](Models/Filters/RichTextFilter.cs) | class | Filters a query by a rich text property |
| [`RollupFilter`](Models/Filters/Rollup/RollupFilter.cs) | class | Filters a query by a rollup property, through any, every or none of its values or its number or date |
| [`SelectFilter`](Models/Filters/SelectFilter.cs) | class | Filters a query by a select property |
| [`SinglePropertyFilter`](Models/Filters/Filter.cs) | class | The base of the filters on one property |
| [`StatusFilter`](Models/Filters/StatusFilter.cs) | class | Filters a query by a status property |
| [`TextFilter`](Models/Filters/RichTextFilter.cs) | class | The conditions on text that the title, rich text, URL, email and phone number filters share |
| [`TimestampCreatedTimeFilter`](Models/Filters/TimestampCreatedTimeFilter.cs) | class | Filters a query by the created time of the pages themselves |
| [`TimestampLastEditedTimeFilter`](Models/Filters/TimestampLastEditedTimeFilter.cs) | class | Filters a query by the last-edited time of the pages themselves |
| [`TitleFilter`](Models/Filters/TitleFilter.cs) | class | Filters a query by a title property |
| [`UniqueIdFilter`](Models/Filters/UniqueIdFilter.cs) | class | Filters a query by a unique ID property |
| [`URLFilter`](Models/Filters/URLFilter.cs) | class | Filters a query by a URL property |
| [`VerificationPropertyStatusFilter`](Models/Filters/VerificationPropertyStatusFilter.cs) | class | Filters a query by the verification status of the pages |
| [`VerificationStatus`](Models/Filters/VerificationStatus.cs) | struct | Represents the verification status of a Notion page |

### Pages

A page, its cover and icon, and where and from which template a new page is created.

| Type | Kind | Purpose |
|---|---|---|
| [`AfterBlockPagePosition`](Models/Page/PagePosition.cs) | class | Places the new page immediately after the specified block |
| [`AfterBlockReference`](Models/Page/PagePosition.cs) | class | The block after which the new page should be placed |
| [`CustomEmoji`](Models/Page/PageIcon/CustomEmoji.cs) | class | A custom emoji of a workspace, with its ID, name and image address |
| [`CustomEmojiPageIcon`](Models/Page/PageIcon/CustomEmojiPageIcon.cs) | class | An icon that is a custom emoji |
| [`DefaultPageTemplate`](Models/Page/PageTemplate.cs) | class | Applies the default template associated with the parent database |
| [`EmojiPageIcon`](Models/Page/PageIcon/EmojiPageIcon.cs) | class | An icon that is an emoji |
| [`ExternalFileInfo`](Models/Page/PageIcon/ExternalFileInfo.cs) | class | The address of a file hosted outside Notion |
| [`ExternalPageCover`](Models/Page/PageCover/ExternalPageCover.cs) | class | A cover that is an image hosted outside Notion |
| [`ExternalPageIcon`](Models/Page/PageIcon/ExternalPageIcon.cs) | class | An icon that is an image hosted outside Notion |
| [`FilePageCover`](Models/Page/PageCover/FilePageCover.cs) | class | A cover that is a file hosted by Notion |
| [`FilePageIcon`](Models/Page/PageIcon/FilePageIcon.cs) | class | An icon that is a file hosted by Notion |
| [`IconPageIcon`](Models/Page/PageIcon/IconPageIcon.cs) | class | An icon from Notion's icon library |
| [`InternalFileInfo`](Models/Page/PageIcon/InternalFileInfo.cs) | class | The temporary address of a file hosted by Notion and when it expires |
| [`IPageCover`](Models/Page/PageCover/IPageCover.cs) | interface | The cover of a page |
| [`IPageIcon`](Models/Page/PageIcon/IPageIcon.cs) | interface | The icon of a page |
| [`NonePageTemplate`](Models/Page/PageTemplate.cs) | class | Clears any template on the page (only valid for Create Page) |
| [`NotionIcon`](Models/Page/PageIcon/NotionIcon.cs) | class | An icon from Notion's built-in icon library, identified by name and color |
| [`Page`](Models/Page/Page.cs) | class | A page, with its parent, properties, icon, cover and address |
| [`PageEndPosition`](Models/Page/PagePosition.cs) | class | Places the new page at the end of the parent |
| [`PageIconTypes`](Models/Page/PageIcon/PageIconTypes.cs) | class | The names of the icon types |
| [`PageMarkdownResponse`](Models/Page/PageMarkdownResponse.cs) | class | The content of a page as Markdown |
| [`PagePosition`](Models/Page/PagePosition.cs) | class | Controls where a newly created page is positioned within its parent |
| [`PageStartPosition`](Models/Page/PagePosition.cs) | class | Places the new page at the start of the parent |
| [`PageTemplate`](Models/Page/PageTemplate.cs) | class | Specifies a template to apply when creating or updating a page |
| [`TemplateIdPageTemplate`](Models/Page/PageTemplate.cs) | class | Applies a specific template by its ID |

### Parents

| Type | Kind | Purpose |
|---|---|---|
| [`BlockParent`](Models/Parents/types/BlockParent.cs) | class | A block as a parent |
| [`DatabaseParent`](Models/Parents/types/DatabaseParent.cs) | class | A database as a parent |
| [`DatasourceParent`](Models/Parents/types/DatasourceParent.cs) | class | A data source as a parent, with its database |
| [`IParentOfBlock`](Models/Parents/IParentOfBlock.cs) | interface | The parent of a block |
| [`IParentOfComment`](Models/Parents/IParentOfComment.cs) | interface | The parent of a comment |
| [`IParentOfDatabase`](Models/Parents/IParentOfDatabase.cs) | interface | The parent of a database |
| [`IParentOfDatasource`](Models/Parents/IParentOfDatasource.cs) | interface | The parent of a data source |
| [`IParentOfPage`](Models/Parents/IParentOfPage.cs) | interface | The parent of a page |
| [`PageParent`](Models/Parents/types/PageParent.cs) | class | A page as a parent |
| [`ParentTypes`](Models/Parents/ParentTypes.cs) | class | The names of the parent types |
| [`WorkspaceParent`](Models/Parents/types/WorkspaceParent.cs) | class | The workspace as a parent |

### Property items

The values that the property item endpoint returns.

| Type | Kind | Purpose |
|---|---|---|
| [`CheckboxPropertyItem`](Models/PropertyItems/CheckboxPropertyItem.cs) | class | The checkbox value of a page property, as the property item endpoint returns it |
| [`CreatedByPropertyItem`](Models/PropertyItems/CreatedByPropertyItem.cs) | class | The created-by value of a page property, as the property item endpoint returns it |
| [`CreatedTimePropertyItem`](Models/PropertyItems/CreatedTimePropertyItem.cs) | class | The created-time value of a page property, as the property item endpoint returns it |
| [`DatePropertyItem`](Models/PropertyItems/DatePropertyItem.cs) | class | The date value of a page property, as the property item endpoint returns it |
| [`EmailPropertyItem`](Models/PropertyItems/EmailPropertyItem.cs) | class | The email value of a page property, as the property item endpoint returns it |
| [`FilesPropertyItem`](Models/PropertyItems/FilesPropertyItem.cs) | class | The files value of a page property, as the property item endpoint returns it |
| [`FormulaPropertyItem`](Models/PropertyItems/FormulaPropertyItem.cs) | class | The formula value of a page property, as the property item endpoint returns it |
| [`IPropertyItemObject`](Models/PropertyItems/IPropertyItemObject.cs) | interface | What the property item endpoint returns, one item or a list of them |
| [`LastEditedByPropertyItem`](Models/PropertyItems/LastEditedByPropertyItem.cs) | class | The last-edited-by value of a page property, as the property item endpoint returns it |
| [`LastEditedTimePropertyItem`](Models/PropertyItems/LastEditedTimePropertyItem.cs) | class | The last-edited-time value of a page property, as the property item endpoint returns it |
| [`ListPropertyItem`](Models/PropertyItems/ListPropertyItem.cs) | class | A paged list of property items, for a property with many values |
| [`MultiSelectPropertyItem`](Models/PropertyItems/MultiSelectPropertyItem.cs) | class | The multi-select value of a page property, as the property item endpoint returns it |
| [`NumberPropertyItem`](Models/PropertyItems/NumberPropertyItem.cs) | class | The number value of a page property, as the property item endpoint returns it |
| [`PeoplePropertyItem`](Models/PropertyItems/PeoplePropertyItem.cs) | class | The people value of a page property, as the property item endpoint returns it |
| [`PhoneNumberPropertyItem`](Models/PropertyItems/PhoneNumberPropertyItem.cs) | class | The phone number value of a page property, as the property item endpoint returns it |
| [`PlacePropertyItem`](Models/PropertyItems/PlacePropertyItem.cs) | class | The place value of a page property, as the property item endpoint returns it |
| [`RelationPropertyItem`](Models/PropertyItems/RelationPropertyItem.cs) | class | The relation value of a page property, as the property item endpoint returns it |
| [`RichTextPropertyItem`](Models/PropertyItems/RichTextPropertyItem.cs) | class | The rich text value of a page property, as the property item endpoint returns it |
| [`RollupPropertyItem`](Models/PropertyItems/RollupPropertyItem.cs) | class | The rollup value of a page property, as the property item endpoint returns it |
| [`SelectPropertyItem`](Models/PropertyItems/SelectPropertyItem.cs) | class | The select value of a page property, as the property item endpoint returns it |
| [`SimplePropertyItem`](Models/PropertyItems/SimplePropertyItem.cs) | class | The base of the single property items, and the fallback for a type the model does not name |
| [`StatusPropertyItem`](Models/PropertyItems/StatusPropertyItem.cs) | class | The status value of a page property, as the property item endpoint returns it |
| [`TitlePropertyItem`](Models/PropertyItems/TitlePropertyItem.cs) | class | The title value of a page property, as the property item endpoint returns it |
| [`UrlPropertyItem`](Models/PropertyItems/UrlPropertyItem.cs) | class | The URL value of a page property, as the property item endpoint returns it |

### Property values

The values of the properties of a page.

| Type | Kind | Purpose |
|---|---|---|
| [`ButtonPropertyValue`](Models/PropertyValue/ButtonPropertyValue.cs) | class | The value of a button property |
| [`CheckboxPropertyValue`](Models/PropertyValue/CheckboxPropertyValue.cs) | class | Checkbox property value objects contain a boolean within the checkbox property |
| [`CreatedByPropertyValue`](Models/PropertyValue/CreatedByPropertyValue.cs) | class | Created by property value object |
| [`CreatedTimePropertyValue`](Models/PropertyValue/CreatedTimePropertyValue.cs) | class | Created time property value object |
| [`Date`](Models/PropertyValue/DatePropertyValue.cs) | class | Date value object |
| [`DateCustomConverter`](Models/PropertyValue/DateCustomConverter.cs) | class | Reads and writes a `Date` in Notion's date and date-time formats |
| [`DatePropertyValue`](Models/PropertyValue/DatePropertyValue.cs) | class | Date property value object |
| [`EmailPropertyValue`](Models/PropertyValue/EmailPropertyValue.cs) | class | Email property value object |
| [`FilesPropertyValue`](Models/PropertyValue/FilesPropertyValue.cs) | class | File property value object |
| [`FormulaPropertyValue`](Models/PropertyValue/FormulaPropertyValue.cs) | class | Formula property value object |
| [`FormulaValue`](Models/PropertyValue/FormulaPropertyValue.cs) | class | Formula value object |
| [`LastEditedByPropertyValue`](Models/PropertyValue/LastEditedByPropertyValue.cs) | class | Last edited by property value object |
| [`LastEditedTimePropertyValue`](Models/PropertyValue/LastEditedTimePropertyValue.cs) | class | Last edited time property value object |
| [`MultiSelectPropertyValue`](Models/PropertyValue/MultiSelectPropertyValue.cs) | class | Multi-select property value object |
| [`NumberPropertyValue`](Models/PropertyValue/NumberPropertyValue.cs) | class | Number formula property value object |
| [`PeoplePropertyValue`](Models/PropertyValue/PeoplePropertyValue.cs) | class | People property value object |
| [`PhoneNumberPropertyValue`](Models/PropertyValue/PhoneNumberPropertyValue.cs) | class | Phone number property value object |
| [`PlacePropertyValue`](Models/PropertyValue/PlacePropertyValue.cs) | class | The value of a place property |
| [`PropertyValue`](Models/PropertyValue/PropertyValue.cs) | class | An object describing the identifier, type, and value of a page property |
| [`PropertyValueType`](Models/PropertyValue/PropertyValueType.cs) | struct | Represents the type of a Notion page property value |
| [`RelationPropertyValue`](Models/PropertyValue/RelationPropertyValue.cs) | class | Relation property value object |
| [`RichTextPropertyValue`](Models/PropertyValue/RichTextPropertyValue.cs) | class | Rich Text property value object |
| [`RollupPropertyValue`](Models/PropertyValue/RollupPropertyValue.cs) | class | Rollup property value object |
| [`RollupValue`](Models/PropertyValue/RollupPropertyValue.cs) | class | Object containing rollup type-specific data |
| [`SelectPropertyValue`](Models/PropertyValue/SelectPropertyValue.cs) | class | Select property value object |
| [`StatusPropertyValue`](Models/PropertyValue/StatusPropertyValue.cs) | class | Status property value objects contain page status |
| [`TitlePropertyValue`](Models/PropertyValue/TitlePropertyValue.cs) | class | Title property value object |
| [`UniqueIdPropertyValue`](Models/PropertyValue/UniqueIdPropertyValue.cs) | class | Unique Id property value object |
| [`UniqueIdValue`](Models/PropertyValue/UniqueIdPropertyValue.cs) | class | The prefix and number of a unique ID |
| [`UrlPropertyValue`](Models/PropertyValue/UrlPropertyValue.cs) | class | URL property value object |
| [`VerificationPropertyValue`](Models/PropertyValue/VerificationPropertyValue.cs) | class | Verification property value |

### Covers, icons and parents to write

| Type | Kind | Purpose |
|---|---|---|
| [`CustomEmojiPageIconRequest`](Models/Request/PageIcon/CustomEmojiPageIconRequest.cs) | class | A custom emoji as the icon to write |
| [`CustomEmojiRequest`](Models/Request/PageIcon/CustomEmojiRequest.cs) | class | The custom emoji of an icon to write |
| [`DatabaseParentRequest`](Models/Request/Parents/DatabaseParentRequest.cs) | class | A database as the parent to write |
| [`DataSourceParentRequest`](Models/Request/Parents/DataSourceParentRequest.cs) | class | A data source as the parent of a page to create |
| [`EmojiPageIconRequest`](Models/Request/PageIcon/EmojiPageIconRequest.cs) | class | An emoji as the icon to write |
| [`ExternalPageCoverRequest`](Models/Request/PageCover/ExternalPageCoverRequest.cs) | class | An image hosted outside Notion as the cover to write |
| [`ExternalPageIconRequest`](Models/Request/PageIcon/ExternalPageIconRequest.cs) | class | An image hosted outside Notion as the icon to write |
| [`FileUploadIconRequest`](Models/Request/PageIcon/FileUploadIconRequest.cs) | class | A file upload as the icon to write |
| [`FileUploadPageCoverRequest`](Models/Request/PageCover/FileUploadPageCoverRequest.cs) | class | A file upload as the cover to write |
| [`IconPageIconRequest`](Models/Request/PageIcon/IconPageIconRequest.cs) | class | An icon of Notion's library as the icon to write |
| [`IconRequest`](Models/Request/PageIcon/IconRequest.cs) | class | The name and color of a library icon to write |
| [`IPageCoverRequest`](Models/Request/PageCover/IPageCoverRequest.cs) | interface | A cover to write |
| [`IPageIconRequest`](Models/Request/PageIcon/IPageIconRequest.cs) | interface | An icon to write |
| [`IParentOfDataSourceRequest`](Models/Request/Parents/IParentOfDataSourceRequest.cs) | interface | The parent of a data source to create |
| [`IParentOfPageRequest`](Models/Request/Parents/IParentOfDatabaseRequest.cs) | interface | The parent of a page to create |
| [`PageCoverRequestTypes`](Models/Request/PageCover/PageCoverRequestTypes.cs) | class | The names of the types of a cover to write |
| [`PageParentRequest`](Models/Request/Parents/PageParentRequest.cs) | class | A page as the parent to write |
| [`WorkspaceParentRequest`](Models/Request/Parents/WorkspaceParentRequest.cs) | class | The workspace as the parent to write |

### Users

| Type | Kind | Purpose |
|---|---|---|
| [`Bot`](Models/User/Bot.cs) | class | The bot part of a user, with its owner |
| [`IBotOwner`](Models/User/BotOwner/IBotOwner.cs) | interface | The owner of a bot |
| [`PartialUser`](Models/User/PartialUser.cs) | class | A user by its ID alone |
| [`Person`](Models/User/Person.cs) | class | The person part of a user, with the email |
| [`User`](Models/User/User.cs) | class | A user, who is a person or a bot |
| [`UserOwner`](Models/User/BotOwner/UserOwner.cs) | class | A user as the owner of a bot |
| [`WorkspaceIntegrationOwner`](Models/User/BotOwner/WorkspaceIntegrationOwner.cs) | class | The workspace as the owner of a bot |

### Views

| Type | Kind | Purpose |
|---|---|---|
| [`BoardViewConfiguration`](Models/View/BoardViewConfiguration.cs) | class | The configuration of a board view |
| [`CalendarViewConfiguration`](Models/View/CalendarViewConfiguration.cs) | class | The configuration of a calendar view |
| [`ChartViewConfiguration`](Models/View/ChartViewConfiguration.cs) | class | The configuration of a chart view |
| [`DashboardViewConfiguration`](Models/View/DashboardViewConfiguration.cs) | class | The configuration of a dashboard view, which places other views in rows |
| [`FormViewConfiguration`](Models/View/FormViewConfiguration.cs) | class | The configuration of a form view |
| [`GalleryViewConfiguration`](Models/View/GalleryViewConfiguration.cs) | class | The configuration of a gallery view |
| [`ListViewConfiguration`](Models/View/ListViewConfiguration.cs) | class | The configuration of a list view |
| [`MapViewConfiguration`](Models/View/MapViewConfiguration.cs) | class | The configuration of a map view |
| [`PageReference`](Models/View/PageReference.cs) | class | A page named by its ID alone, as the results of a view query list the pages a view shows |
| [`TableViewConfiguration`](Models/View/TableViewConfiguration.cs) | class | The configuration of a table view |
| [`TimelineViewConfiguration`](Models/View/TimelineViewConfiguration.cs) | class | The configuration of a timeline view |
| [`UnknownViewConfiguration`](Models/View/UnknownViewConfiguration.cs) | class | The configuration of a view whose layout this library does not know |
| [`View`](Models/View/View.cs) | class | A view of a database: one way of showing a data source, as a table, board, calendar or another layout, with its own filter, sorts and configuration |
| [`ViewChartAggregation`](Models/View/ViewChartAggregation.cs) | class | What a chart counts or calculates for each of its categories |
| [`ViewChartReferenceLine`](Models/View/ViewChartReferenceLine.cs) | class | A line drawn across a chart at a fixed value |
| [`ViewConfiguration`](Models/View/ViewConfiguration.cs) | class | How a view presents its data source |
| [`ViewCover`](Models/View/ViewCover.cs) | class | Where the image of the cards of a gallery or board comes from |
| [`ViewDashboardRow`](Models/View/ViewDashboardRow.cs) | class | One row of a dashboard view |
| [`ViewDashboardWidget`](Models/View/ViewDashboardWidget.cs) | class | A view placed in a row of a dashboard view |
| [`ViewGroupBy`](Models/View/ViewGroupBy.cs) | class | The property a view groups its pages by, and how the groups are made and ordered |
| [`ViewGroupSort`](Models/View/ViewGroupSort.cs) | class | The order of the groups of a view |
| [`ViewPropertyConfiguration`](Models/View/ViewPropertyConfiguration.cs) | class | A property as one view shows it: whether it is visible, and how |
| [`ViewSort`](Models/View/ViewSort.cs) | class | One sort of a view, by a property or by a timestamp of the page |
| [`ViewSubtasks`](Models/View/ViewSubtasks.cs) | class | How a table nests sub-items under their parents |
| [`ViewTimelineArrows`](Models/View/ViewTimelineArrows.cs) | class | The relation whose links a timeline view draws as arrows between bars |
| [`ViewTimelinePreference`](Models/View/ViewTimelinePreference.cs) | class | The zoom of a timeline view and the moment it is centred on |
| [`ViewType`](Models/View/ViewType.cs) | struct | Represents the type of a Notion view |

### Webhook events

The payloads of the webhook deliveries, one per event type.

| Type | Kind | Purpose |
|---|---|---|
| [`CommentCreatedWebhookPayload`](Models/Webhooks/CommentWebhookPayloads.cs) | class | Payload for the "comment.created" webhook event |
| [`CommentDeletedWebhookPayload`](Models/Webhooks/CommentWebhookPayloads.cs) | class | Payload for the "comment.deleted" webhook event |
| [`CommentUpdatedWebhookPayload`](Models/Webhooks/CommentWebhookPayloads.cs) | class | Payload for the "comment.updated" webhook event |
| [`DatabaseContentUpdatedWebhookPayload`](Models/Webhooks/DatabaseWebhookPayloads.cs) | class | Payload for the "database.content_updated" webhook event |
| [`DatabaseCreatedWebhookPayload`](Models/Webhooks/DatabaseWebhookPayloads.cs) | class | Payload for the "database.created" webhook event |
| [`DatabaseDeletedWebhookPayload`](Models/Webhooks/DatabaseWebhookPayloads.cs) | class | Payload for the "database.deleted" webhook event |
| [`DatabaseMovedWebhookPayload`](Models/Webhooks/DatabaseWebhookPayloads.cs) | class | Payload for the "database.moved" webhook event |
| [`DatabaseParentData`](Models/Webhooks/DatabaseWebhookPayloads.cs) | class | Shared data class for database events that only carry a parent |
| [`DatabaseSchemaUpdatedWebhookPayload`](Models/Webhooks/DatabaseWebhookPayloads.cs) | class | Payload for the "database.schema_updated" webhook event |
| [`DatabaseUndeletedWebhookPayload`](Models/Webhooks/DatabaseWebhookPayloads.cs) | class | Payload for the "database.undeleted" webhook event |
| [`DataSourceContentUpdatedWebhookPayload`](Models/Webhooks/DataSourceWebhookPayloads.cs) | class | Payload for the "data_source.content_updated" webhook event |
| [`DataSourceCreatedWebhookPayload`](Models/Webhooks/DataSourceWebhookPayloads.cs) | class | Payload for the "data_source.created" webhook event |
| [`DataSourceDeletedWebhookPayload`](Models/Webhooks/DataSourceWebhookPayloads.cs) | class | Payload for the "data_source.deleted" webhook event |
| [`DataSourceMovedWebhookPayload`](Models/Webhooks/DataSourceWebhookPayloads.cs) | class | Payload for the "data_source.moved" webhook event |
| [`DataSourceParentData`](Models/Webhooks/DataSourceWebhookPayloads.cs) | class | Shared data class for data source events that only carry a parent |
| [`DataSourceSchemaUpdatedWebhookPayload`](Models/Webhooks/DataSourceWebhookPayloads.cs) | class | Payload for the "data_source.schema_updated" webhook event |
| [`DataSourceUndeletedWebhookPayload`](Models/Webhooks/DataSourceWebhookPayloads.cs) | class | Payload for the "data_source.undeleted" webhook event |
| [`FileUploadCompletedWebhookPayload`](Models/Webhooks/FileUploadWebhookPayloads.cs) | class | Payload for the "file_upload.completed" webhook event |
| [`FileUploadCreatedWebhookPayload`](Models/Webhooks/FileUploadWebhookPayloads.cs) | class | Payload for the "file_upload.created" webhook event |
| [`FileUploadExpiredWebhookPayload`](Models/Webhooks/FileUploadWebhookPayloads.cs) | class | Payload for the "file_upload.expired" webhook event |
| [`FileUploadUploadFailedWebhookPayload`](Models/Webhooks/FileUploadWebhookPayloads.cs) | class | Payload for the "file_upload.upload_failed" webhook event |
| [`PageContentUpdatedWebhookPayload`](Models/Webhooks/PageWebhookPayloads.cs) | class | Payload for the "page.content_updated" webhook event |
| [`PageCreatedWebhookPayload`](Models/Webhooks/PageWebhookPayloads.cs) | class | Payload for the "page.created" webhook event |
| [`PageDeletedWebhookPayload`](Models/Webhooks/PageWebhookPayloads.cs) | class | Payload for the "page.deleted" webhook event |
| [`PageLockedWebhookPayload`](Models/Webhooks/PageWebhookPayloads.cs) | class | Payload for the "page.locked" webhook event |
| [`PageMovedWebhookPayload`](Models/Webhooks/PageWebhookPayloads.cs) | class | Payload for the "page.moved" webhook event |
| [`PageParentData`](Models/Webhooks/PageWebhookPayloads.cs) | class | Shared data class for page events that only carry a parent |
| [`PagePropertiesUpdatedWebhookPayload`](Models/Webhooks/PageWebhookPayloads.cs) | class | Payload for the "page.properties_updated" webhook event |
| [`PageTranscriptionBlockTranscriptDeletedWebhookPayload`](Models/Webhooks/PageWebhookPayloads.cs) | class | Payload for the "page.transcription_block.transcript_deleted" webhook event |
| [`PageUndeletedWebhookPayload`](Models/Webhooks/PageWebhookPayloads.cs) | class | Payload for the "page.undeleted" webhook event |
| [`PageUnlockedWebhookPayload`](Models/Webhooks/PageWebhookPayloads.cs) | class | Payload for the "page.unlocked" webhook event |
| [`UnknownWebhookPayload`](Models/Webhooks/UnknownWebhookPayload.cs) | class | Fallback payload type for webhook events with an unrecognized "type" value |
| [`ViewCreatedWebhookPayload`](Models/Webhooks/ViewWebhookPayloads.cs) | class | Payload for the "view.created" webhook event |
| [`ViewDeletedWebhookPayload`](Models/Webhooks/ViewWebhookPayloads.cs) | class | Payload for the "view.deleted" webhook event |
| [`ViewParentData`](Models/Webhooks/ViewWebhookPayloads.cs) | class | Shared data class for view events that only carry a parent |
| [`ViewUpdatedWebhookPayload`](Models/Webhooks/ViewWebhookPayloads.cs) | class | Payload for the "view.updated" webhook event |
| [`WebhookAuthor`](Models/Webhooks/WebhookAuthor.cs) | class | Represents a user or bot that performed a webhook-triggering action |
| [`WebhookCommentEntity`](Models/Webhooks/WebhookEntity.cs) | class | Represents a comment entity in a webhook event |
| [`WebhookDatabaseEventEntity`](Models/Webhooks/WebhookEntity.cs) | class | Represents a database or data source entity in a webhook event |
| [`WebhookEventType`](Models/Webhooks/WebhookEventType.cs) | struct | Represents the type of a Notion webhook event |
| [`WebhookExternalBlock`](Models/Webhooks/WebhookParent.cs) | class | Represents an external block reference (e.g., the parent of a comment) |
| [`WebhookFileUploadEntity`](Models/Webhooks/WebhookEntity.cs) | class | Represents a file upload entity in a webhook event |
| [`WebhookPageEntity`](Models/Webhooks/WebhookEntity.cs) | class | Represents a page entity in a webhook event |
| [`WebhookParentBlock`](Models/Webhooks/WebhookParent.cs) | class | Represents a parent block in a webhook event, including workspace-level parents |
| [`WebhookPayload`](Models/Webhooks/WebhookPayload.cs) | class | Base class for all Notion webhook event payloads |
| [`WebhookSchemaUpdatedProperty`](Models/Webhooks/WebhookSchemaUpdatedProperty.cs) | class | Represents a database property that was created, updated, or deleted in a schema update event |
| [`WebhookUpdatedBlock`](Models/Webhooks/WebhookUpdatedBlock.cs) | class | Represents a block that was updated in a webhook event |
| [`WebhookViewEntity`](Models/Webhooks/WebhookEntity.cs) | class | Represents a view entity in a webhook event |
