// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// Builds a <see cref="KademliaNode"/> from the parts an application chooses, and gives every other part its default: a random identifier, the
/// default settings, storages in memory, no validator, no logging and the system clock.
/// </summary>
/// <remarks>
/// <see cref="Build"/> creates the node without starting it. A builder can build several nodes, each of which gets its own identifier and
/// storages unless the builder was given them, in which case the nodes would share them.
/// </remarks>
public sealed class KademliaNodeBuilder {
	private readonly IPEndPoint _localEndpoint;
	private KademliaID? _id;
	private KademliaSettings _settings;
	private IKademliaStorage _originatorStorage;
	private IKademliaStorage _replicaStorage;
	private IKademliaStorage _cacheStorage;
	private IKademliaValueValidator _valueValidator;
	private ILogger _logger;
	private TimeProvider _timeProvider;

	/// <summary>Starts a node that listens on <paramref name="localEndpoint"/>, whose port 0 lets the system choose a port when the node starts.</summary>
	public KademliaNodeBuilder(IPEndPoint localEndpoint) {
		// The endpoint is the one part without a default
		Guard.ArgumentNotNull(localEndpoint, nameof(localEndpoint));
		_localEndpoint = localEndpoint;
	}

	/// <summary>
	/// Gives the node an identifier of the application's choice, such as the one it had before a restart. An identifier should be random, so that
	/// nodes spread evenly over the identifier space.
	/// </summary>
	public KademliaNodeBuilder WithID(KademliaID id) {
		// A node built without an identifier gets a random one
		_id = id;
		return this;
	}

	/// <summary>Gives the node its parameters, which are validated here.</summary>
	public KademliaNodeBuilder WithSettings(KademliaSettings settings) {
		// A value out of range is refused where it is given
		Guard.ArgumentNotNull(settings, nameof(settings));
		settings.Validate();
		_settings = settings;
		return this;
	}

	/// <summary>Gives the node the storage of the pairs it publishes, which it republishes with a renewed lifetime.</summary>
	public KademliaNodeBuilder WithOriginatorStorage(IKademliaStorage storage) {
		// A storage that outlives the node lets a restarted node publish its pairs again
		Guard.ArgumentNotNull(storage, nameof(storage));
		_originatorStorage = storage;
		return this;
	}

	/// <summary>Gives the node the storage of the pairs other nodes store at it, which it republishes with what remains of their lifetime.</summary>
	public KademliaNodeBuilder WithReplicaStorage(IKademliaStorage storage) {
		// The node holds the settings' limits against this storage
		Guard.ArgumentNotNull(storage, nameof(storage));
		_replicaStorage = storage;
		return this;
	}

	/// <summary>Gives the node the storage of the copies that lookups leave at it, which it serves until they expire.</summary>
	public KademliaNodeBuilder WithCacheStorage(IKademliaStorage storage) {
		// The node holds the settings' limits against this storage
		Guard.ArgumentNotNull(storage, nameof(storage));
		_cacheStorage = storage;
		return this;
	}

	/// <summary>Gives the node the validator that decides which pairs it stores for other nodes and which values its lookups accept.</summary>
	public KademliaNodeBuilder WithValueValidator(IKademliaValueValidator valueValidator) {
		// A node built without a validator accepts every value
		Guard.ArgumentNotNull(valueValidator, nameof(valueValidator));
		_valueValidator = valueValidator;
		return this;
	}

	/// <summary>Gives the node the logger that receives its diagnostics.</summary>
	public KademliaNodeBuilder WithLogger(ILogger logger) {
		// A node built without a logger logs nothing
		Guard.ArgumentNotNull(logger, nameof(logger));
		_logger = logger;
		return this;
	}

	/// <summary>
	/// Gives the node the clock that tells the time for lifetimes, refreshes, republishes, tokens and channel deadlines, which lets a test move
	/// time. The maintenance loop paces itself by real time whatever the clock says.
	/// </summary>
	public KademliaNodeBuilder WithTimeProvider(TimeProvider timeProvider) {
		// A node built without a clock uses the system's
		Guard.ArgumentNotNull(timeProvider, nameof(timeProvider));
		_timeProvider = timeProvider;
		return this;
	}

	/// <summary>Creates the node, which <see cref="KademliaNode.Start"/> then binds and starts.</summary>
	public KademliaNode Build()
		=> new(_localEndpoint, _id ?? KademliaID.Random(), _settings ?? KademliaSettings.Default, _originatorStorage ?? new KademliaMemoryStorage(),
			_replicaStorage ?? new KademliaMemoryStorage(), _cacheStorage ?? new KademliaMemoryStorage(), _valueValidator, _logger ?? new NoOpLogger(),
			_timeProvider ?? TimeProvider.System);
}
