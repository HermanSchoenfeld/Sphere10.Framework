// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Data;
using File = System.IO.File;

namespace Sphere10.Framework.Data.Tests.Forms;

/// <summary>
/// The forms module is registered by one call, keeps what the host registered before it and finds its providers, sources and
/// shared rules by name. The <c>url</c> provider is tested here without a network, its requests answered on this machine.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormServicesTests {

	/// <summary>The module registers its services and the three providers every form may name.</summary>
	[Test]
	public void TheModuleRegistersItsServicesAndProviders() {
		// A host that supplies nothing of its own.
		using var services = FormFixtures.CreateServices();

		// The services are singletons, and each provider answers to its name.
		Assert.That(services.GetService<FormMessages>(), Is.Not.Null.And.SameAs(services.GetService<FormMessages>()));
		Assert.That(services.GetService<FormBinder>().Messages, Is.SameAs(services.GetService<FormMessages>()));
		Assert.That(services.GetService<FormValidator>(), Is.Not.Null);
		Assert.That(services.GetNamedService<IFormDataSourceProvider>(DataSource.ListProvider), Is.InstanceOf<ListFormDataSourceProvider>());
		Assert.That(services.GetNamedService<IFormDataSourceProvider>(DataSource.HostProvider), Is.InstanceOf<HostFormDataSourceProvider>());
		Assert.That(services.GetNamedService<IFormDataSourceProvider>(DataSource.UrlProvider), Is.InstanceOf<UrlFormDataSourceProvider>());
		Assert.That(services.GetNamedService<IFormDataSourceProvider>("notion"), Is.Null);
	}

	/// <summary>The module registers no processor of its own accord, so a host without stores builds and checks its services.</summary>
	[Test]
	public void TheModuleRegistersNoProcessorUnlessAsked() {
		// A host that draws forms and keeps none, built with the checks a web host applies to its services.
		var collection = new ServiceCollection().AddFormDataServices();
		using var services = collection.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

		// Nothing asks for a store, and there is no processor.
		Assert.That(collection.Select(descriptor => descriptor.ServiceType), Has.None.EqualTo(typeof(FormProcessor)));
		Assert.That(services.GetService<FormProcessor>(), Is.Null);
		Assert.That(services.GetService<FormBinder>(), Is.Not.Null);
	}

	/// <summary>A host that asks for the processor gets the module with it, and a processor it registered first is kept.</summary>
	[Test]
	public void AHostThatAsksGetsTheProcessor() {
		// One host asks for the processor alone, and another registered its own before asking.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		IServiceCollection WithStores() => new ServiceCollection()
			.AddSingleton<IFormDefinitionStore, MemoryFormDefinitionStore>()
			.AddSingleton<IFormSubmissionStore, MemoryFormSubmissionStore>()
			.AddSingleton<IFileStore<Guid>>(new GuidFileStore(folder));
		using var asked = WithStores().AddFormDataProcessor().BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
		using var own = WithStores().AddSingleton<FormProcessor, OwnProcessor>().AddFormDataProcessor().AddFormDataProcessor().BuildServiceProvider();

		// The first has the module and its processor, and the second has its own processor once.
		Assert.That(asked.GetService<FormProcessor>(), Is.Not.Null.And.SameAs(asked.GetService<FormProcessor>()));
		Assert.That(asked.GetService<FormValidator>(), Is.Not.Null);
		Assert.That(asked.GetNamedService<IFormDataSourceProvider>(DataSource.ListProvider), Is.InstanceOf<ListFormDataSourceProvider>());
		Assert.That(own.GetServices<FormProcessor>().Single(), Is.InstanceOf<OwnProcessor>());
	}

	/// <summary>What a host registered before the module stays, and registering the module twice changes nothing.</summary>
	[Test]
	public void WhatTheHostRegisteredFirstIsKept() {
		// A host with its own messages and its own way of fetching an address.
		var messages = new FormMessages { Required = "{Label} fehlt" };
		var provider = new RecordingFormDataSourceProvider();
		using var services = FormFixtures.CreateServices(collection => {
			collection.AddSingleton(messages);
			collection.AddNamedSingleton<IFormDataSourceProvider>(DataSource.UrlProvider, _ => provider);
			collection.AddFormDataServices();
		});

		// Both are what the module uses.
		Assert.That(services.GetService<FormBinder>().Messages, Is.SameAs(messages));
		Assert.That(services.GetServices<FormMessages>().Count(), Is.EqualTo(1));
		Assert.That(services.GetNamedService<IFormDataSourceProvider>(DataSource.UrlProvider), Is.SameAs(provider));
		Assert.That(services.GetNamedService<IFormDataSourceProvider>(DataSource.ListProvider), Is.InstanceOf<ListFormDataSourceProvider>());
	}

	/// <summary>A host names its data sources and shared rules, and gets the processor it asked for once it has registered its stores.</summary>
	[Test]
	public void AHostNamesItsSourcesAndRulesAndRegistersItsStores() {
		// A host with a source, a set of rules, the three stores a processor needs and the processor.
		var folder = Tools.FileSystem.GetTempEmptyDirectory();
		using var cleanup = Tools.Scope.DeleteDirOnDispose(folder);
		var created = 0;
		var rules = new ValidationRules { Name = "Postcode", Rules = [new LengthRule { Min = 4, Max = 4 }] };
		using var services = FormFixtures.CreateServices(collection => {
			collection.AddFormDataSource("Countries", _ => {
				created++;
				return new ListDataSource<Option>([new Option("au", "Australia"), new Option("nz", "New Zealand")]);
			});
			collection.AddFormValidationRules(rules);
			collection.AddSingleton<IFormDefinitionStore, MemoryFormDefinitionStore>();
			collection.AddSingleton<IFormSubmissionStore, MemoryFormSubmissionStore>();
			collection.AddSingleton<IFileStore<Guid>>(new GuidFileStore(folder));
			collection.AddFormDataProcessor();
		});

		// The source is created when it is first asked for and then kept, and the rules and the processor resolve.
		Assert.That(created, Is.Zero);
		Assert.That(services.GetNamedService<IDataSource<Option>>("Countries"), Is.SameAs(services.GetNamedService<IDataSource<Option>>("Countries")));
		Assert.That(created, Is.EqualTo(1));
		Assert.That(services.GetNamedService<ValidationRules>("Postcode"), Is.SameAs(rules));
		Assert.That(services.GetService<FormProcessor>(), Is.Not.Null);
	}

	/// <summary>The <c>list</c> provider answers with the options written in the declaration.</summary>
	[Test]
	public async Task TheListProviderAnswersWithTheWrittenOptions() {
		// A declaration with two options.
		var declaration = new DataSource { Name = "Sizes", Options = [new Option("s", "Small"), new Option("l", "Large")] };
		var rows = await Tools.DataSources.ReadAllAsync(new ListFormDataSourceProvider().CreateDataSource(declaration, new FormValues()));

		// The rows are those options.
		Assert.That(rows, Is.EqualTo(declaration.Options));
	}

	/// <summary>The <c>url</c> provider puts field values into the address encoded and leaves other tokens as they are written.</summary>
	[Test]
	public void TheUrlProviderEncodesTheValuesItPutsIntoTheAddress() {
		// A locator that names a field the form has a value for and one it has not.
		var declaration = new DataSource {
			Name = "States", Source = "https://example.test/states?country={Country}&q={Missing}", ValueField = "code", TextField = "name"
		};
		var source = (UrlFormOptionDataSource)new UrlFormDataSourceProvider().CreateDataSource(declaration, new FormValues { ["Country"] = "a b&c=d/é" });

		// The value cannot change what the address means.
		Assert.That(source.Address, Is.EqualTo("https://example.test/states?country=a%20b%26c%3Dd%2F%C3%A9&q={Missing}"));
		Assert.That(source.ValueField, Is.EqualTo("code"));
		Assert.That(source.TextField, Is.EqualTo("name"));
	}

	/// <summary>The rows an address returns become options, with every member of a row as a column.</summary>
	[Test]
	public async Task TheRowsAnAddressReturnsBecomeOptions() {
		// An address that answers with two objects and something that is no row.
		var json = """[ { "code": "qld", "name": "Queensland", "capital": "Brisbane", "area": 1729742 }, "stray", { "code": "act", "name": null } ]""";
		var source = new ScriptedUrlSource(json, "code", "name");
		var rows = await Tools.DataSources.ReadAllAsync(source);

		// Each object is an option whose value and text come from the named members.
		Assert.That(rows.Select(row => $"{row.Value}={row.Text}"), Is.EqualTo(new[] { "qld=Queensland", "act=" }));
		Assert.That(rows[0].Data,
			Is.EqualTo(new Dictionary<string, string> { ["code"] = "qld", ["name"] = "Queensland", ["capital"] = "Brisbane", ["area"] = "1729742" }));
		Assert.That(rows[1].Data["name"], Is.Null);
	}

	/// <summary>Without named members a row is read by its <c>value</c> and <c>text</c>.</summary>
	[Test]
	public async Task ARowIsReadByValueAndTextUnlessTheDeclarationSaysOtherwise() {
		// A source created without member names.
		var source = new ScriptedUrlSource("""[ { "value": "1", "text": "One" } ]""", null, " ");
		var rows = await Tools.DataSources.ReadAllAsync(source);

		// The default members are used.
		Assert.That(rows.Select(row => $"{row.Value}={row.Text}"), Is.EqualTo(new[] { "1=One" }));
		Assert.That(source.ValueField + "/" + source.TextField, Is.EqualTo("value/text"));
	}

	/// <summary>
	/// The address is fetched over HTTP: an answer of success gives the rows, and any other answer fails the fetch with an
	/// <see cref="HttpRequestException"/>.
	/// </summary>
	[TestCase("200 OK", true)]
	[TestCase("500 Internal Server Error", false)]
	public async Task AnAddressIsFetchedOverHttp(string status, bool succeeds) {
		using var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		var answer = AnswerOnceAsync(listener, status, """[ { "value": "1", "text": "One" } ]""");
		var source = new UrlFormOptionDataSource($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/options");

		if (succeeds)
			Assert.That((await Tools.DataSources.ReadAllAsync(source)).Select(row => $"{row.Value}={row.Text}"), Is.EqualTo(new[] { "1=One" }));
		else
			Assert.That(async () => await Tools.DataSources.ReadAllAsync(source), Throws.InstanceOf<HttpRequestException>());
		await answer;
	}

	// Answers one request with the status and body given, and closes the connection.
	private static async Task AnswerOnceAsync(TcpListener listener, string status, string body) {
		using var client = await listener.AcceptTcpClientAsync();
		var stream = client.GetStream();
		var request = new byte[8192];
		var read = 0;
		while (!Encoding.ASCII.GetString(request, 0, read).Contains("\r\n\r\n") && read < request.Length) {
			var count = await stream.ReadAsync(request.AsMemory(read));
			if (count == 0)
				break;
			read += count;
		}
		var content = Encoding.UTF8.GetBytes(body);
		var head = Encoding.ASCII.GetBytes($"HTTP/1.1 {status}\r\nContent-Type: application/json\r\nContent-Length: {content.Length}\r\nConnection: close\r\n\r\n");
		await stream.WriteAsync(head);
		await stream.WriteAsync(content);
	}

	#region Inner Types

	/// <summary>A product's own processor, which a host registers before it asks for the module's.</summary>
	private sealed class OwnProcessor : FormProcessor {

		/// <summary>Creates the processor over the host's services.</summary>
		/// <param name="binder">Binds the submitted values.</param>
		/// <param name="validator">Checks the bound values.</param>
		/// <param name="definitions">Where the definitions are found.</param>
		/// <param name="submissions">Where submissions are stored.</param>
		/// <param name="files">Where uploads are kept.</param>
		public OwnProcessor(FormBinder binder, FormValidator validator, IFormDefinitionStore definitions, IFormSubmissionStore submissions, IFileStore<Guid> files)
			: base(binder, validator, definitions, submissions, files) {
		}
	}

	/// <summary>A source of options whose address answers with a prepared array, so that no request leaves the machine.</summary>
	private sealed class ScriptedUrlSource : UrlFormOptionDataSource {
		private readonly string _json;

		/// <summary>Creates the source.</summary>
		/// <param name="json">The array the address answers with.</param>
		/// <param name="valueField">The member that holds an option's value.</param>
		/// <param name="textField">The member that holds an option's text.</param>
		public ScriptedUrlSource(string json, string valueField, string textField)
			: base("https://example.test/rows", valueField, textField)
			=> _json = json;

		/// <summary>Answers with the prepared array once the caller's turn has been given up, as a request would.</summary>
		/// <param name="cancellationToken">Not used.</param>
		protected override async Task<JArray> DownloadAsync(CancellationToken cancellationToken) {
			await Task.Yield();
			return JArray.Parse(_json);
		}
	}

	#endregion
}
