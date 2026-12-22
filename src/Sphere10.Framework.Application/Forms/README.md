# Forms

Forms that are declared as data. An author writes a form once, in XML or in JSON, and the module reads it into a model, binds it with values and options, validates a submission on the server and stores it. Nothing here draws a form. A renderer draws the bound model, so the same definition serves a web page and any native user interface.

The module is light. A form definition is a plain object graph, a data source is any `IDataSource<FormOption>`, a store is an `IRepository`, and a host swaps each of them by registering its own. A host that does not call `AddFormServices` carries none of it.

```mermaid
flowchart LR
    D[FormDefinition<br/>XML or JSON] --> B[FormBinder]
    S[(data sources)] --> B
    V[values and tokens] --> B
    B --> F[bound form]
    F --> R[renderer]
    F --> X[FormValidator]
    X --> P[FormProcessor]
    P --> T[(submission store<br/>and file store)]
```

## A form in XML and in JSON

The two syntaxes share one vocabulary. An XML element is a JSON object whose `type` is the element's name in camel case, and an XML attribute is the JSON property of the same name. The one exception is the attribute `datasource`, which keeps the spelling of the older definitions and is `dataSource` in JSON. A top-level section needs no `type`. `FormDefinition.Read` takes either syntax and tells them apart by the first character.

```xml
<?xml version="1.0" encoding="utf-8"?>
<Form name="services-enquiry">
  <Title>Services Enquiry</Title>
  <DataSource name="Countries" />
  <Section title="About you">
    <Fields>
      <Columns>
        <TextBox id="FirstName" label="First name" required="true" />
        <TextBox id="LastName" label="Last name" required="true" />
      </Columns>
      <Columns>
        <PhoneBox id="Phone" label="Phone number" required="true" />
        <EmailBox id="Email" label="Email" required="true" />
      </Columns>
      <DropDownList id="Country" label="Country" required="true" datasource="Countries" />
    </Fields>
  </Section>
  <Section title="Your project">
    <Fields>
      <DropDownList id="Budget" label="Estimated Budget" required="true">
        <Option value="under-10k">Under $10,000</Option>
        <Option value="10k-50k">$10,000 to $50,000</Option>
        <Option value="over-50k">Over $50,000</Option>
      </DropDownList>
      <TextBox id="Question" label="Your question" multiline="true" required="true" />
      <HiddenField id="Page" value="{PageUrl}" />
    </Fields>
  </Section>
  <Submit text="Submit" message="Thank you. We will be in touch." />
</Form>
```

The same form in JSON:

```json
{
  "name": "services-enquiry",
  "title": "Services Enquiry",
  "dataSources": [ { "name": "Countries" } ],
  "sections": [
    { "title": "About you", "fields": [
      { "type": "columns", "fields": [
        { "type": "textBox", "id": "FirstName", "label": "First name", "required": true },
        { "type": "textBox", "id": "LastName", "label": "Last name", "required": true } ] },
      { "type": "columns", "fields": [
        { "type": "phoneBox", "id": "Phone", "label": "Phone number", "required": true },
        { "type": "emailBox", "id": "Email", "label": "Email", "required": true } ] },
      { "type": "dropDownList", "id": "Country", "label": "Country", "required": true, "dataSource": "Countries" } ] },
    { "title": "Your project", "fields": [
      { "type": "dropDownList", "id": "Budget", "label": "Estimated Budget", "required": true, "options": [
        { "value": "under-10k", "text": "Under $10,000" },
        { "value": "10k-50k", "text": "$10,000 to $50,000" },
        { "value": "over-50k", "text": "Over $50,000" } ] },
      { "type": "textBox", "id": "Question", "label": "Your question", "multiline": true, "required": true },
      { "type": "hiddenField", "id": "Page", "value": "{PageUrl}" } ] }
  ],
  "submit": { "text": "Submit", "message": "Thank you. We will be in touch." }
}
```

[form-definition.schema.json](form-definition.schema.json) is the JSON Schema of the JSON syntax, for an editor that completes and checks a definition while it is written. XML reading is lenient, so an element or attribute the module does not know is ignored. `FormDefinition.Validate` names what an author has to fix, such as a field without an `id`, an `id` used twice, a row of more than twelve cells or a pattern rule without a message.

### Checking what an author typed

`FormDefinition.Inspect` takes the text of a definition, in either syntax, and returns the definition with every problem and its place in that text. It never throws for text it cannot read, so an editor calls it on every change and lists what it returns.

```csharp
var inspection = FormDefinition.Inspect(text);
foreach (var problem in inspection.Problems)
	Console.WriteLine($"{problem.Severity} at line {problem.Line}, column {problem.Column} ({problem.ControlID}): {problem.Message}");
if (!inspection.HasErrors)
	Console.WriteLine($"{inspection.Definition.Name} can be bound");
```

`FormDefinitionInspection.Definition` is null when the text could not be read, and `HasErrors` says whether any problem is an error. A `FormDefinitionProblem` holds the following.

| Member | Meaning |
|---|---|
| `Severity` | `LogLevel.Error` for a definition that cannot be read or bound, `LogLevel.Warning` for something in the text that is not read |
| `Message` | The problem in words an author can act on |
| `ControlID` | The `id` of the control it concerns, or the name of the data source or the set of validation rules. A problem with a rule names the field or the set that holds the rule. Null when it concerns none of these |
| `Line`, `Column` | The place in the text as it was typed, counted from one, or zero when it is not known. An element or a JSON object is placed at its opening bracket, and an attribute or a JSON property at its name |

What is reported depends on what was found.

| Found | Reported as |
|---|---|
| XML that is not well formed, or that holds a document type declaration | One error where the parser stopped, and no definition |
| A value that cannot be read, such as `required="maybe"`, or a root element other than `Form` | One error where the reader stopped, and no definition |
| A mistake `Validate` names | An error at the line of the control, the rule or the declaration to fix. A duplicate `id` or name stands at the second use |
| An element or an attribute the vocabulary does not know | A warning at its own line |
| A single element written twice, such as a second `Title`, or a second `Fields` or `Rules` list | A warning at the one that is not read |
| Text in an element that reads none | A warning at the text |
| JSON that cannot be read, or an object whose `type` is missing or not known | One error where the reader stopped, and no definition |
| A JSON property the vocabulary does not know | A warning at its name |
| A JSON property written twice | A warning at the one that is not read, which is the first |
| Text after the end of a JSON definition | A warning at the text |

An unknown control is a warning in XML, whose reader passes over it, and an error in JSON, whose reader cannot tell what to create. An attribute in a namespace, such as a schema location, is left alone.

`FormDefinition.GetProblems` gives the same errors for a definition that is already an object, each with its `ControlID` and without a place, and `Validate` returns their messages as a `Result`. Text from a source that is not trusted goes through `Inspect`, which refuses a document type declaration and with it any entity a document could declare.

The `submit` options name the button, the message shown once a submission is accepted and an address to go to instead. `keepDraft` asks a web page to keep the visitor's answers in the browser until the form is sent. `FormDefinition.GetHash` is the SHA-256 of the definition's JSON, which a page posts with its answers so that a host can tell which edition of a form they were given against.

## Using it

`AddFormServices` registers what reading, binding, checking and drawing a form need, which are the messages, the binder, the validator and the `list`, `host` and `url` providers. It asks the host for nothing. A host that also accepts submissions registers its stores and calls `AddFormProcessor` instead, which registers the same and the shared `FormProcessor`.

```csharp
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework;
using Sphere10.Framework.Application;
using Sphere10.Framework.Data;

var services = new ServiceCollection();
services.AddSingleton<IFormDefinitionStore>(new FileFormDefinitionStore("forms"));
services.AddSingleton<IFormSubmissionStore>(new FileFormSubmissionStore("submissions"));
services.AddSingleton<IFileStore<Guid>>(new GuidFileStore("uploads"));
services.AddFormDataSource("Countries", _ => new ListDataSource<FormOption>([new FormOption("au", "Australia"), new FormOption("nz", "New Zealand")]));
services.AddFormProcessor();
using var provider = services.BuildServiceProvider();
```

A host built with `Sphere10FrameworkBuilder` calls `UseFormServices()` or `UseFormProcessor()` on the builder instead. Each registration is made with `TryAdd`, so a service the host registered first is kept, its own `FormProcessor` subclass included. A host that only draws forms, or that keeps its submissions in some other way, calls `AddFormServices` and has no processor, so a container that checks its registrations when it is built is never asked for a store the host does not have.

To draw a form, bind its definition and give the result to a renderer. The bound form is a `FormDefinition` of its own that needs nothing further. Its repeaters are expanded, its choice fields hold their options, its fields hold their values and rules, and every message is written out.

```csharp
var definitions = provider.GetRequiredService<IFormDefinitionStore>();
if (!definitions.TryGet("services-enquiry", out var definition))
	throw new InvalidOperationException("The form is not in the store");

var binder = provider.GetRequiredService<FormBinder>();
var context = new FormBindContext { Tokens = { ["PageUrl"] = "https://example.com/contact" } };
var form = await binder.BindAsync(definition, context);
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

## Controls

Every control takes `id` and `display` (`always`, `hidden` or `hiddenWhenEmpty`). Every field also takes `label`, `required`, `value`, `placeholder`, `help`, `validation`, `requiredMessage` and `invalidMessage`, and may hold rules. A field's value is always text in one invariant format, whatever drew the form.

| XML element | JSON `type` | Own attributes | Value |
|---|---|---|---|
| `Section` | `section` | `title`, `description` | Container. A section may hold sections |
| `Columns` | `columns` | | Container. One row of up to twelve cells that sit side by side on a wide page and stack on a narrow one |
| `Column` | `column` | `width` | Container. A cell of a row that holds several controls or has a relative width |
| `FieldRepeater` | `fieldRepeater` | `datasource` | Container. A template repeated for every row of a data source |
| `Label` | `label` | text content (`text` in JSON) | None |
| `Image` | `image` | `url`, `file`, `alt` | None |
| `HtmlBox` | `htmlBox` | `text`, `url` | None. A link |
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
| `DropDownList` | `dropDownList` | `datasource`, options | The value of one option |
| `RadioList` | `radioList` | `datasource`, options | The value of one option |
| `CheckList` | `checkList` | `datasource`, options | The values of the chosen options, one per line (`FormValues.JoinList` and `SplitList`) |
| `PhotoBox` | `photoBox` | `accept`, `maxSize` | The key of the uploaded file. Accepts `image/*` unless `accept` says otherwise |
| `VideoBox` | `videoBox` | `accept`, `maxSize` | The key of the uploaded file. Accepts `video/*` unless `accept` says otherwise |
| `AttachmentBox` | `attachmentBox` | `accept`, `maxSize` | The key of the uploaded file |

In XML a `Section` and a `FieldRepeater` hold their controls in a `Fields` element, while `Columns` and `Column` hold theirs directly. A field holds its options directly and its rules in a `Rules` element. In JSON every container has a `fields` array, and a field has `options` and `rules` arrays.

`format` is a .NET date and time format for a read-only view. `convention` names the pair of words a read-only view shows for a check box (`yesNo`, `trueFalse`, `openClosed`, `enabledDisabled`, `onOff`, `oneZero` or `activatedDeactivated`). An option written without a `value` has its text as its value.

### Display policies and modes

`FormBindContext.Mode` says what the bound form is for. In `New` and `Edit` a control marked `hidden` is left out, except that a hidden field keeps its value as a `HiddenField`, and `hiddenWhenEmpty` has no effect. In `View` a control marked `hidden` is left out, and so are a hidden field and a control marked `hiddenWhenEmpty` that holds no value anywhere inside it. The bound form carries no policies, so a renderer draws everything it is given.

## Data sources

A choice field or a repeater names a data source. A source is declared in the form as a `DataSource` with a `provider`, or left undeclared, in which case it is a `host` source of that name.

| Provider | Rows come from | Declaration |
|---|---|---|
| `list` | The options written inside the declaration | `<DataSource name="Sizes"><Option value="s">Small</Option></DataSource>` |
| `host` | The `IDataSource<FormOption>` the host registered with `AddFormDataSource`, under the source's name or under `source` | `<DataSource name="Countries" />` |
| `url` | The JSON array of objects an address returns | `<DataSource name="States" provider="url" source="https://example.com/states?country={Country}" valueField="code" textField="name" resolve="load" />` |

A declaration with options and no `provider` is a `list` source. A `{FieldID}` token in a `url` source is replaced by that field's value, encoded, and the source has no rows until the field has a value. `resolve="load"` leaves a source to the page, which fetches it when it loads or when the field it depends on changes. The binder then fetches it only when `FormBindContext.ResolveAllSources` is set, which the processor does so that a submitted choice is checked against the rows. A choice field that ends up with no options at all accepts any value.

A product adds a provider under a name of its own. The provider returns a data source, so every existing data source and decorator can supply rows.

```csharp
public class EditionsFormDataSourceProvider : IFormDataSourceProvider {

	public IDataSource<FormOption> CreateDataSource(FormDataSource declaration, FormValues values)
		=> new ListDataSource<FormOption>([new FormOption("std", "Standard"), new FormOption("pro", "Professional")]);
}

services.AddNamedSingleton<IFormDataSourceProvider>("editions", _ => new EditionsFormDataSourceProvider());
```

```xml
<DataSource name="Editions" provider="editions" />
```

### Repeaters

A `FieldRepeater` holds a template that the binder copies once for every row of its source. In each copy the row's tokens are replaced in every `id`, `label`, `datasource`, and section `title` and `description`.

| Token | Replaced by |
|---|---|
| `{@}` | The row's index, from zero |
| `{Value}` | The row's value |
| `{Text}` | The row's text |
| `{Column}` | A further column of the row, from `FormOption.Data` |

```xml
<FieldRepeater datasource="Trucks">
  <Fields>
    <Section title="{Text}" description="{{{Name} Operator}}">
      <Fields>
        <TextBox id="{Name} Operator" label="Operator of {Name}" />
        <CheckBox id="Ready{@}" label="Ready" />
      </Fields>
    </Section>
  </Fields>
</FieldRepeater>
```

Doubled braces write a brace, so `{{{Name} Operator}}` becomes the token `{DT01 Operator}` for the row whose `Name` is `DT01`, which the section description then resolves to that field's value. A repeater inside a template is expanded in a later pass, so its own row tokens are written with doubled braces (`{{@}}`, `{{Value}}`), and its `datasource` may use the outer row (`Members-{Value}`). Repeaters nest up to `FormBinder.MaxRepeaterDepth` deep.

## Tokens

All replacement goes through a `StringFormatter` instance that asks only the tokens of the table below. A token nobody knows stays as it is written, and a replaced value is never read again for tokens, so text a visitor typed cannot become one. The process's own tokens, such as `{StartPath}`, `{CurrentYear}`, `{UserDataDir}` or `{ProductName}`, are not a form's tokens and stay as written too, so a form never shows where its server runs or what it is. A host that wants one of them in a default passes it in `FormBindContext.Tokens`.

| Where | Tokens |
|---|---|
| A field's default `value` | The host's tokens from `FormBindContext.Tokens`, such as `{PageUrl}` |
| A section's `description` | `{FieldID}` for a field's value (`?` when it has none) and `{SectionID}` for the description of a section inside it |
| A form's `Summary` | `{FieldID}` for a submitted value. The result is stored as `FormSubmission.Summary` |
| A validation message | `{Label}` and the rule's own tokens |
| A `url` source | `{FieldID}` for a field's value |
| A repeater's template | The row tokens above |

## Validation

Rules are declared with the form and enforced twice. `FormValidator` decides on the server, and the bound form carries the same rules with their parameters and resolved messages, so a page applies them in the browser before it submits. A field yields at most one message, from the first check that fails. `required` comes first, then what the kind of field implies (an email address, a number, a date, one of the options), then the field's rules in order.

| XML element | JSON `type` | Attributes | Checks |
|---|---|---|---|
| `Length` | `length` | `min`, `max` | The number of characters, counting a line break once |
| `Pattern` | `pattern` | `value` | The whole value against a regular expression, in the subset .NET and JavaScript share. It has to carry a `message` |
| `Range` | `range` | `min`, `max` | A number, date, time or date and time against limits written in the field's own format |
| `Count` | `count` | `min`, `max` | How many options of a check list are chosen. It is checked for an empty list too |
| `EqualTo` | `equalTo` | `field` | The value against the value of another field |
| `File` | `file` | `accept`, `maxSize` | An upload's type (`.pdf`, `image/*` or `image/png`) and size (`500KB`, `5MB`, `1.5GB`) |
| `Custom` | `custom` | `name`, `argument` | Whatever the `IFormRuleEvaluator` registered under `name` decides. The server alone applies it |

A pattern is matched for at most `FormPatternRule.MatchTimeout`, which is 250 milliseconds. Some patterns take time that grows without bound on some values, and a match that runs out of time fails the value like any other mismatch, so a costly pattern cannot hold up a submission. The phone number check runs under the same limit, and `FormPatternRule.IsWholeMatch` is the check both use.

Every rule takes a `message` of its own. A rule is written inside a field, or once in a named set that fields refer to by their `validation` attribute. A field may name several sets, separated by spaces. Its shared rules are checked before its own.

```xml
<Form name="membership">
  <ValidationRules name="PersonName">
    <Length min="2" max="80" />
    <Pattern value="^[A-Za-z '\-]+$" message="{Label} may contain letters, spaces, hyphens and apostrophes only" />
  </ValidationRules>
  <Section title="About you">
    <Fields>
      <TextBox id="FirstName" label="First name" required="true" validation="PersonName" />
      <TextBox id="Nickname" label="Nickname" validation="PersonName">
        <Rules>
          <Length max="20" />
        </Rules>
      </TextBox>
    </Fields>
  </Section>
</Form>
```

A host shares a set between all its forms by registering it. A form's own set wins over a host's set of the same name.

```csharp
services.AddFormValidationRules(new FormValidationRules {
	Name = "Postcode",
	Rules = [new FormPatternRule { Value = @"\d{4}", Message = "{Label} must be four digits" }]
});
```

A check that no declarative rule covers is a custom rule, decided by an evaluator the host registers under the rule's name.

```csharp
public class CompanyDomainEvaluator : IFormRuleEvaluator {

	public bool IsSatisfiedBy(FormCustomRule rule, FormRuleContext context) => context.Value.EndsWith("@" + rule.Argument);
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

A host rewords the texts, or gives them in another language, by registering its own `FormMessages` before `AddFormServices`.

```csharp
services.AddSingleton(new FormMessages { Required = "Please fill in {Label}" });
```

## Submissions and stores

`FormProcessor.SubmitAsync` returns a `FormSubmitResult` that holds the stored `FormSubmission` or one `FormFieldMessage` for each field that failed. A submission records the form's name and version, the time, the values of the form's own fields, the files kept for it, what the host knew about it (`FormSubmitRequest.Context`) and its summary. Values the form does not ask for are dropped. An upload becomes a new file of the host's `IFileStore<Guid>`, and its key becomes the value of its field. A value posted for a file field is never taken for a file.

| Store | Kept in | For |
|---|---|---|
| `MemoryFormDefinitionStore`, `MemoryFormSubmissionStore` | Memory | Tests, and a host that declares its forms in code |
| `FileFormDefinitionStore` | A folder of `.xml` and `.json` files, each named after its form | A small host whose author edits the forms with a text editor |
| `FileFormSubmissionStore` | A folder with one JSON file for each submission | A small host with few submissions |

A product with a database implements `IFormDefinitionStore` and `IFormSubmissionStore` over it. Both are repositories, so single records are read and written through `IRepository`, and listing goes through a data source.

## Web rendering

`Sphere10.Framework.Web.VisualRenderer` draws a bound form on a web page, checks it in the browser with these rules and messages, and draws a submission's answers. See [forms in the visual renderer](../../../docs/visual-renderer/forms.md).

## Native renderers

`IFormRenderer` is the contract a native user interface implements to draw a bound form (`SetModel`) and to read back what the user entered (`GetUserInput`). The module ships no implementation.

## Contents

### Root

| Type | Kind | Purpose |
|---|---|---|
| [`FormServicesExtensions`](FormServicesExtensions.cs) | static class | `UseFormServices`, `UseFormProcessor`, `AddFormServices`, `AddFormProcessor`, `AddFormDataSource` and `AddFormValidationRules` |
| [form-definition.schema.json](form-definition.schema.json) | JSON Schema | The JSON syntax of a definition, for editors |

### Model

| Type | Kind | Purpose |
|---|---|---|
| [`FormDefinition`](Model/FormDefinition.cs) | class | A form as its author writes it, with `Read`, `ReadXml`, `ReadJson`, `Inspect`, `WriteXml`, `WriteJson`, `GetAllControls`, `GetAllFields`, `Validate`, `GetProblems` and `GetHash` |
| [`FormDefinitionInspection`](Model/FormDefinitionInspection.cs) | record | What `Inspect` found in a text, which is the definition and its problems |
| [`FormDefinitionProblem`](Model/FormDefinitionProblem.cs) | record | Something to fix or look at in a definition, with its severity, its control and its line and column |
| [`FormControl`](Model/FormControl.cs) | abstract class | Anything a section holds, with `ID`, `DisplayPolicy` and `SelfAndDescendants` |
| [`FormField`](Model/FormField.cs) | abstract class | A control that holds a value, with its label, messages and rules |
| [`IFormContainer`](Model/IFormContainer.cs) | interface | A control that holds other controls |
| [`FormSection`](Model/FormSection.cs) | class | A titled group of controls |
| [`FormColumns`](Model/FormColumns.cs) | class | A row of cells that sit side by side on a wide page |
| [`FormColumn`](Model/FormColumn.cs) | class | A cell of a row that holds several controls or has a width |
| [`FormFieldRepeater`](Model/FormFieldRepeater.cs) | class | A template repeated for every row of a data source |
| [`FormLabel`](Model/FormLabel.cs) | class | A line of static text |
| [`FormImage`](Model/FormImage.cs) | class | A static picture from an address or the host's file store |
| [`FormHtmlLink`](Model/FormHtmlLink.cs) | class | A static link, written as `HtmlBox` |
| [`FormTextBox`](Model/FormTextBox.cs) | class | Free text on one line or several |
| [`FormEmailBox`](Model/FormEmailBox.cs) | class | One email address |
| [`FormPhoneBox`](Model/FormPhoneBox.cs) | class | A phone number |
| [`FormUrlBox`](Model/FormUrlBox.cs) | class | An absolute web address |
| [`FormNumberBox`](Model/FormNumberBox.cs) | class | One number |
| [`FormHiddenField`](Model/FormHiddenField.cs) | class | A value the visitor never sees |
| [`FormTemporalField`](Model/FormTemporalField.cs) | abstract class | What the date, time and date-and-time fields share |
| [`FormDateBox`](Model/FormDateBox.cs) | class | A calendar date |
| [`FormTimeBox`](Model/FormTimeBox.cs) | class | A time of day |
| [`FormDateTimeBox`](Model/FormDateTimeBox.cs) | class | A date with a time of day |
| [`FormCheckBox`](Model/FormCheckBox.cs) | class | A single yes or no |
| [`FormChoiceField`](Model/FormChoiceField.cs) | abstract class | What the drop-down, the radio list and the check list share |
| [`FormDropDownList`](Model/FormDropDownList.cs) | class | One of its options, as a list that drops down |
| [`FormRadioList`](Model/FormRadioList.cs) | class | One of its options, as radio buttons |
| [`FormCheckList`](Model/FormCheckList.cs) | class | Any number of its options, as check boxes |
| [`FormFileField`](Model/FormFileField.cs) | abstract class | What the photo, video and attachment fields share |
| [`FormPhotoBox`](Model/FormPhotoBox.cs) | class | One picture |
| [`FormVideoBox`](Model/FormVideoBox.cs) | class | One video |
| [`FormAttachmentBox`](Model/FormAttachmentBox.cs) | class | One file of any kind |
| [`FormOption`](Model/FormOption.cs) | class | One choice of a list and one row of a data source, with further columns in `Data` |
| [`FormDataSource`](Model/FormDataSource.cs) | class | The declaration of where the rows of a named option list come from |
| [`FormSubmitOptions`](Model/FormSubmitOptions.cs) | class | The submit button's text, the message afterwards, an address to go to and whether a page keeps a draft |
| [`FormDisplayPolicy`](Model/FormDisplayPolicy.cs) | enum | `Always`, `Hidden` or `HiddenWhenEmpty` |
| [`FormCheckBoxDisplayConvention`](Model/FormCheckBoxDisplayConvention.cs) | enum | The pair of words a read-only view shows for a check box |
| [`FormDataSourceResolve`](Model/FormDataSourceResolve.cs) | enum | `Render` when the binder fetches a source, `Load` when the page does |
| [`FormMode`](Model/FormMode.cs) | enum | `New`, `Edit` or `View` |

### Rules

| Type | Kind | Purpose |
|---|---|---|
| [`FormRule`](Rules/FormRule.cs) | abstract class | A declarative check on a field's value, with an optional message |
| [`FormLengthRule`](Rules/FormLengthRule.cs) | class | Limits the number of characters |
| [`FormPatternRule`](Rules/FormPatternRule.cs) | class | Requires the whole value to match a regular expression, within `MatchTimeout` |
| [`FormRangeRule`](Rules/FormRangeRule.cs) | class | Limits a number, date or time to a range |
| [`FormCountRule`](Rules/FormCountRule.cs) | class | Limits how many options of a check list are chosen |
| [`FormEqualToRule`](Rules/FormEqualToRule.cs) | class | Requires the value of another field |
| [`FormFileRule`](Rules/FormFileRule.cs) | class | Limits an upload by type and size, with `TryParseSize` |
| [`FormCustomRule`](Rules/FormCustomRule.cs) | class | A rule decided by a named `IFormRuleEvaluator` |
| [`IFormRuleEvaluator`](Rules/IFormRuleEvaluator.cs) | interface | A product's own check behind a custom rule |
| [`FormValidationRules`](Rules/FormValidationRules.cs) | class | A named set of rules that fields share |
| [`FormRuleContext`](Rules/FormRuleContext.cs) | class | The field, its value, the form and the upload a rule is checked against |
| [`FormMessages`](Rules/FormMessages.cs) | class | The default message texts and `Resolve` |
| [`FormFieldMessage`](Rules/FormFieldMessage.cs) | record | A validation message for one field |
| [`FormValidator`](Rules/FormValidator.cs) | class | Checks the values of a bound form on the server |

### Processing

| Type | Kind | Purpose |
|---|---|---|
| [`FormBinder`](Processing/FormBinder.cs) | class | Turns a definition into a bound form |
| [`FormBindContext`](Processing/FormBindContext.cs) | class | The values, the mode and the host's tokens of a bind |
| [`FormValues`](Processing/FormValues.cs) | class | Values by field identifier, with `SplitList` and `JoinList` for a check list |
| [`FormProcessor`](Processing/FormProcessor.cs) | class | Accepts a submission of a stored form and raises `Submitted` |
| [`FormSubmitRequest`](Processing/FormSubmitRequest.cs) | class | The form's name, the values, the uploads and the host's context |
| [`FormFileUpload`](Processing/FormFileUpload.cs) | class | A file that arrives with a submission |
| [`FormSubmitResult`](Processing/FormSubmitResult.cs) | class | The stored submission or the messages for the fields that failed |
| [`FormSubmission`](Processing/FormSubmission.cs) | class | One accepted submission |
| [`FormSubmissionFile`](Processing/FormSubmissionFile.cs) | class | A file stored with a submission |
| [`IFormRenderer`](Processing/IFormRenderer.cs) | interface | What a native user interface implements to draw a bound form |

### DataSources

| Type | Kind | Purpose |
|---|---|---|
| [`IFormDataSourceProvider`](DataSources/IFormDataSourceProvider.cs) | interface | Supplies the rows of the sources that name it as their provider |
| [`ListFormDataSourceProvider`](DataSources/ListFormDataSourceProvider.cs) | class | The `list` provider |
| [`HostFormDataSourceProvider`](DataSources/HostFormDataSourceProvider.cs) | class | The `host` provider |
| [`UrlFormDataSourceProvider`](DataSources/UrlFormDataSourceProvider.cs) | class | The `url` provider |
| [`UrlFormOptionDataSource`](DataSources/UrlFormOptionDataSource.cs) | class | The options an address returns as a JSON array, with `DownloadAsync` to override |

### Storage

| Type | Kind | Purpose |
|---|---|---|
| [`IFormDefinitionStore`](Storage/IFormDefinitionStore.cs) | interface | A repository of definitions by name, with `GetDefinitions` |
| [`IFormSubmissionStore`](Storage/IFormSubmissionStore.cs) | interface | A repository of submissions by identity, with `GetSubmissions` |
| [`MemoryFormDefinitionStore`](Storage/MemoryFormDefinitionStore.cs) | class | Definitions in memory |
| [`MemoryFormSubmissionStore`](Storage/MemoryFormSubmissionStore.cs) | class | Submissions in memory |
| [`FileFormDefinitionStore`](Storage/FileFormDefinitionStore.cs) | class | Definitions as `.xml` and `.json` files of a folder |
| [`FileFormSubmissionStore`](Storage/FileFormSubmissionStore.cs) | class | Submissions as JSON files of a folder |
