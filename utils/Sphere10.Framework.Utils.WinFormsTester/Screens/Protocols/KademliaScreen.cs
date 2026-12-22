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
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Communications.Protocols;
using Sphere10.Framework.Windows.Forms;

namespace Sphere10.Framework.Utils.WinFormsTester;

/// <summary>
/// Runs a Kademlia network of nodes on the loopback interface. The user starts it with the settings its nodes share, adds and removes
/// nodes, and stores and looks up pairs from the selected node, while the node list shows each node's contacts and held pairs and the
/// activity log shows the results and the nodes' failures.
/// </summary>
public partial class KademliaScreen : ApplicationScreen {
	private readonly List<KademliaNode> _nodes = new();
	private readonly CancellationTokenSource _lifetime = new();
	private readonly ILogger _logger;
	private KademliaSettings _settings;

	/// <summary>Creates the screen with no network running.</summary>
	public KademliaScreen() {
		// The designer builds the controls, the application's menus offer the toolbar's commands, and the screen owns the log's font
		// and its lifetime token
		InitializeComponent();
		UseCommandMenus();
		Disposables.Add(_log.Font);
		Disposables.Add(_lifetime);
		_logger = new TextBoxLogger(_log);
		UpdateCommands();
	}

	/// <summary>The running nodes, in the order they joined.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public IReadOnlyList<KademliaNode> Nodes => _nodes.ToArray();

	/// <summary>The node that stores and looks up: the one selected in the node list, otherwise the first, or null with no network.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public KademliaNode SelectedNode => _nodesList.SelectedItems.Count > 0 ? (KademliaNode)_nodesList.SelectedItems[0].Tag : _nodes.FirstOrDefault();

	/// <summary>Starts a network of nodes that share the given settings. The first node starts alone and every other node joins through it.</summary>
	/// <param name="nodeCount">How many nodes to start.</param>
	/// <param name="bucketCapacity">The number of contacts a bucket holds and a lookup returns (k).</param>
	/// <param name="lookupParallelism">The number of requests a lookup sends at once (α).</param>
	public async Task StartNetworkAsync(int nodeCount, int bucketCapacity, int lookupParallelism) {
		// Only one network runs, and its settings are checked before any node starts
		Guard.Ensure(_settings is null, "A network is already running");
		Guard.ArgumentInRange(nodeCount, 1, int.MaxValue, nameof(nodeCount));
		var settings = KademliaSettings.Default with { BucketCapacity = bucketCapacity, LookupParallelism = lookupParallelism };
		settings.Validate();
		_settings = settings;

		// Each node joins in turn, so every later node finds the nodes before it
		for (var i = 0; i < nodeCount; i++)
			await AddNodeAsync();
		_logger.Info($"Started a network of {nodeCount} nodes with k = {bucketCapacity} and α = {lookupParallelism}");
	}

	/// <summary>Starts another node with the network's settings on a free loopback port and joins it through the first node.</summary>
	/// <returns>The node, which has joined the network.</returns>
	public async Task<KademliaNode> AddNodeAsync() {
		// The node is listed as soon as it listens, and its failures go to the activity log
		Guard.Ensure(_settings is not null, "No network is running");
		var node = new KademliaNode(new IPEndPoint(IPAddress.Loopback, 0), _settings, _logger);
		node.Start();
		_nodes.Add(node);
		RefreshNodes();

		// A node that cannot join leaves the network again, and one that joined shows the contacts it found
		try {
			if (_nodes.Count > 1)
				await node.Bootstrap(_nodes[0].LocalEndpoint, _lifetime.Token);
		} catch {
			_nodes.Remove(node);
			RefreshNodes();
			await node.DisposeAsync();
			throw;
		}
		RefreshNodes();
		return node;
	}

	/// <summary>Stops a node of the network. Its contacts at other nodes go stale until they are replaced.</summary>
	/// <param name="node">A running node other than the network's last.</param>
	public async Task RemoveNodeAsync(KademliaNode node) {
		// The last node stops only with the network
		Guard.ArgumentNotNull(node, nameof(node));
		Guard.Argument(_nodes.Contains(node), nameof(node), "The node is not part of the network");
		Guard.Ensure(_nodes.Count > 1, "The last node stops with the network");

		// The node leaves the list before it stops
		_nodes.Remove(node);
		RefreshNodes();
		var endpoint = node.LocalEndpoint;
		await node.DisposeAsync();
		_logger.Info($"Stopped the node at {endpoint}");
	}

	/// <summary>Stops every node of the network.</summary>
	public async Task StopNetworkAsync() {
		// The nodes leave the list before they stop
		var nodes = _nodes.ToArray();
		_nodes.Clear();
		_settings = null;
		RefreshNodes();
		foreach (var node in nodes)
			await node.DisposeAsync();
		_logger.Info($"Stopped a network of {nodes.Length} nodes");
	}

	/// <summary>Publishes a pair from the selected node under the hash of its key.</summary>
	/// <param name="key">The key, which the network finds by its SHA-1 hash.</param>
	/// <param name="value">The value, stored as UTF-8 text.</param>
	/// <returns>The nodes that stored the pair.</returns>
	public async Task<KademliaContact[]> StoreAsync(string key, string value) {
		// The selected node publishes the pair to the nodes closest to the key
		Guard.ArgumentNotNullOrEmpty(key, nameof(key));
		Guard.ArgumentNotNull(value, nameof(value));
		var node = SelectedNode;
		Guard.Ensure(node is not null, "No network is running");
		var storers = await node.Store(KademliaID.FromKey(key), Encoding.UTF8.GetBytes(value), _lifetime.Token);
		_logger.Info($"The node at {node.LocalEndpoint} stored '{key}' at {storers.Length} nodes");
		RefreshNodes();
		return storers;
	}

	/// <summary>Looks up the value of a key from the selected node.</summary>
	/// <param name="key">The key whose value to find.</param>
	/// <returns>The value as text, or null when no node holds the key.</returns>
	public async Task<string> FindValueAsync(string key) {
		// The selected node asks ever closer nodes until one answers with the value
		Guard.ArgumentNotNullOrEmpty(key, nameof(key));
		var node = SelectedNode;
		Guard.Ensure(node is not null, "No network is running");
		var value = await node.FindValue(KademliaID.FromKey(key), _lifetime.Token);
		var text = value is null ? null : Encoding.UTF8.GetString(value);
		_logger.Info(text is null ? $"The node at {node.LocalEndpoint} found no value for '{key}'" : $"The node at {node.LocalEndpoint} found '{key}' = '{text}'");
		RefreshNodes();
		return text;
	}

	/// <summary>Looks up the nodes closest to the hash of a key from the selected node.</summary>
	/// <param name="key">The key whose hash is the target.</param>
	/// <returns>The closest nodes that answered, nearest first.</returns>
	public async Task<KademliaContact[]> FindNodeAsync(string key) {
		// The selected node asks ever closer nodes until none closer is found
		Guard.ArgumentNotNullOrEmpty(key, nameof(key));
		var node = SelectedNode;
		Guard.Ensure(node is not null, "No network is running");
		var target = KademliaID.FromKey(key);
		var contacts = await node.FindNode(target, _lifetime.Token);
		_logger.Info($"The node at {node.LocalEndpoint} found {contacts.Length} nodes closest to {target}: {string.Join(", ", contacts.Select(x => x.Endpoint))}");
		RefreshNodes();
		return contacts;
	}

	/// <summary>Follows the screen's commands, so a command that is running cannot start again.</summary>
	protected override void OnActivityChanged() {
		// The status line and the commands follow the work
		base.OnActivityChanged();
		UpdateCommands();
	}

	/// <summary>Recognises the cancellation of lookups that closing the screen stops.</summary>
	protected override bool IsScreenCancellation(Exception error) => base.IsScreenCancellation(error) || error is OperationCanceledException && _lifetime.IsCancellationRequested;

	/// <summary>Cancels the lookups and stops the nodes when the screen closes.</summary>
	protected override void OnDestroyScreen() {
		// The lookups end first, then the nodes stop in the background and report a failure to the log
		_refreshTimer.Stop();
		_lifetime.Cancel();
		var nodes = _nodes.ToArray();
		_nodes.Clear();
		_settings = null;
		foreach (var node in nodes)
			_ = node.DisposeAsync().AsTask().WithExceptionHandler(error => _logger.Exception(error, $"Stopping the node at {node.LocalEndpoint} failed"));
		base.OnDestroyScreen();
	}

	// Shows each node's contacts and held pairs, keeping the selection on the node it was on, and sums them in the status line.
	private void RefreshNodes() {
		// Rows of nodes that left are removed, and a row whose node changed loses its selection
		_nodesList.BeginUpdate();
		while (_nodesList.Items.Count > _nodes.Count)
			_nodesList.Items.RemoveAt(_nodesList.Items.Count - 1);
		for (var i = 0; i < _nodes.Count; i++) {
			var node = _nodes[i];
			var values = new[] {
				node.LocalEndpoint.ToString(), node.ID.ToString(), node.RoutingTable.Count.ToString(), node.RoutingTable.Buckets.Length.ToString(),
				node.OriginatorStorage.GetAll().Length.ToString(), node.ReplicaStorage.GetAll().Length.ToString(), node.CacheStorage.GetAll().Length.ToString()
			};
			if (i == _nodesList.Items.Count)
				_nodesList.Items.Add(new ListViewItem(values));
			var item = _nodesList.Items[i];
			if (!ReferenceEquals(item.Tag, node)) {
				item.Tag = node;
				item.Selected = false;
			}
			for (var column = 0; column < values.Length; column++)
				item.SubItems[column].Text = values[column];
		}
		_nodesList.EndUpdate();

		// The status line sums the network, which is refreshed every second while it runs
		var contacts = _nodes.Sum(x => x.RoutingTable.Count);
		var pairs = _nodes.Sum(x => x.OriginatorStorage.GetAll().Length + x.ReplicaStorage.GetAll().Length + x.CacheStorage.GetAll().Length);
		StatusText = _nodes.Count == 0 ? "No network running" : $"{_nodes.Count} Nodes • {contacts} Contacts • {pairs} Pairs Held";
		_refreshTimer.Enabled = _nodes.Count > 0;
		UpdateCommands();
	}

	// Enables only the commands that apply now, and the settings only while no network runs.
	private void UpdateCommands() {
		// A running command keeps every network command disabled until it ends
		var running = _settings is not null;
		var idle = !IsWorking;
		_startButton.Enabled = !running && idle;
		_stopButton.Enabled = running && idle;
		_addNodeButton.Enabled = running && idle;
		_removeNodeButton.Enabled = running && idle && _nodes.Count > 1 && _nodesList.SelectedItems.Count > 0;
		_storeButton.Enabled = _findValueButton.Enabled = _findNodeButton.Enabled = running && idle && _key.Text.Length > 0;

		// The settings apply when a network starts, as the note says while one runs
		_nodeCount.Enabled = _bucketCapacity.Enabled = _lookupParallelism.Enabled = !running;
		_settingsNote.Visible = running;
	}

	// Starts a network with the chosen settings, which keeps the screen open until every node has joined.
	private async void StartClicked(object sender, EventArgs e)
		=> await ExecuteUiActionAsync("Start Network", () => StartNetworkAsync((int)_nodeCount.Value, (int)_bucketCapacity.Value, (int)_lookupParallelism.Value), blocksClosing: true);

	// Stops the network, which keeps the screen open until every node has stopped.
	private async void StopClicked(object sender, EventArgs e) => await ExecuteUiActionAsync("Stop Network", StopNetworkAsync, blocksClosing: true);

	// Joins another node to the network.
	private async void AddNodeClicked(object sender, EventArgs e) => await ExecuteUiActionAsync("Add Node", () => AddNodeAsync(), blocksClosing: true);

	// Stops the selected node.
	private async void RemoveNodeClicked(object sender, EventArgs e) => await ExecuteUiActionAsync("Remove Node", () => RemoveNodeAsync(SelectedNode), blocksClosing: true);

	// Publishes the entered pair from the selected node.
	private async void StoreClicked(object sender, EventArgs e) => await ExecuteUiActionAsync("Store", () => StoreAsync(_key.Text, _value.Text));

	// Looks up the entered key's value from the selected node.
	private async void FindValueClicked(object sender, EventArgs e) => await ExecuteUiActionAsync("Find Value", () => FindValueAsync(_key.Text));

	// Looks up the nodes closest to the entered key from the selected node.
	private async void FindNodeClicked(object sender, EventArgs e) => await ExecuteUiActionAsync("Find Node", () => FindNodeAsync(_key.Text));

	// Empties the activity log.
	private void ClearLogClicked(object sender, EventArgs e) => _log.Clear();

	// Shows the nodes' background changes, such as pairs handed over to a new node.
	private void RefreshTimerTicked(object sender, EventArgs e) => RefreshNodes();

	// The key and the selection decide which commands apply.
	private void InputChanged(object sender, EventArgs e) => UpdateCommands();
}
