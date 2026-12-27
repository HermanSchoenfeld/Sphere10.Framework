using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sphere10.Framework.Tests.ObjectSpaces;

public static class TestsHelper {

	/// <summary>The key of every <see cref="TestTraits.Encrypted"/> space in this test run, so that a test reopens what it wrote.</summary>
	public static readonly StreamEncryptionKey EncryptionKey = StreamEncryptionKey.Generate(1);

	public static ObjectSpace CreateObjectSpace(TestTraits traits, Dictionary<string, object> activationArgs = default, IndexNullPolicy nullPolicy = IndexNullPolicy.IgnoreNull) {
		var builder = new ObjectSpaceBuilder().WithIndexBTreeOrder(Sphere10FrameworkDefaults.ObjectSpaceIndexBTreeOrder);
		builder
			.AutoLoad()
			.AddDimension<Account>(true)
				.WithUniqueIndexOn(x => x.Name, nullPolicy: nullPolicy)
				.WithUniqueIndexOn(x => x.UniqueNumber, nullPolicy: nullPolicy)
				.WithChangeTrackingVia(x => x.Dirty)
				.UsingEqualityComparer(CreateAccountComparer())
				.Done()
			.AddDimension<Identity>(true)
				.WithUniqueIndexOn(x => x.Key)
				.WithChangeTrackingVia(x => x.Dirty)
				.UsingEqualityComparer(CreateIdentityComparer())
			.Done();
		return BuildObjectSpace(builder, traits, activationArgs);
	}

	/// <summary>
	/// Builds a space from a builder whose dimensions are already declared, applying the storage, autosave and Merkle choices of
	/// <paramref name="traits"/>. Storage passed in <paramref name="activationArgs"/> ("stream" or "folder") is borrowed and outlives the
	/// space, so a test can open it again. Storage created here is released with the space.
	/// </summary>
	public static ObjectSpace BuildObjectSpace(ObjectSpaceBuilder builder, TestTraits traits, Dictionary<string, object> activationArgs = default) {
		activationArgs ??= [];
		var disposables = new Disposables();

		// PI
		if (traits.HasFlag(TestTraits.PersistentIgnorant))
			builder.AutoSave();

		// memory mapped
		if (traits.HasFlag(TestTraits.MemoryMapped)) { 
			if (!activationArgs.TryGetValue("stream", out var stream)) {
				stream = new MemoryStream();
				disposables.Add((MemoryStream)stream);
			}
			builder.UseMemoryStream((MemoryStream)stream);
			 
		}

		// file mapped
		if (traits.HasFlag(TestTraits.FileMapped)) {
			if (!activationArgs.TryGetValue("folder", out var folder)) {
				folder = Tools.FileSystem.GetTempEmptyDirectory(true);
				disposables.Add(Tools.Scope.DeleteDirOnDispose((string)folder));
			}
			var file = Path.Combine((string)folder, "app.db");
			builder.UseFile(file);
		}

		// encrypted
		if (traits.HasFlag(TestTraits.Encrypted))
			builder.WithEncryption(EncryptionKey);

		// merkleized
		if (traits.HasFlag(TestTraits.Merklized))
			builder.Merkleized();

		var objectSpace = builder.Build();
		objectSpace.Disposables.Add(disposables);
		return objectSpace;
	}

	/// <summary>Copies the raw storage of a space, which is read under the space's lock like every other access to it.</summary>
	public static byte[] GetStorageBytes(ObjectSpace space) {
		using var access = space.EnterAccessScope();
		return space.Streams.RootStream.ToArray();
	}

	public static Account CreateAccount(Random rng = null) {
		rng ??= new Random(31337);
		var secret = "MyPassword";

		var dss = DSS.PQC_WAMSSharp;
		var privateKey = Signers.CreatePrivateKey(dss, Hashers.Hash(CHF.SHA2_256, secret.ToAsciiByteArray()));
		var publicKey = Signers.DerivePublicKey(dss, privateKey, 0);

		var identity = new Identity {
			DSS = dss,
			Key = publicKey.RawBytes
		};

		var account = new Account {
			Identity = identity,
			Name = $"Savings {rng.NextInt64()}",
			UniqueNumber = rng.NextInt64(),
			Quantity = 0
		};

		return account;
	}

	public static IEqualityComparer<Account> CreateAccountComparer() 
		=> EqualityComparerBuilder
			.For<Account>()
			.By(x => x.Name)
			.ThenBy(x => x.Quantity)
			.ThenBy(x => x.Identity, CreateIdentityComparer());

	public static IEqualityComparer<Identity> CreateIdentityComparer() 
		=> EqualityComparerBuilder
			.For<Identity>()
			.By(x => x.DSS)
			.ThenBy(x => x.Key, ByteArrayEqualityComparer.Instance);



	public static readonly IEnumerable<TestTraits> AllTestCases = [
		// FileMapped combinations
		TestTraits.FileMapped,
		TestTraits.FileMapped | TestTraits.Merklized,
		TestTraits.FileMapped | TestTraits.PersistentIgnorant,
		TestTraits.FileMapped | TestTraits.Merklized | TestTraits.PersistentIgnorant,
		TestTraits.FileMapped | TestTraits.Encrypted,
		TestTraits.FileMapped | TestTraits.Merklized | TestTraits.PersistentIgnorant | TestTraits.Encrypted,

		// MemoryMapped combinations
		TestTraits.MemoryMapped,
		TestTraits.MemoryMapped | TestTraits.Merklized,
		TestTraits.MemoryMapped | TestTraits.PersistentIgnorant,
		TestTraits.MemoryMapped | TestTraits.Merklized | TestTraits.PersistentIgnorant
	];

	public static readonly TestTraits[] FileMappedTestCases = {
		TestTraits.FileMapped,
		TestTraits.FileMapped | TestTraits.Merklized,
		TestTraits.FileMapped | TestTraits.PersistentIgnorant,
		TestTraits.FileMapped | TestTraits.Merklized | TestTraits.PersistentIgnorant,
		TestTraits.FileMapped | TestTraits.Encrypted,
		TestTraits.FileMapped | TestTraits.Merklized | TestTraits.Encrypted,
		TestTraits.FileMapped | TestTraits.PersistentIgnorant | TestTraits.Encrypted,
		TestTraits.FileMapped | TestTraits.Merklized | TestTraits.PersistentIgnorant | TestTraits.Encrypted
	};

	public static readonly IEnumerable<TestTraits> MemoryMappedTestCases = [
		TestTraits.MemoryMapped,
		TestTraits.MemoryMapped | TestTraits.Merklized,
		TestTraits.MemoryMapped | TestTraits.PersistentIgnorant,
		TestTraits.MemoryMapped | TestTraits.Merklized | TestTraits.PersistentIgnorant
	];

	public static readonly IEnumerable<TestTraits> PersistentIgnorantTestCases = [
		TestTraits.PersistentIgnorant | TestTraits.FileMapped,
		TestTraits.PersistentIgnorant | TestTraits.MemoryMapped,
		TestTraits.PersistentIgnorant | TestTraits.FileMapped | TestTraits.Merklized,
		TestTraits.PersistentIgnorant | TestTraits.MemoryMapped | TestTraits.Merklized,
		TestTraits.PersistentIgnorant | TestTraits.FileMapped | TestTraits.Encrypted
	];

	
	public static readonly TestTraits[] MerkleizedTestCases = [
		TestTraits.MemoryMapped | TestTraits.Merklized,
		TestTraits.MemoryMapped | TestTraits.Merklized | TestTraits.PersistentIgnorant,
		TestTraits.FileMapped | TestTraits.Merklized,
		TestTraits.FileMapped | TestTraits.Merklized | TestTraits.PersistentIgnorant,
		TestTraits.FileMapped | TestTraits.Merklized | TestTraits.Encrypted,
	];
}

