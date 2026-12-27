// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer;

// The forms part: the base renderers of the records under Model/Forms. The main part dispatches a form, a section and a field here, and
// this part dispatches a field on its kind, so that an output format overrides one method per record as it does for every other block.
public abstract partial class RecursiveRendererBase<TOutput> {

	#region Base renderers

	protected virtual string Render(FormView node) => RenderUnsupported(node);

	protected virtual string Render(FormSectionView node) => RenderUnsupported(node);

	protected virtual string Render(FieldView node)
		=> node switch {
			InputView item => Render(item),
			ChoiceView item => Render(item),
			CheckBoxView item => Render(item),
			FileView item => Render(item),
			_ => RenderUnsupported(node)
		};

	protected virtual string Render(InputView node) => RenderUnsupported(node);

	protected virtual string Render(ChoiceView node) => RenderUnsupported(node);

	protected virtual string Render(CheckBoxView node) => RenderUnsupported(node);

	protected virtual string Render(FileView node) => RenderUnsupported(node);

	protected virtual string Render(CaptchaView node) => RenderUnsupported(node);

	#endregion
}
