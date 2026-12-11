// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Newtonsoft.Json;

namespace Sphere10.Framework.Web.Notion.V1;

/// <summary>The new content of an equation block.</summary>
public class EquationUpdateBlock : UpdateBlock {

	/// <summary>The expression of the equation.</summary>
	[JsonProperty("equation")]
	public Info Equation { get; set; }

	/// <summary>The content of an equation block.</summary>
	public class Info {

		/// <summary>The equation as a KaTeX expression.</summary>
		[JsonProperty("expression")]
		public string Expression { get; set; }
	}
}
