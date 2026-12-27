// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Workflow;

/// <summary>The verb that added a step to a workflow.</summary>
internal enum WorkflowStepKind {

	/// <summary>The workflow itself, which is step 0 and contains every other step.</summary>
	Root,

	/// <summary>A step that executes a method with the state.</summary>
	Execute,

	/// <summary>A step where the instance sleeps.</summary>
	Delay,

	/// <summary>A parent step whose children run when its condition holds.</summary>
	If,

	/// <summary>A parent step whose children run for as long as its condition holds.</summary>
	While,

	/// <summary>The pass-through step a string label or a command's name stands for.</summary>
	Label,

	/// <summary>A pass-through step that jumps to a string label.</summary>
	GoTo,

	/// <summary>A pass-through step that jumps to a string label when its condition holds.</summary>
	GoToIf,

	/// <summary>A step that runs a command's block to its end.</summary>
	Call
}
