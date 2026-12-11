// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="BlocksClient"/> sends each call to its block endpoint with the integration's token and the API version, puts the
/// paging values that were given into the query and the content into the body, and reads Notion's recorded replies as the block
/// types they name. The cases that read a recorded reply follow the block tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class BlocksClientTests {

	/// <summary>The paragraph that the append test sends and the recorded reply returns.</summary>
	private const string LacinatoKaleText =
		"Lacinato kale is a variety of kale with a long tradition in Italian cuisine, especially that of Tuscany. " +
		"It is also known as Tuscan kale, Italian kale, dinosaur kale, kale, flat back kale, palm tree kale, or black Tuscan palm.";

	/// <summary>A list reply without results, for a case that checks only what was sent.</summary>
	private const string EmptyListJson = """{"object":"list","results":[],"next_cursor":null,"has_more":false}""";

	/// <summary>The children of a block are fetched with a GET and read as a list.</summary>
	[Test]
	public async Task RetrieveChildrenReadsEveryChild() {
		// Notion answers with the recorded children of a block.
		var blockId = "3c357473-a281-49a4-88c0-10d2b245a589";
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("RetrieveBlockChildrenResponse.json"));
		var client = new BlocksClient(transport);
		var children = await client.RetrieveChildrenAsync(new BlockRetrieveChildrenRequest { BlockId = blockId });

		// All nine children were read.
		Assert.That(children.Results, Has.Count.EqualTo(9));

		// The call was a signed GET of the block's children, and the paging values that were not given stayed out of the address.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo($"/v1/blocks/{blockId}/children"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>The cursor and the page size of a request for children travel in the query, and the parent's ID in the address alone.</summary>
	[Test]
	public async Task RetrieveChildrenSendsThePagingValuesGiven() {
		// Ask for the children from a cursor, fifty to a page.
		var blockId = "3c357473-a281-49a4-88c0-10d2b245a589";
		using var transport = new ScriptedNotionClient().Answer(EmptyListJson);
		var client = new BlocksClient(transport);
		var children = await client.RetrieveChildrenAsync(new BlockRetrieveChildrenRequest { BlockId = blockId, StartCursor = "cursor123", PageSize = 50 });

		// The empty page was read.
		Assert.That(children.Results, Is.Empty);

		// The call was a GET without a body whose query holds the two values.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo($"/v1/blocks/{blockId}/children"));
		Assert.That(sent.Query, Is.EqualTo("?start_cursor=cursor123&page_size=50"));
		Assert.That(sent.Body, Is.Null);
	}

	/// <summary>Fetching children without a request is refused under the name of its parameter.</summary>
	[Test]
	public async Task RetrieveChildrenRefusesAMissingRequest() {
		// Fetch children without a request.
		using var transport = new ScriptedNotionClient();
		var client = new BlocksClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.RetrieveChildrenAsync(null),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("request")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Appending children without a request is refused under the name of its parameter.</summary>
	[Test]
	public async Task AppendChildrenRefusesAMissingRequest() {
		// Append children without a request.
		using var transport = new ScriptedNotionClient();
		var client = new BlocksClient(transport);

		// The parameter is named and nothing was sent.
		await Assert.ThatAsync(
			async () => await client.AppendChildrenAsync(null),
			Throws.TypeOf<ArgumentNullException>().With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("request")
		);
		Assert.That(transport.Requests, Is.Empty);
	}

	/// <summary>Children are appended with a PATCH, and the reply's blocks are read as a heading and a paragraph.</summary>
	[Test]
	public async Task AppendChildrenReadsTheAppendedBlocks() {
		// Append a heading and a linked paragraph to a block.
		var blockId = "7face6fd-3ef4-4b38-b1dc-c5044988eec0";
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("AppendBlockChildrenResponse.json"));
		var client = new BlocksClient(transport);
		var request = new BlockAppendChildrenRequest {
			BlockId = blockId,
			Children = new IBlockObjectRequest[] {
				new HeadingTwoBlockRequest {
					Heading_2 = new HeadingTwoBlockRequest.Info {
						RichText = new RichTextBase[] { new RichTextText { Text = new Text { Content = "Lacinato kale" } } }
					}
				},
				new ParagraphBlockRequest {
					Paragraph = new ParagraphBlockRequest.Info {
						RichText = new RichTextBase[] {
							new RichTextText {
								Text = new Text { Content = LacinatoKaleText, Link = new Link { Url = "https://en.wikipedia.org/wiki/Lacinato_kale" } }
							}
						}
					}
				}
			}
		};
		var blocks = (await client.AppendChildrenAsync(request)).Results;

		// The reply holds the heading and then the paragraph, whose last text carries the link.
		Assert.That(blocks, Has.Count.EqualTo(2));
		Assert.That(blocks[0].Type, Is.EqualTo(BlockType.Heading2));
		Assert.That(((HeadingTwoBlock)blocks[0]).Heading_2.RichText.OfType<RichTextText>().First().Text.Content, Is.EqualTo("Lacinato kale"));
		Assert.That(blocks[1].Type, Is.EqualTo(BlockType.Paragraph));
		var paragraphText = ((ParagraphBlock)blocks[1]).Paragraph.RichText.OfType<RichTextText>().Last().Text;
		Assert.That(paragraphText.Content, Is.EqualTo(LacinatoKaleText));
		Assert.That(paragraphText.Link.Url, Is.EqualTo("https://en.wikipedia.org/wiki/Lacinato_kale"));

		// The call was a signed PATCH of the block's children.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Patch));
		Assert.That(sent.Path, Is.EqualTo($"/v1/blocks/{blockId}/children"));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>An append sends the children and their position as the body, and the parent's ID in the address alone.</summary>
	[Test]
	public async Task AppendChildrenSendsTheChildrenAndTheirPositionAsTheBody() {
		// Append a paragraph at the start of a block's children.
		var blockId = "7face6fd-3ef4-4b38-b1dc-c5044988eec0";
		using var transport = new ScriptedNotionClient().Answer(EmptyListJson);
		var client = new BlocksClient(transport);
		var children = new IBlockObjectRequest[] {
			new ParagraphBlockRequest {
				Paragraph = new ParagraphBlockRequest.Info {
					RichText = new RichTextBase[] { new RichTextText { Text = new Text { Content = "Lacinato kale" } } }
				}
			}
		};
		await client.AppendChildrenAsync(new BlockAppendChildrenRequest { BlockId = blockId, Children = children, Position = new StartContentPosition() });

		// The call was a PATCH of the block's children without a query.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Patch));
		Assert.That(sent.Path, Is.EqualTo($"/v1/blocks/{blockId}/children"));
		Assert.That(sent.Query, Is.Empty);

		// The body holds the children, as the client writes such blocks, and the position. The parent's ID is not in it.
		var expected = new JObject {
			["children"] = JToken.Parse(JsonConvert.SerializeObject(children, transport.SerializerSettings)),
			["position"] = JToken.Parse("""{"type":"start"}""")
		};
		Assert.That(JToken.DeepEquals(expected, JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>An append without a position leaves the position out of the body.</summary>
	[Test]
	public async Task AppendChildrenLeavesAMissingPositionOutOfTheBody() {
		// Append no children and name no position.
		var blockId = "7face6fd-3ef4-4b38-b1dc-c5044988eec0";
		using var transport = new ScriptedNotionClient().Answer(EmptyListJson);
		var client = new BlocksClient(transport);
		await client.AppendChildrenAsync(new BlockAppendChildrenRequest { BlockId = blockId, Children = Array.Empty<IBlockObjectRequest>() });

		// The body holds the empty list of children alone.
		var sent = transport.Request;
		Assert.That(JToken.DeepEquals(JToken.Parse("""{"children":[]}"""), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>A block is fetched with a GET and read as the type its reply names, here a to-do.</summary>
	[Test]
	public async Task RetrieveReadsTheBlockAsItsType() {
		// Notion answers with a recorded to-do block.
		var blockId = "9bc30ad4-9373-46a5-84ab-0a7845ee52e6";
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("RetrieveBlockResponse.json"));
		var client = new BlocksClient(transport);
		var block = await client.RetrieveAsync(blockId);

		// The block is a to-do without children that holds one text.
		Assert.That(block.Id, Is.EqualTo(blockId));
		Assert.That(block.HasChildren, Is.False);
		Assert.That(block.Type, Is.EqualTo(BlockType.ToDo));
		var richText = ((ToDoBlock)block).ToDo.RichText.ToArray();
		Assert.That(richText, Has.Length.EqualTo(1));
		Assert.That(richText[0], Is.InstanceOf<RichTextText>());
		Assert.That(((RichTextText)richText[0]).Text.Content, Is.EqualTo("Lacinato kale"));

		// The call was a signed GET of the block, without a query or a body.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo($"/v1/blocks/{blockId}"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Body, Is.Null);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A block is updated with a PATCH, and the updated block is read from the reply.</summary>
	[Test]
	public async Task UpdateReadsTheUpdatedBlock() {
		// Check a to-do block and give it a text.
		var blockId = "9bc30ad4-9373-46a5-84ab-0a7845ee52e6";
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("UpdateBlockResponse.json"));
		var client = new BlocksClient(transport);
		var update = new ToDoUpdateBlock {
			ToDo = new ToDoUpdateBlock.Info {
				RichText = new RichTextBaseInput[] { new RichTextTextInput { Text = new Text { Content = "Lacinato kale" } } },
				IsChecked = true
			}
		};
		var block = await client.UpdateAsync(blockId, update);

		// The reply is the to-do with its one text, neither trashed nor a parent.
		Assert.That(block.Id, Is.EqualTo(blockId));
		Assert.That(block.HasChildren, Is.False);
		Assert.That(block.InTrash, Is.False);
		Assert.That(block.Type, Is.EqualTo(BlockType.ToDo));
		var richText = ((ToDoBlock)block).ToDo.RichText.ToArray();
		Assert.That(richText, Has.Length.EqualTo(1));
		Assert.That(richText[0], Is.InstanceOf<RichTextText>());
		Assert.That(((RichTextText)richText[0]).Text.Content, Is.EqualTo("Lacinato kale"));

		// The call was a signed PATCH of the block.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Patch));
		Assert.That(sent.Path, Is.EqualTo($"/v1/blocks/{blockId}"));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>An update sends the new content under the name of the block's type, beside the trash flag.</summary>
	[Test]
	public async Task UpdateSendsTheContentUnderItsTypeWithTheTrashFlag() {
		// Give an equation block a new expression.
		var blockId = "9bc30ad4-9373-46a5-84ab-0a7845ee52e6";
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("UpdateBlockResponse.json"));
		var client = new BlocksClient(transport);
		await client.UpdateAsync(blockId, new EquationUpdateBlock { Equation = new EquationUpdateBlock.Info { Expression = "e=mc^2" } });

		// The call was a PATCH of the block without a query, whose body holds the expression and a trash flag that is off.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Patch));
		Assert.That(sent.Path, Is.EqualTo($"/v1/blocks/{blockId}"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(JToken.DeepEquals(JToken.Parse("""{"equation":{"expression":"e=mc^2"},"in_trash":false}"""), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>An update of a block without content sends the empty content and the trash flag, here to trash a divider.</summary>
	[Test]
	public async Task UpdateSendsTheTrashFlagOfABlockWithoutContent() {
		// Trash a divider block.
		var blockId = "9bc30ad4-9373-46a5-84ab-0a7845ee52e6";
		using var transport = new ScriptedNotionClient().Answer(await ReadDataAsync("UpdateBlockResponse.json"));
		var client = new BlocksClient(transport);
		await client.UpdateAsync(blockId, new DividerUpdateBlock { InTrash = true });

		// The body holds the empty divider and a trash flag that is on.
		var sent = transport.Request;
		Assert.That(JToken.DeepEquals(JToken.Parse("""{"divider":{},"in_trash":true}"""), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>A block is trashed with a DELETE of its own address.</summary>
	[Test]
	public async Task DeleteSendsADeleteOfTheBlock() {
		// The reply to a delete is not read, so the script answers without a body.
		var blockId = "9bc30ad4-9373-46a5-84ab-0a7845ee52e6";
		using var transport = new ScriptedNotionClient().Answer(null);
		var client = new BlocksClient(transport);
		await client.DeleteAsync(blockId);

		// The call was a signed DELETE of the block, without a query or a body.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Delete));
		Assert.That(sent.Path, Is.EqualTo($"/v1/blocks/{blockId}"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Body, Is.Null);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A meeting notes query is sent with a POST whose body holds the values that were given.</summary>
	[Test]
	public async Task QueryMeetingNotesPostsTheValuesGiven() {
		// Ask for at most ten meeting notes from a cursor, fifty to a page, without a filter or an order.
		using var transport = new ScriptedNotionClient().Answer(EmptyListJson);
		var client = new BlocksClient(transport);
		var notes = await client.QueryMeetingNotesAsync(new QueryMeetingNotesRequest { Limit = 10, StartCursor = "cursor123", PageSize = 50 });

		// The empty page was read.
		Assert.That(notes.Results, Is.Empty);

		// The call was a signed POST to the query endpoint without a query string, and the filter and the order stayed out of its body.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
		Assert.That(sent.Path, Is.EqualTo("/v1/blocks/meeting_notes/query"));
		Assert.That(sent.Query, Is.Empty);
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
		Assert.That(JToken.DeepEquals(JToken.Parse("""{"limit":10,"start_cursor":"cursor123","page_size":50}"""), JToken.Parse(sent.Body)), Is.True, sent.Body);
	}

	/// <summary>Reads a recorded reply of the block endpoints from the output folder.</summary>
	/// <param name="fileName">The name of the file under <c>V1\Data\blocks</c>.</param>
	private static Task<string> ReadDataAsync(string fileName)
		=> File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "V1", "Data", "blocks", fileName));
}
