// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// The view, the print preview window and the markup editors stay editable in the Visual Studio WinForms designer: each loads as the root
/// of a design surface with no framework running, and its designer file has the generated shape and assigns only components to fields
/// in InitializeComponent, which is all the designer can keep as fields.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class DesignerCompatibilityTests {
	private static readonly Type[] DesignedTypes = [
		typeof(VisualRendererView),
		typeof(VisualPrintPreviewForm),
		// The page and form editors are designed on the surface of the base they inherit.
		typeof(MarkupEditorBase), typeof(PageMarkupEditor), typeof(FormMarkupEditor),
		typeof(FormValuesView), typeof(FormFillView), typeof(FormDesignerView)
	];

	/// <summary>The type is created on a design surface, as Visual Studio creates it, without an error.</summary>
	[TestCaseSource(nameof(DesignedTypes))]
	public void LoadsAsTheRootOfADesignSurface(Type type) {
		// A design surface has no running framework and no browser engine
		Assert.That(Sphere10Framework.Instance.IsStarted, Is.False, "A design surface has no running framework.");
		using var surface = new DesignSurface();
		surface.BeginLoad(type);
		Assert.That(surface.LoadErrors.Cast<object>().Select(error => error.ToString()), Is.Empty);
		Assert.That(surface.View, Is.Not.Null);
		Assert.That(((IDesignerHost)surface.GetService(typeof(IDesignerHost))).RootComponent, Is.InstanceOf(type));
	}

	/// <summary>
	/// An editor that is a part of the control being designed has no site of its own, and it builds no preview either. A preview that is
	/// built there continues after the surface has gone, on whatever thread the designer's host continues work on.
	/// </summary>
	[Test]
	public void AnEditorInsideADesignedControlBuildsNoPreview() {
		// The host is the root of the surface, and the editor is one of its parts
		using var surface = new DesignSurface();
		surface.BeginLoad(typeof(HostOfAnEditor));
		Assert.That(surface.LoadErrors.Cast<object>().Select(error => error.ToString()), Is.Empty);
		var host = (HostOfAnEditor)((IDesignerHost)surface.GetService(typeof(IDesignerHost))).RootComponent;
		Assert.That(host.Site.DesignMode, Is.True);
		Assert.That(host.Editor.Site, Is.Null);

		// The parts come on screen with the surface's view, which is when an editor builds its first preview
		((Control)surface.View).CreateControl();
		Assert.That(host.Editor.IsHandleCreated, Is.True);
		Assert.That(host.Editor.Built.Wait(TimeSpan.FromMilliseconds(500)), Is.False, "The editor built a preview on a design surface.");

		// Text that the designed control gives its editor later, as a screen does when it loads, builds none either, and neither does
		// asking for one. The pause after a change ends on a worker and returns to this thread, so its messages are handled meanwhile
		host.Editor.MarkupText = "<p>Later</p>";
		var asked = host.Editor.RefreshPreviewAsync();
		for (var waited = 0; waited < host.Editor.PreviewDelay + 600; waited += 20) {
			System.Windows.Forms.Application.DoEvents();
			Thread.Sleep(20);
		}
		Assert.That(asked.IsCompletedSuccessfully, Is.True);
		Assert.That(host.Editor.Built.IsSet, Is.False, "The editor built a preview on a design surface after its text changed.");
	}

	/// <summary>The designer file has the parts Visual Studio writes, and keeps nothing but components in fields.</summary>
	[TestCaseSource(nameof(DesignedTypes))]
	public void TheDesignerFileHasTheGeneratedShape(Type type) {
		// The designer file sits beside the source of the type, or of the nearest base that has one. It is found from this file's own
		// path, since test binaries are built outside the checkout.
		var thisFile = ThisFile();
		var checkout = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(thisFile)));
		var project = Path.Combine(checkout, "src", "Sphere10.Framework.Windows.Forms.VisualRenderer");
		var files = Directory.GetFiles(project, "*.Designer.cs", SearchOption.AllDirectories);
		var designed = type;
		while (designed != null && !files.Any(path => Path.GetFileName(path) == designed.Name + ".Designer.cs"))
			designed = designed.BaseType;
		Assert.That(designed, Is.Not.Null, $"{type.Name} and its bases have no designer file.");
		var source = File.ReadAllText(files.Single(path => Path.GetFileName(path) == designed.Name + ".Designer.cs"));

		// The parts Visual Studio writes and reads
		Assert.That(source, Does.Match(@"private System\.ComponentModel\.IContainer components = null;"));
		Assert.That(source, Does.Match(@"protected override void Dispose\(bool disposing\)"));
		Assert.That(source, Does.Match(@"#region (Windows Form|Component) Designer generated code"));
		var start = source.IndexOf("private void InitializeComponent()", StringComparison.Ordinal);
		Assert.That(start, Is.GreaterThanOrEqualTo(0));

		// A name that InitializeComponent assigns and that is no field is a local the designer declared
		var body = source[start..source.IndexOf("#endregion", start, StringComparison.Ordinal)];
		var assignments = Regex.Matches(body, @"^\s*(?:this\.)?(?<field>[A-Za-z_][A-Za-z0-9_]*)\s*=\s*new\s", RegexOptions.Multiline);
		Assert.That(assignments, Is.Not.Empty);
		foreach (Match assignment in assignments) {
			var field = designed.GetField(
				assignment.Groups["field"].Value,
				BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly
			);
			if (field == null || field.Name == "components")
				continue;
			Assert.That(
				typeof(IComponent).IsAssignableFrom(field.FieldType),
				Is.True,
				$"{designed.Name}.{field.Name} is a {field.FieldType.Name}, and InitializeComponent may assign only components to fields."
			);
		}
	}

	// The path of this source file, which the compiler supplies.
	private static string ThisFile([CallerFilePath] string path = "") => path;

	// A control as a product designs one, with an editor among its parts. The designer gives the fields of the designed control a site
	// each, and not the parts of those, which the editor of a product's screen is. So this host keeps its editor in no field.
	private sealed class HostOfAnEditor : UserControl {

		public HostOfAnEditor() => Controls.Add(new SignallingEditor { Dock = DockStyle.Fill });

		public SignallingEditor Editor => (SignallingEditor)Controls[0];
	}

	// An editor that says when it is asked to build a preview.
	private sealed class SignallingEditor : MarkupEditorBase {
		public readonly ManualResetEventSlim Built = new();

		protected override Task<MarkupEditorPreview> BuildPreviewAsync(string text, CancellationToken cancellationToken) {
			Built.Set();
			return base.BuildPreviewAsync(text, cancellationToken);
		}
	}
}
