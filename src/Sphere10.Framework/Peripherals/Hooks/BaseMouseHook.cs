// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading;


namespace Sphere10.Framework;

public abstract class BaseMouseHook : BaseDeviceHook, IMouseHook {

	public event EventHandler<MouseMoveEvent> MotionStart;
	public event EventHandler<MouseMoveEvent> Motion;
	public event EventHandler<MouseMoveEvent> MotionStop;
	public event EventHandler<MouseWheelEvent> Scroll;
	public event EventHandler<MouseClickEvent> Click;
	public event EventHandler<MouseEvent> Activity;

	private bool _inMotion = false;
	private DateTime _lastMouseMoveOn = DateTime.UtcNow;
	private double _distanceMovedSinceStart;
	private double _distanceMovedSinceClick;
	private readonly AsyncSynchronizedGate _stopDetection = new();

	protected BaseMouseHook(IActiveApplicationMonitor activeApplicationMonitor, TimeSpan movingStoppedInterval) {
		MovingStoppedInterval = movingStoppedInterval;
		ActiveApplicationMonitor = activeApplicationMonitor;
		CurrentMouseX = 0;
		CurrentMouseY = 0;
		PreviousMouseX = 0;
		PreviousMouseY = 0;
		LastClickX = 0;
		LastClickY = 0;
		MotionStartX = 0;
		MotionStartY = 0;
		_distanceMovedSinceStart = 0D;
		_distanceMovedSinceClick = 0D;
	}

	public TimeSpan MovingStoppedInterval { get; set; }
	public Func<MouseButton, MouseButtonState, bool> ShouldIntercept { get; set; }
	public int CurrentMouseX { get; protected set; }
	public int CurrentMouseY { get; protected set; }
	public int LastClickX { get; protected set; }
	public int LastClickY { get; protected set; }
	public int MotionStartX { get; protected set; }
	public int MotionStartY { get; protected set; }
	protected IActiveApplicationMonitor ActiveApplicationMonitor { get; private set; }
	
	protected int PreviousMouseX { get; private set; }
	protected int PreviousMouseY { get; private set; }

	public abstract void Simulate(MouseButton button, MouseButtonState buttonState, int screenX, int screenY);

	protected virtual void OnClick(MouseClickEvent mouseClickEvent) {
	}

	protected virtual void OnMotion(MouseMoveEvent mouseMoveEvent) {
	}

	protected virtual void OnMotionStart(MouseMoveEvent mouseMoveEvent) {
	}

	protected virtual void OnMotionStop(MouseMoveEvent mouseMoveEnt) {
	}

	protected virtual void OnScroll(MouseWheelEvent mouseScrollEvent) {
	}


	protected virtual void OnActivity(MouseEvent mouseEvent) {
	}

	protected void FireMotionStartEvent(MouseMoveEvent mouseMoveEvent) {
		OnMotionStart(mouseMoveEvent);
		MotionStart?.Invoke(this, mouseMoveEvent);
	}

	protected void FireMotionEvent(MouseMoveEvent mouseMoveEvent) {
		OnMotion(mouseMoveEvent);
		Motion?.Invoke(this, mouseMoveEvent);
	}

	protected void FireMotionStopEvent(MouseMoveEvent mouseMoveEvent) {
		OnMotionStop(mouseMoveEvent);
		MotionStop?.Invoke(this, mouseMoveEvent);
	}

	protected void FireClickEvent(MouseClickEvent mouseClickEvent) {
		OnClick(mouseClickEvent);
		Click?.Invoke(this, mouseClickEvent);
	}

	protected void FireScrollEvent(MouseWheelEvent mouseScrollEvent) {
		OnScroll(mouseScrollEvent);
		Scroll?.Invoke(this, mouseScrollEvent);
	}
	protected void FireActivityEvent(MouseEvent mouseEvent) {
		OnActivity(mouseEvent);
		Activity?.Invoke(this, mouseEvent);
	}

	protected virtual void ProcessMouseActivity(int currentX, int currentY, MouseButton buttonClicked, MouseButtonState buttonState, MouseClickType clickType, int wheelDelta)
		=> ProcessMouseActivity(currentX, currentY, buttonClicked, buttonState, clickType, wheelDelta, null);

	/// <summary>
	/// Turns one input message into events. The hook's state changes under its write scope, and the events are raised after the scope in the
	/// order they happened, so a handler may call the hook.
	/// </summary>
	protected virtual void ProcessMouseActivity(int currentX, int currentY, MouseButton buttonClicked, MouseButtonState buttonState, MouseClickType clickType, int wheelDelta, long? monotonicTimestampMilliseconds) {
		// The monitor is asked before the scope is taken
		var activeProcessName = ActiveApplicationMonitor.GetActiveApplicationName();
		var now = DateTime.Now;
		MouseClickEvent clickEvent = null;
		MouseMoveEvent motionStartEvent = null;
		MouseMoveEvent motionEvent = null;
		var distanceSinceLastEvent = 0D;
		var moved = false;
		using (_syncObject.EnterWriteScope()) {
			if (buttonClicked != MouseButton.None) {

				#region Mouse was clicked

				LastClickX = CurrentMouseX;
				LastClickY = CurrentMouseY;
				_distanceMovedSinceClick = 0D;
				clickEvent = new MouseClickEvent(
					activeProcessName,
					currentX,
					currentY,
					buttonClicked,
					buttonState,
					clickType,
					now
				);

				#endregion

			}

			if (CurrentMouseX != currentX || CurrentMouseY != currentY) {

				#region Mouse was moved

				_lastMouseMoveOn = now;
				PreviousMouseX = CurrentMouseX;
				PreviousMouseY = CurrentMouseY;
				CurrentMouseX = currentX;
				CurrentMouseY = currentY;

				// Keep track of distances moved by mouse
				distanceSinceLastEvent = Math.Sqrt(Math.Pow(CurrentMouseX - PreviousMouseX, 2) + Math.Pow(CurrentMouseY - PreviousMouseY, 2));
				_distanceMovedSinceStart += distanceSinceLastEvent;
				_distanceMovedSinceClick += distanceSinceLastEvent;

				if (!_inMotion) {
					// Mouse was previously stationary, now begins motion
					_inMotion = true;
					_distanceMovedSinceStart = 0D;
					MotionStartX = CurrentMouseX;
					MotionStartY = CurrentMouseY;
					PreviousMouseX = CurrentMouseX;
					PreviousMouseY = CurrentMouseY;
					motionStartEvent = new MouseMoveEvent(
						activeProcessName,
						MouseMotionType.Started,
						CurrentMouseX,
						CurrentMouseY,
						_distanceMovedSinceStart,
						distanceSinceLastEvent,
						_distanceMovedSinceClick,
						now,
						monotonicTimestampMilliseconds
					);
				}

				moved = true;

				motionEvent = new MouseMoveEvent(
					activeProcessName,
					MouseMotionType.Move,
					CurrentMouseX,
					CurrentMouseY,
					_distanceMovedSinceStart,
					distanceSinceLastEvent,
					_distanceMovedSinceClick,
					now,
					monotonicTimestampMilliseconds
				);

				#endregion

			}
		}

		// Raise the click and the start of a motion
		if (clickEvent != null)
			FireClickEvent(clickEvent);
		if (motionStartEvent != null)
			FireMotionStartEvent(motionStartEvent);

		#region Detect mouse stopped

		// We detect a stop in motion when the mouse hasn't moved within MovingStoppedInterval. One detection runs at a time, and a motion
		// that finds one running leaves the stop to it. The admission is taken after the handlers above have run, so a handler that throws
		// cannot leak it, and the detection owns it and lets it go when it ends.
		if (moved && _stopDetection.TryEnterScope(out var stopDetection)) {
			Tools.Lambda.ActionAsAsyncronous(
				() => {
					try {
						while (true) {
							DateTime lastMouseMoveOn;
							using (_syncObject.EnterReadScope())
								lastMouseMoveOn = _lastMouseMoveOn;
							if (DateTime.Now.Subtract(lastMouseMoveOn) >= MovingStoppedInterval)
								break;
							Thread.Sleep(MovingStoppedInterval / 2);
						}

						// The mouse hasn't moved in MovingStoppedInterval, so end the motion and fire a mouse stopped event
						var processName = ActiveApplicationMonitor.GetActiveApplicationName();
						MouseMoveEvent motionStopEvent;
						using (_syncObject.EnterWriteScope()) {
							_inMotion = false;
							motionStopEvent = new MouseMoveEvent(
								processName,
								MouseMotionType.Stopped,
								CurrentMouseX,
								CurrentMouseY,
								_distanceMovedSinceStart,
								distanceSinceLastEvent,
								_distanceMovedSinceClick,
								DateTime.UtcNow
							);
						}
						FireMotionStopEvent(motionStopEvent);
					} finally {
						stopDetection.Dispose();
					}
				}
			).Invoke();
		}

		#endregion

		// Raise mouse motion event
		if (motionEvent != null)
			FireMotionEvent(motionEvent);

		#region Mouse was scrolled

		if (wheelDelta != 0) {
			FireScrollEvent(
				new MouseWheelEvent(
					activeProcessName,
					currentX,
					currentY,
					now,
					wheelDelta
				)
			);
		}

		#endregion

		// Raise generic mouse activity event
		FireActivityEvent(
			new MouseEvent(
				activeProcessName,
				currentX,
				currentY,
				now
			)
		);
	}

}

