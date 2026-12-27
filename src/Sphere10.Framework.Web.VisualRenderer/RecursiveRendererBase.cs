// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Data.Forms;
using System;
using System.Collections.Generic;
using System.Linq;

using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer;

public abstract partial class RecursiveRendererBase<TOutput> : IRenderer<TOutput> {

	protected VisualRenderingContext RenderingContext { get; private set; } = null;

	public virtual TOutput Render(PageBase page, RenderOptions options = null) {
		ArgumentNullException.ThrowIfNull(page);
		options ??= new RenderOptions();
		if (!Enum.IsDefined(options.Mode))
			throw new ArgumentOutOfRangeException(nameof(options.Mode));
		if (!Enum.IsDefined(options.Environment))
			throw new ArgumentOutOfRangeException(nameof(options.Environment));
		// Each invocation owns its context, including when an instance is reused concurrently.
		var renderer = (RecursiveRendererBase<TOutput>)MemberwiseClone();
		renderer.RenderingContext = new VisualRenderingContext(page, options);
		renderer.OnRenderingContextCreated();
		return renderer.RenderDocument(page, options);
	}

	public virtual TOutput RenderSnippet(Node node, RenderOptions options = null) {
		ArgumentNullException.ThrowIfNull(node);
		PageBase page = node switch {
			Page item => item with { Frame = false, ShowTitle = false },
			PageBase item => item with { Frame = false },
			Block block => new Page { Frame = false, ShowTitle = false, Children = [block] },
			_ => throw new ArgumentException($"A {node.GetType().Name} is drawn only inside its database.", nameof(node))
		};
		return Render(page, options);
	}

	protected abstract TOutput RenderDocument(PageBase page, RenderOptions options);

	protected virtual void OnRenderingContextCreated() {
	}

	protected virtual string Render(Node node, int index = 0) {
		RenderingContext.Enter(node, index);
		try {
			return node switch {
				Page item => Render(item),
				SectionedPage item => Render(item),
				ArticlesPage item => Render(item),
				LibraryPage item => Render(item),
				GalleryPage item => Render(item),
				PagePart item => Render(item),
				Template item => Render(item),
				Slot item => Render(item),
				Group item => Render(item),
				Paragraph item => Render(item),
				Heading item => Render(item),
				TypedText item => Render(item),
				Quote item => Render(item),
				Callout item => Render(item),
				ToDo item => Render(item),
				Toggle item => Render(item),
				Tabs item => Render(item),
				Tab item => Render(item),
				Carousel item => Render(item),
				Slide item => Render(item),
				CodeBlock item => Render(item),
				EquationBlock item => Render(item),
				Divider item => Render(item),
				Html item => Render(item),
				Columns item => Render(item),
				Column item => Render(item),
				Table item => Render(item),
				TableRow item => Render(item),
				TableCell item => Render(item),
				Media item => Render(item),
				Bookmark item => Render(item),
				ReferenceBlock item => Render(item),
				Breadcrumb item => Render(item),
				TableOfContents item => Render(item),
				LibraryNavigation item => Render(item),
				Database item => Render(item),
				FormView item => Render(item),
				FormSectionView item => Render(item),
				FieldView item => Render(item),
				CaptchaView item => Render(item),

				BulletedList items => RenderBulletedList(items),
				NumberedList items => RenderNumberedList(items),
				ListItem item => RenderingContext.GetParentRenderingNode() is NumberedList
					? RenderNumberedItem(index, item) : RenderBulletedItem(index, item),
				_ => RenderUnsupported(node)
			};
		} finally {
			RenderingContext.Leave(node);
		}
	}

	protected virtual string RenderChildPageItems() {
		IEnumerable<Node> children = RenderingContext.CurrentRenderingNode switch {
			Page page => page.Children,
			Container container => container.Children,
			Table table => table.Rows,
			_ => Enumerable.Empty<Node>()
		};
		return Merge(children.Select((child, index) => Render(child, index)));
	}

	protected virtual string Merge(IEnumerable<string> outputs) => string.Concat(outputs);

	#region Base renderers

	protected virtual string Render(Page node) => RenderUnsupported(node);

	protected virtual string Render(SectionedPage node) => RenderUnsupported(node);

	protected virtual string Render(ArticlesPage node) => RenderUnsupported(node);

	protected virtual string Render(LibraryPage node) => RenderUnsupported(node);

	protected virtual string Render(GalleryPage node) => RenderUnsupported(node);

	protected virtual string Render(PagePart node) => RenderUnsupported(node);

	protected virtual string Render(Template node) => RenderUnsupported(node);

	protected virtual string Render(Slot node) => RenderChildPageItems();

	protected virtual string Render(Group node) => RenderUnsupported(node);

	protected virtual string Render(Paragraph node) => RenderUnsupported(node);

	protected virtual string Render(Heading node) => RenderUnsupported(node);

	protected virtual string Render(TypedText node) => RenderUnsupported(node);

	protected virtual string Render(Quote node) => RenderUnsupported(node);

	protected virtual string Render(Callout node) => RenderUnsupported(node);

	protected virtual string Render(ToDo node) => RenderUnsupported(node);

	protected virtual string Render(Toggle node) => RenderUnsupported(node);

	protected virtual string Render(Tabs node) => RenderUnsupported(node);

	protected virtual string Render(Tab node) => RenderUnsupported(node);

	protected virtual string Render(Carousel node) => RenderUnsupported(node);

	protected virtual string Render(Slide node) => RenderUnsupported(node);

	protected virtual string Render(CodeBlock node) => RenderUnsupported(node);

	protected virtual string Render(EquationBlock node) => RenderUnsupported(node);

	protected virtual string Render(Divider node) => RenderUnsupported(node);

	protected virtual string Render(Html node) => RenderUnsupported(node);

	protected virtual string Render(Columns node) => RenderUnsupported(node);

	protected virtual string Render(Column node) => RenderUnsupported(node);

	protected virtual string Render(Table node) => RenderUnsupported(node);

	protected virtual string Render(TableRow node) => RenderUnsupported(node);

	protected virtual string Render(TableCell node) => RenderUnsupported(node);

	protected virtual string Render(Media node) => RenderUnsupported(node);

	protected virtual string Render(Bookmark node) => RenderUnsupported(node);

	protected virtual string Render(ReferenceBlock node) => RenderUnsupported(node);

	protected virtual string Render(Breadcrumb node) => RenderUnsupported(node);

	protected virtual string Render(TableOfContents node) => RenderUnsupported(node);

	protected virtual string Render(LibraryNavigation node) => RenderUnsupported(node);

	protected virtual string Render(Database node) => RenderUnsupported(node);

	protected virtual string RenderBulletedList(BulletedList items) => RenderUnsupported(items);

	protected virtual string RenderNumberedList(NumberedList items) => RenderUnsupported(items);

	protected virtual string RenderBulletedItem(int number, ListItem item) => RenderUnsupported(item);

	protected virtual string RenderNumberedItem(int number, ListItem item) => RenderUnsupported(item);

	protected virtual string RenderUnsupported(Node node) => throw new NotSupportedException(node.GetType().Name);

	/// <summary>Renders text: strings and inline elements, as runs of one style each.</summary>
	/// <param name="content">The text, or null for none.</param>
	protected virtual string RenderContent(IEnumerable<object> content)
		=> Merge(InlineRuns.Flatten(content).Select(run => run is TextRun text ? Render(text) : Render((Inline)run)));

	/// <summary>Renders a run of text in one style.</summary>
	/// <param name="run">The run.</param>
	protected virtual string Render(TextRun run) {
		var isUrl = run.Url is not null;
		var urlInfo = isUrl ? (Url: run.Url, Icon: string.Empty, Indicator: string.Empty) : default;
		return RenderText(run.Text, isUrl, run.Bold, run.Italic, run.Strikethrough, run.Underline, run.Code, run.Color, urlInfo);
	}

	protected virtual string Render(Inline inline)
		=> inline switch {
			Reference item => Render(item),
			Person item => Render(item),
			Date item => Render(item),
			Badge item => Render(item),
			Equation item => Render(item),
			InlineContainer or Break => RenderContent([inline]),

			_ => throw new NotSupportedException(inline.GetType().Name)
		};

	protected virtual string Render(Reference inline) => throw new NotSupportedException(inline.GetType().Name);

	protected virtual string Render(Badge inline) => RenderBadge(inline.Text, inline.Color);

	protected virtual string Render(Equation inline) => throw new NotSupportedException(inline.GetType().Name);

	protected virtual string Render(VisualValue value) {
		RenderingContext.EnterValue(value);
		try {
			return value switch {
				EmptyValue item => Render(item),
				TextValue item => Render(item),
				NumberValue item => Render(item),
				BooleanValue item => Render(item),
				DateValue item => Render(item),
				PeopleValue item => Render(item),
				FilesValue item => Render(item),
				ChoiceValue item => Render(item),
				ReferenceValue item => Render(item),
				LinkValue item => Render(item),
				CompoundValue item => Render(item),
				ComputedValue item => Render(item),
				PlaceValue item => Render(item),
				UnsupportedValue item => Render(item),

				_ => throw new NotSupportedException(value.GetType().Name)
			};
		} finally {
			RenderingContext.LeaveValue(value);
		}
	}

	protected virtual string Render(EmptyValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(TextValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(NumberValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(BooleanValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(DateValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(PeopleValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(FilesValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(ChoiceValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(ReferenceValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(LinkValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(CompoundValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(ComputedValue value) => throw new NotSupportedException(value.GetType().Name);

	/// <summary>Renders a place. The base rendering is its name and its address, whichever it has.</summary>
	/// <param name="value">The place.</param>
	protected virtual string Render(PlaceValue value)
		=> new[] { value.Name, value.Address }.Where(part => !part.IsNullOrWhiteSpace()).ToDelimittedString(", ");

	protected virtual string Render(UnsupportedValue value) => throw new NotSupportedException(value.GetType().Name);

	protected virtual string Render(Person person) => person.Name;

	/// <summary>Renders an icon. The base rendering is an emoji as it is, and nothing for a picture.</summary>
	/// <param name="icon">The icon: an emoji or the address of a picture, or null.</param>
	protected virtual string RenderIcon(string icon) => VisualFormatting.IsImageIcon(icon) ? string.Empty : icon ?? string.Empty;

	protected virtual string Render(Date date) => VisualFormatting.Date(date);

	protected virtual string Render(DateTimeOffset? date) => date?.ToString() ?? string.Empty;

	protected virtual string Render(bool? value) => value?.ToString() ?? string.Empty;

	protected virtual string Render(double? value) => value?.ToString() ?? string.Empty;

	protected virtual string Render(string value) => value ?? string.Empty;

	protected virtual string RenderBadge(string text, Color color) => text;

	protected virtual string RenderText(string content, bool isUrl, bool isBold, bool isItalic, bool isStrikeThrough, bool isUnderline, bool isCode, Color color, (string Url, string Icon, string Indicator) urlInfo = default)
		=> content;

	/// <summary>Whether a value has nothing to show, so that a card or a list line can leave its property out.</summary>
	/// <param name="value">The value, or null.</param>
	protected static bool IsEmpty(VisualValue value)
		=> value switch {
			null or EmptyValue => true,
			TextValue text => text.Content.Length == 0,
			NumberValue number => !number.HasNumber,
			BooleanValue => false,
			DateValue date => date.Date is not { HasStart: true },
			PeopleValue people => people.People.Length == 0,
			FilesValue files => files.Files.Length == 0,
			ChoiceValue choice => choice.Choices.Length == 0,
			ReferenceValue reference => reference.References.Length == 0,
			LinkValue link => link.Url.IsNullOrEmpty() && link.Label.IsNullOrEmpty(),
			CompoundValue compound => compound.Values.All(IsEmpty),
			ComputedValue computed => IsEmpty(computed.Value),
			PlaceValue place => place.Name.IsNullOrWhiteSpace() && place.Address.IsNullOrWhiteSpace() && !place.HasPosition,
			UnsupportedValue unsupported => unsupported.Text.IsNullOrEmpty() && unsupported.Diagnostic.IsNullOrEmpty(),
			_ => false
		};

	/// <summary>
	/// Finds the first value of a kind in a value, looking inside computed and compound values. A calendar finds the date of a row
	/// this way, and a map its place.
	/// </summary>
	/// <typeparam name="TValue">The kind of value to find.</typeparam>
	/// <param name="value">The value to look in, or null.</param>
	protected static TValue FindValue<TValue>(VisualValue value) where TValue : VisualValue
		=> value switch {
			TValue found => found,
			ComputedValue computed => FindValue<TValue>(computed.Value),
			CompoundValue compound => compound.Values.Select(FindValue<TValue>).FirstOrDefault(found => found != null),
			_ => null
		};

	#endregion
}
