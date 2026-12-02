# Printing

Reads this computer's printers and print jobs, controls them, follows their changes and clears the print spooler's folder.

`Tools.Windows.Printing` calls the spooler API of `winspool.drv`. `GetPrinters` reads the printers of this computer and those the user is connected to, and `GetJobs` the jobs of one printer or of all of them. `ControlPrinter` and `ControlJob` pause, resume, restart and cancel. A user may control their own jobs, and the rest needs the right to manage the printer.

```csharp
foreach (var printer in await Task.Run(() => Tools.Windows.Printing.GetPrinters()))
	Console.WriteLine($"{printer.Name} {printer.Status} {printer.JobCount} jobs");
using var monitor = new WindowsPrinterChangeMonitor();
monitor.Changed += () => Console.WriteLine("printers or jobs changed");
```

`ClearSpoolFolder` stops the spooler, deletes the job files (`.spl`, `.shd` and `.tmp`) from its folder and starts it again if it was running. It needs administrator rights. It deletes nothing else, and refuses a folder that is a link.

| Type | Kind | Purpose |
| --- | --- | --- |
| [`PrinterAttributes`](PrinterAttributes.cs) | enum | How a printer is set up: shared, network, default, working offline and others |
| [`PrinterCommand`](PrinterCommand.cs) | enum | Pause or resume a printer, or cancel all its jobs |
| [`PrinterStatus`](PrinterStatus.cs) | enum | What a printer reports about itself |
| [`PrintJobCommand`](PrintJobCommand.cs) | enum | Pause, resume, restart or cancel a print job |
| [`PrintJobStatus`](PrintJobStatus.cs) | enum | The state of a print job |
| [`WindowsPrinter`](WindowsPrinter.cs) | record | One printer with its port, driver, status, attributes and job count |
| [`WindowsPrinterChangeMonitor`](WindowsPrinterChangeMonitor.cs) | class | Raises an event when printers or jobs change, from the spooler's own notifications |
| [`WindowsPrinterDataSource`](WindowsPrinterDataSource.cs) | class | Read-only data source over the printers |
| [`WindowsPrintJob`](WindowsPrintJob.cs) | record | One print job with its document, owner, state, pages, size and time |
| [`WindowsPrintJobDataSource`](WindowsPrintJobDataSource.cs) | class | Read-only data source over the print jobs of every printer |
| [`Tools.Windows.Printing`](WindowsPrintUtil.cs) | static class | Printers, jobs, their commands, the default printer and the spool folder |
