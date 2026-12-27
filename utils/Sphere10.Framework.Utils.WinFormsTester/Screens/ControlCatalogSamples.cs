// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Application;
using Sphere10.Framework.Application.UI;
using Sphere10.Framework.Data;
using Sphere10.Framework.Windows;
using Sphere10.Framework.Windows.Forms;
using Sphere10.Framework.Windows.Forms.DataVisualization;
using Sphere10.Framework.Windows.Forms.Firebird;
using Sphere10.Framework.Windows.Forms.MSSQL;
using Sphere10.Framework.Windows.Forms.MySQL;
using Sphere10.Framework.Windows.Forms.Oracle;
using Sphere10.Framework.Windows.Forms.PostgreSQL;
using Sphere10.Framework.Windows.Forms.Sqlite;
using Sphere10.Framework.Windows.Forms.TextBoxes;
using Book = Sphere10.Framework.Windows.Forms.VisualCalendar;
using SourceGrid = Sphere10.Framework.Windows.Forms.SourceGrid;
using FormsUI = global::Sphere10.Framework.Windows.Forms;

namespace Sphere10.Framework.Utils.WinFormsTester;

/// <summary>Tester-owned examples. This list deliberately makes additions to the public control surface reviewable.</summary>
public static class ControlCatalogSamples {
	public static ControlCatalogEntry[] CreateEntries() {
		return new[] {
			Sample<ApplicationBanner>("Application", () => new ApplicationBanner { Title = "Control catalog", CompanyName = "Sphere10", Version = "Interactive example" }),
			Sample<ApplicationBannerHost>("Application", () => new ApplicationBannerHost()),
			Sample<ApplicationBar>("Application", CreateApplicationBar, "Select a section using the real application bar buttons."),
			Sample<ApplicationBarButton>("Application", CreateApplicationBar, "Each section button is a themed block selector button; hover, press and select them."),
			Sample<ApplicationControl>("Application", () => Composed(new ApplicationControl())),
			Sample<ApplicationSettingsEditor>("Application", CreateSettingsEditor, "Edit private inspector preferences using the shared settings editor. These sample values are not saved."),
			Window<ApplicationForm>(() => new ApplicationForm()),
			Sample<BarChart>("Charts", () => new ChartTestScreen(), "Use the columns and bars tabs; add samples, change scenarios and inspect the axes."),
			Sample<BasicContactDetailsControl>("Application", () => new BasicContactDetailsControl { ContactIsAnonymous = false, ContactEmail = "sample@example.invalid" }),
			Sample<BitmapButton>("Buttons", CreateBitmapButton, "The bitmap contains five horizontal state frames. Hover, focus, press and disable the actual button to inspect each frame."),
			Sample<BlockConfigurationScreen>("Application", () => Composed(new BlockConfigurationScreen())),
			Window<BlockMainForm>(() => CreateMainForm(new BlockMainForm()), "An independent native shell containing an editable screen. Closing it closes this example."),
			Sample<ButtonTextBox>("Text", CreateButtonTextBox),
			Sample<CaptionedRadioButton>("Choices", () => new CaptionedRadioButton { Caption = "Sample choice", Description = "A bold caption and an explanatory second text run.", AutoSize = true }),
			Sample<CloseOrExitButton>("Buttons", CreateCloseOrExitButton, "Choose Close or the separate Exit Application menu command. This sample displays the choice without closing the tester."),
			Sample<CheckedGroupBox>("Groups", () => Composed(new CheckedGroupBox { Text = "Enable this group" })),
			Sample<CheckedListBoxEx>("Choices", () => Items(new CheckedListBoxEx())),
			Sample<ColorPicker>("Editors", () => new ColorPicker()),
			Sample<ComboBoxEx>("Choices", () => Items(new ComboBoxEx())),
			Sample<ConnectionBarBase>("Database", () => Composed(new ConnectionBarBase()), "Concrete designer base; provider-specific behavior is available under DatabaseConnectionBar."),
			Sample<ConnectionPanelBase>("Database", () => Composed(new ConnectionPanelBase()), "Concrete designer base; provider-specific behavior is available under DatabaseConnectionPanel."),
			Window<VisualGridDialog>(CreateVisualGridDialog, "Edit an isolated in-memory employee list; no application data is used."),
			Window<VisualEntityEditorDialog>(CreateCrudEditorDialog, "Inspect an isolated employee using the real native CRUD entity dialog."),
			Sample<VisualGridReferencePicker>("Data", () => new VisualGridReferencePicker(CreateReferenceBinding(), null), "Search and select an employee from the in-memory list."),
			Sample<CustomComboBox>("Choices", () => new CustomComboBoxScreen(), "Open both custom dropdowns, edit their borrowed controls, then reopen them."),
			Sample<DatabaseConnectionBar>("Database", () => new ConnectionBarTestScreen(), "Configure a connection without connecting automatically; testing a connection is an explicit action."),
			Sample<DatabaseConnectionPanel>("Database", () => new ConnectionPanelTestScreen(), "Choose a database provider and edit its parameters. No connection opens automatically."),
			Sample<MSSQLConnectionBar>("Database providers", () => new MSSQLConnectionBar { Server = "localhost", Database = "sample", Username = "sample" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<MSSQLConnectionPanel>("Database providers", () => new MSSQLConnectionPanel { Server = "localhost", Database = "sample", Username = "sample" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<MySQLConnectionBar>("Database providers", () => new MySQLConnectionBar { Server = "localhost", Database = "sample", Username = "sample" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<MySQLConnectionPanel>("Database providers", () => new MySQLConnectionPanel { Server = "localhost", Database = "sample", Username = "sample" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<OracleConnectionBar>("Database providers", () => new OracleConnectionBar { Server = "localhost", Database = "sample", Username = "sample" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<OracleConnectionPanel>("Database providers", () => new OracleConnectionPanel { Server = "localhost", Database = "sample", Username = "sample" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<PostgreSQLConnectionBar>("Database providers", () => new PostgreSQLConnectionBar { Server = "localhost", Database = "sample", Username = "sample" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<PostgreSQLConnectionPanel>("Database providers", () => new PostgreSQLConnectionPanel { Server = "localhost", Database = "sample", Username = "sample" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<SqliteConnectionBar>("Database providers", () => new SqliteConnectionBar { ConnectionString = "Data Source=:memory:;" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<SqliteConnectionPanel>("Database providers", () => new SqliteConnectionPanel { ConnectionString = "Data Source=:memory:;" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<FirebirdConnectionBar>("Database providers", () => new FirebirdConnectionBar { Server = "localhost", Database = "sample.fdb", Username = "sample" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<FirebirdConnectionPanel>("Database providers", () => new FirebirdConnectionPanel { Server = "localhost", Database = "sample.fdb", Username = "sample" }, "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<FirebirdEmbeddedConnectionBar>("Database providers", () => new FirebirdEmbeddedConnectionBar(), "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<FirebirdEmbeddedConnectionPanel>("Database providers", () => new FirebirdEmbeddedConnectionPanel(), "Edit local sample connection parameters. Selecting or editing this control does not connect to a database."),
			Sample<DecimalBox>("Numbers", () => new DecimalBox { Text = "123.45" }),
			Sample<VisualEntityEditor>("Data", CreateEntityEditor, "Edit the sample employee's properties; the sample is private to this view."),
			Sample<DefaultWinFormsWizardScreen>("Wizards", () => Composed(new DefaultWinFormsWizardScreen()), "Concrete dictionary-model wizard screen, shown as a composed editable surface."),
			Window<DialogEx>(() => new DialogEx()),
			Sample<DropDownButton>("Buttons", () => new DropDownButton { Height = 40 }),
			new ControlCatalogEntry(typeof(DropDownForm), "Dropdowns", "Open the positioned dropdown editor. Press Escape or click outside it to close.", null, true, ShowDropDownAsync),
			Sample<EditableControl>("Editors", () => Composed(new EditableControl())),
			Window<EnterTextDialog>(() => new EnterTextDialog("Edit this sample text")),
			Sample<EnumComboBox>("Choices", () => new EnumComboScreen()),
			new ControlCatalogEntry(typeof(ExceptionDialog), "Forms", "Inspect a sample exception and its details without causing a real failure.", null, true, owner => ExceptionDialog.ShowAsync(owner, new InvalidOperationException("A sample exception for inspecting the error display."))),
			Window<ExecuteScriptForm>(CreateScriptDialog, "Review and execute SELECT 1 against a private SQLite memory database. No existing database is used."),
			new ControlCatalogEntry(typeof(ExpandingCircle), "Feedback", "Play the native expanding-circle effect. It closes itself when the expansion completes.", null, true, ShowExpandingCircleAsync),
			Sample<Expando>("Layout", () => new ExpandoTesterScreen(), "Expand, collapse and rearrange the real task-pane groups."),
			Sample<FlagsCheckedListBox>("Choices", () => new FlagsCheckedBoxListScreen()),
			Window<FormEx>(() => new FormEx()),
			Window<GenericEditorForm>(() => new GenericEditorForm(CreateEmployee(), false)),
			Sample<GradientPanel>("Layout", () => Composed(new GradientPanel(Color.AliceBlue, Color.SteelBlue, 90))),
			Sample<GraphChart>("Charts", () => new ChartTestScreen(), "Select line or area, change the scenario and add values using the chart's actual actions."),
			Sample<HeaderGroupBox>("Groups", () => Composed(new HeaderGroupBox { Text = "HeaderGroupBox" })),
			Sample<HexEditorControl>("Editors", CreateHexEditor, "Overwrite the sample bytes in the hex or text pane, use Go To and Find from the toolbar, and read the caret value in the data inspector."),
			Window<HexEditorFindDialog>(() => new HexEditorFindDialog(), "Enter hexadecimal pairs or UTF-8 text and a direction. Find validates the pattern; this example does not search a document."),
			Window<HexEditorForm>(CreateHexEditorForm, "A standalone editor window over the sample bytes with File, Edit and View menus. Close it to return to the catalog."),
			Window<HexEditorGoToDialog>(() => new HexEditorGoToDialog { MaximumOffset = 4095 }, "Enter a hexadecimal or decimal offset up to 0xFFF. Go validates the input; this example does not move a caret."),
			Sample<HexEditorView>("Editors", CreateHexEditorView, "The painted hex surface alone, bound to a sample viewport: click, drag, use the keyboard and type to overwrite. Commands belong to HexEditorControl."),
			Sample<AttachmentControl>("Images", () => new AttachmentControl(), "Choose the attachment icon to select or paste a file. OK accepts the selection; Cancel preserves it. Choose the filename to edit it."),
			Sample<ImageAttachmentSelectorControl>("Images", () => new ImageAttachmentSelectorControl(), "Choose None, a file (or drop one on the control) or the clipboard image. Images are previewed and read only after your explicit selection."),
			Sample<ImageComboBox>("Choices", CreateImageComboBox, "Choose an image from the native tile dropdown. The two sample images belong to this example."),
			Sample<ImageLinkLabel>("Images", CreateImageLink),
			Sample<ImageNavigator>("Images", CreateImageNavigator, "Use Previous and Next to navigate two owned sample images."),
			Sample<HotKeyEditor>("Keyboard", () => new HotKeyEditor { Shortcut = Keys.Control | Keys.Alt | Keys.K }, "Press a shortcut or clear it. This editor does not register a global hotkey."),
			Sample<HotKeyCommandEditor>("Keyboard", CreateHotKeyCommands, "Edit the sample commands and inspect duplicate-shortcut warnings. No global hotkeys are registered."),
			Sample<IntBox>("Numbers", () => new IntBox { Text = "42" }),
			Sample<ListMerger>("Choices", () => new MiscTestScreen(), "Move entries between the two populated lists with the merge buttons."),
			Window<LiteMainForm>(() => Composed(new LiteMainForm()), "Independent native shell; its close operation closes only this example."),
			Sample<LoadingCircle>("Feedback", () => new LoadingCircleTestScreen()),
			Sample<LoadingCircleToolStripMenuItem>("Tool strip items", CreateLoadingItem, "A real hosted LoadingCircle. Toggle animation using the adjacent button."),
			Window<LogonDialog>(() => new LogonDialog("Sample sign in", "Enter any nonempty username and password. This authenticator runs locally.", (user, password) => Task.FromResult(new AuthenticationResult { ResultCode = !string.IsNullOrWhiteSpace(user) && !string.IsNullOrEmpty(password) ? AuthenticationErrorCode.Success : AuthenticationErrorCode.InvalidCredentials }))),
			new ControlCatalogEntry(typeof(LogOutputConfigurationDialog), "Logging", "Inspect a locally owned logging selector's real configuration dialog.", null, true, ShowLoggingConfigurationAsync),
			WizardStep<LogOutputDestinationWizardScreen>(() => new LogOutputDestinationWizardScreen()),
			WizardStep<LogOutputFileWizardScreen>(() => new LogOutputFileWizardScreen()),
			WizardStep<LogOutputLevelsWizardScreen>(() => new LogOutputLevelsWizardScreen()),
			WizardStep<LogOutputFormattingWizardScreen>(() => new LogOutputFormattingWizardScreen()),
			WizardStep<LogOutputReviewWizardScreen>(() => new LogOutputReviewWizardScreen()),
			WizardStep<LogOutputRollingWizardScreen>(() => new LogOutputRollingWizardScreen()),
			Sample<LogOutputSelectorControl>("Logging", () => new LoggingTestScreen(), "Select an output and send sample messages. File output requires an explicit destination selection."),
			WizardStep<LogOutputWizardScreen>(() => Composed(new LogOutputWizardScreen())),
			Sample<LogScreen>("Logging", CreateLogScreen, "This real host-owned log view receives a sample message when loaded."),
			Window<MainForm>(() => CreateMainForm(new MainForm()), "Independent native application frame with its native menus, toolbar and editable screen."),
			Sample<MaskedTextBoxEx>("Text", () => new MaskedTextBoxEx { Mask = "000-000", Text = "123456" }),
			Window<MergeableMenuStrip>(() => new VisualInheritanceFixerSubForm(), "The hidden MergeableMenuStrip contributes real items to the visible inherited menu. Inspect and use the merged menus in this original example."),
			Window<MergeableStatusStrip>(() => new VisualInheritanceFixerSubForm(), "The hidden MergeableStatusStrip contributes items to the visible inherited status strip in this original example."),
			Window<MergeableToolStrip>(() => new VisualInheritanceFixerSubForm(), "The hidden MergeableToolStrip contributes items to the visible inherited toolbar in this original example."),
			Sample<MoneyBox>("Numbers", () => new MoneyBox { Text = "123.45" }),
			Sample<MonitorLayoutControl>("Windows", CreateMonitorLayout, "Select either fictional monitor tile. This example does not change the desktop display configuration."),
			Sample<MultiSelectionButton>("Choices", CreateMultiSelectionButton),
			new ControlCatalogEntry(typeof(NumericBoxBase<>), "Numbers / abstract", "NumericBoxBase<T> is abstract. IntBox demonstrates the closed NumericBoxBase<int> implementation.", () => new IntBox { Text = "42" }),
			Sample<NumericUpDownEx>("Numbers", () => new NumericUpDownEx { Minimum = -100, Maximum = 100, Value = 42 }),
			Sample<ObjectTextCopyButton>("Buttons", CreateObjectTextCopyButton, "Press Copy to copy the sample record as text, or choose another format from the drop-down."),
			Sample<ObjectTextCopyToolStripButton>("Tool strip items", CreateObjectTextCopyCommand, "Press Copy to copy the sample record as text, or choose another format or Save As from the drop-down; the format of the text made is displayed beside it."),
			new ControlCatalogEntry(typeof(OnScreenNotificationForm), "Feedback", "Show a passive sample notification on this window's screen. It dismisses itself without taking focus.", null, true, ShowNotificationAsync),
			Sample<PadLockButton>("Buttons", () => new PadLockTestScreen()),
			Sample<PanelEx>("Layout", () => Composed(new PanelEx())),
			Window<PasswordDialog>(() => new PasswordDialog("Sample password", "Enter and confirm a sample password. The secret is not printed.")),
			Sample<PathSelectorControl>("Editors", () => new PathSelectorTestScreen()),
			new ControlCatalogEntry(typeof(PerPixelAlphaForm), "Forms", "A per-pixel-alpha sample. Click the image to close it; it also closes automatically after five seconds.", null, true, ShowAlphaFormAsync),
			Sample<PlaceHolderTextExtender>("Components", CreatePlaceholder, "The component supplies native placeholder text. Type into the editor, then clear it to see the cue return."),
			Sample<PictureBoxEx>("Images", CreatePictureBox),
			new ControlCatalogEntry(typeof(PopupDropDown), "Dropdowns", "Opens a real ToolStrip popup containing a sample text editor. Click outside it or press Escape to close.", CreatePopup, true),
			Window<ProductSupportDialog>(() => new ProductProductRequestFeatureDialog(), "Inspect the shared support-dialog layout through its feature-request form. Sending feedback is a separate explicit action."),
			Window<ProductAboutBox>(() => new ProductAboutBox()),
			Window<ProductProductReportBugDialog>(() => new ProductProductReportBugDialog(), "Inspect the product feedback form. Sending feedback is a separate explicit action."),
			Window<ProductProductRequestFeatureDialog>(() => new ProductProductRequestFeatureDialog(), "Inspect the feature request form. Sending feedback is a separate explicit action."),
			Window<ProductProductSendCommentsDialog>(() => new ProductProductSendCommentsDialog(), "Inspect the comments form. Sending feedback is a separate explicit action."),
			Window<ProductUpdateDialog>(() => new ProductUpdateDialog {
				Updater = new ReleaseServerProductUpdater(new NoOpProductUpdateService()),
				AvailableUpdate = new ReleaseServerProductUpdate {
					Version = ApplicationVersion.Parse("2.0.0.0"),
					DownloadUrl = "https://example.com/downloads/sample-setup.exe",
					ReleaseNotes = "Starts faster.\nNames the file that failed in its error messages."
				},
				Product = new ProductInformation { ProductName = "Sample Product", ProductVersion = ApplicationVersion.Parse("1.0.0.0") }
			}, "Inspect the notice for a sample release. Download And Install uses the portable updater, which installs nothing and says so."),
			Sample<ProgressBarEx>("Feedback", () => new ProgressBarEx { Value = 65, Height = 28 }),
			Sample<PropertyGridEx>("Editors", () => new PropertyGridEx { SelectedObject = CreateEmployee() }),
			Window<QuestionDialog>(() => new QuestionDialog(SystemIconType.Question, "Sample question", "Choose one of the sample responses.", "First", "Second", "Cancel")),
			Sample<RadioButtonPanel>("Groups", CreateRadioGroups, "Select either group header or the standalone radio option. RadioButtonPanel coordinates their mutually exclusive selection."),
			Sample<RadioGroupBox>("Groups", CreateRadioGroups, "Select a group header to enable that group's editor and disable the other group."),
			Window<ReviewTextDialog>(() => new ReviewTextDialog { Instructions = "Review, copy or explicitly save this sample text.", PreviewText = "Sphere10 native control catalog\r\nA complete sample text preview.", DefaultFileName = "control-catalog.txt" }),
			Sample<RichTextBoxEx>("Text", () => new RichTextBoxEx { Text = "Edit this rich text sample." }),
			Sample<RoundedPanel>("Layout", () => Composed(new RoundedPanel())),
			Sample<ScreenStatusLine>("Application", () => new ScreenStatusLine { Dock = DockStyle.None, Width = 480, Text = "12 Services • 10:15:03 • 40 ms • Live" },
				"A screen's status line: what the screen shows, along its bottom. A screen assigns it to StatusLine and sets StatusText."),
			Sample<SearchTextBox>("Text", () => new SearchTextBox { Text = "Search sample" }),
			Sample<SeparatorLine>("Layout", () => new SeparatorLine { Height = 24 }),
			Sample<SidebarToggleButton>("Tool strip items", CreateSidebarToggle, "Toggle the sidebar button to show or hide its sample content panel."),
			Window<ServerPostBackForm>(() => new ServerPostBackForm()),
			Sample<ServiceStatusControl>("Windows", () => new ServiceStatusControl { ServiceName = "Sphere10.ControlCatalog.NotInstalled", Status = ServiceStatus.NotInstalled }, "Shows a deliberately absent sample service. No service is started or stopped automatically."),
			Window<SplashScreen>(CreateSplashScreen),
			Sample<SplitButton>("Buttons", CreateSplitButton),
			Sample<SquareButton>("Buttons", () => new SquareButton { Text = "Press this square button", Height = 60 }),
			Sample<StartStopButton>("Buttons", CreateStartStopButton, "Press the one button to start the sample operation, then press it again to stop it."),
			Sample<TaskItem>("Layout", () => new TaskItem { Text = "TaskItem — click this task", Height = 48 }),
			Sample<TaskPane>("Layout", () => new ExpandoTesterScreen()),
			Sample<TelemetryChart>("Charts", () => new TelemetryChartTestScreen()),
			Sample<TextBoxEx>("Text", () => new TextBoxEx { Text = "Editable TextBoxEx sample" }),
			Sample<TextBoxUITypeEditor>("Editors", CreateTypeEditor),
			Sample<ToggleSwitch>("Choices", () => new ToggleSwitch { OnText = "Enabled", OffText = "Disabled" }, "Toggle the sample setting using the native check-box keyboard and pointer behavior."),
			Sample<ToolStripCheckBox>("Tool strip items", CreateCheckBoxCommand, "Check or clear the box on the toolbar; the state beside it follows."),
			Sample<ToolStripChoiceSelector>("Tool strip items", CreateChoiceSelector, "Select an item from the native checked menu; the selected value is displayed beside it."),
			Sample<ToolStripCommandMenu>("Tool strip items", CreateCommandMenu, "Open the Commands menu: each entry mirrors a toolbar command with its current caption and state, and choosing it clicks that command."),
			Sample<ToolStripStartStopButton>("Tool strip items", CreateStartStopCommand, "Press the one command to start the sample operation, then press it again to stop it. Pause Display beside it pauses and resumes, and shows pause bars instead of a second stop square."),
			Sample<ToolStripTrackBar>("Tool strip items", CreateTrackBarCommand, "Drag the slider; the number beside it follows."),
			Window<ToolStripVisualInheritanceFixer>(() => new VisualInheritanceFixerSubForm(), "The component merges the inherited and derived tool strips. Use the original example's commands."),
			Window<TextEditorForm>(() => new TextEditorForm("Edit this sample document.")),
			Sample<UserControlEx>("Layout", () => Composed(new UserControlEx())),
			Sample<ValidatedTextBoxButton>("Editors", CreateValidatedEditor),
			Sample<ValidationIndicator>("Feedback", () => new ValidationIndicatorTestScreen()),
			Sample<VisualGrid>("Data", () => new VisualGridTestScreen()),
			new ControlCatalogEntry(typeof(VisualGridConfigurationContextMenu), "Data", "Open the registered Visual Grid Laboratory in a detached window, then right-click a grid header. Save configuration and Restore defaults use that laboratory's actual settings.", null, true, ShowGridConfigurationMenuAsync),
			Sample<WhoAreYouControl>("Application", () => new WhoAreYouControl()),
			Sample<ApplicationScreen>("Application", () => Composed(new ApplicationScreen { Title = "Standalone screen example" })),
			new ControlCatalogEntry(typeof(ApplicationScreenForm), "Application", "Opens an isolated screen through its native host, then detaches it using the native hosting API.", null, true, ShowDetachedScreenAsync),
			Sample<FormsUI.ApplicationScreenHost>("Application", CreateScreenHost, "A private host containing a native sample screen; its state is independent of the tester's host."),
			new ControlCatalogEntry(typeof(ApplicationScreenHostBase), "Application / abstract", "Abstract host base, demonstrated by the concrete ApplicationScreenHost.", CreateScreenHost),
			Sample<ApplicationScreenTabControl>("Application", CreateScreenTabs),
			new ControlCatalogEntry(typeof(ApplicationSettingsDialog), "Application", "Edits the running application's actual owner settings.", null, true, ShowOptionsAsync),
			new ControlCatalogEntry(typeof(WinFormsWizardDialog<>), "Wizards / generic", "Runs the closed WinFormsWizardDialog<LogOutputConfiguration>. Finish validates sample settings without creating an output or writing a file.", null, true, owner => ShowLogWizardAsync(owner, new LogOutputDestinationWizardScreen(), new LogOutputLevelsWizardScreen(), new LogOutputFormattingWizardScreen(),
				new LogOutputReviewWizardScreen())),
			new ControlCatalogEntry(typeof(WinFormsWizardScreen<>), "Wizards / generic", "Closed WinFormsWizardScreen<LogOutputConfiguration> with a locally owned model.", null, true, owner => ShowLogWizardAsync(owner, Composed(new WinFormsWizardScreen<LogOutputConfiguration>()))),
			Sample<Book.VisualCalendar>("Appointments", () => new VisualCalendarScreen()),
			Sample<Book.BaseVisualCalendar>("Appointments", () => new VisualCalendarScreen()),
			Sample<Book.UnallocatedCalendar>("Appointments", () => new VisualCalendarScreen()),
			Sample<Book.CalendarRecurrenceEditor>("Appointments", CreateRecurrenceEditor, "Choose how the rule repeats. Only the choices that frequency uses are enabled, and the rule is put into words beneath them."),
			Sample<VisualGridDropDown>("Data", () => new VisualGridTestScreen()),
			Sample<Chart>("Charts", () => new ChartGalleryScreen()),
			Sample<SourceGrid.ArrayGrid>("SourceGrid", () => new SourceGridGalleryScreen()),
			new ControlCatalogEntry(typeof(SourceGrid.CustomScrollControl), "SourceGrid / abstract", "Abstract scroll base, demonstrated by a populated, editable SourceGrid.Grid.", () => new SourceGridGalleryScreen()),
			Sample<SourceGrid.DataGrid>("SourceGrid", () => new SourceGridGalleryScreen()),
			Sample<SourceGrid.Grid>("SourceGrid", () => new SourceGridGalleryScreen()),
			new ControlCatalogEntry(typeof(SourceGrid.GridVirtual), "SourceGrid / abstract", "Abstract grid engine, demonstrated by the concrete cell, bound and virtual grid examples.", () => new SourceGridGalleryScreen()),
			Sample<SourceGrid.ListEditor>("SourceGrid", () => new SourceGridGalleryScreen()),
			Sample<SourceGrid.Extensions.PingGrids.PingGrid>("SourceGrid", () => new SourceGridGalleryScreen()),
			Sample<SourceGrid.Planning.PlanningGrid>("SourceGrid", () => new SourceGridGalleryScreen()),
			Sample<TextLog>("Logging", CreateTextLog, "Edit and select the native text. Text and selection properties reflect the visible editor; AppendText appends through that same editor."),
			Sample<Sphere10.Framework.Windows.Forms.WinForms.TransparentPanel>("Layout", () => Composed(new Sphere10.Framework.Windows.Forms.WinForms.TransparentPanel()))
		};
	}

	private static ControlCatalogEntry Sample<T>(string category, Func<Control> create, string instructions = "Interact with the actual control. The property panel edits this live sample only.")
		=> new ControlCatalogEntry(typeof(T), category, instructions, create);

	private static ControlCatalogEntry Window<T>(Func<Control> create, string instructions = "Open this real form in an owned window. Close it to return to the catalog.") {
		return new ControlCatalogEntry(typeof(T), "Forms", instructions, () => {
			var example = create();
			if (example is Form { Controls.Count: 0 })
				Composed(example);
			return example;
		}, true);
	}

	private static ControlCatalogEntry WizardStep<T>(Func<WinFormsWizardScreen<LogOutputConfiguration>> create)
		=> new ControlCatalogEntry(typeof(T), "Logging / wizards", "Open this step with its actual wizard model and native navigation. Finishing this sample does not open output or create a file.", null, true, owner => ShowLogWizardAsync(owner, create()));

	private static T Composed<T>(T control)
		where T : Control {
		if (control is GroupBox)
			control.Padding = new Padding(12, 28, 12, 12);
		control.Controls.Add(new TextBox { Dock = DockStyle.Top, Text = "Edit this content inside " + control.GetType().Name });
		if (control is RadioButtonPanel) {
			control.Controls.Add(new RadioButton { Text = "Second option", Dock = DockStyle.Top });
			control.Controls.Add(new RadioButton { Text = "First option", Checked = true, Dock = DockStyle.Top });
		}
		return control;
	}

	private static ComboBoxEx Items(ComboBoxEx control) {
		control.Items.AddRange(new object[] { "First choice", "Second choice", "Third choice" });
		control.SelectedIndex = 0;
		return control;
	}

	private static CheckedListBoxEx Items(CheckedListBoxEx control) {
		control.Items.AddRange(new object[] { "Read", "Write", "Execute" });
		control.SetItemChecked(0, true);
		return control;
	}

	private static ApplicationBar CreateApplicationBar() {
		var bar = new ApplicationBar();
		bar.AddItem(new ApplicationBar.Item(new TextBox { Multiline = true, Text = "First section content" }, null, "First section"));
		bar.AddItem(new ApplicationBar.Item(new TextBox { Multiline = true, Text = "Second section content" }, null, "Second section"));
		bar.Disposed += (_, _) => {
			foreach (var item in bar.Items)
				item.MenuControl.Dispose();
		};
		return bar;
	}

	private static Control CreateEntityEditor() {
		var editor = new VisualEntityEditor();
		editor.SetEntity(DataSourceCapabilities.CanRead | DataSourceCapabilities.CanUpdate, CreateEmployee(), false);
		return editor;
	}

	// Keep this settings sample detached from any provider or operational screen.
	private static Control CreateSettingsEditor() {
		var editor = new ApplicationSettingsEditor();
		editor.SetEntity(DataSourceCapabilities.CanRead | DataSourceCapabilities.CanUpdate, new Screens.ScreenHostingDesignTestScreen.ScreenHostingPreferences(), false);
		return editor;
	}

	private static Employee CreateEmployee() => new Employee { ID = 1, FirstName = "Ada", LastName = "Lovelace" };

	private static TestCrudDataSource CreateEmployees() {
		var source = new TestCrudDataSource();
		source.AddEmployee(CreateEmployee());
		source.AddEmployee(new Employee { ID = 2, FirstName = "Grace", LastName = "Hopper" });
		return source;
	}

	private static VisualGridReferenceBindingBase CreateReferenceBinding() {
		return new VisualGridReferenceBinding<Employee>(CreateEmployees(), new[] {
			EmployeeColumn(nameof(Employee.FirstName), "First name", employee => employee.FirstName),
			EmployeeColumn(nameof(Employee.LastName), "Last name", employee => employee.LastName)
		}, employee => employee.FirstName + " " + employee.LastName);
	}

	private static Form CreateVisualGridDialog() {
		var dialog = new VisualGridDialog();
		_ = dialog.SetParametersAsync(new[] { EmployeeColumn(nameof(Employee.FirstName), "First name", employee => employee.FirstName), EmployeeColumn(nameof(Employee.LastName), "Last name", employee => employee.LastName) }, typeof(VisualEntityEditor), DataSourceCapabilities.Default, CreateEmployees());
		return dialog;
	}

	private static Form CreateCrudEditorDialog() {
		var dialog = new VisualEntityEditorDialog();
		dialog.SetEntityEditor(null, new VisualEntityEditor(), DataSourceCapabilities.CanRead, CreateEmployee(), false);
		return dialog;
	}

	private static Form CreateScriptDialog() {
		var database = Tools.Sqlite.Open(":memory:");
		var script = database.CreateSQLBuilder();
		script.Emit("SELECT 1;");
		return new ExecuteScriptForm(database, script);
	}

	private static Control CreateHexEditor() {
		var editor = new HexEditorControl();
		editor.OpenStream(new MemoryStream(HexEditorTestScreen.CreateSampleBytes()));
		return editor;
	}

	// The bare view borrows a document that is released with the view.
	private static Control CreateHexEditorView() {
		var document = new HexEditorDocument(new MemoryStream(HexEditorTestScreen.CreateSampleBytes()));
		var view = new HexEditorView { Viewport = new HexEditorViewport(document) };
		view.Disposed += (_, _) => document.Dispose();
		return view;
	}

	private static Form CreateHexEditorForm() {
		var form = new HexEditorForm();
		form.OpenStream(new MemoryStream(HexEditorTestScreen.CreateSampleBytes()), "Sample bytes");
		return form;
	}

	private static Control CreateImageNavigator() {
		var images = new[] { CreateImage(Color.SteelBlue), CreateImage(Color.SeaGreen) };
		var navigator = new ImageNavigator { Images = images, ImageAreaSizeMode = PictureBoxSizeMode.Zoom };
		navigator.Disposed += (_, _) => {
			foreach (var image in images)
				image.Dispose();
		};
		return navigator;
	}

	private static Bitmap CreateImage(Color color) {
		var bitmap = new Bitmap(240, 160);
		using var graphics = Graphics.FromImage(bitmap);
		graphics.Clear(color);
		graphics.DrawEllipse(Pens.White, 30, 25, 180, 110);
		return bitmap;
	}

	private static Control CreatePictureBox() {
		var image = CreateImage(Color.SteelBlue);
		var picture = new PictureBoxEx { Image = image, SizeMode = PictureBoxSizeMode.Zoom };
		picture.Disposed += (_, _) => image.Dispose();
		return picture;
	}

	private static Control CreateImageLink() {
		var image = CreateImage(Color.SteelBlue);
		var link = new ImageLinkLabel { Text = "Click the image link", Image = image, EnableMouseEffect = true, BorderWidth = 2, BorderRound = 12 };
		link.Click += (_, _) => link.Text = "ImageLinkLabel clicked";
		link.Disposed += (_, _) => image.Dispose();
		return link;
	}

	private static Control CreatePopup() {
		var popup = new PopupDropDown(true);
		popup.Items.Add(new ToolStripControlHost(new TextBox { Multiline = true, Text = "Edit this popup content", Size = new Size(300, 120) }));
		return popup;
	}

	private static Control CreateCloseOrExitButton() {
		var button = new CloseOrExitButton { Height = 36 };
		button.Click += (_, _) => button.Text = "Close selected";
		button.ExitApplicationClick += (_, _) => button.Text = "Exit selected";
		return button;
	}

	private static Control CreateImageComboBox() {
		var images = new[] { CreateImage(Color.SteelBlue), CreateImage(Color.SeaGreen) };
		var combo = new ImageComboBox();
		combo.SetChoices(new[] { new ImageComboBoxItem("Blue", images[0]), new ImageComboBoxItem("Green", images[1]) });
		combo.SelectedChoice = combo.Choices[0];
		combo.Disposed += (_, _) => {
			foreach (var image in images)
				image.Dispose();
		};
		return combo;
	}

	private static Control CreateHotKeyCommands() => new HotKeyCommandEditor {
		Commands = new[] {
			new HotKeyCommand("sample.toggle", "Toggle sample", Keys.Control | Keys.Alt | Keys.T, () => { }) { Group = "Sample" },
			new HotKeyCommand("sample.reset", "Reset sample", Keys.Control | Keys.Alt | Keys.R, () => { }) { Group = "Sample" }
		}
	};

	private static Control CreateMonitorLayout() => new MonitorLayoutControl {
		Items = new[] {
			new MonitorLayoutItem { Key = "sample-left", Label = "1", Caption = "Sample primary", Bounds = new Rectangle(0, 0, 1920, 1080), IsPrimary = true },
			new MonitorLayoutItem { Key = "sample-right", Label = "2", Caption = "Sample secondary", Bounds = new Rectangle(1920, 0, 1280, 1024), Accent = Color.SeaGreen }
		},
		SelectedKey = "sample-left"
	};

	private static async Task ShowNotificationAsync(Control owner) {
		using var notification = new OnScreenNotificationForm { Owner = owner.FindForm() };
		var dismissed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		notification.Disposed += (_, _) => dismissed.TrySetResult();
		notification.VisibleChanged += (_, _) => {
			if (!notification.Visible)
				dismissed.TrySetResult();
		};
		notification.ShowMessage("Sphere10 control catalog", Screen.FromControl(owner));
		await dismissed.Task;
	}

	private static Control CreateSplitButton() {
		var button = new SplitButton { Text = "Action and menu", Height = 36, ContextMenuStrip = new ContextMenuStrip() };
		button.ContextMenuStrip.Items.Add("First action");
		button.ContextMenuStrip.Items.Add("Second action");
		button.Disposed += (_, _) => button.ContextMenuStrip?.Dispose();
		return button;
	}

	private static Control CreateObjectTextCopyButton()
		=> new ObjectTextCopyButton { Source = CreateCopySample(), Title = "Sample Adapter", Height = 36 };

	private static Control CreateObjectTextCopyCommand() {
		var strip = new ToolStrip();
		var command = new ObjectTextCopyToolStripButton { Source = CreateCopySample(), Title = "Sample Adapter" };
		var result = new ToolStripLabel("No text made yet");
		command.Copying += (_, e) => result.Text = $"Made {e.Format} text";
		strip.Items.Add(command);
		strip.Items.Add(result);
		return strip;
	}

	private static object CreateCopySample()
		=> new Dictionary<string, object> { ["Name"] = "Ethernet", ["Status"] = "Up", ["Speed"] = "1 Gbps", ["Addresses"] = new[] { "192.168.1.20", "fe80::1" } };

	private static Control CreateLogScreen() {
		var screen = new LogScreen();
		screen.Load += (_, _) => screen.BeginInvoke((Action)(() => screen.Logger.Info("A sample message in the real LogScreen.")));
		return screen;
	}

	private static WinFormsActionWizard<LogOutputConfiguration> CreateLogWizard(params WinFormsWizardScreen<LogOutputConfiguration>[] screens) {
		var builder = new WinFormsWizardBuilder<LogOutputConfiguration>()
			.WithTitle("Sample logging configuration")
			.WithModel(new LogOutputConfiguration { Destination = LogOutputDestination.File, FilePath = "sample.log" })
			.OnFinished(_ => Task.FromResult(Result.Success))
			.OnCancelled(_ => Result.Success);
		foreach (var screen in screens)
			builder.AddScreen(screen);
		return builder.Build();
	}

	private static async Task ShowLogWizardAsync(Control owner, params WinFormsWizardScreen<LogOutputConfiguration>[] screens) {
		using var wizard = CreateLogWizard(screens);
		await wizard.Start(owner.FindForm());
	}

	private static Control CreateScreenHost() {
		var block = new ApplicationBlockBuilder()
			.WithName("Catalog example")
			.AddScreen<ControlCatalogHostedScreen>("Example screen")
			.Build();
		var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		host.Disposed += (_, _) => block.Dispose();
		host.InitializeScreens(new[] { block });
		host.ActivateScreen(block, typeof(ControlCatalogHostedScreen));
		return host;
	}

	private static Control CreateMainForm(MainForm form) {
		var block = new ApplicationBlockBuilder()
			.WithName("Catalog shell example")
			.AddScreen<ControlCatalogHostedScreen>("Editable native screen")
			.Build();
		form.Disposed += (_, _) => block.Dispose();
		form.ScreenHost.InitializeScreens(new[] { block });
		form.ScreenHost.ActivateScreen(block, typeof(ControlCatalogHostedScreen));
		return form;
	}

	private static Control CreateScreenTabs() {
		var tabs = new ApplicationScreenTabControl();
		tabs.TabPages.Add(new TabPage("First native tab"));
		tabs.TabPages.Add(new TabPage("Second native tab"));
		tabs.TabPages[0].Controls.Add(new TextBox { Dock = DockStyle.Top, Text = "Edit the first tab" });
		tabs.TabPages[1].Controls.Add(new TextBox { Dock = DockStyle.Top, Text = "Edit the second tab" });
		return tabs;
	}

	private static async Task ShowDetachedScreenAsync(Control owner) {
		using var block = new ApplicationBlockBuilder()
			.WithName("Detached catalog example")
			.AddScreen<ControlCatalogHostedScreen>("Native detached screen")
			.Build();
		using var host = new FormsUI.ApplicationScreenHost { ScreenMode = ScreenMode.MultiView };
		host.InitializeScreens(new[] { block });
		var screen = await host.OpenScreenAsync(block, block.ScreenDefinitions.Single());
		await ShowDetachedScreenAsync(owner, host, screen);
	}

	// The supplied host retains screen and settings ownership throughout the detached window's lifetime.
	private static async Task ShowDetachedScreenAsync(Control owner, FormsUI.IApplicationScreenHost host, ApplicationScreen screen) {
		Guard.Ensure(await host.ShowScreenUndockedAsync(screen), "The sample screen could not be detached.");
		var form = screen.FindForm();
		var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		form.Disposed += (_, _) => closed.TrySetResult();
		form.Owner = owner.FindForm();
		await closed.Task;
	}

	// Launch the real configured grid so its header menu retains the existing settings owner.
	private static async Task ShowGridConfigurationMenuAsync(Control owner) {
		var catalog = (ApplicationScreen)owner;
		var block = catalog.Block.Parent.Blocks.Cast<FormsUI.IApplicationBlock>().Single(candidate => candidate.ScreenDefinitions.Any(definition => definition.ScreenType == typeof(VisualGridTestScreen)));
		using var screen = new VisualGridTestScreen { Block = block };
		screen.Tag = screen.Controls.Find("_crudGrid", true).OfType<VisualGrid>().Single().HeaderContextMenuStrip;
		await ShowDetachedScreenAsync(owner, catalog.Host, screen);
	}

	private static VisualGridColumn<Employee> EmployeeColumn(string property, string caption, Func<Employee, object> value)
		=> new VisualGridColumn<Employee> { PropertyName = property, ColumnName = caption, PropertyValue = value, DisplayType = VisualGridCellDisplayType.Text, DataType = typeof(string) };

	private static Control CreateMultiSelectionButton() {
		var button = new MultiSelectionButton { Text = "Choose an action", Height = 36 };
		button.ButtonsItems.Add(new SubButtonItem("First action", (_, _) => button.Text = "First action selected"));
		button.ButtonsItems.Add(new SubButtonItem("Second action", (_, _) => button.Text = "Second action selected"));
		return button;
	}

	private static async Task ShowOptionsAsync(Control owner) {
		var application = ((ApplicationScreen)owner).Block.Parent;
		using var dialog = new ApplicationSettingsDialog(application, Sphere10Framework.Instance.ServiceProvider) { Text = "ApplicationSettingsDialog — Options" };
		await dialog.ShowDialogAsync(owner);
	}

	private static async Task ShowLoggingConfigurationAsync(Control owner) {
		using var selector = new LogOutputSelectorControl();
		await selector.ShowConfigurationAsync(owner);
		await selector.DisposeAsync();
	}

	private static Task ShowDropDownAsync(Control owner) {
		using var content = new TextBox { Multiline = true, Text = "Edit this dropdown's content", Size = new Size(320, 180) };
		using var dropdown = new DropDownForm(content, owner, owner.FindForm());
		dropdown.ShowDropDown();
		return Task.CompletedTask;
	}

	private static async Task ShowExpandingCircleAsync(Control owner) {
		using var circle = new ExpandingCircle { Enabled = true };
		var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		circle.FormClosed += (_, _) => closed.TrySetResult();
		circle.Location = owner.PointToScreen(new Point(owner.Width / 2 - circle.Width / 2, owner.Height / 2 - circle.Height / 2));
		circle.Show(owner.FindForm());
		circle.StartExpanding();
		await closed.Task;
	}

	private static async Task ShowAlphaFormAsync(Control owner) {
		using var image = CreateImage(Color.SteelBlue);
		using var form = new PerPixelAlphaForm();
		using var timer = new System.Windows.Forms.Timer { Interval = 5000 };
		form.SetBitmap(image);
		form.Click += (_, _) => form.Close();
		timer.Tick += (_, _) => form.Close();
		timer.Start();
		await form.ShowDialogAsync(owner);
	}

	private static Control CreateSplashScreen() {
		var splash = new SplashScreen();
		splash.UpdateTitle("Sphere10 control catalog");
		splash.UpdateSubTitle("Sample progress display — close to return to the catalog");
		splash.Controls.Add(new Button { Text = "Close sample", Dock = DockStyle.Bottom, DialogResult = DialogResult.OK });
		return splash;
	}

	private static Control CreateChoiceSelector() {
		var strip = new ToolStrip();
		var selector = new ToolStripChoiceSelector();
		var result = new ToolStripLabel();
		selector.SetItems(new object[] { "First choice", "Second choice", "Third choice" });
		selector.SelectedIndexChanged += (_, _) => result.Text = "Selected: " + selector.SelectedItem;
		selector.SelectedIndex = 0;
		strip.Items.Add(selector);
		strip.Items.Add(result);
		return strip;
	}

	// The menu borrows the toolbar's commands, so each entry shows the caption and state its command has when the menu opens.
	private static Control CreateCommandMenu() {
		var result = new Label { AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(3, 6, 3, 3), Text = "Choose a command from the toolbar or from the Commands menu." };
		var refresh = new ToolStripButton("Refresh");
		var export = new ToolStripButton("Export");
		var delete = new ToolStripButton("Delete") { Enabled = false };
		refresh.Click += (_, _) => result.Text = "Refresh was chosen.";
		export.Click += (_, _) => result.Text = "Export was chosen.";
		var toolBar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
		toolBar.Items.AddRange(new ToolStripItem[] { refresh, export, delete });
		var menu = new ToolStripCommandMenu("&Commands");
		menu.AddCommands(refresh, export);
		menu.AddSeparator();
		menu.AddCommand(delete);
		var menuStrip = new MenuStrip { Dock = DockStyle.Top };
		menuStrip.Items.Add(menu);
		var panel = new Panel { Size = new Size(420, 96) };
		panel.Controls.AddRange(new Control[] { result, toolBar, menuStrip });
		return panel;
	}

	private static Control CreateRecurrenceEditor() => new Book.CalendarRecurrenceEditor {
		Recurrence = CalendarRecurrence.Weekly(DateTime.Today.AddHours(9), CalendarDaysOfWeek.Monday | CalendarDaysOfWeek.Thursday, 2)
	};

	private static Control CreateCheckBoxCommand() {
		var strip = new ToolStrip();
		var option = new ToolStripCheckBox { Text = "Flatten Window Hierarchy" };
		var result = new ToolStripLabel("Hierarchy");
		option.CheckedChanged += () => result.Text = option.Checked ? "Flat" : "Hierarchy";
		strip.Items.AddRange(new ToolStripItem[] { option, result });
		return strip;
	}

	// The sample operation reports its state back, as a real owner does once its start or stop has completed.
	private static Control CreateTrackBarCommand() {
		var strip = new ToolStrip();
		var slider = new ToolStripTrackBar { Minimum = 1, Maximum = 64, Value = 16 };
		var result = new ToolStripLabel("16");
		slider.ValueChanged += () => result.Text = slider.Value.ToString();
		strip.Items.AddRange(new ToolStripItem[] { new ToolStripLabel("Bytes per row:"), slider, result });
		return strip;
	}

	private static Control CreateStartStopCommand() {
		var strip = new ToolStrip();
		var command = new ToolStripStartStopButton { StartText = "Start Capture…", StopText = "Stop Capture" };
		// A command that pauses and resumes shows pause bars while running, so it does not read as a second stop command
		var display = new ToolStripStartStopButton { StartText = "Resume Display", StopText = "Pause Display", Pauses = true, Running = true };
		var result = new ToolStripLabel("Stopped");
		command.StartRequested += () => { command.Running = true; result.Text = "Capturing"; };
		command.StopRequested += () => { command.Running = false; result.Text = "Stopped"; };
		display.StartRequested += () => display.Running = true;
		display.StopRequested += () => display.Running = false;
		strip.Items.Add(command);
		strip.Items.Add(display);
		strip.Items.Add(result);
		return strip;
	}

	private static Control CreateStartStopButton() {
		var button = new StartStopButton { StartText = "Start Monitoring", StopText = "Stop Monitoring", Height = 36 };
		button.StartRequested += () => button.Running = true;
		button.StopRequested += () => button.Running = false;
		return button;
	}

	private static Control CreateSidebarToggle() {
		var panel = new Panel();
		var strip = new ToolStrip { Dock = DockStyle.Top };
		var toggle = new SidebarToggleButton();
		var sidebar = new TextBox { Multiline = true, Text = "Sidebar content", Dock = DockStyle.Left, Width = 160 };
		toggle.CheckedChanged += (_, _) => sidebar.Visible = toggle.Checked;
		strip.Items.Add(toggle);
		panel.Controls.Add(sidebar);
		panel.Controls.Add(strip);
		return panel;
	}

	private static Control CreateLoadingItem() {
		var strip = new ToolStrip();
		var loading = new LoadingCircleToolStripMenuItem();
		var toggle = new ToolStripButton("Animate") { CheckOnClick = true };
		toggle.CheckedChanged += (_, _) => loading.LoadingCircleControl.Active = toggle.Checked;
		strip.Items.Add(loading);
		strip.Items.Add(toggle);
		return strip;
	}

	private static Control CreatePlaceholder() {
		var extender = new PlaceHolderTextExtender();
		var editor = new TextBox();
		var panel = new UserControlEx { Tag = extender };
		editor.Dock = DockStyle.Top;
		panel.Controls.Add(editor);
		panel.Load += (_, _) => extender.SetPlaceHolderText(editor, "PlaceHolderTextExtender — type here");
		panel.Disposed += (_, _) => extender.Dispose();
		return panel;
	}

	private static Control CreateBitmapButton() {
		var colors = new[] { Color.SteelBlue, Color.DarkOrange, Color.SeaGreen, Color.MediumPurple, Color.Gray };
		var states = new[] { "Normal", "Pressed", "Focused", "Hover", "Disabled" };
		var image = new Bitmap(180 * states.Length, 54);
		using (var graphics = Graphics.FromImage(image)) {
			for (var index = 0; index < states.Length; index++) {
				using var fill = new SolidBrush(colors[index]);
				graphics.FillRectangle(fill, index * 180, 0, 180, 54);
				graphics.DrawString(states[index], SystemFonts.MessageBoxFont, Brushes.White, index * 180 + 16, 18);
			}
		}
		var panel = new UserControlEx();
		var button = new BitmapButton { Image = image, Size = new Size(180, 54), Location = new Point(12, 12) };
		var disabled = new CheckBox { Text = "Disable button", AutoSize = true, Location = new Point(12, 82) };
		disabled.CheckedChanged += (_, _) => button.Enabled = !disabled.Checked;
		panel.Controls.Add(button);
		panel.Controls.Add(disabled);
		panel.Disposed += (_, _) => image.Dispose();
		return panel;
	}

	private static Control CreateButtonTextBox() {
		var editor = new ButtonTextBox { Text = "Editable text with an embedded button" };
		editor.Button.Text = "Clear";
		editor.ButtonClick += (_, _) => editor.Clear();
		return editor;
	}

	private static Control CreateValidatedEditor() {
		var editor = new ValidatedTextBoxButton { Value = "Edit a value" };
		editor.Button.Text = "Clear";
		editor.Button.Click += (_, _) => editor.Value = string.Empty;
		return editor;
	}

	private static Control CreateTypeEditor() {
		var validator = new Sphere10.Framework.TypeConverterValidator(typeof(Color));
		var editor = new TextBoxUITypeEditor { Validator = validator, Value = Color.SteelBlue };
		editor.Disposed += (_, _) => validator.Dispose();
		return editor;
	}

	private static Control CreateTextLog() {
		var log = new TextLog { Text = "TextLog's actual editable text surface.\r\nTry typing and selecting text here." };
		return log;
	}

	private static Control CreateRadioGroups() {
		var panel = new RadioButtonPanel();
		var first = new RadioGroupBox { Text = "First profile", DisableChildrenIfUnchecked = true, Size = new Size(300, 110), Location = new Point(12, 12), Padding = new Padding(12, 28, 12, 12) };
		var second = new RadioGroupBox { Text = "Second profile", DisableChildrenIfUnchecked = true, Size = new Size(300, 110), Location = new Point(12, 136), Padding = new Padding(12, 28, 12, 12) };
		var neither = new RadioButton { Text = "Neither profile", AutoSize = true, Location = new Point(12, 264) };
		first.Controls.Add(new TextBox { Dock = DockStyle.Top, Text = "First profile draft" });
		second.Controls.Add(new TextBox { Dock = DockStyle.Top, Text = "Second profile draft" });
		panel.Controls.Add(first);
		panel.Controls.Add(second);
		panel.Controls.Add(neither);
		first.Checked = true;
		return panel;
	}
}

