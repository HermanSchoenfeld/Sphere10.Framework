// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using FormsApplication = System.Windows.Forms.Application;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>Checks that a text box writer appends on its text box's UI thread and drops what is written once the text box is gone.</summary>
[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class TextBoxWriterTests {

	/// <summary>Text a worker writes reaches the text box on its UI thread before the write returns.</summary>
	[Test]
	public void AWorkersTextIsAppendedOnTheTextBoxsThread() => AsyncModalTests.RunWithMessageLoop(async owner => {
		// The text box sits in the shown owner, so it has a handle
		var textBox = new TextBox { Multiline = true };
		owner.Controls.Add(textBox);
		var writer = new TextBoxWriter(textBox);

		// The worker's write returns once the text is in the box
		await Task.Run(() => writer.Write("Started"));
		Assert.That(textBox.Text, Is.EqualTo("Started"));
	});

	/// <summary>
	/// Text written after the text box is disposed is dropped without dispatching, even when the only open form has no handle. The Kademlia
	/// screen's asynchronous log drained after its test had closed the screen, and the write overflowed the test host's stack (22 December 2026).
	/// </summary>
	[Test]
	public void TextWrittenAfterTheTextBoxIsDisposedIsDropped() {
		// The only open form is one loaded by hand, without a handle, and the text box is gone
		Assert.That(FormsApplication.OpenForms.Cast<Form>().Where(form => form.IsHandleCreated), Is.Empty, "An earlier test left a live form open.");
		using var stale = new AsyncModalTests.ProbeDialog();
		using var completeClosing = Tools.Scope.ExecuteOnDispose(stale.CompleteClosing);
		stale.InitializeWithoutHandle();
		var textBox = new TextBox();
		var writer = new TextBoxWriter(textBox);
		textBox.Dispose();

		// The write returns at once and leaves nothing behind
		Assert.That(() => writer.Write("Stopped"), Throws.Nothing);
		Assert.That(textBox.Text, Is.Empty);
	}
}
