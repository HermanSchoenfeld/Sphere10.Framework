// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.
using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>The red mark of a destructive answer, read from a dialog that is built and never shown.</summary>
[TestFixture, Apartment(ApartmentState.STA)]
public class DialogExDestructiveTests {

	[Test]
	public void OnlyTheDestructiveAnswerIsRed([Values(DialogExResult.Button1, DialogExResult.Button2, DialogExResult.Button3)] DialogExResult destructive) {
		using var plain = new Question(null);
		using var marked = new Question(destructive);
		Assert.That(plain.Buttons.Any(IsRed), Is.False);
		Assert.That(marked.Buttons.Select(IsRed), Is.EqualTo(Enum.GetValues<DialogExResult>().Take(3).Select(answer => answer == destructive && !SystemInformation.HighContrast)));

		// The mark changes the colour alone
		Assert.That(marked.Buttons.Select(button => button.Text), Is.EqualTo(plain.Buttons.Select(button => button.Text)));
		Assert.That(marked.Buttons.Select(button => button.Bounds), Is.EqualTo(plain.Buttons.Select(button => button.Bounds)));
		Assert.That(marked.AcceptButton, Is.SameAs(marked.Buttons[0]));
	}

	[Test]
	public void AnAnswerTheDialogDoesNotOfferIsRejected()
		=> Assert.That(() => new Question(DialogExResult.Button4), Throws.InstanceOf<ArgumentException>());

	private static bool IsRed(Button button) => button.BackColor.R > 150 && button.BackColor.G < 80 && button.BackColor.B < 80 && button.ForeColor == Color.White;

	private sealed class Question : DialogEx {

		public Question(DialogExResult? destructive)
			: base(SystemIconType.Question, "Delete", "Delete the record?", false, "&Cancel", "&Delete", "&Archive") {
			if (destructive.HasValue)
				MarkDestructive(destructive.Value);
		}

		public Button[] Buttons => new[] { button1, button2, button3 };
	}
}