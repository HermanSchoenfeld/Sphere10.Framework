// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// What a step method asks its workflow to do next. A step that returns nothing asks for <see cref="Next"/>.
/// </summary>
/// <remarks>
/// <see cref="RunAgainAfter"/> and <see cref="RunAgainAt"/> are for steps of <c>Main</c> only, because a command and a trigger block run
/// to their end inside one transaction and cannot wait.
/// </remarks>
public sealed class StepResult {

	/// <summary>Creates a result of the given kind with the values that kind carries.</summary>
	private StepResult(StepResultKind kind, string label = null, TimeSpan? delay = null, DateTime? time = null) {
		Kind = kind;
		Label = label;
		Delay = delay;
		Time = time;
	}

	/// <summary>Moves the workflow to the step that follows.</summary>
	public static StepResult Next { get; } = new(StepResultKind.Next);

	/// <summary>Ends the block the step is in. In <c>Main</c> that ends the workflow.</summary>
	public static StepResult Complete { get; } = new(StepResultKind.Complete);

	/// <summary>What the result asks for.</summary>
	public StepResultKind Kind { get; }

	/// <summary>The string label a <see cref="StepResultKind.GoTo"/> result jumps to.</summary>
	public string Label { get; }

	/// <summary>How long a <see cref="StepResultKind.RunAgain"/> result rests, when it was given as a duration.</summary>
	public TimeSpan? Delay { get; }

	/// <summary>When a <see cref="StepResultKind.RunAgain"/> result executes its step again, when it was given as a UTC time.</summary>
	public DateTime? Time { get; }

	/// <summary>Jumps to a string label placed in the same block as the step.</summary>
	public static StepResult GoTo(string label) {
		Guard.ArgumentNotNullOrWhitespace(label, nameof(label));
		return new StepResult(StepResultKind.GoTo, label);
	}

	/// <summary>Rests at the step and executes it again once the delay has passed.</summary>
	public static StepResult RunAgainAfter(TimeSpan delay) {
		Guard.Argument(delay >= TimeSpan.Zero, nameof(delay), "A step cannot run again in the past");
		return new StepResult(StepResultKind.RunAgain, delay: delay);
	}

	/// <summary>
	/// Rests at the step and executes it again at the given UTC time. A local time is converted, and a time without a kind is taken as UTC,
	/// which is what a time read from a database usually is.
	/// </summary>
	public static StepResult RunAgainAt(DateTime time)
		=> new(StepResultKind.RunAgain, time: time.Kind == DateTimeKind.Local ? time.ToUniversalTime() : DateTime.SpecifyKind(time, DateTimeKind.Utc));
}
