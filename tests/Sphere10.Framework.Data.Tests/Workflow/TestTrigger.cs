// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

/// <summary>The triggers the test workflows are fired with.</summary>
public enum TestTrigger {

	/// <summary>A trigger the tests give an <c>OnTrigger</c> block or a step's own handling.</summary>
	Poke,

	/// <summary>A trigger whose block ends what the workflow is doing.</summary>
	Stop,

	/// <summary>A trigger no test workflow accepts.</summary>
	Unknown
}
