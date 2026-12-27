// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualCalendar;

/// <summary>The picture a calendar moves with the mouse while an appointment is dragged: the appointment as the calendar shows it, framed
/// in green where it can be dropped and in red where it cannot, under a bubble that says what dropping does or why it is refused. The
/// picture is also a cursor whose hot spot is the appointment's top left corner, so the appointment stays on the cells it would take.</summary>
public sealed class AppointmentDragImage : IDisposable {
	/// <summary>The widest a bubble grows before its text wraps, in pixels.</summary>
	public const int MaximumBubbleWidth = 340;

	/// <summary>The frame and bubble outline where the appointment can be dropped.</summary>
	public static readonly Color AcceptedColor = Color.FromArgb(255, 34, 160, 70);

	/// <summary>The frame and bubble outline where the appointment cannot be dropped.</summary>
	public static readonly Color RefusedColor = Color.FromArgb(255, 210, 40, 45);

	private const int BubbleOutline = 2;
	private const int BubblePaddingX = 8;
	private const int BubblePaddingY = 5;
	private const int BubbleRadius = 5;
	private const int LineGap = 2;
	private const int PointerHeight = 6;
	private const int PointerLeft = 12;
	private static readonly Color AcceptedFill = Color.FromArgb(255, 236, 250, 240);
	private static readonly Color RefusedFill = Color.FromArgb(255, 255, 238, 238);
	private static readonly Color TextColor = Color.FromArgb(255, 28, 28, 28);
	private Cursor _cursor;
	private IntPtr _cursorHandle;

	private AppointmentDragImage(Bitmap bitmap, Rectangle appointmentBounds, Rectangle bubbleBounds) {
		Bitmap = bitmap;
		AppointmentBounds = appointmentBounds;
		BubbleBounds = bubbleBounds;
	}

	/// <summary>The whole picture, transparent where nothing is drawn. This object owns it.</summary>
	public Bitmap Bitmap { get; }

	/// <summary>Where the appointment's own picture sits, inside the frame.</summary>
	public Rectangle AppointmentBounds { get; }

	/// <summary>Where the bubble sits, above the frame. Empty when there is nothing to say.</summary>
	public Rectangle BubbleBounds { get; }

	/// <summary>The point of the picture that follows the mouse: the appointment's top left corner.</summary>
	public Point HotSpot => AppointmentBounds.Location;

	/// <summary>The picture as a cursor, created on first use. This object owns it.</summary>
	public Cursor Cursor {
		get {
			if (_cursor == null) {
				_cursorHandle = Tools.Windows.Win32.CreateCursorHandle(Bitmap, HotSpot.X, HotSpot.Y);
				_cursor = new Cursor(_cursorHandle);
			}
			return _cursor;
		}
	}

	/// <summary>Draws the picture for an appointment and what the calendar says about dropping it.</summary>
	/// <param name="appointment">The appointment as the calendar shows it. It is copied.</param>
	/// <param name="feedback">Whether it can be dropped, and the bubble's two lines.</param>
	/// <param name="font">The font of the detail; the title is written in its bold.</param>
	/// <param name="borderThickness">The thickness of the frame, in pixels.</param>
	public static AppointmentDragImage Create(Bitmap appointment, AppointmentDropAssessment feedback, Font font, int borderThickness) {
		Guard.ArgumentNotNull(appointment, nameof(appointment));
		Guard.ArgumentNotNull(feedback, nameof(feedback));
		Guard.ArgumentNotNull(font, nameof(font));
		Guard.ArgumentGTE(borderThickness, 0, nameof(borderThickness));
		var title = string.IsNullOrWhiteSpace(feedback.Title) ? null : feedback.Title.Trim();
		var detail = string.IsNullOrWhiteSpace(feedback.Detail) ? null : feedback.Detail.Trim();
		var frameColor = feedback.CanDrop ? AcceptedColor : RefusedColor;

		using var titleFont = new Font(font, FontStyle.Bold);
		using var format = new StringFormat(StringFormat.GenericDefault) { Trimming = StringTrimming.EllipsisWord };
		var maximumTextWidth = MaximumBubbleWidth - 2 * (BubblePaddingX + BubbleOutline);
		Size titleSize, detailSize;
		using (var measuring = new Bitmap(1, 1, PixelFormat.Format32bppArgb))
		using (var graphics = Graphics.FromImage(measuring)) {
			graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
			titleSize = title == null ? Size.Empty : Size.Ceiling(graphics.MeasureString(title, titleFont, maximumTextWidth, format));
			detailSize = detail == null ? Size.Empty : Size.Ceiling(graphics.MeasureString(detail, font, maximumTextWidth, format));
		}

		var hasBubble = title != null || detail != null;
		var bubble = Rectangle.Empty;
		if (hasBubble) {
			var textHeight = titleSize.Height + detailSize.Height + (title != null && detail != null ? LineGap : 0);
			bubble = new Rectangle(
				0,
				0,
				Math.Max(titleSize.Width, detailSize.Width) + 2 * (BubblePaddingX + BubbleOutline),
				textHeight + 2 * (BubblePaddingY + BubbleOutline)
			);
		}

		var frameTop = hasBubble ? bubble.Bottom + PointerHeight : 0;
		var bounds = new Rectangle(borderThickness, frameTop + borderThickness, appointment.Width, appointment.Height);
		var bitmap = new Bitmap(
			Math.Max(bounds.Right + borderThickness, bubble.Right),
			bounds.Bottom + borderThickness,
			PixelFormat.Format32bppArgb
		);
		using (var graphics = Graphics.FromImage(bitmap))
		using (var frameBrush = new SolidBrush(frameColor)) {
			graphics.Clear(Color.Transparent);

			// The frame, then the appointment over its middle, pixel for pixel
			graphics.FillRectangle(frameBrush, Rectangle.Inflate(bounds, borderThickness, borderThickness));
			graphics.CompositingMode = CompositingMode.SourceCopy;
			graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
			graphics.PixelOffsetMode = PixelOffsetMode.Half;
			graphics.DrawImage(appointment, bounds, new Rectangle(Point.Empty, appointment.Size), GraphicsUnit.Pixel);
			graphics.CompositingMode = CompositingMode.SourceOver;

			if (hasBubble) {
				graphics.SmoothingMode = SmoothingMode.AntiAlias;

				// A pointer joins the bubble to the frame, near the mouse
				var pointerLeft = Math.Min(PointerLeft, Math.Max(0, bubble.Width - 2 * PointerHeight - BubbleRadius));
				graphics.FillPolygon(
					frameBrush,
					new[] {
						new Point(pointerLeft, bubble.Bottom - BubbleOutline),
						new Point(pointerLeft + 2 * PointerHeight, bubble.Bottom - BubbleOutline),
						new Point(pointerLeft + PointerHeight, frameTop + 1)
					}
				);

				using (var outline = RoundedRectangle(bubble, BubbleRadius))
					graphics.FillPath(frameBrush, outline);
				using (var fillBrush = new SolidBrush(feedback.CanDrop ? AcceptedFill : RefusedFill))
				using (var inside = RoundedRectangle(Rectangle.Inflate(bubble, -BubbleOutline, -BubbleOutline), BubbleRadius - BubbleOutline))
					graphics.FillPath(fillBrush, inside);

				graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
				using var textBrush = new SolidBrush(TextColor);
				var left = bubble.Left + BubbleOutline + BubblePaddingX;
				var top = bubble.Top + BubbleOutline + BubblePaddingY;
				if (title != null) {
					graphics.DrawString(title, titleFont, textBrush, new RectangleF(left, top, titleSize.Width, titleSize.Height), format);
					top += titleSize.Height + LineGap;
				}
				if (detail != null)
					graphics.DrawString(detail, font, textBrush, new RectangleF(left, top, detailSize.Width, detailSize.Height), format);
			}
		}
		return new AppointmentDragImage(bitmap, bounds, bubble);
	}

	public void Dispose() {
		_cursor?.Dispose();
		_cursor = null;
		if (_cursorHandle != IntPtr.Zero) {
			// A cursor made from a handle does not release it
			WinAPI.USER32.DestroyCursor(_cursorHandle);
			_cursorHandle = IntPtr.Zero;
		}
		Bitmap.Dispose();
	}

	private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius) {
		var path = new GraphicsPath();
		var diameter = 2 * Math.Max(1, radius);
		path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
		path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
		path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
		path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
		path.CloseFigure();
		return path;
	}
}
