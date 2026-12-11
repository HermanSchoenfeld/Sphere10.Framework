// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.Notion.V1;

public abstract class Block : IBlock {
	public ObjectType Object => ObjectType.Block;

	public string Id { get; set; }

	public virtual BlockType Type { get; set; }

	public DateTime CreatedTime { get; set; }

	public DateTime LastEditedTime { get; set; }

	public virtual bool HasChildren { get; set; }

	public bool InTrash { get; set; }

	public PartialUser CreatedBy { get; set; }

	public PartialUser LastEditedBy { get; set; }

	/// <summary>
	///     Information about the block's parent.
	/// </summary>
	public IParentOfBlock Parent { get; set; }
}
