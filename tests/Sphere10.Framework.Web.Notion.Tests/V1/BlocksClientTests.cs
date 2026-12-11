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
using NUnit.Framework;
using Sphere10.Framework.Web.Notion.V1;

namespace Sphere10.Framework.Web.Notion.Tests.V1;

/// <summary>
/// <see cref="BlocksClient"/> sends each call to its block endpoint with the integration's token and the API version, and reads
/// Notion's recorded replies as the block types they name. The cases follow the block tests of the Notion SDK for .NET.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
public class BlocksClientTests {

	/// <summary>The paragraph that the append test sends and the recorded reply returns.</summary>
	private const string LacinatoKaleText =
		"Lacinato kale is a variety of kale with a long tradition in Italian cuisine, especially that of Tuscany. " +
		"It is also known as Tuscan kale, Italian kale, dinosaur kale, kale, flat back kale, palm tree kale, or black Tuscan palm.";

	/// <summary>The children of a block are fetched with a GET and read as a list.</summary>
	[Test]
	public async Task RetrieveChildrenReadsEveryChild() {
		// Notion answers with the recorded children of a block.
		var blockId = "3c357473-a281-49a4-88c0-10d2b245a589";
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("RetrieveBlockChildrenResponse.json"));
		var client = new BlocksClient(transport);
		var children = await client.RetrieveChildrenAsync(new BlockRetrieveChildrenRequest { BlockId = blockId });

		// All nine children were read.
		Assert.That(children.Results, Has.Count.EqualTo(9));

		// The call was a signed GET of the block's children.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.BlocksApiUrls.RetrieveChildren(blockId)));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Fetching children without a request is refused under the name of its parameter.</summary>
	[Test]
	public async Task RetrieveChildrenRefusesAMissingRequest() {
		// Fetch children without a request.
		using var transport = new ScriptedNotionRestClient();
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
		using var transport = new ScriptedNotionRestClient();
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
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("AppendBlockChildrenResponse.json"));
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
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.BlocksApiUrls.AppendChildren(blockId)));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A block is fetched with a GET and read as the type its reply names, here a to-do.</summary>
	[Test]
	public async Task RetrieveReadsTheBlockAsItsType() {
		// Notion answers with a recorded to-do block.
		var blockId = "9bc30ad4-9373-46a5-84ab-0a7845ee52e6";
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("RetrieveBlockResponse.json"));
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

		// The call was a signed GET of the block.
		var sent = transport.Request;
		Assert.That(sent.Method, Is.EqualTo(HttpMethod.Get));
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.BlocksApiUrls.Retrieve(blockId)));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>A block is updated with a PATCH, and the updated block is read from the reply.</summary>
	[Test]
	public async Task UpdateReadsTheUpdatedBlock() {
		// Check a to-do block and give it a text.
		var blockId = "9bc30ad4-9373-46a5-84ab-0a7845ee52e6";
		using var transport = new ScriptedNotionRestClient().Answer(await ReadDataAsync("UpdateBlockResponse.json"));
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
		Assert.That(sent.Path, Is.EqualTo(ApiEndpoints.BlocksApiUrls.Update(blockId)));
		Assert.That(sent.Headers["Authorization"], Is.EqualTo("Bearer " + ScriptedNotionRestClient.Token));
		Assert.That(sent.Headers["Notion-Version"], Is.EqualTo(NotionClientOptions.DefaultNotionVersion));
	}

	/// <summary>Reads a recorded reply of the block endpoints from the output folder.</summary>
	/// <param name="fileName">The name of the file under <c>V1\Data\blocks</c>.</param>
	private static Task<string> ReadDataAsync(string fileName)
		=> File.ReadAllTextAsync(Path.Combine(TestContext.CurrentContext.TestDirectory, "V1", "Data", "blocks", fileName));
}
