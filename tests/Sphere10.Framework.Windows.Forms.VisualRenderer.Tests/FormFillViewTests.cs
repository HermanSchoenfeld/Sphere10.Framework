// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// The control a person fills a form in with: the form is drawn to be sent to the control itself, what is sent goes to the host's
/// receiver, and the receiver's answer goes back to the page. The drawing and the sending are checked without the browser engine, and
/// one test fills the form in and sends it in the engine.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class FormFillViewTests {
	private const string ToolboxTalk = """
		<Form name="toolbox-talk" title="Toolbox Talk">
			<Section title="Talk">
				<TextBox id="Topic" label="Topic" required="true" />
				<TextBox id="Notes" label="Notes" />
			</Section>
			<Submit text="Send Talk" />
		</Form>
		""";

	private const string SubmitUrl = VisualRendererDocument.BaseUrl + FormFillView.SubmitPath;
	private ServiceProvider _services;

	/// <summary>Registers the forms services as a host does, without a started framework.</summary>
	[SetUp]
	public void RegisterFormServices() => _services = new ServiceCollection().AddFormServices().BuildServiceProvider();

	/// <summary>Releases the services.</summary>
	[TearDown]
	public void ReleaseFormServices() => _services.Dispose();

	/// <summary>The form is drawn to type in, holding the values the host gives it, and it is sent to the control's own address.</summary>
	[Test]
	public void TheFormIsDrawnToBeFilledInAndSentToTheControl() => VisualRendererTestHost.Run(async _ => {
		using var view = CreateView();
		var document = await view.RenderAsync(ToolboxTalk, new FormValues { ["Topic"] = "Working at heights" }, new Receiver());

		Assert.That(document.Html, Does.Contain("<form").And.Contain($"action=\"{FormFillView.SubmitPath}\""));
		Assert.That(document.Html, Does.Contain("value=\"Working at heights\"").And.Contain("Send Talk"));
		Assert.That(document.PostReceiver, Is.Not.Null);
		Assert.That(view.View.EngineState, Is.EqualTo(VisualRendererEngineState.NotStarted), "Drawing a document asks for no browser engine.");

		// A host that names an address of its own for the form is overruled: the form of this control is sent to the control
		var own = await view.RenderAsync(ToolboxTalk, null, new Receiver(), new FormViewOptions { Action = "https://elsewhere.example/receive" });
		Assert.That(own.Html, Does.Contain($"action=\"{FormFillView.SubmitPath}\"").And.Not.Contain("elsewhere.example"));
	});

	/// <summary>What the page sends reaches the receiver with the moment the form was drawn, and an accepted form is told to the page and to the host.</summary>
	[Test]
	public void WhatIsSentReachesTheReceiverAndAnAcceptedFormIsToldToThePageAndTheHost() => VisualRendererTestHost.Run(async _ => {
		using var view = CreateView();
		var receiver = new Receiver { Reply = FormFillReply.Accept("Thank you, the talk is recorded.") };
		var accepted = new List<FormSubmitRequest>();
		view.Accepted += accepted.Add;
		var before = DateTime.UtcNow;
		var document = await view.RenderAsync(ToolboxTalk, null, receiver);
		var after = DateTime.UtcNow;

		var response = await document.GetResponseAsync("POST", SubmitUrl, "application/json", Json("""{"values":{"Topic":"Slings","Notes":""}}"""));

		Assert.That(response.StatusCode, Is.EqualTo(200));
		Assert.That(response.ContentType, Is.EqualTo("application/json; charset=utf-8"));
		Assert.That(Encoding.UTF8.GetString(response.Content.Span), Is.EqualTo("""{"accepted":true,"message":"Thank you, the talk is recorded."}"""));
		Assert.That(receiver.Requests, Has.Count.EqualTo(1));
		Assert.That(receiver.Requests[0].Values["Topic"], Is.EqualTo("Slings"));
		Assert.That(receiver.Requests[0].FormName, Is.EqualTo("toolbox-talk"));
		Assert.That(receiver.Requests[0].DrawnUtc, Is.InRange(before, after));
		await VisualRendererTestHost.WaitUntilAsync(() => accepted.Count == 1, "the host to be told of the accepted form");
		Assert.That(accepted[0], Is.SameAs(receiver.Requests[0]));
	});

	/// <summary>
	/// A receiver that fails, or gives no answer, fails the post, which the view answers the page as a server that failed. The host is
	/// told what it failed with, and of no accepted form.
	/// </summary>
	[Test]
	public void AReceiverThatFailsIsToldToTheHost() => VisualRendererTestHost.Run(async _ => {
		using var view = CreateView();
		var receiver = new Receiver { Failure = new System.IO.IOException("The job file is locked.") };
		var failures = new List<Exception>();
		var accepted = 0;
		view.SubmitFailed += failures.Add;
		view.Accepted += _ => accepted++;
		var document = await view.RenderAsync(ToolboxTalk, null, receiver);

		await Assert.ThatAsync(() => document.GetResponseAsync("POST", SubmitUrl, "application/json", Json("{\"values\":{\"Topic\":\"Slings\"}}")), Throws.InstanceOf<System.IO.IOException>());
		await VisualRendererTestHost.WaitUntilAsync(() => failures.Count == 1, "the host to be told of the failure");
		Assert.That(failures[0], Is.SameAs(receiver.Failure));

		receiver.Failure = null;
		receiver.Reply = null;
		await Assert.ThatAsync(() => document.GetResponseAsync("POST", SubmitUrl, "application/json", Json("{\"values\":{\"Topic\":\"Slings\"}}")), Throws.InvalidOperationException);
		await VisualRendererTestHost.WaitUntilAsync(() => failures.Count == 2, "the host to be told of the missing answer");
		Assert.That(failures[1].Message, Is.EqualTo("The receiver of the form gave no answer."));
		Assert.That(accepted, Is.Zero);
	});

	/// <summary>
	/// A control without a window of its own, whose page another view shows, tells its host on the thread of the application's
	/// windows, wherever the receiver ran.
	/// </summary>
	[Test]
	public void AControlWithoutAWindowTellsItsHostOnTheThreadOfTheWindows() => VisualRendererTestHost.Run(async _ => {
		using var view = CreateView();
		var receiver = new Receiver();
		var here = Environment.CurrentManagedThreadId;
		var acceptedOn = 0;
		var failedOn = 0;
		view.Accepted += _ => Volatile.Write(ref acceptedOn, Environment.CurrentManagedThreadId);
		view.SubmitFailed += _ => Volatile.Write(ref failedOn, Environment.CurrentManagedThreadId);
		var document = await view.RenderAsync(ToolboxTalk, null, receiver);
		Assert.That(view.IsHandleCreated, Is.False);

		// The page is answered on a worker, as a view answers it
		await Task.Run(() => document.GetResponseAsync("POST", SubmitUrl, "application/json", Json("{\"values\":{\"Topic\":\"Slings\"}}")));
		await VisualRendererTestHost.WaitUntilAsync(() => Volatile.Read(ref acceptedOn) != 0, "the host to be told of the accepted form");
		Assert.That(acceptedOn, Is.EqualTo(here));

		receiver.Failure = new System.IO.IOException("The job file is locked.");
		await Assert.ThatAsync(() => Task.Run(() => document.GetResponseAsync("POST", SubmitUrl, "application/json", Json("{\"values\":{\"Topic\":\"Slings\"}}"))), Throws.InstanceOf<System.IO.IOException>());
		await VisualRendererTestHost.WaitUntilAsync(() => Volatile.Read(ref failedOn) != 0, "the host to be told of the failure");
		Assert.That(failedOn, Is.EqualTo(here));
	});

	/// <summary>A refused form goes back to the page with each message at its field, and the host is told of nothing.</summary>
	[Test]
	public void ARefusedFormGoesBackToThePageWithItsMessages() => VisualRendererTestHost.Run(async _ => {
		using var view = CreateView();
		var receiver = new Receiver { Reply = FormFillReply.Refuse([new FormFieldMessage("Topic", "Topic is required"), new FormFieldMessage(null, "The job is closed")]) };
		var accepted = 0;
		view.Accepted += _ => accepted++;
		var document = await view.RenderAsync(ToolboxTalk, null, receiver);

		var response = await document.GetResponseAsync("POST", SubmitUrl, "application/json", Json("""{"values":{"Topic":""}}"""));

		Assert.That(response.StatusCode, Is.EqualTo(200));
		Assert.That(
			Encoding.UTF8.GetString(response.Content.Span),
			Is.EqualTo("""{"accepted":false,"errors":[{"field":"Topic","message":"Topic is required"},{"field":null,"message":"The job is closed"}]}""")
		);
		await Task.Delay(50);
		Assert.That(accepted, Is.Zero);
	});

	/// <summary>Only a form's post to the control's address is taken: another address is not found, and a body that is no form's post is refused.</summary>
	[Test]
	public void OnlyAFormsPostToTheControlsAddressIsTaken() => VisualRendererTestHost.Run(async _ => {
		using var view = CreateView();
		var receiver = new Receiver();
		var document = await view.RenderAsync(ToolboxTalk, null, receiver);

		Assert.That((await document.GetResponseAsync("POST", VisualRendererDocument.BaseUrl + "elsewhere", "application/json", Json("""{"values":{}}"""))).StatusCode, Is.EqualTo(404));
		Assert.That((await document.GetResponseAsync("POST", SubmitUrl, "text/plain", Json("Topic=Slings"))).StatusCode, Is.EqualTo(400));
		Assert.That((await document.GetResponseAsync("GET", SubmitUrl, null, default)).StatusCode, Is.EqualTo(404), "The address answers a post alone.");
		Assert.That(receiver.Requests, Is.Empty);
	});

	/// <summary>A person types into the form in the engine and sends it: the receiver gets what was typed, and the page shows its answer.</summary>
	[Test]
	public void AFormFilledInInTheEngineIsSentToTheReceiver() => VisualRendererTestHost.RunWithEngine(async owner => {
		using var view = CreateView();
		view.Dock = System.Windows.Forms.DockStyle.Fill;
		view.View.UserDataFolder = VisualRendererTestHost.UserDataFolder;
		owner.Controls.Add(view);
		var receiver = new Receiver { Reply = FormFillReply.Refuse([new FormFieldMessage("Notes", "Say who attended")]) };
		var accepted = new List<FormSubmitRequest>();
		view.Accepted += accepted.Add;
		await view.ShowAsync(ToolboxTalk, new FormValues { ["Topic"] = "Slings" }, receiver);

		// The receiver refuses the first sending, and the page shows its message at the field
		await view.View.ExecuteScriptAsync("document.querySelector('form').requestSubmit()");
		await VisualRendererTestHost.WaitUntilAsync(() => receiver.Requests.Count == 1, "the first sending");
		Assert.That(receiver.Requests[0].Values["Topic"], Is.EqualTo("Slings"));
		await WaitForTextAsync(view, "Say who attended");
		Assert.That(accepted, Is.Empty);

		// The person adds what was asked for and sends again, which is accepted
		receiver.Reply = FormFillReply.Accept("The talk is recorded.");
		await view.View.ExecuteScriptAsync("(() => { const notes = document.querySelector('[name=Notes]'); notes.value = 'Crew of four'; notes.dispatchEvent(new Event('input', { bubbles: true })); document.querySelector('form').requestSubmit(); })()");
		await VisualRendererTestHost.WaitUntilAsync(() => accepted.Count == 1, "the accepted sending");
		Assert.That(accepted[0].Values["Notes"], Is.EqualTo("Crew of four"));
		await WaitForTextAsync(view, "The talk is recorded.");
	});

	private FormFillView CreateView() => new() { Themes = VisualRendererTestHost.CreateThemes(), Preparer = _services.GetRequiredService<FormPreparer>() };

	private static ReadOnlyMemory<byte> Json(string text) => Encoding.UTF8.GetBytes(text);

	// Waits until the page shows a text.
	private static async Task WaitForTextAsync(FormFillView view, string text) {
		var shown = string.Empty;
		for (var attempt = 0; attempt < 100 && !shown.Contains(text); attempt++) {
			await Task.Delay(100);
			shown = await view.View.ExecuteScriptAsync("document.body.innerText");
		}
		Assert.That(shown, Does.Contain(text));
	}

	// A receiver that keeps what it was sent and answers as the test says.
	private sealed class Receiver : IFormFillReceiver {
		public List<FormSubmitRequest> Requests { get; } = [];
		public FormFillReply Reply { get; set; } = FormFillReply.Accept();
		public Exception Failure { get; set; }

		public Task<FormFillReply> SubmitAsync(FormSubmitRequest request, CancellationToken cancellationToken) {
			Requests.Add(request);
			if (Failure != null)
				throw Failure;
			return Task.FromResult(Reply);
		}
	}
}
