// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Data.Workflow;

/// <summary>What a <see cref="StepResult"/> asks the workflow to do after its step.</summary>
public enum StepResultKind {

	/// <summary>Move to the step that follows.</summary>
	Next,

	/// <summary>Jump to a string label of the same block.</summary>
	GoTo,

	/// <summary>Rest at the step and execute it again later.</summary>
	RunAgain,

	/// <summary>End the block. In <c>Main</c> that ends the workflow.</summary>
	Complete
}
