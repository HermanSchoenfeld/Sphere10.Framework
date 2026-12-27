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
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using Sphere10.Framework.Windows.Forms.VisualCalendar;
using VisualCalendarControl = Sphere10.Framework.Windows.Forms.VisualCalendar.VisualCalendar;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>
/// The notices a calendar raises as an appointment is dragged and dropped, what it tells the user while the appointment is over a
/// cell, and the picture of a column heading. A real drag runs the system's drag loop, which needs the mouse, so each case calls the
/// step the loop would call.
/// </summary>
[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class VisualCalendarDragTests {
	private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic;

	[Test]
	public void DragAndDropStartWithOnlyAResizeSubscriber() {
		VisualCalendarAppearanceTests.RunWithMessageLoop(async owner => {
			var (book, source) = await ShowAsync(owner);
			using var owned = book;
			// The drag and drop notices once tested the resize event before raising their own, which failed for a consumer that
			// listened to resizing alone.
			book.AppointmentResizingFinished += _ => { };
			var column = source.GetColumns().First();
			var appointment = source.GetAppointments(column).First();
			var formsBefore = OpenForms();

			// Model cell (column 0, row 2) is "Site inspection", and row 5 of that column is free.
			Assert.That(StartDrag(book, 0, 2), Is.True);
			Assert.That(StartDrop(book, column, appointment, 0, 5), Is.True);
			Assert.That(OpenForms().Except(formsBefore), Is.Empty, "A failed notice shows an error dialog.");
		});
	}

	[Test]
	public void DragAndDropStartCanBeCancelledByTheirSubscribers() {
		VisualCalendarAppearanceTests.RunWithMessageLoop(async owner => {
			var (book, source) = await ShowAsync(owner);
			using var owned = book;
			var column = source.GetColumns().First();
			var appointment = source.GetAppointments(column).First();
			Appointment dragged = null, dropped = null;
			DateTime droppedAt = default;
			book.AppointmentDragStarting += args => {
				dragged = args.Appointment;
				args.Cancel = true;
			};
			book.AppointmentDropStarting += args => {
				dropped = args.Appointment;
				droppedAt = args.StartTime;
				args.Cancel = true;
			};

			Assert.That(StartDrag(book, 0, 2), Is.False);
			Assert.That(dragged, Is.SameAs(appointment));
			Assert.That(StartDrop(book, column, appointment, 0, 5), Is.False);
			Assert.That(dropped, Is.SameAs(appointment));
			Assert.That(droppedAt, Is.EqualTo(appointment.StartTime.AddHours(3)), "Row 5 is three hourly rows below the appointment's row 2.");
		});
	}

	[Test]
	public void DraggingOverAFreeTimeSaysWhenTheAppointmentWouldRunAndWhatDroppingDoes() {
		VisualCalendarAppearanceTests.RunWithMessageLoop(async owner => {
			var (book, source) = await ShowAsync(owner);
			using var owned = book;
			var column = source.GetColumns().First();
			var appointment = source.GetAppointments(column).First();
			var day = appointment.StartTime.Date;
			var drag = NewDrag(column, appointment);

			// "Site inspection" runs 02:00 to 03:00 in the first column. Row 5 of that column is free.
			Assert.That(DragOver(book, drag, 0, 5), Is.True);
			Assert.That(Feedback(drag), Is.EqualTo(new AppointmentDropAssessment(true, "Reschedule 05:00 – 06:00", "Moves Site inspection from 02:00 – 03:00.")));

			// Row 8 of the third column is free too.
			Assert.That(DragOver(book, drag, 2, 8), Is.True);
			Assert.That(Feedback(drag), Is.EqualTo(new AppointmentDropAssessment(true, "Reschedule 08:00 – 09:00", "Moves Site inspection from Resource 1 to Resource 3.")));

			Assert.That(DragOver(book, drag, 0, 2), Is.True);
			Assert.That(Feedback(drag), Is.EqualTo(new AppointmentDropAssessment(true, "Reschedule 02:00 – 03:00", "Site inspection stays where it is.")));
			Assert.That(appointment.StartTime, Is.EqualTo(day.AddHours(2)), "Dragging over a cell changes nothing.");
		});
	}

	[Test]
	public void DraggingOverATakenTimeIsRefusedWithTheSourcesReason() {
		VisualCalendarAppearanceTests.RunWithMessageLoop(async owner => {
			var (book, source) = await ShowAsync(owner);
			using var owned = book;
			var column = source.GetColumns().First();
			var appointment = source.GetAppointments(column).First();
			var drag = NewDrag(column, appointment);

			// "Fleet servicing" holds the second column from 02:00 to 11:00.
			Assert.That(DragOver(book, drag, 1, 4), Is.False);
			Assert.That(Feedback(drag), Is.EqualTo(new AppointmentDropAssessment(false, "Cannot Reschedule 04:00 – 05:00", "Resource 2 has Fleet servicing from 02:00 – 11:00.")));
		});
	}

	[Test]
	public void ADraggingSubscriberCanRefuseWithItsOwnReasonOrWithNone() {
		VisualCalendarAppearanceTests.RunWithMessageLoop(async owner => {
			var (book, source) = await ShowAsync(owner);
			using var owned = book;
			var columns = source.GetColumns().ToArray();
			var appointment = source.GetAppointments(columns[0]).First();
			var offered = new List<AppointmentDropAssessment>();
			book.AppointmentDragging += args => {
				offered.Add(new AppointmentDropAssessment(args.IsDestinationCompatible, args.Title, args.Detail));
				if (args.DestinationColumn == columns[2]) {
					args.IsDestinationCompatible = false;
					args.Detail = "Resource 3 is closed for maintenance.";
				} else if (args.DestinationColumn == columns[3])
					args.IsDestinationCompatible = false;
				else if (args.DestinationColumn == columns[4]) {
					args.Title = "Swap 05:00 – 06:00";
					args.Detail = "Swaps Site inspection with the night shift.";
				}
			};
			var drag = NewDrag(columns[0], appointment);

			Assert.That(DragOver(book, drag, 2, 8), Is.False);
			Assert.That(offered.Single(), Is.EqualTo(new AppointmentDropAssessment(true, "Reschedule 08:00 – 09:00", "Moves Site inspection from Resource 1 to Resource 3.")), "A subscriber is shown what the calendar would say.");
			Assert.That(Feedback(drag), Is.EqualTo(new AppointmentDropAssessment(false, "Cannot Reschedule 08:00 – 09:00", "Resource 3 is closed for maintenance.")));

			// Rows 0 to 7 of the fourth column are free, and its subscriber gives no reason.
			Assert.That(DragOver(book, drag, 3, 5), Is.False);
			Assert.That(Feedback(drag), Is.EqualTo(new AppointmentDropAssessment(false, "Cannot Reschedule 05:00 – 06:00", "Resource 4 is not available at that time.")));

			Assert.That(DragOver(book, drag, 4, 5), Is.True);
			Assert.That(Feedback(drag), Is.EqualTo(new AppointmentDropAssessment(true, "Swap 05:00 – 06:00", "Swaps Site inspection with the night shift.")));
		});
	}

	[Test]
	public void OneDragAsksOncePerCellAndTheNextDragAsksAgain() {
		VisualCalendarAppearanceTests.RunWithMessageLoop(async owner => {
			var (book, source) = await ShowAsync(owner);
			using var owned = book;
			var column = source.GetColumns().First();
			var appointment = source.GetAppointments(column).First();
			var asked = 0;
			var refuse = false;
			book.AppointmentDragging += args => {
				asked++;
				args.IsDestinationCompatible = !refuse;
			};

			var first = NewDrag(column, appointment);
			Assert.That(DragOver(book, first, 0, 5), Is.True);
			Assert.That(DragOver(book, first, 0, 5), Is.True);
			Assert.That(asked, Is.EqualTo(1), "The mouse moves many times within one cell.");

			// The calendar once remembered the last cell of the drag before, and answered for it without asking.
			refuse = true;
			var second = NewDrag(column, appointment);
			Assert.That(DragOver(book, second, 0, 5), Is.False);
			Assert.That(asked, Is.EqualTo(2));
		});
	}

	[Test]
	public void ADropOnAFreeTimeMovesTheAppointment() {
		VisualCalendarAppearanceTests.RunWithMessageLoop(async owner => {
			var (book, source) = await ShowAsync(owner);
			using var owned = book;
			var columns = source.GetColumns().ToArray();
			var appointment = source.GetAppointments(columns[0]).First();
			var day = appointment.StartTime.Date;
			var drag = NewDrag(columns[0], appointment);

			// Row 8 of the third column is free.
			Assert.That(DragOver(book, drag, 2, 8), Is.True);
			Drop(book, drag, 2, 8);
			Assert.That(source.GetAppointments(columns[2]), Does.Contain(appointment));
			Assert.That(source.GetAppointments(columns[0]), Does.Not.Contain(appointment));
			Assert.That(appointment.StartTime, Is.EqualTo(day.AddHours(8)));
		});
	}

	[Test]
	public void ADropTheSourceRefusesIsNotPerformed() {
		VisualCalendarAppearanceTests.RunWithMessageLoop(async owner => {
			var schedule = VisualCalendarAppearanceTests.CreateSchedule();
			var columns = schedule.GetColumns().ToArray();
			// The third column's resource is away, which the source's check of the time knows nothing of
			var source = new RuledSource(schedule) { Away = columns[2] };
			using var book = await ShowAsync(owner, source);
			var appointment = schedule.GetAppointments(columns[0]).First();
			var start = appointment.StartTime;
			var formsBefore = OpenForms();

			var drag = NewDrag(columns[0], appointment);
			Assert.That(DragOver(book, drag, 2, 8), Is.False);
			Assert.That(Feedback(drag), Is.EqualTo(new AppointmentDropAssessment(false, "Cannot Reschedule 08:00 – 09:00", "Resource 3 is away.")));
			Drop(book, drag, 2, 8);
			Assert.That(source.Rescheduled, Is.Zero, "The user saw the red frame and the reason, and let go.");

			// A drop on a cell the drag was never over is asked about as it lands
			Drop(book, NewDrag(columns[0], appointment), 2, 9);
			Assert.That(source.Rescheduled, Is.Zero);
			Assert.That(schedule.GetAppointments(columns[0]), Does.Contain(appointment));
			Assert.That(appointment.StartTime, Is.EqualTo(start));
			Assert.That(OpenForms().Except(formsBefore), Is.Empty, "A refused drop is no error.");
		});
	}

	[Test]
	public void ADropADraggingSubscriberRefusesIsNotPerformed() {
		VisualCalendarAppearanceTests.RunWithMessageLoop(async owner => {
			var (book, source) = await ShowAsync(owner);
			using var owned = book;
			var columns = source.GetColumns().ToArray();
			var appointment = source.GetAppointments(columns[0]).First();
			var start = appointment.StartTime;
			book.AppointmentDragging += args => {
				if (args.DestinationColumn == columns[2])
					args.IsDestinationCompatible = false;
			};
			var dropsAsked = 0;
			book.AppointmentDropStarting += _ => dropsAsked++;

			var drag = NewDrag(columns[0], appointment);
			Assert.That(DragOver(book, drag, 2, 8), Is.False);
			Drop(book, drag, 2, 8);
			Assert.That(source.GetAppointments(columns[0]), Does.Contain(appointment));
			Assert.That(appointment.StartTime, Is.EqualTo(start));
			Assert.That(dropsAsked, Is.Zero, "A drop that was refused while dragging does not start.");
		});
	}

	[Test]
	public void ADropTheSourceAcceptsIsPerformedWhateverItsCheckOfTheTimeSays() {
		VisualCalendarAppearanceTests.RunWithMessageLoop(async owner => {
			var schedule = VisualCalendarAppearanceTests.CreateSchedule();
			var columns = schedule.GetColumns().ToArray();
			// The source's assessment is its whole answer: the user is shown a green frame, so the drop happens
			var source = new RuledSource(schedule) { TimeIsAvailable = false };
			using var book = await ShowAsync(owner, source);
			var appointment = schedule.GetAppointments(columns[0]).First();
			var day = appointment.StartTime.Date;

			var drag = NewDrag(columns[0], appointment);
			Assert.That(DragOver(book, drag, 2, 8), Is.True);
			Drop(book, drag, 2, 8);
			Assert.That(source.Rescheduled, Is.EqualTo(1));
			Assert.That(schedule.GetAppointments(columns[2]), Does.Contain(appointment));
			Assert.That(appointment.StartTime, Is.EqualTo(day.AddHours(8)));
		});
	}

	[TestCase(true)]
	[TestCase(false)]
	public void TheDragPictureFramesTheAppointmentInGreenOrRedUnderABubble(bool canDrop) {
		const int Border = 4;
		using var appointment = new Bitmap(120, 60);
		using (var graphics = Graphics.FromImage(appointment))
			graphics.Clear(Color.Blue);
		var feedback = canDrop
			? new AppointmentDropAssessment(true, "Reschedule 05:00 – 06:00", "Moves Site inspection from Resource 1 to Resource 3.")
			: new AppointmentDropAssessment(false, "Cannot Reschedule 04:00 – 05:00", "Resource 2 has Fleet servicing from 02:00 – 11:00.");
		var frameColor = (canDrop ? AppointmentDragImage.AcceptedColor : AppointmentDragImage.RefusedColor).ToArgb();

		using var font = new Font("Segoe UI", 9F);
		using var image = AppointmentDragImage.Create(appointment, feedback, font, Border);
		var picture = image.Bitmap;
		var frame = image.AppointmentBounds;
		var bubble = image.BubbleBounds;

		// The appointment's own picture, unchanged, with the mouse at its top left corner as before
		Assert.That(frame.Size, Is.EqualTo(appointment.Size));
		Assert.That(image.HotSpot, Is.EqualTo(frame.Location));
		Assert.That(picture.GetPixel(frame.Left, frame.Top).ToArgb(), Is.EqualTo(Color.Blue.ToArgb()));
		Assert.That(picture.GetPixel(frame.Right - 1, frame.Bottom - 1).ToArgb(), Is.EqualTo(Color.Blue.ToArgb()));

		// Four pixels of border on every side, and no fifth
		Assert.That(frame.Left, Is.EqualTo(Border));
		Assert.That(picture.Height, Is.EqualTo(frame.Bottom + Border));
		var middle = frame.Top + frame.Height / 2;
		for (var step = 1; step <= Border; step++) {
			Assert.That(picture.GetPixel(frame.Left - step, middle).ToArgb(), Is.EqualTo(frameColor), $"Left, pixel {step}");
			Assert.That(picture.GetPixel(frame.Right - 1 + step, middle).ToArgb(), Is.EqualTo(frameColor), $"Right, pixel {step}");
			Assert.That(picture.GetPixel(frame.Right - 2, frame.Top - step).ToArgb(), Is.EqualTo(frameColor), $"Top, pixel {step}");
			Assert.That(picture.GetPixel(frame.Left + 1, frame.Bottom - 1 + step).ToArgb(), Is.EqualTo(frameColor), $"Bottom, pixel {step}");
		}
		Assert.That(picture.GetPixel(frame.Right + Border, middle).A, Is.Zero, "Nothing is drawn beside the border.");

		// The bubble sits above the border, is outlined in the same colour and holds text
		Assert.That(bubble.Bottom, Is.LessThanOrEqualTo(frame.Top - Border));
		Assert.That(bubble.Top, Is.Zero);
		Assert.That(bubble.Width, Is.GreaterThan(TextRenderer.MeasureText(feedback.Title, font).Width / 2));
		Assert.That(picture.GetPixel(bubble.Left + bubble.Width / 2, bubble.Top).ToArgb(), Is.EqualTo(frameColor), "The bubble's outline");
		var written = 0;
		for (var x = bubble.Left + 4; x < bubble.Right - 4; x++)
			for (var y = bubble.Top + 4; y < bubble.Bottom - 4; y++)
				if (picture.GetPixel(x, y).GetBrightness() < 0.35F)
					written++;
		Assert.That(written, Is.GreaterThan(100), "The title and the detail are written in the bubble.");

		// Windows accepts the picture as a cursor whose hot spot is the appointment's corner
		Assert.That(image.Cursor.Handle, Is.Not.EqualTo(IntPtr.Zero));
		Assert.That(image.Cursor.HotSpot, Is.EqualTo(image.HotSpot));
		Save(picture, canDrop ? "calendar-drag-accepted" : "calendar-drag-refused");
	}

	[Test]
	public void ALongReasonWrapsInsideTheBubble() {
		using var appointment = new Bitmap(90, 40);
		using var font = new Font("Segoe UI", 9F);
		var reason = "Resource 2 cannot take this job because its operator holds no dogging ticket and the job requires one for every lift over ten tonnes.";
		using var shortImage = AppointmentDragImage.Create(appointment, new AppointmentDropAssessment(false, "Cannot Reschedule 04:00 – 05:00", "Resource 2 is booked."), font, 4);
		using var longImage = AppointmentDragImage.Create(appointment, new AppointmentDropAssessment(false, "Cannot Reschedule 04:00 – 05:00", reason), font, 4);

		Assert.That(longImage.BubbleBounds.Width, Is.LessThanOrEqualTo(AppointmentDragImage.MaximumBubbleWidth));
		Assert.That(longImage.BubbleBounds.Height, Is.GreaterThan(shortImage.BubbleBounds.Height + font.Height), "The reason takes more lines, not more width.");
		Assert.That(longImage.Bitmap.Width, Is.GreaterThanOrEqualTo(longImage.BubbleBounds.Right));
		Save(longImage.Bitmap, "calendar-drag-long-reason");
	}

	[Test]
	public void AColumnHeadingShowsItsPicture() {
		VisualCalendarAppearanceTests.RunWithMessageLoop(async owner => {
			var source = VisualCalendarAppearanceTests.CreateSchedule();
			using var picture = new Bitmap(16, 16);
			source.GetColumns().ElementAt(1).Image = picture;
			using var book = new VisualCalendarControl { Dock = DockStyle.Fill };
			owner.Controls.Add(book);
			book.DataSource = source;
			await Task.Yield();
			var grid = book.Controls.OfType<SourceGrid.Grid>().Single();

			// The grid adds two time columns before the first data column.
			Assert.That(((SourceGrid.Cells.Cell)grid[0, 2]).Image, Is.Null);
			Assert.That(((SourceGrid.Cells.Cell)grid[0, 3]).Image, Is.SameAs(picture));
			Assert.That(grid[0, 3].DisplayText, Is.EqualTo("Resource 2"));

			// The picture sits above the name, and the heading row is taller by the picture so both of the name's lines keep their room.
			var view = (SourceGrid.Cells.Views.Cell)grid[0, 3].View;
			Assert.That(view.ImageAlignment, Is.EqualTo(ContentAlignment.TopCenter));
			Assert.That(view.TextAlignment, Is.EqualTo(ContentAlignment.TopCenter));
			Assert.That(grid.Rows[0].Height, Is.GreaterThanOrEqualTo(2 * grid.Font.Height + picture.Height));
			Assert.That(((SourceGrid.Cells.Views.Cell)grid[0, 2].View).ImageAlignment, Is.Not.EqualTo(ContentAlignment.TopCenter), "A column without a picture keeps the plain heading.");
		});
	}

	private static async Task<(VisualCalendarControl Book, Sphere10.Framework.Utils.WinFormsTester.MyVisualCalendarDataSource Source)> ShowAsync(Form owner) {
		var source = VisualCalendarAppearanceTests.CreateSchedule();
		var book = new VisualCalendarControl { Dock = DockStyle.Fill };
		owner.Controls.Add(book);
		book.DataSource = source;
		await Task.Yield();
		return (book, source);
	}

	private static async Task<VisualCalendarControl> ShowAsync(Form owner, IVisualCalendarDataSource source) {
		var book = new VisualCalendarControl { Dock = DockStyle.Fill };
		owner.Controls.Add(book);
		book.DataSource = source;
		await Task.Yield();
		return book;
	}

	// The drop as the drag loop reports it: the mouse let go over a cell of the model
	private static void Drop(VisualCalendarControl book, object dragObject, int column, int row) {
		var grid = book.Controls.OfType<SourceGrid.Grid>().Single();
		// The grid adds a heading row above the first data row and two time columns before the first data column.
		var cell = grid.PositionToRectangle(new SourceGrid.Position(row + 1, column + 2));
		var mouse = grid.PointToScreen(new Point(cell.Left + cell.Width / 2, cell.Top + cell.Height / 2));
		var args = new DragEventArgs(new DataObject(dragObject), 0, mouse.X, mouse.Y, DragDropEffects.Move, DragDropEffects.Move);
		typeof(VisualCalendarControl).GetMethod("ResourceCalendar_DragDrop", Internal).Invoke(book, [book, args]);
	}

	// A source that decides a drop by a rule of its own, apart from its check of whether the time is free
	private sealed class RuledSource(IVisualCalendarDataSource schedule) : IVisualCalendarDataSource {

		public AppointmentColumn Away { get; init; }

		public bool TimeIsAvailable { get; init; } = true;

		public int Rescheduled { get; private set; }

		public void SetTimeRange(DateTime startTime, DateTime endTime) => schedule.SetTimeRange(startTime, endTime);

		public void Reschedule(Appointment appointment, AppointmentColumn sourceColumn, AppointmentColumn destColumn, DateTime newStartTime, DateTime newEndTime) {
			Rescheduled++;
			schedule.Reschedule(appointment, sourceColumn, destColumn, newStartTime, newEndTime);
		}

		public Appointment NewAppointment(AppointmentColumn column, string id, DateTime startTime, DateTime endTime, string subject, string locationPart1, string locationPart2, string notes, Color color, object userObject)
			=> schedule.NewAppointment(column, id, startTime, endTime, subject, locationPart1, locationPart2, notes, color, userObject);

		public void DeleteAppointment(AppointmentColumn column, Appointment appointment) => schedule.DeleteAppointment(column, appointment);

		public IEnumerable<AppointmentColumn> GetColumns() => schedule.GetColumns();

		public IEnumerable<Appointment> GetAppointments(AppointmentColumn column) => schedule.GetAppointments(column);

		public bool IsTimeAvailable(AppointmentColumn column, Appointment appointment, DateTime startTime, DateTime endTime) => TimeIsAvailable;

		public AppointmentDropAssessment AssessDrop(Appointment appointment, AppointmentColumn sourceColumn, AppointmentColumn destColumn, DateTime startTime, DateTime endTime)
			=> destColumn == Away ? AppointmentDropAssessment.Refuse($"{destColumn.Name} is away.") : AppointmentDropAssessment.Accept();
	}

	// What the drag loop holds for the appointment it carries, and the step it runs as the mouse moves over a cell
	private static object NewDrag(AppointmentColumn sourceColumn, Appointment appointment) {
		var dragObject = Activator.CreateInstance(DragObjectType, true);
		DragObjectType.GetProperty("SourceColumn").SetValue(dragObject, sourceColumn);
		DragObjectType.GetProperty("Appointment").SetValue(dragObject, appointment);
		return dragObject;
	}

	private static bool DragOver(VisualCalendarControl book, object dragObject, int column, int row)
		=> (bool)typeof(VisualCalendarControl).GetMethod("FireAppointmentDraggingEvent", Internal).Invoke(book, [column, row, dragObject]);

	private static AppointmentDropAssessment Feedback(object dragObject)
		=> (AppointmentDropAssessment)DragObjectType.GetProperty("Feedback", Internal | BindingFlags.Public).GetValue(dragObject);

	private static Type DragObjectType => typeof(VisualCalendarControl).Assembly.GetType("Sphere10.Framework.Windows.Forms.VisualCalendar.AppointmentDragObject", true);

	// Kept for a person to look at; the assertions above do not read it back
	private static void Save(Bitmap picture, string name) {
		var folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "calendar-drag");
		Directory.CreateDirectory(folder);
		picture.Save(Path.Combine(folder, name + ".png"), System.Drawing.Imaging.ImageFormat.Png);
	}

	private static bool StartDrag(VisualCalendarControl book, int column, int row)
		=> (bool)typeof(VisualCalendarControl).GetMethod("FireAppointmentDragStartingEvent", Internal).Invoke(book, [column, row]);

	// What the drag loop holds for the appointment it carries
	private static bool StartDrop(VisualCalendarControl book, AppointmentColumn sourceColumn, Appointment appointment, int column, int row) {
		var dragObjectType = typeof(VisualCalendarControl).Assembly.GetType("Sphere10.Framework.Windows.Forms.VisualCalendar.AppointmentDragObject", true);
		var dragObject = Activator.CreateInstance(dragObjectType, true);
		dragObjectType.GetProperty("SourceColumn").SetValue(dragObject, sourceColumn);
		dragObjectType.GetProperty("Appointment").SetValue(dragObject, appointment);
		return (bool)typeof(VisualCalendarControl).GetMethod("FireAppointmentDropStartingEvent", Internal).Invoke(book, [dragObject, column, row]);
	}

	// Forms other fixtures of the same run left open are not this test's
	private static Form[] OpenForms()
		=> System.Windows.Forms.Application.OpenForms.Cast<Form>().ToArray();
}
