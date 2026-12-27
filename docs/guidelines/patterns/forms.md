# Declarative forms

A form is declared as data, in markup or in JSON. Its records (`Form`, its sections, fields, rules, data sources, content and `<Success>`) are the form's own data model in `Sphere10.Framework.Data.Forms`, part of the `Sphere10.Framework.Data` package, which reads a form, checks it, binds it, validates a submission and stores it. The Visual Renderer prepares a form for drawing and writes its success message, in `Sphere10.Framework.Web.VisualRenderer.Forms`. The [forms guide](../../../src/Sphere10.Framework.Data/Forms/README.md) is the reference for the vocabulary, the tokens, the data sources, the rules, the messages and the stores. This topic states the practices to keep when a product hosts forms or when the library is extended.

## Who owns a change

A kind of field, block, rule or data source provider that any product could use belongs in the Framework. Everything a product needs for itself plugs in without changing it.

| The product needs | It supplies |
|---|---|
| Its own check on a value | An `IFormRuleEvaluator` registered by name, used by a `custom` rule |
| Its own source of options | A named `IDataSource<Option>` for the `host` provider, or an `IFormDataSourceProvider` registered under its own kind |
| Rules that many of its forms share | A named `ValidationRules` registered with `AddFormValidationRules` |
| Its own wording | A `FormMessages` instance registered before `AddFormServices` |
| Its own persistence | An `IFormDefinitionStore`, an `IFormSubmissionStore` and an `IFileStore<Guid>` |
| Its own steps after a submission | A `FormProcessor` subclass that overrides a step, or a subscriber to `Submitted` |
| Its own drawing of one kind of block | A `FormPreparer` subclass that overrides that kind's build step, or a `FormContentMapper` subclass that overrides the map of one kind of content |

The split between the two assemblies is fixed. `Sphere10.Framework.Data` holds the form's data model, its markup and JSON (`FormMarkup`), the checkers, inspection, binding, validation, processing and the stores, and draws nothing. The Visual Renderer holds `FormPreparer`, `FormContentMapper`, `FormContentWriter`, `EmbeddedForm` (the `<Form>` of page markup), the view records and their drawing, and no processing. Neither depends on a web framework. A native user interface implements `IFormRenderer`, and the web draws the `FormView` that `FormPreparer` makes.

The form's data model and the renderer's visual model are distinct, even where they are alike. A form's text and pictures are the form's own records (`FormParagraph`, `FormHeading`, `FormImage`, `FormColumns`, `FormBold`, `FormLink` and the rest), and `FormContentMapper` maps them to the renderer's blocks when a form is prepared or its success message is written. Never put a visual block in a form or a form record in a page. A page holds a form through `EmbeddedForm`.

## One vocabulary, two syntaxes

Form markup has the syntax of the visual markup. An element is the record of that name and a plain property is an attribute in camel case. A record whose name differs from its element names the element with `[XmlRoot]`. `CaptchaBlock` is written `<Captcha>`, `FormSection` `<Section>`, and each content record drops its `Form` prefix (`FormParagraph` is `<Paragraph>`). Every list of elements takes the name from `FormMarkup.ElementNameOf` for a form and `VisualMarkupVocabulary.ElementNameOf` for a page, never from `Type.Name`. The form's vocabulary (`FormMarkupVocabulary`) is closed, so an element of another model is left out where it stands. In JSON an element is an object whose `type` is the element's name in camel case, and an attribute is the JSON property of that name. A container's blocks are its content in markup and its `fields` array in JSON. Keep the two syntaxes equal when the model changes.

A kind of field is declared in these places, and all of them change together.

1. Its record in `src/Sphere10.Framework.Data/Forms/Model`, with an `[XmlAttribute]` and a `[JsonProperty]` on every written member.
2. A `[JsonSubType]` on `FormBlock`.
3. Its class in the form types of `FormMarkupVocabulary`, from which every list of blocks takes its elements.
4. A checker derived from `FieldCheckerBase<TField>` and listed in `FieldCheckers`, when its kind implies a check.
5. A definition in `Model/form-definition.schema.json`.
6. Its view in `FormPreparer.BuildField` and the renderers of the Visual Renderer, when it draws differently from an existing kind.

A kind of content follows the same pattern with its record in `Model/Content`, a `[JsonSubType]` on `FormBlock` (or on `FormInline` for an inline element), its class in the content or inline types of `FormMarkupVocabulary`, a schema definition and a map in `FormContentMapper` to the visual block it is drawn as.

A kind of rule follows the same pattern with its record in `Model/Rules`, `[JsonSubType]` on `Rule`, `[XmlArrayItem]` on `Field.Rules`, `[XmlElement]` on `ValidationRules.Rules`, a checker derived from `RuleCheckerBase<TRule>` and listed in `RuleCheckers`, a default text in `FormMessages` and a schema definition.

- The records are immutable and hold no logic. What a field accepts and what a rule checks lives in its checker.
- Members are opt-in for JSON, so every written member carries `[JsonProperty]` beside its XML attribute.
- An enumeration is written in camel case and read without regard to case through `FormEnumText`.
- A collection member is an array that is never null, with a `ShouldSerialize<Name>` method so that an empty list is not written by either serializer.
- An older shape keeps reading through a property hidden from code (`[EditorBrowsable(Never)]`) whose getter returns nothing, so the writers write only the current shape. `FormMarkup.Upgrade` turns old blocks (`Label`, `HtmlBox`) into current ones, and the binder upgrades every form it is given.
- `FormChecker.GetProblems` is where a mistake is named for the author, so a new field or rule that can be written wrongly gets a check and a sentence there, through `FormProblem.About` with the object it concerns. `Validate` returns those sentences, and `FormInspector.Inspect` gives them with their lines in the text, with what the reader left out as warnings.
- `FormInspector` finds its lines through the model's own XML attributes and the JSON text, so a new member needs nothing there. Text from a source that is not trusted is read through `Inspect` with `FormMarkupOptions.Safe`, which refuses tokens and links that are not `http`, `https`, `mailto` or an anchor. A document type declaration is refused with either option, and raw HTML, templates, databases, embeds and any other element a form does not have are left out because the vocabulary is closed. `FormMarkupOptions.Themes` limits the themes a form may name.
- `JsonSubTypeConverter` writes the discriminator only for a hierarchy that asks for it with `[JsonConverter(typeof(JsonSubTypeConverter), "type", true)]`. Hierarchies that declare the converter without the last argument are read and never written with a discriminator.

## Values are text

A value is always text in one invariant format for its kind of field. A check box is `1` or `0`, a date is `yyyy-MM-dd`, and a check list is its chosen values with one per line. A field's checker decides what is well formed (`IsWellFormed`), how it compares for a range (`TryGetComparable`) and how a value or limit reads (`FormatForReading`). A new kind of field brings its checker and does not teach the validator about itself.

A value posted for a file field is never taken for a file. The processor clears such values and keeps only uploads, so nobody attaches a stored file by knowing its key.

## Binding

`FormBinder.BindAsync` never changes the form it is given. Forms are immutable records, and the binder builds the bound form as a new tree that a renderer draws without asking for anything more.

- Replace tokens through an instance, `new StringFormatter(new ActionTokenResolver(resolver)).Format(text)`, never through the static `StringFormatter.FormatEx`. The instance asks only the form's own resolver, so the process's tokens (`{StartPath}`, `{UserDataDir}`, `{ProductName}` and the rest) never reach a form. The replacement is never recursive, so text that a visitor typed cannot become a token, and an unknown token stays as written.
- A source is fetched once for a bind however many fields name it. Rows are copied into each field, so a host's `Option` objects are never changed.
- A source declared with `resolve="load"` is fetched only when `FormBindContext.ResolveAllSources` is set. The processor sets it, because the server has to know every option before it validates.
- A repeater inside a template is expanded in a later pass, so its own row tokens are written with doubled braces. Repeaters nest at most `FormBinder.MaxRepeaterDepth` deep.
- A host without named registrations subclasses the binder and overrides `GetDataSourceProvider` and `GetValidationRules`.
- The binder leaves `<Success>` as written. Its tokens are filled after a submission by `FormContentWriter`, from the answers only, and never through the registered token resolvers, so content a stranger wrote cannot read the host's values.

## Validation

The server decides. A page may repeat the checks to spare the visitor a round trip, and it is never trusted.

- `FormValidator` is always given a bound form, because the binder has copied the shared rule sets into the fields and resolved every message.
- A field shows one message, from the first failing check. The order is `required`, then what the kind of field implies, then the shared rules in the order named, then the field's own rules.
- A message reads as a sentence, names the field by its label and shows a limit as a person writes it. A pattern rule always carries its own message, because no default can describe a pattern.
- A pattern runs with `RegexOptions.ECMAScript` and is anchored to the whole value, so a browser and the server decide alike. It runs through `PatternRuleChecker.IsWholeMatch`, which fails a value whose match takes longer than `PatternRuleChecker.MatchTimeout`. Run any other pattern an author supplies the same way. Keep a new declarative rule within what a script can repeat. A check that only the server can make is a `custom` rule.
- Default texts live in `FormMessages` and nowhere else.

## Hosting

`AddFormDataServices` registers the messages, the binder, the validator and the `list`, `host` and `url` providers with `TryAdd`, so whatever the host registered first is kept. The Visual Renderer's `AddFormServices`, or `UseFormServices` on the Framework builder, registers the same and the `FormContentMapper`, the `FormPreparer` (also as an `IVisualNodePreparer`), the `FormContentWriter` and the `VisualPagePreparer`. Neither registers a processor, so a host that only reads, binds or draws forms needs no store. A host that accepts submissions registers its two stores and its file store itself and calls `AddFormDataProcessor`, or `AddFormProcessor` (`UseFormProcessor` on the builder) when it also draws forms, which registers the same and the shared `FormProcessor`. A host that never draws a form references `Sphere10.Framework.Data` alone.

Register sources, rule sets, providers and evaluators by factory (`AddFormDataSource`, `AddFormValidationRules`, `AddNamedSingleton<TService>(name, factory)`). A factory registration belongs to its service collection, so two hosts in one process, or two tests, do not meet. See the [IoC guide](../../../src/Sphere10.Framework.Data/IoC/README.md) for the difference from a registration by type.

A store is an [`IRepository`](persistence-and-transactions.md) with a [data source](data-sources.md) for listing. `FileFormDefinitionStore` and `FileFormSubmissionStore` suit a small host. A product with a database writes its own stores over its own records.

`FormProcessor` is extended through its protected virtual steps (`Validate`, `StoreFilesAsync`, `CreateSubmission`, `OnSubmitted`) and its `Submitted` event, `FormPreparer` through its build steps, `FormContentMapper` through its map of each kind and `FormContentWriter` through its virtual members, as the [type hierarchy practice](type-hierarchies.md#event-notifications-and-template-hooks) describes. None of them takes delegates.

## Tests

- The forms tests are in `tests/Sphere10.Framework.Data.Tests/Forms` (namespace `Sphere10.Framework.Data.Tests.Forms`), with their definition files under `Forms/Fixtures`. The drawing tests are in `tests/Sphere10.Framework.Web.VisualRenderer.Tests/Forms`. They hold no process-wide state and run in parallel. Build the services with `FormFixtures.CreateServices`, which registers the host's services before `AddFormDataServices` as a product does.
- Fetch nothing from a network. Override `UrlFormOptionDataSource.DownloadAsync` with a prepared array, and use `RecordingFormDataSourceProvider` where a test has to see what a provider was asked.
- `Forms/Fixtures/validation-cases.json` states a form, the values, optional uploads and the expected message per field. Every behaviour of a rule gets a case there, so that any other implementation of the rules can be run against the same file.
- A field or rule added to the model is added to `Everything.xml` and `Everything.json`. `FormDefinitionSyntaxTests` fails when the two syntaxes disagree, `FormDefinitionSchemaTests` when the schema and the model do, and `FormGoldenTests` when a form written before stops reading with the same meaning.
- `Forms/Fixtures/golden-forms.json` holds a corpus of definitions with the JSON, the XML and the hash that the forms module wrote for each before the move, which `FormGoldenCorpusTests` compares, and the renderer's `golden-forms-html.json` holds the HTML it drew, which `FormGoldenDrawingTests` compares. A changed hash stops every sealed snippet and stored submission from matching its form, so a model change that fails either is a break to report, not a corpus to rewrite. Every drawn form names the `.forms` theme by a hash of its files, so any change to `forms.js` or `forms.css` changes every golden drawing: a control that needs script or styles of its own ships them in its own internal theme behind its own runtime marker, as the signature box does with `.forms-signature`, and its specification maps it onto a kind the forms runtime already checks and posts. `FormModelMappingTests` checks that content maps to the renderer's blocks, that a page holds a form as an `EmbeddedForm` read as the form read alone, with its problems at their exact places, and that a page whose form cannot be read is not read.
- The two serializers order members differently, so compare a rewritten XML document without regard to child order.

## Pitfalls

- `XmlSerializer` refuses a document whose declaration is not the first thing in the text. `FormMarkup.Read` trims leading white space before it decides the syntax, and `FormInspector` blanks a leading declaration so that every place stays where it was typed.
- `Tools.Memory.GetBytesReadable` writes its unit in lower case. `FileRuleChecker` upper-cases it for a message.
- A range limit is text in the field's own format, so a JSON number given as a limit is read as text and written back as a string.
- A choice field without any options accepts any value, because there is nothing to check it against.
- The form's section is `FormSection`, written `<Section>`, and its content records carry the `Form` prefix, so code that names the form model and the page model together needs no alias. A record's element comes from its `[XmlRoot]` and its JSON `type` from the `[JsonSubType]` on its base, so a record can be renamed without changing a single definition, which the golden corpus proves.
- An element written inside a page's `<Form>` is read by the form's vocabulary, not the page's. A page block written there is left out and reported at its place in the page.

Implementation references: [form](../../../src/Sphere10.Framework.Data/Forms/Model/Form.cs),
[markup and JSON](../../../src/Sphere10.Framework.Data/Forms/Markup/FormMarkup.cs),
[field vocabulary](../../../src/Sphere10.Framework.Data/Forms/Model/Field.cs),
[content](../../../src/Sphere10.Framework.Data/Forms/Model/Content),
[rule vocabulary](../../../src/Sphere10.Framework.Data/Forms/Model/Rules/Rule.cs),
[checker](../../../src/Sphere10.Framework.Data/Forms/Checking/FormChecker.cs),
[inspector](../../../src/Sphere10.Framework.Data/Forms/Inspection/FormInspector.cs),
[binder](../../../src/Sphere10.Framework.Data/Forms/Processing/FormBinder.cs),
[validator](../../../src/Sphere10.Framework.Data/Forms/Rules/FormValidator.cs),
[processor](../../../src/Sphere10.Framework.Data/Forms/Processing/FormProcessor.cs),
[registration](../../../src/Sphere10.Framework.Data/Forms/FormServicesExtensions.cs),
[schema](../../../src/Sphere10.Framework.Data/Forms/Model/form-definition.schema.json),
[preparer](../../../src/Sphere10.Framework.Web.VisualRenderer/Forms/FormPreparer.cs),
[content mapper](../../../src/Sphere10.Framework.Web.VisualRenderer/Forms/FormContentMapper.cs),
[content writer](../../../src/Sphere10.Framework.Web.VisualRenderer/Forms/FormContentWriter.cs),
[form in a page](../../../src/Sphere10.Framework.Web.VisualRenderer/Forms/EmbeddedForm.cs),
[drawing registration](../../../src/Sphere10.Framework.Web.VisualRenderer/Forms/FormRenderingServicesExtensions.cs),
the [forms fixtures](../../../tests/Sphere10.Framework.Data.Tests/Forms)
and the [drawing fixtures](../../../tests/Sphere10.Framework.Web.VisualRenderer.Tests/Forms).
