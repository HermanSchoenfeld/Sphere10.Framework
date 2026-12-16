// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using Sphere10.Framework.Data;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>Checks the Copy split button's formats, ticked choice, text and designer behaviour without touching the clipboard.</summary>
[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class ObjectTextCopyButtonTests {

	/// <summary>The button reads Copy and its drop-down lists every format, then Save As below a separator.</summary>
	[Test]
	public void DefaultsToCopyWithEveryFormatAndSaveAs() {
		// The captions come from the formats' display text.
		using var button = new ObjectTextCopyButton();
		Assert.That(button.Text, Is.EqualTo("&Copy"));
		Assert.That(button.Format, Is.EqualTo(ObjectTextFormat.Text));
		Assert.That(button.AutoSize, Is.False);
		Assert.That(button.SplitMenuStrip.Items.Cast<ToolStripItem>().Select(item => item.Text),
			Is.EqualTo(new[] { "Copy as Text", "Copy as Flattened Text", "Copy as Markdown", "Copy as JSON", "Copy as XML", "Copy as CSV", string.Empty, "&Save As..." }));
		Assert.That(button.SplitMenuStrip.Items[6], Is.InstanceOf<ToolStripSeparator>());
	}

	/// <summary>Choosing a format makes it the ticked one, and with no source nothing is copied.</summary>
	[Test]
	public void ChoosingAFormatTicksItAndCopiesNothingWithoutASource() {
		// The XML item is chosen while the button has nothing to copy, so the clipboard is untouched.
		using var button = new ObjectTextCopyButton();
		var clicks = 0;
		button.Click += (_, _) => clicks++;
		button.SplitMenuStrip.Items.Cast<ToolStripItem>().Single(item => item.Text == "Copy as XML").PerformClick();
		Assert.That(button.Format, Is.EqualTo(ObjectTextFormat.Xml));
		Assert.That(clicks, Is.EqualTo(1), "Choosing a format acts as the main part in that format.");

		// Opening the menu ticks the chosen format alone and disables the commands without a source.
		typeof(ToolStripDropDown).GetMethod("OnOpening", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(button.SplitMenuStrip, new object[] { new CancelEventArgs() });
		var items = button.SplitMenuStrip.Items.OfType<ToolStripMenuItem>().ToArray();
		Assert.That(items.Where(item => item.Checked).Select(item => item.Text), Is.EqualTo(new[] { "Copy as XML" }));
		Assert.That(items.All(item => !item.Enabled), Is.True);
	}

	/// <summary>The text comes from the button's formatter with its title as the heading.</summary>
	[Test]
	public void CreatesTheSourceTextInEachFormatWithTheTitle() {
		// Each format is the formatter's own output for the same source and title.
		using var button = new ObjectTextCopyButton { Source = new Sample { MaxDaysUnverified = 3 }, Title = "Sample Record" };
		foreach (var format in Enum.GetValues<ObjectTextFormat>())
			Assert.That(button.CreateText(format), Is.EqualTo(ObjectTextFormatter.Default.Format(button.Source, format, "Sample Record")), format.ToString());
		Assert.That(button.CreateText(ObjectTextFormat.Markdown), Does.StartWith("# Sample Record").And.Contain("| Max Days Unverified | 3 |"));
	}

	/// <summary>The designer never writes the button's own menu, its source or its formatter, nor unchanged defaults.</summary>
	[Test]
	public void DesignerSerializesOnlyChangedValuesAndNeverTheOwnMenu() {
		// Hidden members are runtime state, and defaults stay out of InitializeComponent.
		using var button = new ObjectTextCopyButton();
		var properties = TypeDescriptor.GetProperties(button);
		foreach (var name in new[] { nameof(ObjectTextCopyButton.SplitMenuStrip), nameof(ObjectTextCopyButton.ContextMenuStrip), nameof(ObjectTextCopyButton.Source), nameof(ObjectTextCopyButton.Formatter) })
			Assert.That(properties[name].SerializationVisibility, Is.EqualTo(DesignerSerializationVisibility.Hidden), name);
		foreach (var name in new[] { nameof(ObjectTextCopyButton.Text), nameof(ObjectTextCopyButton.AutoSize), nameof(ObjectTextCopyButton.Format), nameof(ObjectTextCopyButton.Title) })
			Assert.That(properties[name].ShouldSerializeValue(button), Is.False, name);
		Assert.That(() => button.ContextMenuStrip = new ContextMenuStrip(), Throws.InstanceOf<NotSupportedException>());
	}

	/// <summary>The button's menu goes with it.</summary>
	[Test]
	public void DisposingTheButtonDisposesItsMenu() {
		// The menu is owned, never shared.
		var button = new ObjectTextCopyButton();
		var menu = button.SplitMenuStrip;
		button.Dispose();
		Assert.That(menu.IsDisposed, Is.True);
	}

	/// <summary>The asynchronous text is the synchronous one, written on a worker so that a large object does not hold the UI thread.</summary>
	[Test]
	public async Task CreateTextAsyncWritesTheSameTextOnAWorker() {
		var formatter = new ThreadRecordingFormatter();
		using var button = new ObjectTextCopyButton { Source = new Sample { MaxDaysUnverified = 3 }, Title = "Sample Record", Formatter = formatter };
		var caller = Environment.CurrentManagedThreadId;
		var text = await button.CreateTextAsync(ObjectTextFormat.Markdown);
		Assert.That(formatter.Threads, Is.Not.Empty);
		Assert.That(formatter.Threads.First(), Is.Not.EqualTo(caller), "The asynchronous text is written off the calling thread.");
		Assert.That(text, Is.EqualTo(button.CreateText(ObjectTextFormat.Markdown)));
		Assert.That(await new ObjectTextCopyButton().CreateTextAsync(ObjectTextFormat.Text), Is.Null, "Without a source there is nothing to write.");
	}

	/// <summary>The tool strip button raises Copying on the calling thread, where the owner reads its selection, and writes the object on a worker.</summary>
	[Test]
	public async Task ToolStripCreateTextAsyncAsksTheOwnerOnTheCallerAndWritesOnAWorker() {
		var formatter = new ThreadRecordingFormatter();
		using var button = new ObjectTextCopyToolStripButton { Title = "Button Title", Formatter = formatter };
		var caller = Environment.CurrentManagedThreadId;
		var copyingThread = 0;
		button.Copying += (_, args) => {
			copyingThread = Environment.CurrentManagedThreadId;
			args.Source = new Sample { MaxDaysUnverified = 7 };
			args.Title = "Owner Title";
		};
		var text = await button.CreateTextAsync(ObjectTextFormat.Markdown);
		Assert.That(copyingThread, Is.EqualTo(caller));
		Assert.That(formatter.Threads, Is.Not.Empty);
		Assert.That(formatter.Threads.First(), Is.Not.EqualTo(caller));
		Assert.That(text, Is.EqualTo(button.CreateText(ObjectTextFormat.Markdown)));
		Assert.That(text, Does.StartWith("# Owner Title").And.Contain("| Max Days Unverified | 7 |"));
	}

	#region Inner Types

	/// <summary>A record with a multi-word member.</summary>
	public sealed class Sample {
		/// <summary>A number whose caption is spaced.</summary>
		public int MaxDaysUnverified { get; set; }
	}

	/// <summary>Records the threads that write values, in order.</summary>
	private sealed class ThreadRecordingFormatter : ObjectTextFormatter {
		private readonly System.Collections.Concurrent.ConcurrentQueue<int> _threads = new();

		public int[] Threads => _threads.ToArray();

		protected override string FormatScalar(object value) {
			_threads.Enqueue(Environment.CurrentManagedThreadId);
			return base.FormatScalar(value);
		}
	}

	#endregion
}
