// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

// The forms part: the base renderers of the records under Model/Forms. The main part dispatches a form, a section and a field here, and
// this part dispatches a field on its kind, so that an output format overrides one method per record as it does for every other block.
public abstract partial class RecursiveRendererBase<TOutput> {

	#region Base renderers

	protected virtual string Render(FormBlock node) => RenderUnsupported(node);

	protected virtual string Render(FormSectionBlock node) => RenderUnsupported(node);

	protected virtual string Render(FormFieldBlock node)
		=> node switch {
			FormInputBlock item => Render(item),
			FormChoiceBlock item => Render(item),
			FormCheckBoxBlock item => Render(item),
			FormFileBlock item => Render(item),
			_ => RenderUnsupported(node)
		};

	protected virtual string Render(FormInputBlock node) => RenderUnsupported(node);

	protected virtual string Render(FormChoiceBlock node) => RenderUnsupported(node);

	protected virtual string Render(FormCheckBoxBlock node) => RenderUnsupported(node);

	protected virtual string Render(FormFileBlock node) => RenderUnsupported(node);

	#endregion
}
