// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading.Tasks;

namespace Sphere10.Framework.Data.Workflow;

/// <summary>
/// What every workflow definition has in common whatever the class of its state: its name, version, fingerprint and listings, and the
/// units of work a <see cref="WorkflowOrchestrator"/> asks of it. <see cref="WorkflowBuilder{TState}.Build"/> creates the one kind of
/// definition there is, <see cref="WorkflowDefinition{TState}"/>.
/// </summary>
/// <remarks>
/// An orchestrator holds workflows of different state classes in one list, so it works through this type. The members that touch an
/// instance take it as an <see cref="IWorkflowInstance"/>, and the definition knows the class behind it.
/// </remarks>
public abstract class WorkflowDefinitionBase {

	/// <summary>Only <see cref="WorkflowDefinition{TState}"/> derives from this class.</summary>
	private protected WorkflowDefinitionBase() {
	}

	/// <summary>The workflow's name, which is stored with every instance.</summary>
	public string Name { get; private protected init; }

	/// <summary>The workflow's version, which is stored with every instance.</summary>
	public int Version { get; private protected init; }

	/// <summary>How many history records an instance keeps.</summary>
	public int HistoryLimit { get; private protected init; }

	/// <summary>
	/// A hash of the workflow's steps, which is stored with every instance. An instance whose fingerprint differs from its definition's was
	/// started on other steps, so its stored step number no longer means what it did.
	/// </summary>
	public string StepFingerprint { get; private protected init; }

	/// <summary>The class of the state every step, condition and delay of the workflow receives.</summary>
	public abstract Type StateType { get; }

	/// <summary>The triggers the workflow has an <c>OnTrigger</c> block for.</summary>
	public abstract Enum[] Triggers { get; }

	/// <summary>
	/// Lists the workflow's steps with their numbers and names, one per line, indented once per <c>If</c> or <c>While</c> around them. A
	/// workflow with commands or triggers lists each block under its own heading.
	/// </summary>
	public abstract string GetStepListing();

	/// <summary>
	/// Exports the workflow as a Mermaid flowchart. The arrows are the transitions of the workflow's Stateless machine, so those a
	/// <c>statelessBuilder</c> callback added are shown as well. Dotted arrows are calls into commands and triggers.
	/// </summary>
	public abstract string ToMermaid();

	/// <summary>Gives the name of the step with the given number, or null when the workflow has no such step.</summary>
	public abstract string GetStepName(int step);

	/// <summary>
	/// The classes an instance of the workflow is stored with and the members the serializer writes of them, one class per line. It is kept
	/// with every instance, and an instance that was written with another layout is not read with this workflow.
	/// </summary>
	internal abstract string Layout { get; }

	/// <summary>
	/// Opens the file of an instance of this workflow, which the caller closes by disposing the space.
	/// </summary>
	/// <param name="path">Where the file store keeps the instance.</param>
	/// <param name="maxMemory">The budget in bytes of the file's page cache, or null for the builder's own setting.</param>
	internal abstract FileObjectSpace OpenFile(string path, long? maxMemory);

	/// <summary>Reads the instance's record and state from its open file.</summary>
	internal abstract IWorkflowInstance Read(ObjectSpace space);

	/// <summary>Adds the record and the state of a new instance to its open file, which the caller commits.</summary>
	internal abstract void Add(ObjectSpace space, IWorkflowInstance instance);

	/// <summary>
	/// Creates the record of a new instance with the given state. The instance is at the workflow itself and is due at once, so its first
	/// unit of work arrives at the first step of <c>Main</c>. This is the unit of work of a start, and it runs nothing of the workflow.
	/// </summary>
	/// <param name="state">The instance's state, which must be of <see cref="StateType"/>.</param>
	/// <param name="startTrigger">The trigger the instance is started with, which is recorded and selects nothing, or null.</param>
	/// <param name="id">The ID the new instance gets.</param>
	/// <param name="now">The UTC time of the unit of work.</param>
	internal abstract IWorkflowInstance Start(object state, Enum startTrigger, Guid id, DateTime now);

	/// <summary>
	/// Executes the step of <c>Main</c> the instance is at and moves the instance to where it rests next. This is the unit of work of a
	/// step. A step that throws leaves the record as it was changed so far, so the caller discards those changes and calls
	/// <see cref="ApplyError"/> on the record as it was stored.
	/// </summary>
	/// <param name="now">The UTC time of the unit of work.</param>
	internal abstract Task RunAsync(IWorkflowInstance instance, DateTime now);

	/// <summary>
	/// Fires a trigger at the instance. This is the unit of work of a trigger. The workflow's <c>OnTrigger</c> block runs to its end and the
	/// instance stays where it was, unless a <c>While</c> around it no longer holds or a step's own Stateless configuration says otherwise.
	/// </summary>
	/// <param name="now">The UTC time of the unit of work.</param>
	/// <returns>False when the instance is not active or nothing accepts the trigger at the step the instance is at.</returns>
	internal abstract Task<bool> FireTriggerAsync(IWorkflowInstance instance, Enum trigger, DateTime now);

	/// <summary>
	/// Records that the step the instance is at threw, and does what the workflow's error handler asks for: suspend the instance, retry the
	/// step after an interval or terminate the instance. A workflow without a handler suspends.
	/// </summary>
	/// <param name="now">The UTC time of the unit of work.</param>
	internal abstract void ApplyError(IWorkflowInstance instance, Exception error, DateTime now);

	/// <summary>Puts a suspended instance back on the schedule, due at once at the step it failed at.</summary>
	/// <param name="now">The UTC time of the unit of work.</param>
	internal abstract void Resume(IWorkflowInstance instance, DateTime now);

	/// <summary>
	/// Creates a record of this workflow that continues an instance read from another file store: the same identity, position, status, times
	/// and history, in the layout of this workflow. Instances are copied with it when a state class has changed its members.
	/// </summary>
	/// <param name="source">The instance as the other store holds it.</param>
	/// <param name="state">The state the copy gets, which must be of <see cref="StateType"/>.</param>
	internal abstract IWorkflowInstance Import(IWorkflowInstance source, object state);
}
