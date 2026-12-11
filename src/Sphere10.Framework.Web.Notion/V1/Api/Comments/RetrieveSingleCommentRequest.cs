// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>Names the comment to fetch.</summary>
public class RetrieveSingleCommentRequest {

	/// <summary>The ID of the comment, which goes into the address.</summary>
	public string CommentId { get; set; }
}
