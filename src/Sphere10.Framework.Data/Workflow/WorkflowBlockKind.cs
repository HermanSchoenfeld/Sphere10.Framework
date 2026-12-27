// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Workflow;

/// <summary>The three kinds of block a workflow has.</summary>
internal enum WorkflowBlockKind {

	/// <summary>The workflow's own steps. An instance starts at its first step and ends after its last.</summary>
	Main,

	/// <summary>A named block that runs when a <c>Call</c> reaches it and then returns.</summary>
	Command,

	/// <summary>A block that runs when its trigger is fired at an active instance.</summary>
	Trigger
}
