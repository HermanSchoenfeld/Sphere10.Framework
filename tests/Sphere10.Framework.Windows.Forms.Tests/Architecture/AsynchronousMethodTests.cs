// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>
/// Guards the rule that an asynchronous method does asynchronous work. A public method that only schedules synchronous work with
/// <c>Task.Run</c> hides that the work is synchronous, so the synchronous method is exposed and the caller schedules it.
/// </summary>
[TestFixture]
[NUnit.Framework.Category("Architecture")]
[Parallelizable(ParallelScope.Children)]
public class AsynchronousMethodTests {
	private static readonly Dictionary<ushort, OpCode> _opCodes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
		.Where(field => field.FieldType == typeof(OpCode)).Select(field => (OpCode)field.GetValue(null)).ToDictionary(code => unchecked((ushort)code.Value));

	// What may schedule synchronous work, each for its own reason.
	private static readonly Dictionary<string, string> _allowed = new() {
		["Tools.Windows+Bluetooth.PairAsync"] = "Windows' pairing call blocks while asynchronous answers of the user are waited for.",
		["Sphere10.Framework.Windows.Forms.HexEditorDocument.SaveAsync"] = "The stream is shared with synchronous readers under a monitor, which no wait may hold."
	};

	/// <summary>No public asynchronous method of the libraries is only synchronous work that it scheduled itself.</summary>
	[Test]
	public void PublicAsynchronousMethodsDoAsynchronousWork() {
		// Overrides and interface members keep the signature that their contract forces, and the directional bases adapt one direction to the other.
		// A control is a caller, which schedules work for its own thread's sake.
		var violations = Libraries().SelectMany(assembly => assembly.GetExportedTypes())
			.Where(type => (!type.Name.StartsWith("Sync", StringComparison.Ordinal) || !type.IsAbstract) && !typeof(IComponent).IsAssignableFrom(type))
			.SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly))
			.Where(method => method.Name.EndsWith("Async", StringComparison.Ordinal) && method.Name != "DisposeAsync" && !IsForced(method) && SchedulesSynchronousWorkOnly(method))
			.Select(method => method.DeclaringType.FullName + "." + method.Name).Distinct().Where(name => !_allowed.ContainsKey(name)).OrderBy(name => name).ToArray();
		Assert.That(violations, Is.Empty, "Expose the synchronous method and let the caller schedule it with Task.Run, or write the method with asynchronous APIs.");
	}

	/// <summary>The scan recognises the pattern that it guards against, and tells it from asynchronous work.</summary>
	[TestCase(nameof(Samples.WrapperAsync), true)]
	[TestCase(nameof(Samples.AwaitedWrapperAsync), true)]
	[TestCase(nameof(Samples.RealAsync), false)]
	[TestCase(nameof(Samples.StartedOnAWorkerAsync), false)]
	public void TheScanTellsAWrapperFromAsynchronousWork(string name, bool wrapper)
		=> Assert.That(SchedulesSynchronousWorkOnly(typeof(Samples).GetMethod(name)), Is.EqualTo(wrapper));

	// The library that this project tests and every library of the framework that it reaches.
	private static Assembly[] Libraries() {
		var found = new Dictionary<string, Assembly>(StringComparer.Ordinal);
		var pending = new Stack<Assembly>();
		pending.Push(typeof(VisualGrid).Assembly);
		while (pending.TryPop(out var assembly)) {
			if (found.ContainsKey(assembly.GetName().Name))
				continue;
			found.Add(assembly.GetName().Name, assembly);
			foreach (var reference in assembly.GetReferencedAssemblies().Where(reference => reference.Name.StartsWith("Sphere10.Framework", StringComparison.Ordinal)))
				pending.Push(Assembly.Load(reference));
		}
		return found.Values.ToArray();
	}

	private static bool IsForced(MethodInfo method)
		=> method.GetBaseDefinition() != method
			|| !method.DeclaringType.IsInterface && method.DeclaringType.GetInterfaces().Any(contract => method.DeclaringType.GetInterfaceMap(contract).TargetMethods.Contains(method));

	// A method whose own body, or whose state machine, schedules synchronous work and starts no other asynchronous operation.
	private static bool SchedulesSynchronousWorkOnly(MethodInfo method) {
		var machine = method.GetCustomAttribute<AsyncStateMachineAttribute>()?.StateMachineType;
		var body = machine == null ? method : machine.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic);
		var started = CallTargets(body).OfType<MethodInfo>().Where(target => IsTask(target.ReturnType) && !IsPlumbing(target)).ToArray();
		return started.Length == 1 && IsSynchronousSchedule(started[0]);
	}

	private static bool IsSynchronousSchedule(MethodInfo target) {
		if (target.DeclaringType != typeof(Task) || target.Name != nameof(Task.Run))
			return false;
		var work = target.GetParameters()[0].ParameterType;
		return work == typeof(Action) || work.IsGenericType && !IsTask(work.GetGenericArguments()[0]);
	}

	// Awaiting and the builders return tasks without starting an operation.
	private static bool IsPlumbing(MethodInfo target)
		=> target.DeclaringType?.Namespace == "System.Runtime.CompilerServices" || target.Name.StartsWith("get_", StringComparison.Ordinal)
			|| target.DeclaringType == typeof(Task) && target.Name is nameof(Task.FromCanceled) or nameof(Task.FromResult) or nameof(Task.FromException);

	private static bool IsTask(Type type) {
		var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
		return definition == typeof(Task) || definition == typeof(Task<>) || definition == typeof(ValueTask) || definition == typeof(ValueTask<>);
	}

	private static IEnumerable<MethodBase> CallTargets(MethodBase method) {
		var bytes = method?.GetMethodBody()?.GetILAsByteArray();
		if (bytes == null)
			yield break;
		var index = 0;
		while (index < bytes.Length) {
			var value = bytes[index++];
			var code = _opCodes[value == 0xFE ? (ushort)(0xFE00 | bytes[index++]) : value];
			if (code.OperandType == OperandType.InlineMethod && code != OpCodes.Ldftn && code != OpCodes.Ldvirtftn)
				yield return method.Module.ResolveMethod(BitConverter.ToInt32(bytes, index), method.DeclaringType?.GetGenericArguments(), method is MethodInfo { IsGenericMethod: true } info ? info.GetGenericArguments() : null);
			index += code.OperandType switch {
				OperandType.InlineNone => 0,
				OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
				OperandType.InlineVar => 2,
				OperandType.InlineI8 or OperandType.InlineR => 8,
				OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(bytes, index),
				_ => 4
			};
		}
	}

	#region Inner Types

	/// <summary>One method of each shape that the scan has to tell apart.</summary>
	public static class Samples {

		/// <summary>Synchronous work behind an asynchronous name.</summary>
		public static Task<int> WrapperAsync() => Task.Run(() => 1);

		/// <summary>The same, awaited.</summary>
		public static async Task<int> AwaitedWrapperAsync() => await Task.Run(() => 1).ConfigureAwait(false);

		/// <summary>Asynchronous work.</summary>
		public static async Task RealAsync() => await Task.Delay(1).ConfigureAwait(false);

		/// <summary>Asynchronous work that starts on a worker.</summary>
		public static Task StartedOnAWorkerAsync() => Task.Run(async () => await Task.Delay(1));
	}

	#endregion
}
