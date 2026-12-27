# Forms

The processing of forms that are declared as data. An author writes a form once, in markup or in JSON, and this library reads it, binds it with values and options, checks it, validates a submission on the server and stores the submission. The form is a data model of its own, `Form` with its sections, fields, rules and `<Success>`, kept distinct from the Visual Renderer's visual model even where the two look alike. Its markup uses the element names of the visual markup, so a form stands on its own or as a block of a `<Page>`. Drawing a form, and writing its success message, belong to the [Visual Renderer](../../Sphere10.Framework.Web.VisualRenderer/README.md#draw-a-form), whose `FormPreparer` turns a bound form into the view it draws.

The library is light. A form is a plain, immutable record tree, a data source is any `IDataSource<Option>`, a store is an `IRepository`, and a host swaps each of them by registering its own. A host that calls neither `AddFormDataServices` nor the Visual Renderer's `AddFormServices` carries none of it.

The forms are a folder of the `Sphere10.Framework.Data` package. Code that reads, binds, validates or stores a form names `Sphere10.Framework.Data.Forms`. Code that also prepares or draws one names `Sphere10.Framework.Web.VisualRenderer.Forms` (the preparer, the content writer and the view records) and `Sphere10.Framework.Web.VisualRenderer` (the page model, the page markup and the renderers). A form's section is `FormSection`, written `<Section>`, so it never collides with the page's `Section`. Up to Framework 3.2.9 the forms were the package `Sphere10.Framework.Forms`, with their records in the Visual Renderer. Every form written for it reads, writes and hashes the same now.

```mermaid
flowchart LR
    D[Form<br/>markup or JSON] --> M[FormMarkup]
    D --> I[FormInspector]
    M --> B[FormBinder]
    S[(data sources)] --> B
    V[values and tokens] --> B
    B --> F[bound Form]
    F --> P[FormPreparer<br/>Visual Renderer]
    P --> R[FormView, drawn by<br/>HtmlRenderer or TextRenderer]
    F --> X[FormValidator]
    X --> Q[FormProcessor]
    Q --> T[(submission store<br/>and file store)]
    F --> W[FormContentWriter, Visual Renderer<br/>success message, email]
```

## A form in markup and in JSON

Form markup has the syntax of the Visual Renderer's markup, in which an element is the record of that name and a plain property is an attribute in camel case. Its root is exactly one `<Form>`. A form's sections hold their fields and blocks directly, and among the fields a form may show text and pictures: `Paragraph`, `Heading`, `Quote`, `BulletedList` and `NumberedList` with their `ListItem`s, `Divider`, `Image`, and the rows `Columns` and `Column`, with the inline `Bold`, `Italic`, `Underline`, `Strikethrough`, `Code`, `Highlight`, `Link` and `Break` in their text. Each of these is a record of the form model named after its element (`FormParagraph`, `FormHeading`, `FormColumns` and the rest), so the form never holds a block of the page model. Any other element, such as a `Callout`, an `Html` or a `Pdf`, is left out and reported at its place, as a warning when the form is [inspected](#checking-what-an-author-typed).

```xml
<Form name="services-enquiry" title="Services Enquiry">
  <DataSources>
    <DataSource name="Countries" />
  </DataSources>
  <Section title="About you">
    <Paragraph>We reply within <Bold>one working day</Bold>.</Paragraph>
    <Columns>
      <TextBox id="FirstName" label="First name" required="true" />
      <TextBox id="LastName" label="Last name" required="true" />
    </Columns>
    <Columns>
      <PhoneBox id="Phone" label="Phone number" required="true" />
      <EmailBox id="Email" label="Email" required="true" />
    </Columns>
    <DropDownList id="Country" label="Country" required="true" dataSource="Countries" />
  </Section>
  <Section title="Your project">
    <DropDownList id="Budget" label="Estimated Budget" required="true">
      <Option value="under-10k">Under $10,000</Option>
      <Option value="10k-50k">$10,000 to $50,000</Option>
      <Option value="over-50k">Over $50,000</Option>
    </DropDownList>
    <TextBox id="Question" label="Your question" multiline="true" required="true" />
    <HiddenField id="Page" value="{PageUrl}" />
  </Section>
  <Submit text="Submit" message="Thank you. We will be in touch." />
  <Success>
    <Heading level="2">Thank you, {FirstName}</Heading>
    <Paragraph>We will reply to <Bold>{Email}</Bold> within one working day.</Paragraph>
  </Success>
</Form>
```

The same form in JSON:

```json
{
  "name": "services-enquiry",
  "title": "Services Enquiry",
  "dataSources": [ { "name": "Countries" } ],
  "sections": [
    { "type": "section", "title": "About you", "fields": [
      { "type": "paragraph", "content": [ "We reply within ", { "type": "bold", "content": [ "one working day" ] }, "." ] },
      { "type": "columns", "fields": [
        { "type": "textBox", "id": "FirstName", "label": "First name", "required": true },
        { "type": "textBox", "id": "LastName", "label": "Last name", "required": true } ] },
      { "type": "columns", "fields": [
        { "type": "phoneBox", "id": "Phone", "label": "Phone number", "required": true },
        { "type": "emailBox", "id": "Email", "label": "Email", "required": true } ] },
      { "type": "dropDownList", "id": "Country", "label": "Country", "required": true, "dataSource": "Countries" } ] },
    { "type": "section", "title": "Your project", "fields": [
      { "type": "dropDownList", "id": "Budget", "label": "Estimated Budget", "required": true, "options": [
        { "value": "under-10k", "text": "Under $10,000" },
        { "value": "10k-50k", "text": "$10,000 to $50,000" },
        { "value": "over-50k", "text": "Over $50,000" } ] },
      { "type": "textBox", "id": "Question", "label": "Your question", "required": true, "multiline": true },
      { "type": "hiddenField", "id": "Page", "value": "{PageUrl}" } ] }
  ],
  "submit": { "text": "Submit", "message": "Thank you. We will be in touch." },
  "success": { "type": "success", "fields": [
    { "type": "heading", "level": 2, "content": [ "Thank you, {FirstName}" ] },
    { "type": "paragraph", "content": [ "We will reply to ", { "type": "bold", "content": [ "{Email}" ] }, " within one working day." ] } ] }
}
```

The two syntaxes share one vocabulary. An element is a JSON object whose `type` is the element's name in camel case, and an attribute is the JSON property of the same name. A container's blocks, in a section, a row, a cell, a repeater and `<Success>`, are its `fields` array, and text with inline elements is a `content` array of strings and inline objects. A section in `sections` may leave out its `type`. A few presentational members are written in markup only, such as a container's `themes`, a heading's `toggleable` and a picture's size and caption.

`FormMarkup.Read` takes either syntax, tells them apart by the first character and throws a `FormatException` for text that holds no form. `FormMarkup.ReadXml` reads markup and returns a `FormMarkupResult`, whose `Form` is null when the markup holds no form and whose `Problems` name each `FormMarkupProblem` with its `Severity`, `Line`, `Column` and `Message`. `LeftOut` marks a problem that only left out a part the form does not know: it is an error, so `HasErrors` is true, while the form is still read without that part, and `FormInspector` reports it as a warning. `HasErrors` says whether any problem is an error. `ReadJson`, `WriteXml` and `WriteJson` read and write one syntax. [form-definition.schema.json](Model/form-definition.schema.json) is the JSON Schema of the JSON syntax, for an editor that completes and checks a form while it is written.

```csharp
var read = FormMarkup.ReadXml(markup, FormMarkupOptions.Safe);
foreach (var problem in read.Problems)
	Console.WriteLine(problem);   // "Line 4, column 5: <Callout> is not allowed in <Section>. It is left out."
if (read.Form != null)
	Console.WriteLine(FormMarkup.WriteJson(read.Form));
```

`FormMarkupOptions.Full` reads forms that a product writes itself. `FormMarkupOptions.Safe` reads forms that strangers write: a `url` may go only to `http`, `https`, `mailto` or an anchor of the page, and a `<Token>` is refused. `Themes` names the themes the markup may name, and any other theme is a warning at its place. Markup whose root is not one `<Form>` reads as no form, with the error "The markup holds no form: its root has to be one <Form>." `FormMarkup.ElementNameOf` gives the element of a model class, such as `Captcha` for `CaptchaBlock`, and `FormMarkup.FormOnlyElements` names the elements that page markup accepts only inside a `<Form>`.

Forms written in the older shape still read, and reading turns them into the current one, so the writers write only current elements:

- `<Title>`, `<Description>` and `<Summary>` as elements, which are now attributes of `<Form>`;
- `<Fields>` wrappers in a section or a repeater, whose blocks are now its content;
- `<DataSource>` directly under `<Form>`, now inside `<DataSources>`, and `datasource` written in lower case;
- `<Label>text</Label>`, which becomes a `Paragraph`, and `<HtmlBox text url>`, which becomes a paragraph holding a `Link`. One marked `hidden` is left out, and one marked `hiddenWhenEmpty` is put in an untitled section with that policy;
- `<Image file>`, which becomes an image of that address.

JSON written before reads the same way (`label`, `htmlBox`, an image's `file`). `FormMarkup.Upgrade` makes the same change to a form that is already an object.

### Checking what an author typed

`FormInspector.Inspect` takes the text of a form, in either syntax, and returns the form with every problem and its place in that text. It never throws for text it cannot read, so an editor calls it on every change and lists what it returns. Text written by strangers is read with `FormMarkupOptions.Safe`.

```csharp
var inspection = FormInspector.Inspect(text, FormMarkupOptions.Safe);
foreach (var problem in inspection.Problems)
	Console.WriteLine($"{problem.Severity} at line {problem.Line}, column {problem.Column} ({problem.BlockId}): {problem.Message}");
if (!inspection.HasErrors)
	Console.WriteLine($"{inspection.Form.Name} can be bound");
```

`FormInspection.Form` is the form with its old shapes turned into current ones, or null when the text could not be read, and `HasErrors` says whether any problem is an error. A `FormProblem` holds the following.

| Member | Meaning |
|---|---|
| `Severity` | `LogLevel.Error` for a form that cannot be read or bound, `LogLevel.Warning` for something in the text that is not read |
| `Message` | The problem in words an author can act on |
| `BlockId` | The `id` of the block it concerns, or the name of the data source or the set of validation rules. A problem with a rule names the field or the set that holds the rule. Null when it concerns none of these |
| `Line`, `Column` | The place in the text as it was typed, counted from one, or zero when it is not known. An element or a JSON object is placed at its opening bracket, and an attribute or a JSON property at its name |

What is reported depends on what was found. The problems come in the order of the text, and those without a place come last.

| Found | Reported as |
|---|---|
| Markup that is not well formed, or that holds a document type declaration | One error where the parser stopped, and no form |
| A value that cannot be read, such as `required="maybe"` or `display="sometimes"` | One error where the reader stopped, and no form |
| A root other than one `<Form>` | An error at the start, and no form |
| An element or attribute in a namespace | An error at its place, and no form. A schema location attribute is left alone |
| A `<Token>`, read with `FormMarkupOptions.Safe` | An error at its place, and no form |
| A link or picture address that safe markup refuses | An error at its place |
| A mistake `FormChecker` names | An error at the line of the block, the rule or the declaration to fix. A duplicate `id` or name stands at the second use |
| An element a form does not have, such as `<Callout>`, `<Html>` or `<Pdf>`, a misspelt attribute or a second `<Title>` | A warning at its place, such as `<Callout> is not allowed in <Section>. It is left out.`, and the form is read without it |
| A theme that `FormMarkupOptions.Themes` does not hold | A warning at its place |
| Text in an element that holds none | A warning at the text |
| JSON that cannot be read, or an object whose `type` is missing or not known | One error where the reader stopped, and no form |
| A JSON property the vocabulary does not know | A warning at its name |
| A JSON property written twice | A warning at the one that is not read, which is the first |
| Text after the end of a JSON form | A warning at the text |

An unknown element is a warning in markup, whose reader passes over it, and an error in JSON, whose reader cannot tell what to create. `FormMarkup.ReadXml` itself reports an unknown element or attribute as an error marked `FormMarkupProblem.LeftOut`. The inspector reports those as warnings, because forms have always been read leniently and one written before is still used as it was. A form that holds an element of another model is therefore read without it, and it can always be hashed and drawn.

`FormChecker.GetProblems`, also the extension `form.GetProblems()`, gives the same errors for a form that is already an object, each with its `BlockId` and without a place, and `FormChecker.Validate` (`form.Validate()`) returns their messages as a `Result`. The checks name a field without an `id`, an `id` used twice, a data source or a rule set without a name or with a name used twice, a row of more than twelve cells, a row inside a row, a column outside a row, a repeater without a data source, a form inside a form, a field or a captcha in the success message, a second captcha, a captcha in a repeater or a hidden section, a captcha that names a submit button the form does not have, and a rule whose parameters make no sense, such as a pattern rule without a message.

The `submit` options give the button its `name`, which a captcha names, and its text, the one-line message shown once a submission is accepted and an address to go to instead. `keepDraft` asks a web page to keep the visitor's answers in the browser until the form is sent. `<Success>` holds the blocks shown once the form is sent (see [The success message](#the-success-message)). `form.GetHash()` is the SHA-256 of the form's JSON, which a page posts with its answers so that a host can tell which edition of a form they were given against.

## Using it

`AddFormDataServices` registers what reading, binding, checking and validating a form need: the messages, the binder, the validator and the `list`, `host` and `url` providers. It asks the host for nothing. A host that also accepts submissions registers its stores and calls `AddFormDataProcessor` instead, which registers the same and the shared `FormProcessor`.

A host that draws forms calls the Visual Renderer's `AddFormServices` or `AddFormProcessor` instead. Each registers what the data registration of the same kind registers, and with it the `FormContentMapper`, the `FormPreparer` (also as an `IVisualNodePreparer`), the `FormContentWriter` and the `VisualPagePreparer`. A host built with `Sphere10FrameworkBuilder` calls `UseFormServices()` or `UseFormProcessor()` on the builder.

```csharp
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework;
using Sphere10.Framework.Data;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;

var services = new ServiceCollection();
services.AddSingleton<IFormDefinitionStore>(new FileFormDefinitionStore("forms"));
services.AddSingleton<IFormSubmissionStore>(new FileFormSubmissionStore("submissions"));
services.AddSingleton<IFileStore<Guid>>(new GuidFileStore("uploads"));
services.AddFormDataSource("Countries", _ => new ListDataSource<Option>([new Option("au", "Australia"), new Option("nz", "New Zealand")]));
services.AddFormProcessor();
using var provider = services.BuildServiceProvider();
```

A host that reads, binds, validates and stores forms but never draws one references only `Sphere10.Framework.Data` and registers the data side alone.

```csharp
var services = new ServiceCollection();
services.AddSingleton<IFormDefinitionStore>(new MemoryFormDefinitionStore());
services.AddSingleton<IFormSubmissionStore>(new MemoryFormSubmissionStore());
services.AddSingleton<IFileStore<Guid>>(new GuidFileStore("uploads"));
services.AddFormDataProcessor();
```

Each registration is made with `TryAdd`, so a service the host registered first is kept, its own `FormProcessor` subclass included. A host that keeps its submissions in some other way calls `AddFormDataServices` or `AddFormServices` and has no processor, so a container that checks its registrations when it is built is never asked for a store the host does not have.

To bind a form, give the binder the form and a context. The bound form is a `Form` of its own that needs nothing further: its repeaters are expanded, its choice fields hold their options, its fields hold their values and rules, and every message is written out. The form passed in is never changed.

```csharp
var definitions = provider.GetRequiredService<IFormDefinitionStore>();
if (!definitions.TryGet("services-enquiry", out var definition))
	throw new InvalidOperationException("The form is not in the store");

var binder = provider.GetRequiredService<FormBinder>();
var context = new FormBindContext { Tokens = { ["PageUrl"] = "https://example.com/contact" } };
var form = await binder.BindAsync(definition, context);
```

To draw a form on its own, prepare it with the Visual Renderer and render the `FormView` as a snippet. `FormPreparer` binds the form and builds the view, with the hash of the form as it was written. `FormViewOptions` holds what only the host knows, such as the address the form posts to.

```csharp
var preparer = provider.GetRequiredService<FormPreparer>();
var view = await preparer.PrepareAsync(definition, context, new FormViewOptions { Action = "https://example.com/api/forms/services-enquiry" });
var formHtml = new HtmlRenderer().RenderSnippet(view).Html;
```

A form inside a page is prepared with the page. Page markup reads its `<Form>` as an `EmbeddedForm`, a block that holds the form read by `FormMarkup` and places the form's problems among the page's. `VisualPagePreparer` replaces every `EmbeddedForm` with its view, reading the bind context and the view options from the `VisualPrepareContext`.

```csharp
var read = VisualMarkup.Read(pageMarkup, VisualMarkupOptions.Safe);
var prepareContext = VisualPrepareContext.Empty
	.With(new FormBindContext { Tokens = { ["PageUrl"] = "https://example.com/contact" } })
	.With(new FormViewOptions { Action = "https://example.com/api/forms/services-enquiry" });
var page = await provider.GetRequiredService<VisualPagePreparer>().PrepareAsync((Page)read.Root, prepareContext);
var pageHtml = new HtmlRenderer().Render(page).Html;
```

To accept a submission, give the processor the form's name, the values by field `id` and the uploaded files. It binds, validates, keeps the files, stores the submission and raises `Submitted`.

```csharp
var processor = provider.GetRequiredService<FormProcessor>();
processor.Submitted += submission => Console.WriteLine($"{submission.FormName}: {submission.Summary}");

var result = await processor.SubmitAsync(new FormSubmitRequest {
	FormName = "services-enquiry",
	Values = new FormValues { ["FirstName"] = "Ada", ["Email"] = "ada@example.com" },
	Context = { ["PageUrl"] = "https://example.com/contact" }
});
if (!result.IsAccepted)
	foreach (var message in result.Messages)
		Console.WriteLine($"{message.Field}: {message.Message}");
```

A product that sends an email, calls a webhook or applies a check of its own derives from `FormProcessor` and overrides `Validate`, `StoreFilesAsync`, `CreateSubmission` or `OnSubmitted`, or subscribes to `Submitted`.

## Contents

The library's types, by folder. The drawing side, in the Visual Renderer, is listed after them.

### Root

| Type | Kind | Purpose |
|---|---|---|
| [`FormServicesExtensions`](FormServicesExtensions.cs) | static class | `AddFormDataServices`, `AddFormDataProcessor`, `AddFormDataSource` and `AddFormValidationRules` |
| [`FormExtensions`](FormExtensions.cs) | static class | `Validate`, `GetProblems` and `GetHash` on a `Form` |

### Markup

| Type | Kind | Purpose |
|---|---|---|
| [`FormMarkup`](Markup/FormMarkup.cs) | static class | `Read`, `ReadXml`, `ReadJson`, `WriteXml`, `WriteJson`, `Upgrade`, `ElementNameOf` and `FormOnlyElements` |
| [`FormMarkupOptions`](Markup/FormMarkupOptions.cs) | record | How markup is read: `Full`, `Safe` and the `Themes` it may name |
| [`FormMarkupResult`](Markup/FormMarkupResult.cs) | record | What `ReadXml` gave: the form, its problems and `HasErrors` |
| [`FormMarkupProblem`](Markup/FormMarkupProblem.cs) | record | A problem of the markup with its severity, line, column and message, and `LeftOut` for a part that was only left out |
| [`FormMarkupSeverity`](Markup/FormMarkupSeverity.cs) | enum | `Warning` or `Error` |

### Inspection

| Type | Kind | Purpose |
|---|---|---|
| [`FormInspector`](Inspection/FormInspector.cs) | static class | `Inspect` reads the text of a form in either syntax and names every problem at its place |
| [`FormInspection`](Inspection/FormInspection.cs) | record | What `Inspect` found: the form, its problems and `HasErrors` |
| [`FormProblem`](Inspection/FormProblem.cs) | record | Something to fix or look at in a form, with its severity, its block and its line and column |

### Checking

| Type | Kind | Purpose |
|---|---|---|
| [`FormChecker`](Checking/FormChecker.cs) | static class | `GetProblems` and `Validate`: everything an author has to fix before a form can be bound, and `MaxCells` |
| [`IFieldChecker`](Checking/IFieldChecker.cs) | interface | What a kind of field decides about its values |
| [`FieldCheckerBase<TField>`](Checking/FieldCheckerBase.cs) | abstract class | `IsWellFormed`, `GetInvalidMessage`, `TryGetComparable` and `FormatForReading` of one kind of field |
| [`FieldCheckers`](Checking/FieldCheckers.cs) | static class | `For` finds the checker of a field's kind |
| [`PlainFieldChecker`](Checking/PlainFieldChecker.cs) | class | The checker of a kind that implies nothing, such as a text box |
| [`EmailBoxChecker`](Checking/EmailBoxChecker.cs) | class | One email address |
| [`PhoneBoxChecker`](Checking/PhoneBoxChecker.cs) | class | A phone number |
| [`UrlBoxChecker`](Checking/UrlBoxChecker.cs) | class | An absolute `http` or `https` address |
| [`NumberBoxChecker`](Checking/NumberBoxChecker.cs) | class | A number with a point as its decimal separator |
| [`TemporalFieldCheckerBase<TField>`](Checking/TemporalFieldCheckerBase.cs) | abstract class | What the date, time and date-and-time checkers share: the value formats and the format a reader sees |
| [`DateBoxChecker`](Checking/DateBoxChecker.cs) | class | A calendar date |
| [`TimeBoxChecker`](Checking/TimeBoxChecker.cs) | class | A time of day |
| [`DateTimeBoxChecker`](Checking/DateTimeBoxChecker.cs) | class | A date with a time of day |
| [`ChoiceFieldChecker`](Checking/ChoiceFieldChecker.cs) | class | One of a drop-down's or radio list's options |
| [`CheckListChecker`](Checking/CheckListChecker.cs) | class | Any number of a check list's options |
| [`CheckBoxChecker`](Checking/CheckBoxChecker.cs) | class | `1` or `0`, and `GetDisplayText`, the words of the box's convention |
| [`FileFieldChecker`](Checking/FileFieldChecker.cs) | class | The key of an uploaded file, and `GetAccept` and `GetMaxSize`, the types and size a file field accepts |
| [`SignatureBoxChecker`](Checking/SignatureBoxChecker.cs) | class | A signature: `IsDrawing`, whether an upload is a PNG that is not blank, `TryReadDrawing`, its clean copy to store or send, and `GetSignedUtc`, the moment it was signed |
| [`IRuleChecker`](Checking/IRuleChecker.cs) | interface | What a kind of rule decides |
| [`RuleCheckerBase<TRule>`](Checking/RuleCheckerBase.cs) | abstract class | `IsSatisfiedBy`, `GetDefaultMessage`, `ResolveToken` and `GetDefinitionError` of one kind of rule |
| [`RuleCheckers`](Checking/RuleCheckers.cs) | static class | `For` finds the checker of a rule's kind, and `GetMessage` writes a rule's message |
| [`LengthRuleChecker`](Checking/LengthRuleChecker.cs) | class | The number of characters |
| [`PatternRuleChecker`](Checking/PatternRuleChecker.cs) | class | A whole match of a regular expression, with `IsWholeMatch` and `MatchTimeout` |
| [`RangeRuleChecker`](Checking/RangeRuleChecker.cs) | class | A number, date or time within limits |
| [`CountRuleChecker`](Checking/CountRuleChecker.cs) | class | How many options of a check list are chosen |
| [`EqualToRuleChecker`](Checking/EqualToRuleChecker.cs) | class | The value of another field |
| [`FileRuleChecker`](Checking/FileRuleChecker.cs) | class | An upload's type and size, with `TryParseSize` and `DescribeAccept` |
| [`CustomRuleChecker`](Checking/CustomRuleChecker.cs) | class | Asks the `IFormRuleEvaluator` registered under the rule's name |

### Processing

| Type | Kind | Purpose |
|---|---|---|
| [`FormBinder`](Processing/FormBinder.cs) | class | Turns a form into a bound form, with `Bind`, `BindAsync` and `MaxRepeaterDepth` |
| [`FormBindContext`](Processing/FormBindContext.cs) | class | The values, the mode, the host's tokens and `ResolveAllSources` of a bind |
| [`FormValues`](Processing/FormValues.cs) | class | Values by field identifier, with `SplitList` and `JoinList` for a check list |
| [`FormProcessor`](Processing/FormProcessor.cs) | class | Accepts a submission of a stored form and raises `Submitted` |
| [`FormSubmitRequest`](Processing/FormSubmitRequest.cs) | class | The form's name, the values, the uploads and the host's context |
| [`FormFileUpload`](Processing/FormFileUpload.cs) | class | A file that arrives with a submission |
| [`FormSubmitResult`](Processing/FormSubmitResult.cs) | class | The stored submission or the messages for the fields that failed |
| [`FormSubmission`](Processing/FormSubmission.cs) | class | One accepted submission |
| [`FormSubmissionFile`](Processing/FormSubmissionFile.cs) | class | A file stored with a submission |
| [`IFormRenderer`](Processing/IFormRenderer.cs) | interface | What a native user interface implements to draw a bound form |

### Rules

| Type | Kind | Purpose |
|---|---|---|
| [`FormValidator`](Rules/FormValidator.cs) | class | Checks the values of a bound form on the server |
| [`FormMessages`](Rules/FormMessages.cs) | class | The default message texts and `Resolve` |
| [`FormFieldMessage`](Rules/FormFieldMessage.cs) | record | A validation message for one field |
| [`FormRuleContext`](Rules/FormRuleContext.cs) | class | The field, its value, the form and the upload a rule is checked against |
| [`IFormRuleEvaluator`](Rules/IFormRuleEvaluator.cs) | interface | A product's own check behind a custom rule |

### DataSources

| Type | Kind | Purpose |
|---|---|---|
| [`IFormDataSourceProvider`](DataSources/IFormDataSourceProvider.cs) | interface | Supplies the rows of the sources that name it as their provider |
| [`ListFormDataSourceProvider`](DataSources/ListFormDataSourceProvider.cs) | class | The `list` provider |
| [`HostFormDataSourceProvider`](DataSources/HostFormDataSourceProvider.cs) | class | The `host` provider |
| [`UrlFormDataSourceProvider`](DataSources/UrlFormDataSourceProvider.cs) | class | The `url` provider |
| [`UrlFormOptionDataSource`](DataSources/UrlFormOptionDataSource.cs) | class | The options an address returns as a JSON array, fetched with one shared `HttpClient`, with `DownloadAsync` to override. An address that cannot be reached or answers without success throws `HttpRequestException` |

### Storage

| Type | Kind | Purpose |
|---|---|---|
| [`IFormDefinitionStore`](Storage/IFormDefinitionStore.cs) | interface | A repository of forms by name, with `GetDefinitions` |
| [`IFormSubmissionStore`](Storage/IFormSubmissionStore.cs) | interface | A repository of submissions by identity, with `GetSubmissions` |
| [`MemoryFormDefinitionStore`](Storage/MemoryFormDefinitionStore.cs) | class | Forms in memory |
| [`MemoryFormSubmissionStore`](Storage/MemoryFormSubmissionStore.cs) | class | Submissions in memory |
| [`FileFormDefinitionStore`](Storage/FileFormDefinitionStore.cs) | class | Forms as `.xml` and `.json` files of a folder |
| [`FileFormSubmissionStore`](Storage/FileFormSubmissionStore.cs) | class | Submissions as JSON files of a folder |

### Model

The form's data model, in [`Model`](Model), is plain, immutable data.

| Type | Purpose |
|---|---|
| [`Form`](Model/Form.cs) | A form as its author writes it, with `GetAllBlocks`, `GetAllFields`, `HasCaptcha` and `WithCaptcha`, which adds a captcha beside the submit button for a host that asks every form for one |
| [`FormBlock`](Model/FormBlock.cs), [`FormContainer`](Model/FormContainer.cs) | The base of every block, with its `Id` and JSON `type`, and the base of a block that holds others, with its `Children` and `Themes` |
| [`FormTree`](Model/FormTree.cs) | Walks and rebuilds the blocks of a form |
| [`FormSection`](Model/FormSection.cs) (`<Section>`), [`FieldRepeater`](Model/FieldRepeater.cs), [`Success`](Model/Success.cs) | The form's containers |
| [`Field`](Model/Field.cs), [`ChoiceField`](Model/ChoiceField.cs), [`FileField`](Model/FileField.cs), [`TemporalField`](Model/TemporalField.cs) | The bases of the fields |
| `TextBox`, `EmailBox`, `PhoneBox`, `UrlBox`, `NumberBox`, `HiddenField`, `DateBox`, `TimeBox`, `DateTimeBox`, `CheckBox`, `DropDownList`, `RadioList`, `CheckList`, `PhotoBox`, `VideoBox`, `AttachmentBox`, `SignatureBox` | The fields, one file each, named after the class |
| [`CaptchaBlock`](Model/CaptchaBlock.cs) | The host's captcha, written as the element `Captcha`, which may name the submit button it stands beside |
| [`Option`](Model/Option.cs), [`DataSource`](Model/DataSource.cs), [`ValidationRules`](Model/ValidationRules.cs), [`Submit`](Model/Submit.cs) | An option or row, a data source declaration, a shared rule set and the submit options |
| [`Label`](Model/Label.cs), [`HtmlBox`](Model/HtmlBox.cs) | The older text and link blocks, which reading turns into paragraphs |
| [`Rule`](Model/Rules/Rule.cs) and `LengthRule`, `PatternRule`, `RangeRule`, `CountRule`, `EqualToRule`, `FileRule`, `CustomRule` in [`Rules`](Model/Rules) | The validation rules |
| `FormMode`, `FormDisplayPolicy`, `FormDataSourceResolve`, `FormCheckBoxDisplayConvention` | The enumerations |

The text and pictures a form shows, in [`Model/Content`](Model/Content), are the form model's own records, named after their elements.

| Type | Purpose |
|---|---|
| [`FormTextBlock`](Model/Content/FormTextBlock.cs) | The base of a block of text, with its `Content` of strings and inline elements and its `Color` |
| [`FormParagraph`](Model/Content/FormParagraph.cs), [`FormHeading`](Model/Content/FormHeading.cs), [`FormQuote`](Model/Content/FormQuote.cs), [`FormListItem`](Model/Content/FormListItem.cs) | `<Paragraph>`, `<Heading>`, `<Quote>` and `<ListItem>` |
| [`FormBulletedList`](Model/Content/FormBulletedList.cs), [`FormNumberedList`](Model/Content/FormNumberedList.cs) | `<BulletedList>` and `<NumberedList>` with their items |
| [`FormDivider`](Model/Content/FormDivider.cs) | `<Divider>` |
| [`FormImage`](Model/Content/FormImage.cs) | `<Image>`, with its address, text, size, alignment and caption |
| [`FormColumns`](Model/Content/FormColumns.cs), [`FormColumn`](Model/Content/FormColumn.cs) | `<Columns>`, a row of up to twelve cells, and `<Column>`, a cell with an optional `width` |
| [`FormRichText`](Model/Content/FormRichText.cs) | Text with inline elements in an element of its own, such as a picture's caption |
| [`FormInline`](Model/Content/FormInline.cs), [`FormInlineContainer`](Model/Content/FormInlineContainer.cs) | The base of an inline element and of one that holds text |
| `FormBold`, `FormItalic`, `FormUnderline`, `FormStrikethrough`, `FormCode`, `FormHighlight`, `FormLink`, `FormBreak` | The inline elements `<Bold>`, `<Italic>`, `<Underline>`, `<Strikethrough>`, `<Code>`, `<Highlight>`, `<Link>` and `<Break>` |
| [`FormContentJsonConverter`](Model/Content/FormContentJsonConverter.cs) | Reads and writes one item of a form's text in JSON, a string or an inline object |
| `FormColor`, `FormImageAlignment`, `FormImageSpan`, `FormImageProvider` | The enumerations of the content |

### Drawing (Visual Renderer)

These live in [`Sphere10.Framework.Web.VisualRenderer/Forms`](../../Sphere10.Framework.Web.VisualRenderer/Forms), namespace `Sphere10.Framework.Web.VisualRenderer.Forms`.

| Type | Purpose |
|---|---|
| [`FormPreparer`](../../Sphere10.Framework.Web.VisualRenderer/Forms/FormPreparer.cs) | Binds a form and builds the `FormView` the renderer draws, and is the `IVisualNodePreparer` of `EmbeddedForm` |
| [`FormViewOptions`](../../Sphere10.Framework.Web.VisualRenderer/Forms/FormViewOptions.cs) | What only the host knows: the action, the source and file addresses, a submission's files and errors, the captcha and the receiver's state |
| [`FormContentMapper`](../../Sphere10.Framework.Web.VisualRenderer/Forms/FormContentMapper.cs) | Maps the form's content blocks and inline elements to the renderer's visual blocks, with a virtual map for each kind |
| [`FormContentWriter`](../../Sphere10.Framework.Web.VisualRenderer/Forms/FormContentWriter.cs) | Fills the `{Field}` tokens of a success message or other content from the answers and writes it as HTML or text |
| [`EmbeddedForm`](../../Sphere10.Framework.Web.VisualRenderer/Forms/EmbeddedForm.cs) | The `<Form>` element of page markup: a block that holds a `Form`, read and written by `FormMarkup`, with the form's problems placed in the page |
| [`FormRenderingServicesExtensions`](../../Sphere10.Framework.Web.VisualRenderer/Forms/FormRenderingServicesExtensions.cs) | `AddFormServices`, `AddFormProcessor`, `UseFormServices` and `UseFormProcessor` |
| [`View`](../../Sphere10.Framework.Web.VisualRenderer/Forms/View) | `FormView` and its parts, which `FormPreparer` builds and the renderers draw |

## Controls

Every block takes `id`. Sections, repeaters and fields also take `display` (`always`, `hidden` or `hiddenWhenEmpty`). Every field also takes `label`, `required`, `value`, `placeholder`, `help`, `validation`, `requiredMessage` and `invalidMessage`, and may hold rules. A field's value is always text in one invariant format, whatever drew the form.

| Element | JSON `type` | Own attributes | Value |
|---|---|---|---|
| `Section` | `section` | `title`, `description` | Container. A section may hold sections |
| `FieldRepeater` | `fieldRepeater` | `dataSource` | Container. A template repeated for every row of a data source |
| `Columns` | `columns` | | Container. One row of up to twelve cells that sit side by side on a wide page and stack on a narrow one. A block in it that is not a `Column` is a cell of its own |
| `Column` | `column` | `width` | Container. A cell of a row that holds several blocks or has a relative width |
| `Paragraph`, `Heading`, `Quote`, `BulletedList`, `NumberedList` with `ListItem`, `Divider` | `paragraph`, `heading`, `quote`, `bulletedList`, `numberedList`, `listItem`, `divider` | Their own, such as `level` on a heading and `start` on a numbered list | None. Static text with inline elements |
| `Image` | `image` | `url`, `alt` | None |
| `TextBox` | `textBox` | `multiline` | Any text |
| `EmailBox` | `emailBox` | | One email address |
| `PhoneBox` | `phoneBox` | | Digits, spaces, brackets, dots and hyphens with an optional leading plus |
| `UrlBox` | `urlBox` | | An absolute `http` or `https` address |
| `NumberBox` | `numberBox` | | A number with a point as its decimal separator |
| `HiddenField` | `hiddenField` | | Any text, supplied by the page or the host |
| `DateBox` | `dateBox` | `format` | `yyyy-MM-dd` |
| `TimeBox` | `timeBox` | `format` | `HH:mm` or `HH:mm:ss` |
| `DateTimeBox` | `dateTimeBox` | `format` | `yyyy-MM-ddTHH:mm` or `yyyy-MM-ddTHH:mm:ss` |
| `CheckBox` | `checkBox` | `convention` | `1` when ticked, `0` or nothing when not. A required check box has to be ticked |
| `DropDownList` | `dropDownList` | `dataSource`, options | The value of one option |
| `RadioList` | `radioList` | `dataSource`, options | The value of one option |
| `CheckList` | `checkList` | `dataSource`, options | The values of the chosen options, one per line (`FormValues.JoinList` and `SplitList`) |
| `PhotoBox` | `photoBox` | `accept`, `maxSize` | The key of the uploaded file. Accepts `image/*` unless `accept` says otherwise |
| `VideoBox` | `videoBox` | `accept`, `maxSize` | The key of the uploaded file. Accepts `video/*` unless `accept` says otherwise |
| `AttachmentBox` | `attachmentBox` | `accept`, `maxSize` | The key of the uploaded file |
| `SignatureBox` | `signatureBox` | `maxSize`, `placeholder` | The key of the stored drawing. The page posts the drawing as a PNG file and, as the value, the moment it was finished |
| `Captcha` | `captcha` | `submit` | None. The host's captcha: one whose `submit` names the form's submit button stands in the button's row, and one that names none stands where it is written. A form without one shows no captcha, and a form has at most one, outside repeaters, hidden sections and the success message |

The record of a captcha is `CaptchaBlock`, and its element is `Captcha` by its `[XmlRoot]`. The records of the section and of the text and pictures carry a `Form` prefix (`FormSection`, `FormParagraph`, `FormColumns` and the rest) and name their elements the same way, so every element keeps the name it had. The host supplies the site key or the frame address in the Visual Renderer's `FormViewOptions`, and a captcha without either draws nothing.

A container holds its blocks directly. A field holds its options directly and its rules in a `<Rules>` element. In JSON every container has a `fields` array, and a field has `options` and `rules` arrays. `<Label>` and `<HtmlBox>` read as paragraphs, as [above](#a-form-in-markup-and-in-json).

A `SignatureBox` is signed by drawing in a box with a mouse, a finger or a pen. The page posts the drawing as `signature.png`, a PNG file, under the field's `id`, and the moment the drawing was finished, in ISO 8601 universal time, as the field's value. A required signature needs a drawing. A drawing that is not a PNG, is wider than 2048 or taller than 1024 pixels (`SignatureBox.MaxWidth` and `MaxHeight`), is blank or is larger than `maxSize` (256 KB unless the field says otherwise) reads `Draw the signature again`. `SignatureBoxChecker.IsDrawing` checks an upload, reading at most 16 MB of it, and leaves it as it is. `TryReadDrawing` gives the drawing's clean copy, which keeps only the chunks that draw the image; the processor stores that copy as `signature.png` with the type `image/png`, whatever the visitor's file was called, and keeps no signature that is not a drawing. `SignatureBoxChecker.GetSignedUtc` takes the posted moment unless it is missing, unreadable, later than the moment the receiver took the signature or earlier than the moment the page was drawn (`FormSubmitRequest.DrawnUtc`, when the host knows it), and takes the moment of receipt instead, so a signature is never later than its receipt. A drawing posted without a moment, which the signature box of a drawn form never sends but another client may, is kept and dated at receipt. The processor stores the moment as the file's `FormSubmissionFile.SignedUtc`. The field takes no `accept`.

`format` is a .NET date and time format for a read-only view. `convention` names the pair of words a read-only view shows for a check box (`yesNo`, `trueFalse`, `openClosed`, `enabledDisabled`, `onOff`, `oneZero` or `activatedDeactivated`). An option written without a `value` has its text as its value.

### Display policies and modes

`FormBindContext.Mode` says what the bound form is for. In `New` and `Edit` a block marked `hidden` is left out, except that a hidden field keeps its value as a `HiddenField`, and `hiddenWhenEmpty` has no effect. In `View` a block marked `hidden` is left out, and so are a hidden field and a block marked `hiddenWhenEmpty` that holds no value anywhere inside it. The bound form carries no policies, so a renderer draws everything it is given.

## Data sources

A choice field or a repeater names a data source. A source is declared in the form's `<DataSources>` as a `DataSource` with a `provider`, or left undeclared, in which case it is a `host` source of that name.

| Provider | Rows come from | Declaration |
|---|---|---|
| `list` | The options written inside the declaration | `<DataSource name="Sizes"><Option value="s">Small</Option></DataSource>` |
| `host` | The `IDataSource<Option>` the host registered with `AddFormDataSource`, under the source's name or under `source` | `<DataSource name="Countries" />` |
| `url` | The JSON array of objects an address returns | `<DataSource name="States" provider="url" source="https://example.com/states?country={Country}" valueField="code" textField="name" resolve="load" />` |

A declaration with options and no `provider` is a `list` source. A `{FieldID}` token in a `url` source is replaced by that field's value, encoded, and the source has no rows until the field has a value. `resolve="load"` leaves a source to the page, which fetches it when it loads or when the field it depends on changes. The binder then fetches it only when `FormBindContext.ResolveAllSources` is set, which the processor does so that a submitted choice is checked against the rows. A choice field that ends up with no options at all accepts any value.

A product adds a provider under a name of its own. The provider returns a data source, so every existing data source and decorator can supply rows. Providers, sources, rule sets and evaluators are [named registrations](../IoC/README.md) of the same package.

```csharp
public class EditionsFormDataSourceProvider : IFormDataSourceProvider {

	public IDataSource<Option> CreateDataSource(DataSource declaration, FormValues values)
		=> new ListDataSource<Option>([new Option("std", "Standard"), new Option("pro", "Professional")]);
}

services.AddNamedSingleton<IFormDataSourceProvider>("editions", _ => new EditionsFormDataSourceProvider());
```

```xml
<DataSources>
  <DataSource name="Editions" provider="editions" />
</DataSources>
```

### Repeaters

A `FieldRepeater` holds a template that the binder copies once for every row of its source. In each copy the row's tokens are replaced in every `id`, field `label`, `dataSource`, and section `title` and `description`.

| Token | Replaced by |
|---|---|
| `{@}` | The row's index, from zero |
| `{Value}` | The row's value |
| `{Text}` | The row's text |
| `{Column}` | A further column of the row, from `Option.Data` |

```xml
<FieldRepeater dataSource="Trucks">
  <Section title="{Text}" description="{{{Name} Operator}}">
    <TextBox id="{Name} Operator" label="Operator of {Name}" />
    <CheckBox id="Ready{@}" label="Ready" />
  </Section>
</FieldRepeater>
```

Doubled braces write a brace, so `{{{Name} Operator}}` becomes the token `{DT01 Operator}` for the row whose `Name` is `DT01`, which the section description then resolves to that field's value. A repeater inside a template is expanded in a later pass, so its own row tokens are written with doubled braces (`{{@}}`, `{{Value}}`), and its `dataSource` may use the outer row (`Members-{Value}`). Repeaters nest up to `FormBinder.MaxRepeaterDepth` deep.

## Tokens

All replacement goes through a `StringFormatter` instance that asks only the tokens of the table below. A token nobody knows stays as it is written, and a replaced value is never read again for tokens, so text a visitor typed cannot become one. The process's own tokens, such as `{StartPath}`, `{CurrentYear}`, `{UserDataDir}` or `{ProductName}`, are not a form's tokens and stay as written too, so a form never shows where its server runs or what it is. A host that wants one of them in a default passes it in `FormBindContext.Tokens`.

| Where | Tokens |
|---|---|
| A field's default `value` | The host's tokens from `FormBindContext.Tokens`, such as `{PageUrl}` |
| A section's `description` | `{FieldID}` for a field's value (`?` when it has none) and `{SectionID}` for the description of a section inside it |
| A form's `summary` | `{FieldID}` for a submitted value. The result is stored as `FormSubmission.Summary` |
| A validation message | `{Label}` and the rule's own tokens |
| A `url` source | `{FieldID}` for a field's value |
| A repeater's template | The row tokens above |
| `<Success>`, and content written with `FormContentWriter` | `{FieldID}` for a field's answer as the form shows it when read, and whatever the host adds to the answers, such as `{FormName}` or `{PageUrl}`. The registered token resolvers are not asked |

## The success message

`<Success>` holds the blocks a visitor sees once the form is sent, with `{Field}` tokens in their text and links. It stands over `Submit message`, which stays as the one-line form, and `Submit redirect` wins over both. It may hold text and pictures, and no field, repeater or form.

The receiver fills it on the server with the Visual Renderer's `FormContentWriter`. The writer takes the bound form, maps its content to visual blocks with its `FormContentMapper`, fills each token with that field's answer as the form shows it when read (a choice by its option's text, a check box by the words of its convention, a date in its reading format) and draws the result. An answer always goes in as text, so what a visitor typed is never read as markup, and in a link it is escaped as a part of the address. A token that names no answer stays as written. The registered token resolvers are never asked, because the content is often written by strangers, who must not read the host's values, such as its folders, through a token like `{StartPath}`.

```csharp
var writer = provider.GetRequiredService<FormContentWriter>();
var bound = await binder.BindAsync(definition, new FormBindContext { Values = values });
var successHtml = writer.WriteSuccessHtml(bound);   // null when the form has no <Success>
var successText = writer.WriteSuccessText(bound);
```

A web receiver returns the HTML as `successHtml` in its reply, and the forms runtime puts it into the form's success panel in place of the one-line message.

The same writer draws any content that speaks of a submission, such as the body of the email a submission sends. That content is page markup without a root, read with `VisualMarkupOptions.Safe` into an implicit page, and its HTML and text parts are both drawn from it. Table cells, list items, captions and media addresses are filled too. A host adds its own tokens to the answers before it writes. The writer takes a form's own content (`FormBlock`) and visual content (`Block`) alike.

```csharp
var body = VisualMarkup.Read("""
	<Heading level="2">New enquiry from {FirstName}</Heading>
	<Table header="Column">
	  <TableRow><TableCell>Email</TableCell><TableCell>{Email}</TableCell></TableRow>
	</Table>
	<Paragraph>Sent from {PageUrl}</Paragraph>
	""", VisualMarkupOptions.Safe);
var answers = writer.GetAnswers(bound).ToDictionary(pair => pair.Key, pair => pair.Value);
answers["PageUrl"] = "https://example.com/contact";
var content = ((Page)body.Root).Children;
var html = writer.WriteHtml(content, answers);
var text = writer.WriteText(content, answers);
```

`Fill` returns the filled blocks without drawing them, and `DrawHtml` and `DrawText` draw blocks that are already filled, for a host that puts blocks of its own among them. `GetAnswers`, `GetAnswer`, `FillText` and the renderer factories are virtual.

## Validation

Rules are declared with the form and enforced twice. `FormValidator` decides on the server, and the bound form carries the same rules with their parameters and resolved messages, so a page applies them in the browser before it submits. A field yields at most one message, from the first check that fails. `required` comes first, then what the kind of field implies (an email address, a number, a date, one of the options), then the field's rules in order.

| Element | JSON `type` | Attributes | Checks |
|---|---|---|---|
| `Length` | `length` | `min`, `max` | The number of characters, counting a line break once |
| `Pattern` | `pattern` | `value` | The whole value against a regular expression, in the subset .NET and JavaScript share. It has to carry a `message` |
| `Range` | `range` | `min`, `max` | A number, date, time or date and time against limits written in the field's own format |
| `Count` | `count` | `min`, `max` | How many options of a check list are chosen. It is checked for an empty list too |
| `EqualTo` | `equalTo` | `field` | The value against the value of another field |
| `File` | `file` | `accept`, `maxSize` | An upload's type (`.pdf`, `image/*` or `image/png`) and size (`500KB`, `5MB`, `1.5GB`) |
| `Custom` | `custom` | `name`, `argument` | Whatever the `IFormRuleEvaluator` registered under `name` decides. The server alone applies it |

A pattern is matched for at most `PatternRuleChecker.MatchTimeout`, which is 250 milliseconds. Some patterns take time that grows without bound on some values, and a match that runs out of time fails the value like any other mismatch, so a costly pattern cannot hold up a submission. The phone number check runs under the same limit, and `PatternRuleChecker.IsWholeMatch` is the check both use.

Every rule takes a `message` of its own. A rule is written inside a field, or once in a named set that fields refer to by their `validation` attribute. A field may name several sets, separated by spaces. Its shared rules are checked before its own. A `<ValidationRules>` set stands directly under `<Form>`.

```xml
<Form name="membership">
  <ValidationRules name="PersonName">
    <Length min="2" max="80" />
    <Pattern value="^[A-Za-z '\-]+$" message="{Label} may contain letters, spaces, hyphens and apostrophes only" />
  </ValidationRules>
  <Section title="About you">
    <TextBox id="FirstName" label="First name" required="true" validation="PersonName" />
    <TextBox id="Nickname" label="Nickname" validation="PersonName">
      <Rules>
        <Length max="20" />
      </Rules>
    </TextBox>
  </Section>
</Form>
```

A host shares a set between all its forms by registering it. A form's own set wins over a host's set of the same name.

```csharp
services.AddFormValidationRules(new ValidationRules {
	Name = "Postcode",
	Rules = [new PatternRule { Value = @"\d{4}", Message = "{Label} must be four digits" }]
});
```

A check that no declarative rule covers is a custom rule, decided by an evaluator the host registers under the rule's name.

```csharp
public class CompanyDomainEvaluator : IFormRuleEvaluator {

	public bool IsSatisfiedBy(CustomRule rule, FormRuleContext context) => context.Value.EndsWith("@" + rule.Argument);
}

services.AddNamedSingleton<IFormRuleEvaluator>("company-domain", _ => new CompanyDomainEvaluator());
```

```xml
<EmailBox id="Email" label="Email">
  <Rules>
    <Custom name="company-domain" argument="example.com" message="Use your company address" />
  </Rules>
</EmailBox>
```

What a kind of field accepts and what a kind of rule checks is decided by its checker (`FieldCheckers.For`, `RuleCheckers.For`), not by the validator, so a new kind of field or rule brings its own checker.

### Messages

A message is the rule's own `message`, or else the host's text for that rule from `FormMessages`. A field's `requiredMessage` and `invalidMessage` replace the texts for `required` and for what the kind of field implies. Each text may name the field as `{Label}`, and the rule texts use `{Min}`, `{Max}`, `{Other}`, `{Accept}` and `{MaxSize}`. Limits read as a person writes them, so a date limit reads `1 January 2026` and a size reads `5 MB`.

| Check | Default text |
|---|---|
| `required` | `{Label} is required` |
| `Length` | `{Label} must be at least {Min} characters`, `{Label} must be {Max} characters or fewer`, `{Label} must be between {Min} and {Max} characters` |
| `Range` | `{Label} must be at least {Min}`, `{Label} must be no more than {Max}`, `{Label} must be between {Min} and {Max}` |
| `Count` | `{Label}: choose at least {Min}`, `{Label}: choose no more than {Max}`, `{Label}: choose between {Min} and {Max}` |
| `EqualTo` | `{Label} must match {Other}` |
| `File` | `{Label} must be {Accept}`, `{Label} must be no larger than {MaxSize}`, `{Label} must be {Accept} no larger than {MaxSize}`, with `{Accept}` written for reading, such as `an image` or `a .pdf or .docx file` |
| `Custom` | `{Label} is not valid` |
| Kind of field | `Enter a valid email address`, `Enter a valid web address`, `Enter a valid phone number`, `Enter a valid number`, `Enter a valid date`, `Enter a valid time`, `Enter a valid date and time`, `Choose one of the options`, `Upload the file again` |

`FormMessages` also holds the texts of the form itself: `NeedsAttention` above a form with failing fields, `Submitted` when the form writes no message of its own, and `SubmitFailed`. A host rewords the texts, or gives them in another language, by registering its own `FormMessages` before `AddFormDataServices` or `AddFormServices`.

```csharp
services.AddSingleton(new FormMessages { Required = "Please fill in {Label}" });
```

## Submissions and stores

`FormProcessor.SubmitAsync` returns a `FormSubmitResult` that holds the stored `FormSubmission` or one `FormFieldMessage` for each field that failed. A submission records the form's name and version, the time, the values of the form's own fields, the files kept for it, what the host knew about it (`FormSubmitRequest.Context`) and its summary. Values the form does not ask for are dropped. An upload becomes a new file of the host's `IFileStore<Guid>`, and its key becomes the value of its field. A value posted for a file field is never taken for a file.

| Store | Kept in | For |
|---|---|---|
| `MemoryFormDefinitionStore`, `MemoryFormSubmissionStore` | Memory | Tests, and a host that declares its forms in code |
| `FileFormDefinitionStore` | A folder of `.xml` and `.json` files, each named after its form. A new form is written as markup, and a changed one keeps the syntax of its file | A small host whose author edits the forms with a text editor |
| `FileFormSubmissionStore` | A folder with one JSON file for each submission | A small host with few submissions |

A product with a database implements `IFormDefinitionStore` and `IFormSubmissionStore` over it. Both are repositories, so single records are read and written through `IRepository`, and listing goes through a data source.

## Web rendering

`FormPreparer`, in the Visual Renderer, turns a bound form into a `FormView`, which `Sphere10.Framework.Web.VisualRenderer` draws on a web page with a runtime that checks it in the browser with these rules and messages, and which it draws read-only as a submission's answers. A field becomes the view of its kind. A paragraph, a picture or a row of columns among the fields becomes the renderer's block of the same kind through `FormContentMapper`, whose map of each kind a product overrides to draw it differently. See [forms in the visual renderer](../../../docs/visual-renderer/forms.md).

## Native renderers

`IFormRenderer` is the contract a native user interface implements to draw a bound form (`SetModel`) and to read back what the user entered (`GetUserInput`). The library ships no implementation.
