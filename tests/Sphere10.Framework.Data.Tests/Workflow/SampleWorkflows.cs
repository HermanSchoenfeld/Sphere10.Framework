// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Data.Workflow;

namespace Sphere10.Framework.Data.Tests.Workflow;

/// <summary>The workflows that the tests of the orchestrator, its store and its concurrency share.</summary>
internal static class SampleWorkflows {

	/// <summary>A workflow that logs, sleeps for the state's wait and logs again. Its Delay is step 2.</summary>
	public static WorkflowDefinition<TestState> Sleeper()
		=> WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Sleeper")
			.Main(main => main
				.Execute(state => state.Log.Add("before"))
				.Delay(state => state.Wait)
				.Execute(state => state.Log.Add("after"))
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(state => state.Log.Add("poke"))
			)
			.Build();

	/// <summary>A workflow that sleeps in a loop for as long as its state is active. Poke counts and Stop ends the loop. Its Delay is step 2.</summary>
	public static WorkflowDefinition<TestState> Looping()
		=> WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Looping")
			.Main(main => main
				.While(state => state.Active, loop => loop
					.Delay(state => state.Wait)
				)
			)
			.OnTrigger(TestTrigger.Poke, trigger => trigger
				.Execute(state => {
					state.Count++;
				})
			)
			.OnTrigger(TestTrigger.Stop, trigger => trigger
				.Execute(state => {
					state.Active = false;
				})
			)
			.Build();

	/// <summary>A workflow whose first step stores a count and whose second step changes it and throws for as long as the test says it is broken.</summary>
	public static WorkflowDefinition<TestState> Failing(Func<bool> broken, Func<Exception, WorkflowErrorAction> handler) {
		var builder = WorkflowBuilder
			.CreateBuilder<TestState>()
			.WithName("Failing")
			.Main(main => main
				.Execute(state => {
					state.Count = 5;
				})
				.Execute(state => {
					state.Count = 99;
					if (broken())
						throw new FormatException("broken");
				})
			);
		return handler != null ? builder.OnError(handler).Build() : builder.Build();
	}

	/// <summary>A workflow of one step over the second state class.</summary>
	public static WorkflowDefinition<OtherState> Other()
		=> WorkflowBuilder
			.CreateBuilder<OtherState>()
			.WithName("Other")
			.Main(main => main
				.Execute(state => {
					state.Number++;
				})
			)
			.Build();
}
