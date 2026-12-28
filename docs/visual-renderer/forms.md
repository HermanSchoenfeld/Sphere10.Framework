# Forms

The renderer draws a form, `<Form>` with its sections, fields and `<Success>`, whose data model is the [forms](../../src/Sphere10.Framework.Data/Forms/README.md) of `Sphere10.Framework.Data`, namespace `Sphere10.Framework.Data.Forms`. That model reads, checks and binds a form and processes its submissions, and it is distinct from the renderer's visual model even where the two look alike. The renderer's `Forms` folder, namespace `Sphere10.Framework.Web.VisualRenderer.Forms`, prepares a bound form for drawing and holds no forms processing. A visitor fills a form in on a web page, a host edits stored answers in it, and an administrator reads a submission as answers under their labels. The page checks values with the same rules and the same messages as the server, so a visitor sees a problem as soon as they leave a field, and the server still checks every submission.

```mermaid
flowchart LR
    Definition["Form<br/>markup or JSON"] --> Preparer["FormPreparer"]
    Preparer --> Binder["FormBinder<br/>(Sphere10.Framework.Data.Forms)<br/>sources, rules, messages"]
    Preparer --> Mapper["FormContentMapper<br/>text and pictures"]
    Preparer --> View["FormView"]
    Mapper --> View
    View --> Html["HtmlRenderer<br/>form, specification, runtime"]
    View --> Text["TextRenderer<br/>labels or answers"]
    Html -- "POST values" --> Service["Forms service<br/>FormProcessor, FormContentWriter"]
```

## Drawing a form

`FormPreparer` binds a form and builds its `FormView`, which is drawn like any other block. A field becomes the view of its kind, and the form's text, pictures, lists and rows of columns become the renderer's blocks through `FormContentMapper`. `AddFormServices` registers both, with the data services of the forms (`AddFormDataServices`), the `FormContentWriter` and the `VisualPagePreparer`, and `AddFormProcessor` adds the shared `FormProcessor` for a host that registers the stores.

```csharp
var services = new ServiceCollection().AddFormServices().BuildServiceProvider();
var preparer = services.GetRequiredService<FormPreparer>();
var form = FormMarkup.Read(File.ReadAllText("enquiry.xml"), FormMarkupOptions.Safe);

var view = await preparer.PrepareAsync(form, new FormBindContext(), new FormViewOptions {
	Action = "https://forms.example.com/api/forms/v1/enquiry/submissions",
	SourceUrl = "https://forms.example.com/api/forms/v1/enquiry/sources/{Name}"
});
var result = new HtmlRenderer().Render(new Page { Title = "Contact us", Children = [view] });
```

A form inside a page is the `<Form>` element of page markup, read as an `EmbeddedForm`: a block that holds the form, read and written by the form's own `FormMarkup`. `VisualMarkup.Read` reports the form's problems at their places in the page, and an element the form does not have, such as a `Callout` written inside it, is left out and reported. A form that cannot be read at all, such as one with `required="maybe"`, leaves no page: `Root` is null and the problems say why. `VisualPagePreparer` replaces each `EmbeddedForm` with its view, with the `FormBindContext` and `FormViewOptions` given in the `VisualPrepareContext`.

```csharp
var read = VisualMarkup.Read(pageMarkup, VisualMarkupOptions.Safe);
if (read.Root is not Page page)
	return read.Problems;   // the markup, or a form in it, could not be read
var context = VisualPrepareContext.Empty
	.With(new FormBindContext())
	.With(new FormViewOptions { Action = "https://forms.example.com/api/forms/v1/enquiry/submissions" });
var prepared = await services.GetRequiredService<VisualPagePreparer>().PrepareAsync(page, context);
```

`FormBindContext` chooses the mode and supplies values. `FormMode.New` draws an empty form to fill in, `FormMode.Edit` draws it with the values given, and `FormMode.View` draws the answers. `FormViewOptions` supplies what only the host knows.

| Member | Meaning |
|--------|---------|
| `Action` | The address the form posts to. Without one the form is a preview whose submit button is disabled. |
| `SourceUrl` | The address of the host's named lists, with a `{Name}` token. A list that must be fetched by the page uses it, and without it the page keeps the options it was drawn with. |
| `FileUrl` | The address of an uploaded file, with a `{Value}` token, for answers that link to their files. |
| `Files` | The files of a submission, which give a file answer its name. |
| `TimeZone` | The zone of the reader, in which answers state when a signature was signed, such as `Signed 24 Dec 2026 15:30:12 UTC+10:00`. Null states it in UTC, which is all a server can say that does not know its reader. A desktop application gives `TimeZoneInfo.Local`. |
| `Errors` | The messages of a refused submission. A message with a field goes under that field, and one without goes above the submit button. |
| `CaptchaSiteKey` | The Cloudflare Turnstile site key, when the host checks a captcha and the form is drawn on a host name the key was issued for. The form's `<Captcha>` shows it, and a form without one shows no captcha. |
| `CaptchaFrameUrl` | The address of a page of the receiver that shows the captcha, for a form drawn in the pages of other sites. The form shows that page in a frame and takes the captcha's token from it. Null shows the captcha in the page itself, and when both are given the frame is used. |
| `ReceiverState` | A text of the receiver's own that the page posts back unchanged with the values. A receiver that keeps nothing between drawing a form and reading its answers puts here what it has to know again. Visitors can read and change it, so seal it with `ItemSealer<TItem>`. |

The preparer's protected virtual methods (`BuildBlock`, `BuildContent`, `BuildSection`, `BuildColumns`, `BuildField`, `BuildChoice`, `BuildSource`, `BuildFile`, `BuildRule`, `BuildCaptcha`) let a host change how one kind of block becomes a view. `FormContentMapper` has a virtual map for each kind of content (`MapParagraph`, `MapHeading`, `MapQuote`, `MapListItem`, `MapBulletedList`, `MapNumberedList`, `MapDivider`, `MapImage`, `MapColumns`, `MapColumn`) and for inline elements (`MapInline`). A host registers its own subclass of either before `AddFormServices`. A map that returns null leaves a cell of a row or an item of a list out, and an item mapped to a block that is not a `ListItem` is left out too. `FormContentWriter` maps with the mapper in its own `Mapper` property, which a host sets when the writer is created.

### The captcha

A form shows a captcha only when it has a `<Captcha>`, the record `CaptchaBlock`, written `{ "type": "captcha" }` in JSON. The host decides how it is shown, with `CaptchaSiteKey` or `CaptchaFrameUrl`, and without either nothing is drawn. One whose `submit` names the form's `<Submit name>` stands in the button's row, after the button: the preparer puts it in `FormView.SubmitCaptcha`, and the default theme's `form.html` draws it with the `{captcha}` token inside `.ln-form-actions`. One that names no button stays among the blocks where it is written, as a `CaptchaView`. The checker refuses a second captcha, one in a repeater or a hidden section, one in the success message and one that names a button the form does not have. A linked captcha written as a cell of a row of columns leaves no empty cell behind. `Form.HasCaptcha()` says whether a form holds one, and a host whose forms service checks a captcha for every form calls `Form.WithCaptcha()` before binding: a form without one gets a captcha at the end of its last section that is not hidden (or a section of its own), naming the submit button, which is named `send` (`Form.CaptchaSubmitName`) when it has no name. The added captcha changes the form's hash, which `FormPreparer` takes from the form it is given. A host whose forms service knows a form by the hash of its definition puts that hash back in the view with `preparer.Prepare(form.WithCaptcha(), context, options) with { Hash = form.GetHash() }`.

```xml
<Section title="Your message">
  <TextBox id="Message" label="Message" multiline="true" />
  <Captcha submit="send" />
</Section>
<Submit name="send" text="Send" />
```

## The view records

A `<Form>` is markup and plain data of the form model, and what the renderer draws is the view that preparing it makes. The view records live in `Forms/View`, in the `Sphere10.Framework.Web.VisualRenderer.Forms` namespace, and are not markup.

| Type | Base | Purpose |
|------|------|---------|
| `FormView` | `Container` | The form. `Name`, `Version` and `Hash` name it, `Mode` chooses how it is drawn, `Action`, the submit text and the messages of the outcome configure the page, `SubmitCaptcha` is the captcha beside the button, and `Errors` holds messages of the whole form. |
| `CaptchaView` | `Block` | A captcha's holder, with the host's `SiteKey` or `FrameUrl`. `IsShown` says whether either is given. Only a form to fill in draws it. |
| `FormSectionView` | `Container` | A titled group of fields and blocks. |
| `FieldView` | `Block` | The base of every field: `Name`, `Label`, `Help`, `Placeholder`, `Required`, the resolved messages, `Value`, `Rules` and the server's `Error`. |
| `InputView` | `FieldView` | Text, multiline, email, phone, web address, number, date, time, date and time, or hidden, chosen by `FormInputKind`. |
| `ChoiceView` | `FieldView` | A drop-down, radio list or check list, chosen by `FormChoiceKind`, with `Options` and an optional `Source` the page fetches. |
| `CheckBoxView` | `FieldView` | One box to tick. |
| `FileView` | `FieldView` | An attachment, photo, video or signature, chosen by `FormFileKind`, with `Accept`. A signature drawn as answers also has `SignedUtc` and the `SignedZone` it is stated in. |

A form's `<Columns>` and `<Column>` (`FormColumns` and `FormColumn`) are mapped to the renderer's own `Columns` and `Column`, so a form's widths behave exactly as a page's. A `<Paragraph>`, `<Heading>`, `<Quote>`, list, `<Divider>` or `<Image>` among the fields is mapped to the renderer's block of the same kind and drawn in its place. The older `<Label>` and `<HtmlBox>` are read as paragraphs. View records can also be built by hand, without a form, for a form the host composes itself.

## What the page holds

A form to fill in is a real `<form>` that posts to its action, `multipart/form-data` when it has a file field. Each control has its native type and constraints (`required`, `minlength`, `maxlength`, `min`, `max`, `pattern`, `accept`, `inputmode`, `autocomplete`), a label tied to it, and its help and message slot named by `aria-describedby`. A radio or check list is a group named by its label.

Each field also carries `data-ln-form-spec`, a JSON specification of its kind, its required and invalid messages, its rules with their resolved messages, and the values of its options. The runtime checks values with these, so the page holds no rule or message table of its own. The form carries its name, version and the form's hash (`GetHash()` of `Sphere10.Framework.Data.Forms`, the SHA-256 of its JSON) so that the service can tell which edition of the form a submission was filled in against.

A form sent back with the server's messages shows them without any script. The failing fields are marked `is-invalid` with their message under them, and a summary at the top links to each one.

A signature to fill in is a box to draw in as with a pen, with a mouse, a finger or a pen, which keeps the shape of a signing slip at every width and stops the page scrolling under a finger. Over the box the cursor is a pen whose nib draws the line, with a crosshair where a browser cannot show the picture. The line is smooth however fast the pointer moves, and as thick as a pen presses; a mouse and a finger draw the plain line. Under the box are Redo, Finish and Type instead, which a screen reader hears with the field's label, so that several boxes on a page are told apart; typing a name draws it in the box. A drawing is not yet a signature: Finish signs it, which locks the box until Redo, keeps the moment and shows it under the box as "Signed at" in the visitor's own time and zone. Redo empties the box, finished or not, to start again. The box is a labelled group that a keyboard reaches, where Enter or Space opens the typed name, and Enter in the name finishes it, unless it only chooses what an input method is composing; Finish is in the keyboard's order only when there is something to finish, and its live words say whether the box is unsigned, not finished or signed at a moment. It holds a file input out of sight, which carries the drawing as `signature.png`, and a hidden value of the same name, which carries the moment Finish was chosen; both stay empty until then. A drawing that is not finished stops the form, whether the box is required or not, with the field's message "Press Finish to sign, or Redo to clear", its mark, its entry in the banner, which names the field ("Customer signature: Press Finish to sign, or Redo to clear"), and the focus, so that no drawing is dropped unseen; Finish clears it, and so does Redo back to an empty box, which is then what any attachment is, required or not. The signature script tells the forms runtime through the field's `data-ln-form-incomplete` attribute, whose message comes before any other check of a field and is listed in the banner after the field's label, and which any script that completes a field of its own can use. Its specification has the kind `attachment` and `signature: true`, so the forms runtime checks and posts it as it does any attachment. Drawn as answers, it shows the drawing, when the host gives its address, and "Signed" with the moment.

A form drawn as answers has no form element and no control. Each field shows its label and its answer as a person reads it. A choice shows its option text, a date reads as a date, a box reads Yes or No, and a file links to its upload. An empty answer reads "Not answered" and a hidden field is left out.

## The forms runtime

The `.forms` internal theme holds `forms.js` and `forms.css`. A page that holds a form to fill in loads them once, however many forms it holds. A page of answers does not load them. Like the Mermaid runtime, these files have no CDN address, so **a page with a form returns them as assets in both online and offline mode**. Serve each returned `RenderAsset` at its `RelativePath` beneath `RenderOptions.AssetBaseUrl`.

A page that holds a signature to fill in also loads `signature.js` and `signature.css` of the `.forms-signature` internal theme, once, and returns them as assets in the same way. The forms theme does not change, so a page without a signature is drawn exactly as before signatures existed. A host that inserts a drawn form into a page itself, where its script tags do not run, loads the signature script from the address the form names; it brings to life every signature box in the page, then or later, and is also exposed as `window.Sphere10Signatures.attach(container)`.

The runtime makes each form behave as follows.

- A field is checked when the visitor leaves it, a choice or a chosen file as soon as it is made, and a message goes as soon as its value is valid. A field compared with another is checked again when the other changes.
- On submit every field is checked. When any fails, the summary lists the failures, is announced, and the first failing field takes the focus. From then on the summary follows the fields: a field that becomes valid leaves it, one that fails again comes back in the order of the form, and the summary hides once it lists nothing. Those changes are not announced again, because each field shows its own message, and the focus stays where the visitor is.
- A list that depends on another field (`{Country}` in its source's address) is fetched again whenever that field changes, and at load when its fields already have values.
- With `keepDraft` in the form's submit options, answers are kept in the browser's storage until the form is sent, and come back when the page is opened again.
- A hidden field written as `{PageUrl}`, `{Referrer}` or `{Query:name}` takes that value from the page, and an empty hidden field takes the query parameter of its own name.
- A hidden `ln-trap` input catches simple bots. The form's captcha, where its `<Captcha>` stands, is drawn in the page with the site key, or in a frame of the receiver when it has a frame address.
- The values are posted as JSON, or as multipart with a `payload` part and one part per file, named by the field. The reply decides whether the form shows its thank-you message, follows a redirect or shows the server's messages. A reply with `successHtml` shows that HTML in the success panel in place of the message; a receiver writes it from the form's `<Success>` with `FormContentWriter.WriteSuccessHtml`, which maps the content to visual blocks with `FormContentMapper` and fills each `{Field}` token with the answer as text.

The container's `data-ln-form-state` is `ready`, `submitting`, `submitted` or `error`, for a theme to style.

The rule engine is also exposed as `window.Sphere10Forms.validate(spec, value, values, upload)` and `validateAll(specs, values, uploads)`, and as a Node module, which the tests use to run the shared validation cases of the server's validator through the script. A host that inserts a form snippet after the page loaded calls `window.Sphere10Forms.attach(container)`.

### A captcha in a frame of the receiver

A Turnstile site key works only on the host names it was issued for, so a form drawn in the pages of other sites cannot show the widget itself. With `FormViewOptions.CaptchaFrameUrl` the captcha holder carries the address as `data-frame`, and the runtime draws an `<iframe class="ln-form-captcha-frame">` of that address inside the holder instead of loading Turnstile. The address is a page of the receiver, which shows the captcha on the receiver's own host name and tells the form the token.

```js
window.parent.postMessage({ type: "ln-form-captcha", token: token, height: 70 }, "*");
```

| Member | Meaning |
|--------|---------|
| `type` | Always `ln-form-captcha`. A message of another type is ignored. |
| `token` | The captcha's token. An empty text withdraws the last one, as when a token expires. |
| `height` | Optional. The height the frame needs, in pixels. |

The runtime takes a message only when it comes from the frame's own window and from the origin of the frame's address. It keeps the latest token and posts it as `captcha`, exactly where the response of a captcha in the page goes. After a submission that was refused or that failed it drops the token and loads the frame again, so the frame's page issues a new one. The address has to be an `http` or `https` address, and a relative one is read against the page. A theme with its own `form_captcha` template carries `data-frame="{frame_url}"` beside `data-sitekey="{site_key}"`.

### The service contract

| Request | Body or query | Reply |
|---------|---------------|-------|
| `POST {Action}` | `{ values, version, hash, page, elapsed, trap, captcha }`, and `receiverState` when the form was drawn with one | `{ accepted, message, successHtml, redirect, errors: [{ field, message }] }`, status 200 whether accepted or refused. `successHtml` is optional |
| `GET {SourceUrl}` | the values of the fields the list depends on | `[{ value, text }]`, or the fields the source names |

## Text output

`TextRenderer` writes a form to fill in as its title, its sections and each label, with `*` after a required one. It writes answers as `Label: answer` lines, which suit a notification email.

## Templates

The `default` theme draws a form with the `form_*` templates, each with an editable variant in `.root/editable`. `form` and `form_view` frame the two kinds of page, `form_field` frames every field with its label, help and message slot, and the control templates (`form_input`, `form_choice_dropdown`, `form_choice_radio`, `form_check_box`, `form_file` and the rest) draw one control each. A theme overrides any of them by name. See [themes](renderer-themes.md).
