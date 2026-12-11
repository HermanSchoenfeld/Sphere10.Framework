// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Net.Http;

namespace Sphere10.Framework.Web.Notion.Tests;

/// <summary>What one request held when a <see cref="ScriptedHttpHandler"/> received it.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Path">The path of the address, such as <c>/api/v3/loadPageChunk</c>.</param>
/// <param name="Query">The query of the address with its leading question mark, or the empty string without one.</param>
/// <param name="Headers">The request headers, each with its values joined by a comma.</param>
/// <param name="ContentType">The media type of the body, or null without a body.</param>
/// <param name="Body">The body as text, or null without a body.</param>
public record SentRequest(HttpMethod Method, string Path, string Query, IDictionary<string, string> Headers, string ContentType, string Body);
