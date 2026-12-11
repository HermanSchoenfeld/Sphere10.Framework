// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="CommentsClient"/> sends each call to its comment endpoint with the integration's token and the API version, writes a
/// new comment and a comment's new text into the body, puts the block and the paging values of a listing into the query, and
/// refuses a missing request or comment ID before anything is sent.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class CommentsClientTests {

	/// <summary>A comment as Notion returns it, for a case that checks what was sent.</summary>
	private const string CommentJson = """{"object":"comment","id":"comment-1","discussion_id":"discussion-1"}""";

	/// <summary>A comment on a page is created with a POST whose body holds the text and the page.</summary>
	[Test]
	public async Task CreatePostsACommentOnAPage() {
		// Comment on a page.
		using var transport = new ScriptedNotionClient().Answer(CommentJson);
		var client = new CommentsClient(transport);
		var richText = new RichTextBaseInput[] { new RichTextTextInput { Text = new Text { Content = "Lacinato kale" } } };
		var comment = await client.CreateAsync(CreateCommentRequest.CreatePageComment(new ParentPageInput { PageId = "page-1" }, richText));

		// The new comment was read from the reply.
		Assert.That(comment.Id, Is.EqualTo("comment-1"));
		Assert.That(comment.DiscussionId, Is.EqualTo("discussion-1"));

		// The call was a signed POST to the comments endpoint without a query string.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/comments"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));

		// The body holds the text, as the client writes rich text, and the page. No discussion is in it.
		var expected = new JObject {
			["rich_text"] = JToken.Parse(JsonConvert.SerializeObject(richText, transport.SerializerSettings)),
			["parent"] = JToken.Parse("""{"page_id":"page-1"}""")
		};
		Assert.That(JToken.DeepEquals(expected, JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>A reply to a discussion is created with a POST whose body holds the discussion and the text.</summary>
	[Test]
	public async Task CreatePostsAReplyToADiscussion() {
		// Reply to a discussion.
		using var transport = new ScriptedNotionClient().Answer(CommentJson);
		var client = new CommentsClient(transport);
		var richText = new RichTextBaseInput[] { new RichTextTextInput { Text = new Text { Content = "Lacinato kale" } } };
		await client.CreateAsync(CreateCommentRequest.CreateDiscussionComment("discussion-1", richText));

		// The call was a POST to the comments endpoint without a query string.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/comments"));
		Assert.That(sent.Query, Is.Empty);

		// The body holds the discussion and the text. No page is in it.
		var expected = new JObject {
			["discussion_id"] = "discussion-1",
			["rich_text"] = JToken.Parse(JsonConvert.SerializeObject(richText, transport.SerializerSettings))
		};
		Assert.That(JToken.DeepEquals(expected, JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>The comments of a block are listed with a GET whose query holds the block, the cursor and the page size.</summary>
	[Test]
	public async Task RetrieveSendsTheBlockAndThePagingValuesInTheQuery() {
		// Ask for the comments of a block from a cursor, fifty to a page.
		using var transport = new ScriptedNotionClient().Answer("""{"object":"list","results":[],"next_cursor":null,"has_more":false}""");
		var client = new CommentsClient(transport);
		var comments = await client.RetrieveAsync(new RetrieveCommentsRequest { BlockId = "block-1", StartCursor = "cursor123", PageSize = 50 });

		// The empty page was read.
		Assert.That(comments.Results, Is.Empty);

		// The call was a signed GET of the comments without a body, whose query holds the three values.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/comments"));
		Assert.That(sent.Query, Is.EqualTo("?block_id=block-1&start_cursor=cursor123&page_size=50"));
		Assert.That(sent.Body, Is.Null);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Listing comments without a request is refused under the name of its parameter.</summary>
	[Test]
	public async Task RetrieveRefusesAMissingRequest() {
		// List comments without a request.
		using var transport = new ScriptedNotionClient();
		var client = new CommentsClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.RetrieveAsync(null),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("parameters")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A comment is fetched with a GET of its own address.</summary>
	[Test]
	public async Task RetrieveSingleGetsTheComment() {
		// Notion answers with the comment.
		using var transport = new ScriptedNotionClient().Answer(CommentJson);
		var client = new CommentsClient(transport);
		var comment = await client.RetrieveSingleAsync(new RetrieveSingleCommentRequest { CommentId = "comment-1" });

		// The comment was read from the reply.
		Assert.That(comment.Id, Is.EqualTo("comment-1"));
		Assert.That(comment.DiscussionId, Is.EqualTo("discussion-1"));

		// The call was a signed GET of the comment, without a query or a body.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo("/v1/comments/comment-1"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Body, Is.Null);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Fetching a comment without a request is refused under the name of its parameter.</summary>
	[Test]
	public async Task RetrieveSingleRefusesAMissingRequest() {
		// Fetch a comment without a request.
		using var transport = new ScriptedNotionClient();
		var client = new CommentsClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.RetrieveSingleAsync(null),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("request")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Fetching a comment with a request that names none is refused.</summary>
	[TestCase("")]
	[TestCase(null)]
	public async Task RetrieveSingleRefusesAMissingCommentId(string commentId) {
		// The request names no comment.
		using var transport = new ScriptedNotionClient();
		var client = new CommentsClient(transport);
		var request = new RetrieveSingleCommentRequest { CommentId = commentId };

		// The call fails as a bad argument before anything is sent.
		await Assert.ThatAsync(async () => await client.RetrieveSingleAsync(request), Throws.InstanceOf<ArgumentException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A comment's text is replaced with a PATCH of the comment whose body holds the new text.</summary>
	[Test]
	public async Task UpdatePatchesTheCommentWithItsNewText() {
		// Give a comment a new text.
		using var transport = new ScriptedNotionClient().Answer(CommentJson);
		var client = new CommentsClient(transport);
		var richText = new RichTextBase[] { new RichTextText { Text = new Text { Content = "Tuscan kale" } } };
		var comment = await client.UpdateAsync(new UpdateCommentRequest { CommentId = "comment-1", RichText = richText });

		// The updated comment was read from the reply.
		Assert.That(comment.Id, Is.EqualTo("comment-1"));

		// The call was a signed PATCH of the comment without a query string.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Patch));
		Assert.That(sent.Path, Is.EqualTo("/v1/comments/comment-1"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));

		// The body holds the new text alone, as the client writes rich text. The comment's ID is in the address only.
		var expected = new JObject {
			["rich_text"] = JToken.Parse(JsonConvert.SerializeObject(richText, transport.SerializerSettings))
		};
		Assert.That(JToken.DeepEquals(expected, JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Updating a comment without a request is refused under the name of its parameter.</summary>
	[Test]
	public async Task UpdateRefusesAMissingRequest() {
		// Update a comment without a request.
		using var transport = new ScriptedNotionClient();
		var client = new CommentsClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.UpdateAsync(null),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("request")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Updating a comment with a request that names none is refused.</summary>
	[TestCase("")]
	[TestCase(null)]
	public async Task UpdateRefusesAMissingCommentId(string commentId) {
		// The request names no comment.
		using var transport = new ScriptedNotionClient();
		var client = new CommentsClient(transport);
		var request = new UpdateCommentRequest { CommentId = commentId };

		// The call fails as a bad argument before anything is sent.
		await Assert.ThatAsync(async () => await client.UpdateAsync(request), Throws.InstanceOf<ArgumentException>());
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>A comment is deleted with a DELETE of its own address.</summary>
	[Test]
	public async Task DeleteSendsADeleteOfTheComment() {
		// The reply to a delete is not read, so the script answers without a body.
		using var transport = new ScriptedNotionClient().Answer(null);
		var client = new CommentsClient(transport);
		await client.DeleteAsync("comment-1");

		// The call was a signed DELETE of the comment, without a query or a body.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Delete));
		Assert.That(sent.Path, Is.EqualTo("/v1/comments/comment-1"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Body, Is.Null);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Deleting a comment without an ID is refused.</summary>
	[TestCase("")]
	[TestCase(null)]
	public async Task DeleteRefusesAMissingCommentId(string commentId) {
		// Delete a comment and name none.
		using var transport = new ScriptedNotionClient();
		var client = new CommentsClient(transport);

		// The call fails as a bad argument before anything is sent.
		await Assert.ThatAsync(async () => await client.DeleteAsync(commentId), Throws.InstanceOf<ArgumentException>());
		Assert.That(transport.Requests, Is.Empty);
	}
}
