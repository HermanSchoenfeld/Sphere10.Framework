// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>Where the browser engine of a <see cref="VisualRendererView"/> is in its life.</summary>
public enum VisualRendererEngineState {

	/// <summary>Nothing has asked for the engine yet. It starts with the first document or with <see cref="VisualRendererView.StartEngineAsync"/>.</summary>
	NotStarted,

	/// <summary>The engine is starting.</summary>
	Starting,

	/// <summary>The engine runs and shows documents.</summary>
	Ready,

	/// <summary>The engine is missing, failed to start or stopped. The view shows <see cref="VisualRendererView.EngineProblem"/> in place of the page.</summary>
	Unavailable
}
