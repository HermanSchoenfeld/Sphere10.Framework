// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;

namespace Sphere10.Framework.Data.Tests.Forms;

/// <summary>
/// A form holds a captcha when its author wrote <c>&lt;Captcha&gt;</c>, and <see cref="Form.WithCaptcha"/> gives a form without one a captcha
/// beside its submit button, which is how a host shows a captcha on every form.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormCaptchaTests {

	// A form of two fields in one section, with its submit button.
	private const string Contact = """
		<Form name="contact">
		  <Section title="Your Details">
		    <TextBox id="Name" label="Name" />
		    <EmailBox id="Email" label="Email" />
		  </Section>
		  <Submit text="Send" />
		</Form>
		""";

	/// <summary>A form with a captcha, beside the button or among the fields, holds it and is kept as it is, and one without holds none.</summary>
	[TestCase("<Captcha submit=\"send\" />", "<Submit name=\"send\" text=\"Send\" />")]
	[TestCase("<Captcha />", "<Submit text=\"Send\" />")]
	public void AFormWithACaptchaIsKeptAsItIs(string captcha, string submit) {
		var form = FormMarkup.Read(Contact.Replace("  </Section>", "    " + captcha + "\n  </Section>").Replace("<Submit text=\"Send\" />", submit));
		Assert.That(form.HasCaptcha(), Is.True);
		Assert.That(form.WithCaptcha(), Is.SameAs(form));
		Assert.That(FormMarkup.Read(Contact).HasCaptcha(), Is.False);
	}

	/// <summary>
	/// A form without a captcha gets one at the end of its last section, which names its button. A button without a name is given one, one
	/// with a name keeps it, and a form without a button gets one. The form is one the checker takes.
	/// </summary>
	[TestCase("<Submit text=\"Send\" />", Form.CaptchaSubmitName)]
	[TestCase("<Submit name=\"go\" text=\"Send\" />", "go")]
	[TestCase("", Form.CaptchaSubmitName)]
	public void ACaptchaIsAddedBesideTheButton(string submit, string name) {
		var form = FormMarkup.Read(Contact.Replace("<Submit text=\"Send\" />", submit));
		var added = form.WithCaptcha();
		var captcha = added.GetAllBlocks().OfType<CaptchaBlock>().Single();
		Assert.That(captcha.Submit, Is.EqualTo(name));
		Assert.That(added.Submit.Name, Is.EqualTo(name));
		Assert.That(added.Sections[^1].Children[^1], Is.SameAs(captcha));
		Assert.That(added.Sections[^1].Children[..^1], Is.EqualTo(form.Sections[^1].Children));
		Assert.That(added.Submit.Text, Is.EqualTo(form.Submit?.Text));
		Assert.That(added.Validate().IsSuccess, Is.True, string.Join("; ", added.Validate().ErrorMessages));
	}

	/// <summary>
	/// The captcha joins the last section a visitor sees, since a hidden section is left out of a form to fill in with all it holds, and a
	/// form whose sections are all hidden gets a section of its own. Either way the bound form holds the captcha.
	/// </summary>
	[TestCase(false)]
	[TestCase(true)]
	public async Task ACaptchaIsNeverAddedToAHiddenSection(bool everySectionHidden) {
		// The form, its section hidden or not, and a hidden last section after it
		var contact = everySectionHidden ? Contact.Replace("<Section title=\"Your Details\">", "<Section title=\"Your Details\" display=\"hidden\">") : Contact;
		var form = FormMarkup.Read(contact.Replace("  <Submit ", "  <Section title=\"Office\" display=\"hidden\"><HiddenField id=\"Desk\" value=\"sales\" /></Section>\n  <Submit "));
		var added = form.WithCaptcha();
		var holder = added.Sections.Single(section => section.Children.OfType<CaptchaBlock>().Any());
		Assert.That(holder.Display, Is.Not.EqualTo(FormDisplayPolicy.Hidden));
		Assert.That(added.Sections, Has.Length.EqualTo(everySectionHidden ? 3 : 2));
		Assert.That(added.Validate().IsSuccess, Is.True, string.Join("; ", added.Validate().ErrorMessages));
		using var services = FormFixtures.CreateServices();
		var bound = await services.GetRequiredService<FormBinder>().BindAsync(added);
		Assert.That(bound.GetAllBlocks().OfType<CaptchaBlock>().Count(), Is.EqualTo(1), "The form a visitor fills in still holds the captcha");
	}
}
