# Declarative forms

A form is declared as data, in XML or JSON, and the forms module of `Sphere10.Framework.Application` reads it, binds it, validates a submission and stores it. The module draws nothing. The [forms guide](../../../src/Sphere10.Framework.Application/Forms/README.md) is the reference for the vocabulary, the tokens, the data sources, the rules, the messages and the stores. This topic states the practices to keep when a product hosts forms or when the module is extended.

## Who owns a change

A kind of control, rule or data source provider that any product could use belongs in the module. Everything a product needs for itself plugs in without changing the module.

| The product needs | It supplies |
|---|---|
| Its own check on a value | An `IFormRuleEvaluator` registered by name, used by a `custom` rule |
| Its own source of options | A named `IDataSource<FormOption>` for the `host` provider, or an `IFormDataSourceProvider` registered under its own kind |
| Rules that many of its forms share | A named `FormValidationRules` registered with `AddFormValidationRules` |
| Its own wording | A `FormMessages` instance registered before `AddFormServices` |
| Its own persistence | An `IFormDefinitionStore`, an `IFormSubmissionStore` and an `IFileStore<Guid>` |
| Its own steps after a submission | A `FormProcessor` subclass that overrides a step, or a subscriber to `Submitted` |

The module has no dependency on a web framework and none is added to it. Whatever draws a bound form lives with its renderer. A native user interface implements `IFormRenderer`, and a web renderer reads the bound `FormDefinition` and draws it from a visual model of its own.

## One vocabulary, two syntaxes

An XML element is a JSON object whose `type` is the element's name in camel case, and an XML attribute is the JSON property of that name. The one exception is the `datasource` attribute, which is `dataSource` in JSON. Keep the two syntaxes equal when the model changes.

A kind of control is declared in three places, and all three change together.

1. A `[JsonSubType]` on `FormControl`.
2. An XML item on every container's `Fields`. `FormSection` and `FormFieldRepeater` hold their controls in a `Fields` element and use `[XmlArrayItem]`. `FormColumns` and `FormColumn` hold theirs directly and use `[XmlElement]`.
3. A definition in `form-definition.schema.json`.

A kind of rule follows the same pattern with `[JsonSubType]` on `FormRule`, `[XmlArrayItem]` on `FormField.Rules`, `[XmlElement]` on `FormValidationRules.Rules` and a schema definition. It also needs a default text in `FormMessages`.

- Members are opt-in for JSON, so every written member carries `[JsonProperty]` beside its XML attribute.
- An enumeration is written in camel case and read without regard to case through `FormEnumText`.
- A collection member is an array that is never null, with a `ShouldSerialize<Name>` method so that an empty list is not written by either serializer.
- XML reading ignores what it does not know. `FormDefinition.GetProblems` is where a mistake is named for the author, so a new control or rule that can be written wrongly gets a check and a sentence there, with the object it concerns. `Validate` returns those sentences, and `FormDefinition.Inspect` gives them with their lines in the text and warns about what was not read.
- `Inspect` finds its lines through the model's own XML attributes, so a new member needs nothing there. Text from a source that is not trusted is read through `Inspect`, which refuses a document type declaration.
- `JsonSubTypeConverter` writes the discriminator only for a hierarchy that asks for it with `[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]`. Hierarchies that declare the converter without the last argument are read and never written with a discriminator.

## Values are text

A value is always text in one invariant format for its kind of field. A check box is `1` or `0`, a date is `yyyy-MM-dd`, and a check list is its chosen values with one per line. A field decides what is well formed (`IsWellFormed`), how it compares for a range (`TryGetComparable`) and how a limit reads in a message (`FormatForReading`). A new kind of field overrides these and does not teach the validator about itself.

A value posted for a file field is never taken for a file. The processor clears such values and keeps only uploads, so nobody attaches a stored file by knowing its key.

## Binding

`FormBinder.BindAsync` never changes the definition it is given. It works on a copy and returns a bound form that a renderer draws without asking for anything more.

- Replace tokens through an instance, `new StringFormatter(new ActionTokenResolver(resolver)).Format(text)`, never through the static `StringFormatter.FormatEx`. The instance asks only the form's own resolver, so the process's tokens (`{StartPath}`, `{UserDataDir}`, `{ProductName}` and the rest) never reach a form. The replacement is never recursive, so text that a visitor typed cannot become a token, and an unknown token stays as written.
- A source is fetched once for a bind however many controls name it. Rows are copied into each field, so a host's `FormOption` objects are never changed.
- A source declared with `resolve="load"` is fetched only when `FormBindContext.ResolveAllSources` is set. The processor sets it, because the server has to know every option before it validates.
- A repeater inside a template is expanded in a later pass, so its own row tokens are written with doubled braces. Repeaters nest at most `FormBinder.MaxRepeaterDepth` deep.
- A host without named registrations subclasses the binder and overrides `GetDataSourceProvider` and `GetValidationRules`.

## Validation

The server decides. A page may repeat the checks to spare the visitor a round trip, and it is never trusted.

- `FormValidator` is always given a bound form, because the binder has copied the shared rule sets into the fields and resolved every message.
- A field shows one message, from the first failing check. The order is `required`, then what the kind of field implies, then the shared rules in the order named, then the field's own rules.
- A message reads as a sentence, names the field by its label and shows a limit as a person writes it. A pattern rule always carries its own message, because no default can describe a pattern.
- A pattern runs with `RegexOptions.ECMAScript` and is anchored to the whole value, so a browser and the server decide alike. It runs through `FormPatternRule.IsWholeMatch`, which fails a value whose match takes longer than `FormPatternRule.MatchTimeout`. Run any other pattern an author supplies the same way. Keep a new declarative rule within what a script can repeat. A check that only the server can make is a `custom` rule.
- Default texts live in `FormMessages` and nowhere else.

## Hosting

`AddFormServices`, or `UseFormServices` on the Framework builder, registers the messages, the binder, the validator and the `list`, `host` and `url` providers with `TryAdd`, so whatever the host registered first is kept. It registers no processor, so a host that only reads, binds or draws forms needs no store. A host that accepts submissions registers its two stores and its file store itself and calls `AddFormProcessor`, or `UseFormProcessor` on the builder, which registers the same and the shared `FormProcessor`.

Register sources, rule sets, providers and evaluators by factory (`AddFormDataSource`, `AddFormValidationRules`, `AddNamedSingleton<TService>(name, factory)`). A factory registration belongs to its service collection, so two hosts in one process, or two tests, do not meet. See the [IoC guide](../../../src/Sphere10.Framework.Application/IoC/README.md) for the difference from a registration by type.

A store is an [`IRepository`](persistence-and-transactions.md) with a [data source](data-sources.md) for listing. `FileFormDefinitionStore` and `FileFormSubmissionStore` suit a small host. A product with a database writes its own stores over its own records.

`FormProcessor` is extended through its protected virtual steps (`Validate`, `StoreFilesAsync`, `CreateSubmission`, `OnSubmitted`) and its `Submitted` event, as the [type hierarchy practice](type-hierarchies.md#event-notifications-and-template-hooks) describes. It takes no delegates.

## Tests

- The forms fixtures hold no process-wide state and run in parallel. Build the services with `FormFixtures.CreateServices`, which registers the host's services before the module as a product does.
- Fetch nothing from a network. Override `UrlFormOptionDataSource.DownloadAsync` with a prepared array, and use `RecordingFormDataSourceProvider` where a test has to see what a provider was asked.
- `Fixtures/validation-cases.json` states a form, the values, optional uploads and the expected message per field. Every behaviour of a rule gets a case there, so that any other implementation of the rules can be run against the same file.
- A control or rule added to the model is added to `Everything.xml` and `Everything.json`. `FormDefinitionSyntaxTests` fails when the two syntaxes disagree and `FormDefinitionSchemaTests` when the schema and the model do.
- The serializers order members differently (JSON writes derived members first, XML writes `Rules` before `Option`), so compare a rewritten XML document without regard to child order.

## Pitfalls

- `XmlSerializer` refuses a document whose declaration is not the first thing in the text. `FormDefinition.Read` trims leading white space before it decides the syntax.
- `Tools.Memory.GetBytesReadable` writes its unit in lower case. `FormFileRule` upper-cases it for a message.
- A range limit is text in the field's own format, so a JSON number given as a limit is read as text and written back as a string.
- A choice field without any options accepts any value, because there is nothing to check it against.

Implementation references: [definition](../../../src/Sphere10.Framework.Application/Forms/Model/FormDefinition.cs),
[control vocabulary](../../../src/Sphere10.Framework.Application/Forms/Model/FormControl.cs),
[rule vocabulary](../../../src/Sphere10.Framework.Application/Forms/Rules/FormRule.cs),
[binder](../../../src/Sphere10.Framework.Application/Forms/Processing/FormBinder.cs),
[validator](../../../src/Sphere10.Framework.Application/Forms/Rules/FormValidator.cs),
[processor](../../../src/Sphere10.Framework.Application/Forms/Processing/FormProcessor.cs),
[registration](../../../src/Sphere10.Framework.Application/Forms/FormServicesExtensions.cs),
[schema](../../../src/Sphere10.Framework.Application/Forms/form-definition.schema.json)
and the [forms fixtures](../../../tests/Sphere10.Framework.Application.Tests/Forms).
