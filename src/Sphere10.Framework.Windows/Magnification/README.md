# Magnification

The Windows Magnification API: the process-level session with its full-screen colour effect, and magnifier windows that re-render a desktop region through a colour matrix.

`MagnificationSession` owns the process-level `MagInitialize`/`MagUninitialize` lifetime and the full-screen effect. `MagnifierWindow` is a click-through, topmost layered popup whose `WC_MAGNIFIER` child re-renders a desktop region at 1:1 scale through a colour matrix. It can exclude windows from the capture and restrict rendering to a source rectangle. Create, use and dispose all of these on one UI thread with a message loop, and keep the session alive longer than its windows. Only one application can own the full-screen effect, so `SetFullscreenColorEffect` throws a `Win32Exception` when another one holds it. Coordinates are physical desktop pixels. The native declarations are in `WinAPI.MAGNIFICATION` in the [WinAPI](../WinAPI/README.md) domain.

The full-screen effect is applied by the compositor without recurring application callbacks, and it covers the whole desktop. A magnifier window captures a frame each time `Refresh` is called, so it trails the screen by about one frame; drive it with a `DisplayFrameClock` from the [Display](../Display/README.md) domain. `ExcludedWindows` leaves windows out of the captured source, `ExcludedAreas` leaves physical desktop areas uncovered through `WindowsDesktopRegionMask` of the [Windowing](../Windowing/README.md) domain, and `IsHiddenFromCapture` keeps the window out of screen captures. `MagnificationColorEffects` converts between a GDI+ `ColorMatrix` and the API's native layout.

```csharp
using var session = new MagnificationSession();
var window = new MagnifierWindow(session, screenBounds, "Inverter") { ColorEffect = negative };
window.Show();
using var clock = new DisplayFrameClock();
clock.Frame += window.Refresh;
clock.Start();
```

Choosing between the full-screen effect and capture windows for each display, fades, window exceptions and preserved media are application policy. Lumina's colour-effect renderer does this on top of these types.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`MagnificationColorEffects`](MagnificationColorEffects.cs) | static class | Converts between GDI+ colour matrices and the Magnification API's native colour effect layout |
| [`MagnificationSession`](MagnificationSession.cs) | class | Owns the process's Magnification API initialization and sets, reads and resets the full-screen colour effect |
| [`MagnifierWindow`](MagnifierWindow.cs) | class | Topmost click-through magnifier that re-renders a desktop region through a colour matrix, with excluded windows, source clipping and optional exclusion from screen capture |
