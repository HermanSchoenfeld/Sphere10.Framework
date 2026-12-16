// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;


namespace Sphere10.Framework;

/// <summary>
/// Base implementation of <see cref="ILogger"/> that filters messages using <see cref="Options"/>.
/// </summary>
public abstract class LoggerBase : ILogger {
	private readonly Synchronized<LogOptions> _options = new(Tools.Runtime.IsDebugBuild ? LogOptions.VerboseProfile : LogOptions.StandardProfile);

	/// <summary>
	/// Gets or sets the flags that control which messages are emitted. Any thread may change them while others log.
	/// Defaults to <see cref="LogOptions.VerboseProfile"/> in debug builds and <see cref="LogOptions.StandardProfile"/> otherwise.
	/// </summary>
	public LogOptions Options {
		get => _options.Value;
		set => _options.Value = value;
	}

	/// <summary>
	/// Logs a debug message.
	/// </summary>
	/// <param name="message">The message.</param>
	/// <param name="formatOptions">The format options (if any)</param>
	/// <remarks></remarks>
	public void Debug(string message) {
		if (message != null && Options.HasFlag(LogOptions.DebugEnabled))
			Log(LogLevel.Debug, message);
	}

	/// <summary>
	/// Logs an information message.
	/// </summary>
	/// <param name="message">The message.</param>
	/// <param name="formatOptions">The format options (if any)</param>
	/// <remarks></remarks>
	public void Info(string message) {
		if (message != null && Options.HasFlag(LogOptions.InfoEnabled))
			Log(LogLevel.Info, message);
	}

	/// <summary>
	/// Logs a warning message.
	/// </summary>
	/// <param name="message">The message.</param>
	/// <param name="formatOptions">The format options (if any)</param>
	/// <remarks></remarks>
	public void Warning(string message) {
		if (message != null && Options.HasFlag(LogOptions.WarningEnabled))
			Log(LogLevel.Warning, message);
	}

	/// <summary>
	/// Logs an error message.
	/// </summary>
	/// <param name="message">The message.</param>
	/// <param name="formatOptions">The format options (if any)</param>
	/// <remarks></remarks>
	public void Error(string message) {
		if (message != null && Options.HasFlag(LogOptions.ErrorEnabled))
			Log(LogLevel.Error, message);
	}

	/// <summary>
	/// Logs an exception.
	/// </summary>
	/// <param name="exception">The exception.</param>
	/// <param name="message">Additional context to append to the exception details.</param>
	public virtual void Exception(Exception exception, string message = null) {
		var options = Options;
		if (options.HasFlag(LogOptions.ErrorEnabled))
			Log(LogLevel.Error, FormatExceptionMessage(exception, options, message));
	}

	/// <summary>
	/// Implemented by sub-class.
	/// </summary>
	/// <param name="logLevel">The logging level.</param>
	/// <param name="message">The message.</param>
	protected abstract void Log(LogLevel logLevel, string message);

	/// <summary>
	/// Formats an admitted exception using the caller's snapshot of the logging options.
	/// </summary>
	/// <param name="exception">Exception to format.</param>
	/// <param name="options">The enabled error and exception detail flags.</param>
	/// <param name="message">Additional context to prepend to the exception details.</param>
	protected static string FormatExceptionMessage(Exception exception, LogOptions options, string message = null) {
		if (!LoggerHelper.TryHydrateErrorMessage(exception, options, out var exceptionMessage))
			return null;
		return !string.IsNullOrWhiteSpace(message) ? $"{message}. {exceptionMessage}" : exceptionMessage;
	}
}

