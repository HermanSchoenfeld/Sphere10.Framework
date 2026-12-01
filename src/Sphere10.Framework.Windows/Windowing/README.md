# Windowing

Read-only queries over other processes' native windows, verified window messaging, isolated UI Automation capture and thread DPI awareness scopes.

All windows here are borrowed. `WindowsWindow` enumerates windows, reads the window under a point or the pointer, and reads bounds in caller or physical desktop pixels. It returns detached `WindowsWindowInfo` records that capture handle, class, process, thread and process start time. Later calls such as `GetPhysicalBounds` and `WindowMessageSender.Send` check that identity again before acting, so a reused handle is not mistaken for the original window. `WindowsWindowLayering` answers z-order questions without activating anything. `Tools.Windows.Windowing` exposes the same operations as instance methods through `Tools.Windows.Windowing`, adds `AllowForeground`, and is the preferred entry point.

`WindowsUiAutomationUtil.CaptureAsync`, reached through `Tools.Windows.UiAutomation`, reads a selected window's UI Automation Control View in a separate helper process so a hung provider cannot block the application. The helper is the application's own executable started with `WorkerArgument`, so the application's `Main` must call `WindowsUiAutomationUtil.TryRunWorker(args, out var exitCode)` first and return `exitCode` when it returns `true`. `WindowsUiAutomationOptions` sets node, depth and time budgets, and the capture returns detached `WindowsUiAutomationElement` rows. `ThreadDpiAwarenessScope` changes the current thread's DPI awareness and restores it on dispose on the same thread. Highlight and picker UI over these queries is in the Windows Forms project's `WindowHighlight` domain.

`WindowsMessageLoopThread` is a dedicated thread with a native message loop, for objects that must live on one thread with a loop but must not hold up the user-interface thread: native windows, magnifier windows, out-of-context window-event hooks. `Tools.Windows.Windowing.CreateMessageLoopThread(name)` starts one and returns once its loop accepts work. `Post` queues work, which runs in the order posted, between the window messages the loop dispatches. `Context` is the thread's synchronization context, for anything that publishes to its owner's context, such as a `DisplayFrameClock`; sending through it from the loop's own work runs at once. Work that throws is reported through `UnhandledException` on the loop thread and the loop carries on. Disposal runs the work already posted, ends the loop and waits for the thread for at most `ShutdownTimeout`; work posted after that is refused with an `ObjectDisposedException`.

```csharp
using var loop = Tools.Windows.Windowing.CreateMessageLoopThread("Window watcher");
loop.UnhandledException += error => SystemLog.Exception(error);
WindowsWindowEventHook hook = null;
loop.Post(() => {
	// Created, used and disposed on the loop thread, where its events are raised
	hook = Tools.Windows.Hooks.CreateWindowEventHook(WinAPI.USER32.EVENT_OBJECT_SHOW, WinAPI.USER32.EVENT_OBJECT_HIDE);
	hook.EventRaised += change => Console.WriteLine(change.Window);
	hook.InstallHook();
});

// Later, before the loop is disposed
loop.Post(() => hook.Dispose());
```

`Tools.Windows.Windowing.GetTopLevelTargetAsync` resolves a picked child to its verified top-level window and physical frame. `GetExecutablePathAsync` reads the verified window owner's executable. `GetApplicationExecutablePathAsync` reads the executable of the application the window shows, which differs for Store apps: Windows draws their top-level windows in one frame host (`ApplicationFrameHost.exe`) for all of them, with the app's own window inside, so the owner's executable would name every Store app at once. Application exceptions match a frame through either executable. Both execute complete native queries on workers. `TryGetHostedApplicationProcessId` reports the app process inside such a frame, `ExecuteVerified` runs a read only while the window still is the one a `WindowsWindowInfo` identified, and `HasIdentityExpired` tells a closed or reused window from a failed query.

`WindowsDesktopRegionMask` owns front-to-back region composition and native overlay-region application. Add every visible window in z order, preserving either its entire shape or selected physical rectangles, and obtain detached rectangles through `ToRectangles`. Ordinary foreground windows occlude preserved areas below them. `GetVisibleAreas(window)` returns what the windows added so far leave uncovered of a window, and `IntersectAreas` clips areas to it. `ApplyToWindow` gives a native overlay window the complement of the preserved areas, which is how `MagnifierWindow` leaves them uncovered.

Dispatch the helper protocols before ordinary application startup when using diagnostic capture or title-bar reads:

```csharp
if (WindowsUiAutomationUtil.TryRunTitleBarWorker(args, out var exitCode)
	|| WindowsUiAutomationUtil.TryRunWorker(args, out exitCode))
	return exitCode;
```

`WindowsTitleBarReader.Read` finds what occupies a physical strip of another window's title bar, as `WindowsTitleBarContent` rectangles. It walks the application's accessibility tree only through elements that reach into the strip, so a page beneath is never visited, and takes buttons, tabs, images, text and similar controls there as they are. When the application reports nothing there, it reads the window's own composed pixels with `PrintWindow`, unaffected by windows covering it, and `WindowsTitleBarSpace.FindContent` takes columns that differ from the plain background (or a smooth gradient) as content. A window that is not per-monitor aware is drawn at another scale than its physical size and its pixels are not read. `Source` says which reading was used, and `None` that neither could be. Both readings call into the other process, so `Tools.Windows.UiAutomation.CreateTitleBarSession()` runs them in an isolated helper within 0.8 s each; the executable dispatches it with `WindowsUiAutomationUtil.TryRunTitleBarWorker` beside the other helpers. `WindowsTitleBarSpace.FindFreeLeft` then steps left from a preferred place past whatever is in the way until a square of a given size keeps its gap from all of it. The Windows Forms project's [WindowTitleBar](../../Sphere10.Framework.Windows.Forms/WindowTitleBar/README.md) buttons place themselves this way.

Geometry consumers can call `Tools.Windows.Windowing.EnumerateAsync(includeProcessDetails: true, includeTitles: false, visibleOnly: true, cancellationToken: cancellationToken)`. Hidden and minimized windows are rejected before metadata queries, and omitted titles remain empty. Skipping captions avoids `GetWindowText` sending synchronous messages to the caller's own UI windows while an inventory worker is being joined. The existing enumeration overloads retain their original behavior.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`DpiAwarenessContext`](DpiAwarenessContext.cs) | enum | Per-thread Windows DPI awareness modes from unaware to per-monitor v2 and GDI-scaled. |
| [`NativeWindowMessageResult`](NativeWindowMessageResult.cs) | record | Outcome of a sent or posted message with success flag, return value, Win32 error, send time and elapsed time. |
| [`ThreadDpiAwarenessScope`](ThreadDpiAwarenessScope.cs) | struct | Synchronous scope that sets the calling thread's DPI awareness and restores the previous context on dispose. |
| [`WindowMessageSender`](WindowMessageSender.cs) | static class | Sends or posts messages, synchronously or on a worker, to a window after re-verifying its captured identity. |
| [`WindowsUiAutomationCapture`](WindowsUiAutomationCapture.cs) | record | Result of a UI Automation capture with element rows, capture time, partial flag and availability notes. |
| [`WindowsUiAutomationElement`](WindowsUiAutomationElement.cs) | record | Detached UI Automation node metadata with tree position, identity, bounds, state, patterns and properties. |
| [`WindowsUiAutomationOptions`](WindowsUiAutomationOptions.cs) | record | Node, depth, timeout and pattern-support budgets for one capture, checked by `Validate`. |
| [`WindowsUiAutomationProperty`](WindowsUiAutomationProperty.cs) | record | One captured UI Automation property with ID, name, value and availability note. |
| [`WindowsTitleBarContent`](WindowsTitleBarContent.cs) | record | Physical rectangles occupying a strip of a window's title bar, with how they were found (`WindowsTitleBarContentSource`) and why a reading was unavailable. |
| [`WindowsTitleBarContentSource`](WindowsTitleBarContent.cs) | enum | Whether title-bar content came from the accessibility tree, the window's pixels or neither. |
| [`WindowsTitleBarReader`](WindowsTitleBarReader.cs) | static class | Reads a title-bar strip's content from the application's accessibility tree, or else from its own composed pixels. |
| [`WindowsTitleBarSession`](WindowsTitleBarSession.cs) | class | Asynchronous disposal owner of bounded title-bar reads through one lazy isolated helper. |
| [`WindowsTitleBarSpace`](WindowsTitleBarSpace.cs) | static class | Finds the first free place for a square beside title-bar content, and the content columns of a strip of pixels. |
| [`WindowsUiAutomationUtil`](WindowsUiAutomationUtil.cs) | class | Captures diagnostic metadata, creates persistent title-bar sessions and dispatches the two helper protocols, in two partial files. |
| [`WindowsWindow`](WindowsWindow.cs) | static class | Enumerates windows, reads the window at a point or the pointer, and reads verified bounds without taking ownership. |
| [`WindowsDesktopRegionMask`](WindowsDesktopRegionMask.cs) | class | Composes preserved areas against top-level window occlusion, reports what is visible of a window and applies the complement to native overlay windows. |
| [`WindowsMessageLoopThread`](WindowsMessageLoopThread.cs) | class | Dedicated thread with a native message loop and its own synchronization context, for windows, hooks and other thread-bound objects kept off the user-interface thread. |
| [`WindowsWindowEnumerationScope`](WindowsWindowEnumerationScope.cs) | enum | Flags selecting top-level, descendant and message-only windows for enumeration. |
| [`WindowsWindowInfo`](WindowsWindowInfo.cs) | record | Detached window snapshot with handle, title, class, process, thread, start time, visibility, styles and DPI. |
| [`WindowsWindowLayering`](WindowsWindowLayering.cs) | static class | Finds visible click-through layered overlays above given windows, tests whether a window is one, and puts overlays back above windows that were placed over them. |
| [`WindowsWindowTarget`](WindowsWindowTarget.cs) | record | A window and its highlight bounds, with empty bounds when the owning process could not be verified. |
| [`Tools.Windows.Windowing`](WindowsWindowUtil.cs) | static class | Instance facade over window queries, verified bounds reads, verified messaging and foreground hand-off, exposed as `Tools.Windows.Windowing`. |
