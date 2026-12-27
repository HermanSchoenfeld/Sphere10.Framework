// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;
using Sphere10.Framework.Communications.Protocols;
using Sphere10.Framework.Utils.WinFormsTester;

namespace Sphere10.Framework.Windows.Forms.Tests;

/// <summary>Drives the tester's Kademlia screen over a real loopback network through its toolbar, inputs and node list.</summary>
[TestFixture]
[NonParallelizable]
[Apartment(ApartmentState.STA)]
public class KademliaScreenTests {

	[Test]
	public void ToolbarStartsANetworkStoresAndFindsAPairAndStopsIt() {
		RunWithMessageLoop(async (owner, screen) => {
			// Only Start applies before a network runs
			var toolBar = Find<ToolStrip>(screen, "_toolBar");
			Assert.That(Item(toolBar, "_startButton").Enabled, Is.True);
			Assert.That(new[] { "_stopButton", "_addNodeButton", "_removeNodeButton", "_storeButton", "_findValueButton", "_findNodeButton" }.Select(name => Item(toolBar, name).Enabled), Is.All.False);

			// Start brings six nodes into the list and locks the settings
			Find<NumericUpDown>(screen, "_nodeCount").Value = 6;
			Item(toolBar, "_startButton").PerformClick();
			var nodes = Find<ListView>(screen, "_nodesList");
			await WaitUntilAsync(() => !screen.IsWorking && nodes.Items.Count == 6);
			Assert.That(screen.Nodes, Has.Count.EqualTo(6));
			Assert.That(Item(toolBar, "_startButton").Enabled, Is.False);
			Assert.That(Item(toolBar, "_stopButton").Enabled, Is.True);
			Assert.That(Find<NumericUpDown>(screen, "_nodeCount").Enabled, Is.False);
			Assert.That(Find<Label>(screen, "_settingsNote").Visible, Is.True);
			Assert.That(nodes.Items.Cast<ListViewItem>().Select(item => int.Parse(item.SubItems[2].Text)), Is.All.GreaterThan(0));

			// A key enables the lookups, and Store publishes the pair from the first node
			Assert.That(Item(toolBar, "_storeButton").Enabled, Is.False);
			Find<TextBox>(screen, "_key").Text = "colour";
			Find<TextBox>(screen, "_value").Text = "blue";
			Assert.That(Item(toolBar, "_storeButton").Enabled, Is.True);
			Item(toolBar, "_storeButton").PerformClick();
			var log = Find<TextBox>(screen, "_log");
			await WaitUntilAsync(() => !screen.IsWorking && log.Text.Contains("stored 'colour' at"));
			Assert.That(screen.Nodes[0].OriginatorStorage.Count, Is.EqualTo(1));

			// Another node, once selected, finds the value and the nodes closest to the key
			nodes.Items[4].Selected = true;
			Assert.That(screen.SelectedNode, Is.SameAs(screen.Nodes[4]));
			Item(toolBar, "_findValueButton").PerformClick();
			await WaitUntilAsync(() => !screen.IsWorking && log.Text.Contains($"The node at {screen.Nodes[4].LocalEndpoint} found 'colour' = 'blue'"));
			Item(toolBar, "_findNodeButton").PerformClick();
			await WaitUntilAsync(() => !screen.IsWorking && log.Text.Contains("nodes closest to"));
			Assert.That(log.Text, Does.Match($@"The node at {screen.Nodes[4].LocalEndpoint} found [1-5] nodes closest to"));

			// Stop empties the list and unlocks the settings
			Item(toolBar, "_stopButton").PerformClick();
			await WaitUntilAsync(() => !screen.IsWorking && nodes.Items.Count == 0);
			Assert.That(screen.Nodes, Is.Empty);
			Assert.That(Item(toolBar, "_startButton").Enabled, Is.True);
			Assert.That(Find<NumericUpDown>(screen, "_nodeCount").Enabled, Is.True);
			Assert.That(Find<Label>(screen, "_settingsNote").Visible, Is.False);
			Assert.That(screen.StatusText, Is.EqualTo("No network running"));
		});
	}

	[Test]
	public void APairStaysFindableAfterTheNodeThatStoredItStops() {
		RunWithMessageLoop(async (owner, screen) => {
			// Five nodes with k = 3 hold the pair at the three nodes closest to its key
			await screen.StartNetworkAsync(5, 3, 2);
			var storers = await screen.StoreAsync("planet", "mars");
			Assert.That(storers, Has.Length.EqualTo(3));

			// Remove Node needs a selection, and stops the selected node
			var toolBar = Find<ToolStrip>(screen, "_toolBar");
			var nodes = Find<ListView>(screen, "_nodesList");
			Assert.That(Item(toolBar, "_removeNodeButton").Enabled, Is.False);
			var publisher = screen.Nodes[0];
			nodes.Items[0].Selected = true;
			Assert.That(Item(toolBar, "_removeNodeButton").Enabled, Is.True);
			Item(toolBar, "_removeNodeButton").PerformClick();
			await WaitUntilAsync(() => !screen.IsWorking && nodes.Items.Count == 4);
			Assert.That(screen.Nodes, Does.Not.Contain(publisher));
			Assert.That(publisher.Running, Is.False);
			Assert.That(nodes.SelectedItems, Is.Empty);

			// The replicas still answer from every remaining node
			for (var i = 0; i < screen.Nodes.Count; i++) {
				nodes.Items[i].Selected = true;
				Assert.That(await screen.FindValueAsync("planet"), Is.EqualTo("mars"), $"node {i}");
			}
			await screen.StopNetworkAsync();
		});
	}

	[Test]
	public void AddNodeJoinsTheRunningNetworkAndTheLastNodeStopsOnlyWithIt() {
		RunWithMessageLoop(async (owner, screen) => {
			// A one-node network accepts a second node, which learns the first from its answer, and the first learns the second once the second has
			// answered the first's ping, which the first node's routing table tells the screen of
			await screen.StartNetworkAsync(1, 20, 3);
			var toolBar = Find<ToolStrip>(screen, "_toolBar");
			Item(toolBar, "_addNodeButton").PerformClick();
			await WaitUntilAsync(() => !screen.IsWorking && screen.Nodes.Count == 2);
			Assert.That(screen.Nodes[1].RoutingTable.Count, Is.EqualTo(1));
			await WaitUntilAsync(() => screen.StatusText.StartsWith("2 Nodes • 2 Contacts"));

			// Of two nodes one can stop, and the remaining one cannot
			await screen.RemoveNodeAsync(screen.Nodes[0]);
			Find<ListView>(screen, "_nodesList").Items[0].Selected = true;
			Assert.That(Item(toolBar, "_removeNodeButton").Enabled, Is.False);
			Assert.That(() => screen.RemoveNodeAsync(screen.Nodes[0]), Throws.InvalidOperationException);
			await screen.StopNetworkAsync();
		});
	}

	[Test]
	public void NodeListFollowsAChangeThatNoCommandMade() {
		RunWithMessageLoop(async (owner, screen) => {
			// Of two nodes that know each other, the first publishes a pair without the screen's Store command
			await screen.StartNetworkAsync(2, 20, 3);
			await WaitUntilAsync(() => screen.StatusText.StartsWith("2 Nodes • 2 Contacts"));
			var nodes = Find<ListView>(screen, "_nodesList");
			Assert.That(nodes.Items.Cast<ListViewItem>().Select(item => item.SubItems[4].Text + item.SubItems[5].Text), Is.All.EqualTo("00"));
			await screen.Nodes[0].StoreAsync(KademliaID.FromKey("colour"), [1]);

			// The publisher's row counts its own pair and the other node's row its replica, which the nodes' events told the screen of
			await WaitUntilAsync(() => nodes.Items[0].SubItems[4].Text == "1" && nodes.Items[1].SubItems[5].Text == "1");
			Assert.That(screen.StatusText, Is.EqualTo("2 Nodes • 2 Contacts • 2 Pairs Held"));
			await screen.StopNetworkAsync();
		});
	}

	[Test]
	public void SettingsThatNodesRefuseStartNoNode() {
		RunWithMessageLoop(async (owner, screen) => {
			// A lookup cannot ask more nodes at once than a bucket holds
			Assert.That(() => screen.StartNetworkAsync(4, 2, 3), Throws.InstanceOf<ArgumentException>());
			Assert.That(screen.Nodes, Is.Empty);
			Assert.That(Item(Find<ToolStrip>(screen, "_toolBar"), "_startButton").Enabled, Is.True);
			await Task.CompletedTask;
		});
	}

	private static T Find<T>(Control owner, string name) where T : Control => (T)owner.Controls.Find(name, true).Single();

	private static ToolStripItem Item(ToolStrip toolBar, string name) => toolBar.Items[name];

	// Await a result while keeping the owning dispatcher responsive.
	private static async Task WaitUntilAsync(Func<bool> predicate) {
		// Poll until the state holds or the wait runs out
		var elapsed = Stopwatch.StartNew();
		while (!predicate() && elapsed.Elapsed < TimeSpan.FromSeconds(15))
			await Task.Delay(10);
		Assert.That(predicate(), Is.True, "The screen did not reach the expected state.");
	}

	// Each case hosts a new screen in its own off-screen window and dispatcher, and stops any network the case left running.
	private static void RunWithMessageLoop(Func<Form, KademliaScreen, Task> test) {
		// Install a WinForms dispatcher on this thread and restore the previous one afterwards
		Exception failure = null;
		var previous = SynchronizationContext.Current;
		using var context = new WindowsFormsSynchronizationContext();
		using var restore = Tools.Scope.ExecuteOnDispose(() => SynchronizationContext.SetSynchronizationContext(previous));
		SynchronizationContext.SetSynchronizationContext(context);
		using var owner = new Form {
			ShowInTaskbar = false,
			StartPosition = FormStartPosition.Manual,
			Location = new Point(-20000, -20000),
			ClientSize = new Size(1100, 800)
		};
		using var screen = new KademliaScreen { Dock = DockStyle.Fill };
		owner.Controls.Add(screen);
		using var watchdog = new System.Windows.Forms.Timer { Interval = 60000 };
		watchdog.Tick += (_, _) => {
			failure = new AssertionException("The Kademlia screen test timed out.");
			System.Windows.Forms.Application.ExitThread();
		};
		owner.Shown += async (_, _) => {
			try {
				await test(owner, screen);
			} catch (Exception error) {
				failure = error;
			} finally {
				if (screen.Nodes.Count > 0)
					await screen.StopNetworkAsync();
				watchdog.Stop();
				owner.Close();
			}
		};
		watchdog.Start();
		System.Windows.Forms.Application.Run(owner);
		Assert.That(failure, Is.Null, failure?.ToString());
	}
}
