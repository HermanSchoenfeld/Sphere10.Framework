// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Sphere10.Framework.Data.Workflow;

// The storage side: the layout an instance of the workflow is stored with, and how its record and state are read from and added to its
// file. The orchestrator handles instances of every state class through these members.
public sealed partial class WorkflowDefinition<TState> {

	/// <inheritdoc />
	internal override string Layout {
		get {
			// The layout follows from the classes alone, so it is described once
			if (field != null)
				return field;

			// Describe the record and the state, then every class their members are of. Its lines end the same way on every system, because a
			// file may be written on one and opened on another.
			var layout = new StringBuilder();
			var described = new HashSet<Type>();
			var pending = new Queue<Type>(new[] { typeof(WorkflowInstance<TState>), typeof(TState) });
			while (pending.Count > 0) {
				// A class is described once, however many members are of it
				var type = pending.Dequeue();
				if (!described.Add(type))
					continue;
				var members = SerializerBuilder.GetSerializableMembers(type);
				layout.Append($"{type}: {string.Join(", ", members.Select(member => $"{member.Name} {member.PropertyType}"))}\n");

				// A member's class is stored with its own members, and so are the classes inside an array or a generic type
				var parts = new Stack<Type>(members.Select(member => member.PropertyType));
				while (parts.Count > 0) {
					var part = parts.Pop();
					if (part.IsArray)
						parts.Push(part.GetElementType());
					else if (part.IsGenericType)
						part.GetGenericArguments().ForEach(parts.Push);
					if (!part.IsArray && !part.IsPrimitive && !part.IsEnum && part.Namespace?.StartsWith("System", StringComparison.Ordinal) != true)
						pending.Enqueue(part);
				}
			}
			return field = layout.ToString();
		}
	}

	/// <inheritdoc />
	internal override FileObjectSpace OpenFile(string path, long? maxMemory)
		=> WorkflowInstanceFile.Open<TState>(path, maxMemory);

	/// <inheritdoc />
	internal override IWorkflowInstance Read(ObjectSpace space) {
		// The file holds one record and one state object
		Guard.ArgumentNotNull(space, nameof(space));
		var instance = space.GetAll<WorkflowInstance<TState>>().Single();
		instance.State = space.GetAll<TState>().Single();
		return instance;
	}

	/// <inheritdoc />
	internal override void Add(ObjectSpace space, IWorkflowInstance record) {
		// The record and the state are two objects of the space
		Guard.ArgumentNotNull(space, nameof(space));
		Guard.ArgumentNotNull(record, nameof(record));
		var instance = (WorkflowInstance<TState>)record;
		space.AcceptNew(instance);
		space.AcceptNew(instance.State);
	}

	/// <inheritdoc />
	internal override IWorkflowInstance Import(IWorkflowInstance source, object state) {
		// The copy keeps everything but the layout, which is this workflow's
		Guard.ArgumentNotNull(source, nameof(source));
		Guard.Argument(state is TState, nameof(state), $"Workflow '{Name}' takes a state of type {typeof(TState).Name}, not {state?.GetType().Name ?? "null"}");
		return new WorkflowInstance<TState> {
			Layout = Layout,
			ID = source.ID,
			WorkflowName = source.WorkflowName,
			WorkflowVersion = source.WorkflowVersion,
			StepFingerprint = source.StepFingerprint,
			StartedBy = source.StartedBy,
			StartedInUnit = source.StartedInUnit,
			UnitsOfWork = source.UnitsOfWork,
			Step = source.Step,
			Status = source.Status,
			Attempt = source.Attempt,
			StartTrigger = source.StartTrigger,
			StartedOn = source.StartedOn,
			UpdatedOn = source.UpdatedOn,
			DueTime = source.DueTime,
			State = (TState)state,
			History = source.History
		};
	}
}
