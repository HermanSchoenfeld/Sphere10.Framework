# Moving to Framework 3.3

This note lists what a program built on the 3.2.8 packages notices on 3.3.0: removed or changed members, changed behaviour, and data,
signatures or markup that no longer read the same. Two areas have notes of their own:

- [Communications 3.3 migration](communications-3.3-migration.md): the UDP server, protocol channels, the orchestrator and the Kademlia
  node, sending without holding a thread (`ProcessSendMessageAsync`, asynchronous `ProcessingQueue<T>` processors), and the serializers
  that now bound lengths read from a stream.
- [Buffer views migration](buffer-views-migration.md): paged buffers, their views and the lists built on them.

Rows marked **Data** mean something stored or sent by 3.2.8 does not read, verify or compare the same on 3.3.0.

## Coming from 3.2.7 or earlier

3.2.8 changed public types and one default as well. The other sections start from 3.2.8, so apply these changes first. The table has the
larger changes, not every one. The [communications note](communications-3.3-migration.md) starts from 3.2.7 itself.

| 3.2.7 | 3.3.0 | What to do |
|---|---|---|
| The visual model named its types `DocumentBlock`, `VisualNode`, `VisualInline`, `ParagraphBlock`, `HeadingBlock` and so on | The plain names `Page`, `Node`, `Inline`, `Paragraph`, `Heading`. A text block holds strings and inlines in `Content`, where `Text` held `VisualInline[]`, and `HeadingBlock.IsToggleable` and `IsOpen` are `Heading.Toggleable` and `Open` | Rename the types and members in code that builds or walks a page |
| `ListBlock` with a `ListType`, and `MediaBlock` with a `MediaType` | `BulletedList` or `NumberedList`, and `Image`, `Audio`, `Video`, `Pdf`, `File` or `Embed` | Build the type that the kind named |
| `FormDefinition`, `FormTextBox` and the other form types in the namespace `Sphere10.Framework.Application` | `Form`, `TextBox` and so on in `Sphere10.Framework.Data.Forms` | Reference `Sphere10.Framework.Data`, change the `using` and rename the types, then read [Forms and the visual renderer](#forms-and-the-visual-renderer) |
| `IBuffer.AsSpan(long, long)` | `EnterSpanScope` and `EnterReadOnlySpanScope` | See the [buffer views migration](buffer-views-migration.md) |
| `EncryptedStream(stream, key, initialCounter, leaveOpen)` encrypted with AES-CTR | The constructor takes `initializationVector` and a `StreamEncryptionMode` before `leaveOpen`, and `XTS` is the default | **Data.** What 3.2.7 wrote is CTR, so pass `StreamEncryptionMode.CTR` to read it, and pass `leaveOpen` by name. The [core README](../../src/Sphere10.Framework/README.md#callers-of-327-and-328) has the list |

## Signatures and hashing

| 3.2.8 | 3.3.0 | What to do |
|---|---|---|
| W-OTS# signed a hash of the message with a random salt | W-OTS# signs `H(salt‖m)` over the whole message, with the salt `H(privateKey‖m)` in the last signature row. `SignDigest` and `VerifyDigest` take the message itself | **Data.** 3.2.8 W-OTS# and WAMS# signatures do not verify on 3.3.0, and the reverse. Sign again. Pass the message, not its hash |
| WAMS# `CalculateMessageDigest(m)` hashed the message | It returns `m` and `MessageDigestLength` is 0. `OTSConfig.MessageDigestHashFunction` names the hash that turns a message into the signed digest (`CHF.ConcatBytes` for W-OTS#) | Pass the message. Code that hashed first still verifies against that hash but loses the protection against collisions |
| `SaltedSignatureScheme.CalculateMessageDigest(m)` returned a salted digest that `SignDigest` split | It returns `m`. `SignDigest` draws a salt, has the inner scheme sign `Inner.CalculateMessageDigest(salt‖m)` and appends the salt. `SaltingCHF` is no longer used | **Data.** Older salted signatures do not verify. The signature layout (inner signature ‖ salt) is unchanged |
| `ItemSigner` accepted any digestor | Its digestor constructors throw `ArgumentNullException` for a null argument, and `ArgumentException` when a scheme with `MessageDigestLength == 0` gets a digestor that hashes | Build item signers over WAMS# or a salted scheme with an `ItemDigestor` of `CHF.ConcatBytes` |
| W-OTS rows were counted for a 256-bit digest whatever the hash | Rows follow the digest size of the hash. 256-bit hashes are unchanged | **Data** for W-OTS, W-OTS#, WAMS and WAMS# over any hash that is not 256 bits: generate keys again and sign again |
| `WOTS.GenerateKeys(seed)` prefixed one byte of the row number, so rows from 256 on repeated earlier rows | Rows from 256 on use two bytes, little endian | **Data** for keys of more than 256 rows, such as w=1 with SHA2-256 or w=1 or 2 with SHA2-512. Generate them again |
| `AMS.MaxHeight` was 20 | 16. A greater height throws `ArgumentOutOfRangeException`, and a private key of height 17 to 20 no longer parses | Use height 16 or less. Rebuild: the constant is inlined |
| An AMS private key worked under any scheme | `TryParsePrivateKey` refuses a key of another one-time scheme or parameters, and signing with one throws `ArgumentException` | Use each key with the scheme that made it |
| `AMS.Key` equality compared bytes | Keys are equal when key code and bytes match. A private key's `GetHashCode()` is its key code, and a public key's is a hash code of its bytes. `KeyCode` moved to `AMS.Key`, whose constructor takes it | Rebuild hash-based indexes of AMS keys. A subclass of `AMS.Key` passes its key code |
| `protected OTSConfig(...)` and `protected WOTS.Configuration(...)` | Both take the message-digest hash after the hash function | Custom configurations pass it: the same `CHF` for a W-OTS-like scheme, `CHF.ConcatBytes` for one that salts the message |
| `DigitalSignatureSchemeDecorator.MessageDigestLength` was not virtual | Virtual | Rebuild a subclass that hid it with `new` |
| Schnorr refused an empty message | It signs and verifies one, as BIP-340 allows | Check the length yourself if you relied on the refusal |
| `MerkleMath.VerifyExistenceProof` accepted `MerkleCoordinate.Null` with an empty proof | Returns false. `CalculateHeight` of a negative count throws `ArgumentOutOfRangeException` | Do not use a proof of the null coordinate as an emptiness check |
| `Pow2.CalculatePow2Partition` used floating point | Exact integer arithmetic for every `long` | Results from 2³¹ up, which were wrong, change |

## Encrypted streams

| 3.2.8 | 3.3.0 | What to do |
|---|---|---|
| An XTS stream shorter than 16 bytes was combined with block zero's tweak encrypted under the data key | It is combined with the tweak encrypted under the tweak key | **Data.** 3.2.8 XTS data under 16 bytes reads as garbage, with no error. Read it with 3.2.8 and write it again with 3.3.0 |
| XTS accepted a key whose halves are equal | `ArgumentException` | Generate keys at random |
| XTS `SetLength` shrank the backing stream before rewriting the tail | It rewrites the tail first, so a crash leaves the kept bytes intact | Nothing |
| `BoundedStream.Seek` with `Current` or `End` passed an absolute position with the caller's origin, and `End` counted the wrong way | `Current` counts from the position and `End` from the end of the bounded bytes, as `MemoryStream` does. The inner stream always gets `SeekOrigin.Begin` | Remove any compensation for the old result. `Begin` is unchanged |

The changes of 3.2.8 (XTS as the default mode, `initialCounter` renamed `initializationVector`, `mode` before `leaveOpen`) are listed in the
[core README](../../src/Sphere10.Framework/README.md).

New: `StreamEncryptionKey`, `EncryptedStorageStream`, `EncryptedTransactionalStream`, `EncryptedTransactionalList<T>`,
`EncryptedTransactionalDictionary<TKey,TValue>`, `EncryptedTransactionalHashSet<T>`, `ObjectSpaceBuilder.WithEncryption`, a
`FileObjectSpace` constructor with a key, and `FileLockScope` (`Tools.Scope.EnterFileLockScope`). A password key costs at most
`StreamEncryptionKey.MaximumPasswordIterations` (10,000,000) PBKDF2 iterations: `FromPassword` refuses more, and storage whose header names
more is refused with `CryptographicException` before the derivation runs.

## User secrets

The Application module now registers `IUserSecrets` unless the host registered one first: `ContainerUserSecrets` in a container,
`UserSettingsSecrets` otherwise. Nothing touches the disk until the first `Set`. `UserSettingsSecrets` needs a directory-based user settings
provider and, when settings are encrypted, an `[assembly: AssemblyApplicationSecret]`. A host with its own `IUserSecrets` registers it
before the module's `RegisterComponents`. See the [user secrets guide](../../src/Sphere10.Framework.Application/Secrets/README.md).

`DirectoryFileSettingsProvider.DetermineFilepath` is now public.

## Settings

`SettingsObject` now overrides `RestoreDefaultValues()` to apply `[EnvironmentDefault]` variables after the `[DefaultValue]` defaults,
so an override that calls the base keeps them. Existing settings types need no change.

## Transactions and BSOB stores

| 3.2.8 | 3.3.0 | What to do |
|---|---|---|
| `BSOBHashSet` was a set of keys | It is also an `ILookup<byte[], long>` (`IBSOBCollection`) | LINQ calls that infer the item type (`set.ToArray()`, `set.Select(...)`) no longer compile: name it (`set.ToArray<byte[]>()`) |
| A purge marked itself done with `<file>.purge.done`; `Sphere10FrameworkDefaults.BSOBPurgeDoneFileExtension` | The purge writes the open file through a `FileTransaction` whose header is `<file>.purge.txn`; `BSOBPurgeTransactionFileExtension` replaces the removed constant | A store whose 3.2.8 purge crashed after its `.done` mark keeps all its records on 3.3.0 and leaves the `.done` file behind: open such stores once with 3.2.8 first, or delete the `.done` file |
| `LoadAsync`, `CommitAsync` and `RollbackAsync` on BSOB stores threw `NotSupportedException` | They run the synchronous member on the thread pool | Do not await them inside an access scope |
| A read-only open read past pages a crash left uncommitted | It throws `InvalidOperationException` until a writable open rolls them back | Open such a file for writing once |
| A failed purge left the store on whatever file it had | It reopens the file; if that fails, `Commit` and `Rollback` throw `InvalidOperationException` until `Load()` | Call `Load()` after a failed purge |
| The default key checksum was MurmurHash3 | A SipHash-2-4 under a random key per instance, never stored | Pass `keyChecksum` for a hash that is the same in every run |
| `FileTransaction.Dispose()` deleted its header after a failed commit or rollback | The header stays, so the next transaction finishes the work. A transaction counts a file that only shrank as changed | Do not delete a `.txn` header by hand |
| `FileTransaction.Dispose()` released files until one with an open view threw | It throws `InvalidOperationException` before it releases any file while a view is open on a file it closes; every file stays enlisted | Close views before ending the transaction, and dispose it again after a refusal |
| `TransactionalStream` could not join a `FileTransaction` | It is an `ITransactionalFile` (`FileDescriptor`, `AsBuffer`), and a rollback that shortens the file moves its position to the end | Nothing |
| `CompactLookup` enumerators of a key's values or of the groups missed an add, remove or clear made from the last value or group | The next `MoveNext` throws `InvalidOperationException` | Do not change a lookup while enumerating it |

## Data access

| 3.2.8 | 3.3.0 | What to do |
|---|---|---|
| `FirebirdCorrectingReader` reversed the bytes inside each of the first three groups of a `Guid` read through the Firebird DAC | Removed. GUIDs read as FirebirdClient reads them, matching `CHAR_TO_UUID` | **Data.** GUIDs read through the DAC differ from 3.2.8 for the same row. Remove any use of the reader |
| `MySQLBuilder.Literal` doubled backslashes | Text with a backslash is written as `_utf8mb4 X'…'`, so it reads the same whatever `NO_BACKSLASH_ESCAPES` says | Update tests that compare generated SQL |
| `MySQLDAC.BulkInsert` failed on any warning | Only on warnings and errors; notes pass | Nothing |
| Oracle `NUMBER(p)` mapped 3 → `byte`, 5 → `short`, 10 → `int`, 19 → `long` | 4 → `short`, 9 → `int`, 18 → `long`, more → `decimal`; `NUMBER(1)` stays `bool` | Schema types widen; adjust casts |
| PostgreSQL `timestamptz` mapped to `DateTimeOffset` | `DateTime` (UTC), as Npgsql 6 and later read it | Type schema-driven code on `DateTime` |
| `SqliteDAC.BulkInsert` stored `DateTime` with up to seven fractional digits | `yyyy-MM-dd HH:mm:ss.fff`, as the builder's literals | **Data.** New rows keep milliseconds only; rows from 3.2.8 keep their text |
| `MSSQLDAC` and `MySQLDAC` turned a bulk-insert timeout under a second into 0, no limit | They round it up to whole seconds, as the other providers did | Nothing |
| `DACFactory.CreateDAC` without a logger passed null | The DAC gets a `NoOpLogger` | Nothing |
| `Tools.Object.ToSQLString`, the dialects' literals and the values in a builder's `{0}` placeholders wrote numbers and dates in the thread's culture, so a decimal-comma culture wrote `19,95` | They are written as SQL reads them under every culture. An enum is its number, `DateTimeOffset`, `DateOnly` and `TimeOnly` have literals, and a value of any other type is its quoted text, where 3.2.8 wrote `''` | Update tests that compare generated SQL for enums or other types |
| `DataRow.Get<T>` converted a value of another type through text in the thread's culture | Through invariant text, and text in a column is read as stored | **Data.** Text stored in a regional format, such as `19,95` in a text column read as `decimal`, now reads differently; parse it with `Tools.Parser.Parse<T>(text, culture)` |

## Workflows

The package `Sphere10.Framework.Workflow` is deprecated and has no 3.3.0: the workflows are part of `Sphere10.Framework.Data`, in the namespace
`Sphere10.Framework.Data.Workflow`. Replace the package reference with `Sphere10.Framework.Data`, which now references Stateless, and
`using Sphere10.Framework.Workflow;` with `using Sphere10.Framework.Data.Workflow;`. A workflows folder written by 3.2.7 or 3.2.8 opens
unchanged: each instance file stores its layout with the library's former class names, and the orchestrator reads those as the current
ones. A product's own state classes are stored under their own names, so do not move or rename them in the same release. The way back
is closed once 3.3.0 has started an instance: its file names the new classes, which 3.2.x does not know, so a product moved back to
3.2.x suspends that instance when it comes due. Instances started before the move keep their former names and still run there.

## Forms and the visual renderer

The package `Sphere10.Framework.Forms` is gone, and the forms are part of `Sphere10.Framework.Data`, in the namespace
`Sphere10.Framework.Data.Forms`. The form is now a data model of its own, distinct from the Visual Renderer's visual model, so its
records moved out of `Sphere10.Framework.Web.VisualRenderer.Forms` as well. Replace the package reference with
`Sphere10.Framework.Data`, and add `Sphere10.Framework.Web.VisualRenderer` where forms are drawn. Replace
`using Sphere10.Framework.Forms;` with `using Sphere10.Framework.Data.Forms;`, and keep
`using Sphere10.Framework.Web.VisualRenderer.Forms;` only where a form is prepared or drawn. No `Section` alias is needed any more.
The XML element names and JSON `type` names are unchanged, so every definition reads, writes and hashes exactly as before, and a
form drawn from it gives the same HTML. The `Sphere10.Framework.Forms` package is deprecated.

| 3.2.8 | 3.3.0 | What to do |
|---|---|---|
| Package `Sphere10.Framework.Forms`, namespace `Sphere10.Framework.Forms` | Part of `Sphere10.Framework.Data`, namespace `Sphere10.Framework.Data.Forms` | Reference `Sphere10.Framework.Data`, and change the `using` |
| `Form`, the fields, `Rule` and its kinds, `Option`, `DataSource`, `ValidationRules`, `Submit`, `Success` and `CaptchaBlock` in `Sphere10.Framework.Web.VisualRenderer.Forms` | The same names in `Sphere10.Framework.Data.Forms` | Change the `using` |
| A form's blocks were visual blocks: `Block`, `Container`, `Section`, `Columns`, `Column`, `Paragraph`, `Heading`, `Quote`, `BulletedList`, `NumberedList`, `ListItem`, `Divider`, `Image` and the inlines `Bold`, `Italic`, `Underline`, `Strikethrough`, `Code`, `Highlight`, `Link`, `Break` | The form's own records: `FormBlock`, `FormContainer`, `FormSection`, `FormColumns`, `FormColumn`, `FormParagraph`, `FormHeading`, `FormQuote`, `FormBulletedList`, `FormNumberedList`, `FormListItem`, `FormDivider`, `FormImage` and `FormBold` to `FormBreak`, on `FormTextBlock`, `FormInline` and `FormInlineContainer` | Rename them in code that builds or walks a form. Markup and JSON are unchanged |
| `<Form>` in page markup read as a `Form` block | It reads as an `EmbeddedForm` block whose `Form` is the form and whose `Problems` are placed in the page. A form that cannot be read at all leaves no page, as before: `Root` is null, and the problems now include the form's own at their places | Read `embedded.Form` where code took the block for the form |
| A form in page markup was read as written: an older `<Label>` or `<HtmlBox>` stayed in it, and fields written inside an older `<Fields>` wrapper were dropped | It is read as `FormMarkup.Read` reads a form alone: older shapes become paragraphs and wrapped fields are kept, so the page draws those fields and posts the same hash as the form read alone | Nothing. A form in the current shape reads, draws and hashes as before. Only a form in a page that uses the older shapes draws its wrapped fields and posts a different hash than 3.2.8 did on that page |
| A form could hold any visual block, such as `Callout`, `Html` or `Pdf`, and then could not be hashed or drawn | The form's vocabulary is closed. Such an element is left out, and `FormMarkup.ReadXml` reports it as an error marked `LeftOut` (`<X> is not allowed in <Owner>. It is left out.`), so `HasErrors` is true while `Form` is still read without it. `FormInspector` reports it as a warning | Nothing for a form that drew before. Code that refuses a form on `HasErrors` and wants to keep such forms checks `LeftOut` |
| `FormMarkup.Read` and `ReadXml` took `VisualMarkupOptions`, and `ReadXml` returned a `VisualMarkupResult` | They take `FormMarkupOptions` (`Full`, `Safe`, `Themes`), and `ReadXml` returns a `FormMarkupResult` with `Form`, `Problems` (`FormMarkupProblem`) and `HasErrors`. A root other than one `<Form>` is "The markup holds no form: its root has to be one <Form>." | Pass `FormMarkupOptions.Safe` for markup strangers write, and read `result.Form` |
| `FormMarkup.WriteXml(form, vocabulary)` | `FormMarkup.WriteXml(form)` | Drop the vocabulary |
| `FormInspector.Inspect(text, VisualMarkupOptions)` | `FormInspector.Inspect(text, FormMarkupOptions)` | Pass `FormMarkupOptions.Safe` |
| `FormPreparer`, `FormViewOptions` and `FormContentWriter` in `Sphere10.Framework.Forms` | In `Sphere10.Framework.Web.VisualRenderer.Forms`. The preparer's build steps take the form's records (`FormBlock`, `FormSection`, `FormColumns`), and the new `FormContentMapper` maps a form's content to visual blocks. `FormContentWriter` takes a form's own content (`FormBlock`) as well as visual content (`Block`). A `FormContentMapper` override that returns null leaves a cell of a row or an item of a list out. | Change the `using`, and update overrides of the build steps |
| `AddFormServices`, `AddFormProcessor`, `UseFormServices`, `UseFormProcessor` in `Sphere10.Framework.Forms` | Same names, in the Visual Renderer, for hosts that draw forms. A host that never draws a form calls `AddFormDataServices` or `AddFormDataProcessor` from `Sphere10.Framework.Data.Forms` | Drawing hosts change the `using` only. Data-only hosts switch to the `Data` registrations and drop the renderer |
| `AddFormDataSource` and `AddFormValidationRules` in `Sphere10.Framework.Forms` | In `Sphere10.Framework.Data.Forms` | Change the `using` |
| `INamedLookup<T>`, `NamedLookup<T>`, `NamedLookupInfo`, `AddNamed*` and `GetNamedService` in the `Sphere10.Framework.Application` assembly | In the `Sphere10.Framework.Data` assembly, with the namespaces unchanged (`Sphere10.Framework.Application`, `Microsoft.Extensions.DependencyInjection`). Application forwards them | Nothing. Assemblies built against Application still load |
| `UrlFormOptionDataSource` fetched through a new `Sphere10.Framework.Application.RestClient` each time, and an answer that was not success threw `InvalidOperationException` | It fetches with one shared `HttpClient`, whose connections are renewed every five minutes, and a failure is an `HttpRequestException` | Catch `HttpRequestException` instead of `InvalidOperationException`, or override `DownloadAsync` |

| 3.2.8 | 3.3.0 | What to do |
|---|---|---|
| A site key in `FormViewOptions` drew a captcha on every form | A form draws one only where it holds `<Captcha>` (`CaptchaBlock`, JSON `captcha`) | Add `<Captcha/>`, or `<Captcha submit="name"/>` with `<Submit name="name">`, or call `form.WithCaptcha()` before binding to keep a captcha on every form |
| `FormView.CaptchaSiteKey` and `CaptchaFrameUrl` | Removed. `FormView.SubmitCaptcha` (a `CaptchaView`) is the captcha beside the button; one written among the fields is a `CaptchaView` child | Read `SubmitCaptcha?.SiteKey`, or set `SubmitCaptcha` on a view built by hand |
| The captcha stood above the error line | A captcha linked to a submit button stands after it inside `.ln-form-actions`, now a wrapping flex row | A theme with its own `form.html` moves `{captcha}` into its actions |
| `FormPreparer.BuildBlock` and `BuildSection` always returned a node | They return null for a block or section drawn elsewhere, and take the form's own `FormBlock` and `FormSection` | Overrides and callers handle null |
| `RecursiveRendererBase` had no captcha node | `Render(CaptchaView)` returns `RenderUnsupported` until overridden | Custom renderers override it |
| Vocabulary elements were named after the class | `VisualMarkupVocabulary.ElementNameOf(Type)` and, for a form, `FormMarkup.ElementNameOf(Type)` honour `[XmlRoot]` | A model class with `[XmlRoot("X")]` reads and writes `<X>` |
| `forms.js` followed any redirect starting with `/` | It refuses `//host`, `/\host` and addresses with control characters | Redirect to absolute addresses |
| The form checker named classes | It names elements, and refuses a second captcha, one in a repeater, a hidden section or the success message, and one naming a missing button | Update tests that compare its messages. Do not send definitions with captchas to 3.2.8 hosts, which refuse them |
| No signature field | `SignatureBox` (`<SignatureBox>`, JSON `signatureBox`): the visitor draws with a mouse, a finger or a pen, or types a name. The page posts the drawing as `signature.png` under the field's `id` and the moment it was finished as the value; `FormSubmissionFile.SignedUtc` keeps the moment, never later than receipt nor earlier than `FormSubmitRequest.DrawnUtc` (`SignatureBoxChecker.GetSignedUtc`). A drawing is at most 2048 by 1024 pixels and 256 KB unless the field's `maxSize` says otherwise. The processor stores its clean copy (`SignatureBoxChecker.TryReadDrawing`, only the chunks that draw the image) as `signature.png` of type `image/png` | Nothing for existing forms, whose hashes and drawn HTML are unchanged. A receiver that takes multipart posts reads the file part and the value under the same name. Do not send definitions with a signature to 3.2.8 hosts, which do not know the field |
| A host serving the forms runtime itself served `forms.js` and `forms.css` of `.forms` | A form with a signature also needs `signature.js` and `signature.css` of the new `.forms-signature` theme, which a rendered page names and returns as assets. `forms.js` and `forms.css` are unchanged | Serve the two files beside the forms runtime. A host that inserts drawn forms with `innerHTML` loads the signature script from the address the form names. A website whose themes are served from a CDN publishes the two files with them |

## WinForms

| 3.2.8 | 3.3.0 | What to do |
|---|---|---|
| `InvokeEx` and `BeginInvokeEx` on a control without a handle used the last open form, which could have no handle | They use the most recent open form with a handle, and throw `InvalidOperationException` when there is none | Create a handle before marshalling at startup, or catch the exception |
| `TextBoxWriter` wrote to a disposed text box | It drops the text | Nothing |
| `AppointmentDragStarting` and `AppointmentDropStarting` fired only when `AppointmentResizingFinished` had handlers | They fire when they have handlers | Check that such handlers do not refuse drags unexpectedly |
| Calendar column headings were one line | They wrap over two lines, and `AppointmentColumn.Image` draws above the name | Nothing |
| `IntBox`, `DecimalBox` and `MoneyBox` read text in the display language's culture and wrote it in the regional format | They read and write in the regional format (`CultureInfo.CurrentCulture`), so a box reads back what it wrote | Nothing, unless a program set the two cultures apart on purpose |
| `VisualGrid.AllowCellEditing = true` edited a cell on a double click or F2 when `LeftClickToDeselect` was on, and on a single click when it was off | It means `CellEditMode.ClickCellOfSelectedRow`: the first click selects the row, and a second click on a cell of it edits the cell | A grid with `LeftClickToDeselect = false` that should edit on one click as before sets `CellEditMode = ClickCellDirectly`; `None` turns cell editing off |
| `VisualCalendar.OnAppointmentDragging` returned `bool` | It takes the drag's source column as well and returns the drop's `AppointmentDropAssessment`, which the calendar shows while dragging | Update overrides to the new parameters and return an assessment; a data source may implement `IVisualCalendarDataSource.AssessDrop` |
| The WinForms host's `CanNavigateAsync`, `CanCloseScreenAsync` and `CanCloseActiveScreenAsync` only checked | They ask a screen with unsaved changes the close question | Don't check and then close: call `CloseScreenAsync` alone, or the question is asked twice |
| A calendar subclass could override the protected `VisualCalendar.IsTimeAvailable`, which `OnAppointmentDropStarting` checked as the drop landed; an `AppointmentDragging` handler that set `IsDestinationCompatible = false` changed only the cursor | `IsTimeAvailable` is gone from the calendar. The drop is decided by the assessment the user saw while dragging, including what `AppointmentDragging` handlers made of it, so a place framed in red takes no drop. `OnAppointmentDropStarting` checks only that the start is not after the end | Move the rule into the data source's `IsTimeAvailable` or `AssessDrop`, or override `OnAppointmentDragging`; check that dragging handlers refuse only places that should take no drop |
| A main form's `SuppressExitConfirmation` skipped "Are you sure you want to exit?" only for the window's X, where it forced the application's exit; File > Exit and other exits still asked. Without an application it closed the window at once without asking anything | Every exit skips "Are you sure you want to exit?", File > Exit included, and nothing more: the exit guards run and a screen with unsaved changes asks its close question, which can keep the window open. Without an application a close finishes after the screens are asked, not at once. Only a forced exit or a Windows shutdown closes without a question | A program that relied on File > Exit asking stops setting the flag; nothing else, unless a program relied on closing past its screens' questions |

New, with the 3.2.8 behaviour as default: `VisualGrid.SelectedRowClick` (`Deselect` or `Edit`), `VisualGrid.AllowEntityCopy`,
`VisualGrid.CanEditEntities`, and `VisualEntityEditorDialog.AllowCopy`. Also new: `BlockMainForm.RefreshNavigationPane()`, which builds the
selected block's pane again after a menu's items change while the application runs.

The WinForms `IApplication` gains `AddScreenDefinitionAsync`, which registers a screen with one of the application's blocks while it runs.
A class outside the Framework that implements `IApplication` must add it; `Application` implements it.

A screen can now answer a close with Save, Discard or Cancel before it closes (`UnsavedChangesAnswer`); screens that do not ask close as
before. The new package `Sphere10.Framework.Windows.Forms.VisualRenderer` holds the WebView2 view, the print preview, the markup editors,
the form designer screen and the filled-form view. It depends on `Microsoft.Web.WebView2` and needs the WebView2 runtime, so
`Sphere10.Framework.Windows.Forms` alone still does not.
