# Cryptography

Hash functions, digital signature schemes, post-quantum one-time signatures, random number generators, key derivation, encryption and verifiable random functions.

The registries are the entry points. `Hashers` maps each `CHF` value to a pooled `IHashFunction`, and `Signers` maps each `DSS` value to an `IDigitalSignatureScheme`. This core package registers SHA-2, SHA-1 and Blake2b hashers and the post-quantum `PQC_WAMS` and `PQC_WAMSSharp` signers. The `Sphere10.Framework.CryptoEx` package registers the ECDSA and Schnorr signers and further hash functions through its module configuration, so a `CHF` or `DSS` value without a registration fails at first use. `Hashers` reuses pooled hasher instances, so the static methods are safe to call from several threads. `EnterBorrowHasherScope` lends one to a caller through a scope that borrows the hasher when it is created and returns it to its pool on disposal. Each algorithm's pool keeps one stack per processor, and a borrow or return takes the write scope of the calling thread's stack, so threads that hash at the same time seldom wait for each other. `Register` replaces the pool, and hashers borrowed from the replaced pool are disposed when they come back. Every borrowed hasher is reset first, a newly made one included.

A signature scheme signs a message digest with a signer nonce. Stateless schemes (`StatelessDigitalSignatureScheme<TPrivateKey, TPublicKey>`) ignore the nonce. The AMS family (`AMS`, `WAMS`, `WAMSSharp`) is stateful, because the nonce selects the one-time key batch and index used for the signature. An AMS private key is 64 bytes that hold the version, the one-time scheme, the height, the one-time scheme's parameters and a 256-bit secret. A batch holds two to the power of the height one-time keys, so a scheme of height `h` signs `2^h` digests under one public key and its signatures carry an authentication path of `h` hashes. The greatest height is 16 (`AMS.MaxHeight`), whose last key index of 65,535 fills the two index bytes of a signature. A greater height throws `ArgumentOutOfRangeException`, and signing refuses an index outside the batch. A scheme parses, derives from and signs with only a private key that names its own one-time scheme and Winternitz parameter (`IsKeyOfThisScheme`), and throws `ArgumentException` for the key of another. The key does not record the hash function or the public key hashing of its scheme. One private key may sign on many threads, as it remembers its derived batches in a synchronized dictionary. `WOTS` and `WAMS` hash a message with their own hash function, and sign and verify only a message digest of exactly that length (`MessageDigestLength`, `OTSConfig.MessageDigestSize`), throwing `ArgumentException` for any other length. `WOTSSharp` and `WAMSSharp` sign the message itself: their message digest is the message, of any length (`CHF.ConcatBytes`, so `MessageDigestLength` and `OTSConfig.MessageDigestSize` are 0), and `WOTSSharp` signs the hash of a salt followed by the whole message and carries the salt in the last row of the signature. A collision of message hashes found ahead of time therefore does not carry a signature to another message, and a forgery needs a second preimage of the salted hash however short the hash of the chains is. Public keys, one-time public keys and authentication paths keep the digest length of the hash function. An AMS signature whose header names a one-time key outside its batch does not verify, and nothing verifies under bytes that are not the length of a public key. Keys are equal when they have the same key code and the same bytes, which are compared in fixed time, so keys of schemes with other hash functions are not equal. A private key's hash code is its key code, so none is computed from its secret, and a public key's is a hash code of its bytes, since every public key of one private key carries the same key code. The Winternitz parameter of `WOTS` and `WOTSSharp` is 1 to 16 and any other value throws `ArgumentOutOfRangeException`. `WOTS.GenerateKeys` with a row generator requires rows of exactly the digest length. A key has one digit for every `w` bits of the digest, for any digest size, and as many checksum digits as the largest checksum needs. A key generated from a seed hashes each row number with the seed, in one byte below row 256 and in two bytes, little endian, from row 256 on, so no two rows share their input. `WOTSSharp` derives the salt as the hash of the private key followed by the message, so it signs one message alike each time, and a caller may pass its own salt of the digest length of the hash function instead. `ItemSigner<TItem>` and `SignedItem<T>` sign serialized objects through [Serialization](../Serialization/README.md). A scheme whose message digest length is 0, as WAMS# and `SaltedSignatureScheme` have, signs the serialized item itself, so `ItemSigner<TItem>` takes only a digestor of `CHF.ConcatBytes` for it and throws `ArgumentException` for one that hashes the item. `Tools.Crypto` collects the common one-call helpers for random bytes, fixed-time comparison, password hashing and the string and stream ciphers of `Encryptor`. `Encrypted<TObject>` stores a serialized object under a password-derived key with an authentication tag. `PasswordHasher` hashes passwords with PBKDF2-SHA512 in the `SP10-PBKDF2-SHA512:<iterations>:<salt>:<hash>` format, still validates the legacy PBKDF2-SHA1 `<iterations>:<salt>:<hash>` format, and reports through `NeedsRehash` when a stored hash should be replaced after a successful sign-in. `PasswordPolicy` checks a chosen password and `PasswordGenerator` generates one that meets a policy.

```csharp
var hash = PasswordHasher.CreateHash(username, password);
if (PasswordHasher.ValidatePassword(username, password, storedHash) && PasswordHasher.NeedsRehash(storedHash))
	storedHash = PasswordHasher.CreateHash(username, password);

var check = new PasswordPolicy { MinimumLength = 16 }.Validate(chosenPassword);
var machinePassword = PasswordGenerator.Generate();
```

```csharp
byte[] digest = Hashers.Hash(CHF.SHA2_256, data);

// A stream is hashed in blocks from its position, so a large file never has to fit in memory.
using var file = File.OpenRead(path);
byte[] fileDigest = Hashers.Hash(CHF.SHA2_256, file);

var privateKey = Signers.GeneratePrivateKey(DSS.PQC_WAMS);
var publicKey = Signers.DerivePublicKey(DSS.PQC_WAMS, privateKey, signerNonce: 0);
var signature = Signers.Sign(DSS.PQC_WAMS, privateKey, message, signerNonce: 0);
var valid = Signers.Verify(DSS.PQC_WAMS, signature, message, publicKey);
```

`ItemSealer<TItem>` is for state that a server hands to a stranger and takes back, such as a block in a web page. It serializes, compresses and encrypts the item with a strong random key, and adds an HMAC-SHA256. `TryOpen` and `TryOpenText` check the length and the checksum before they decrypt anything, so refusing a forged block costs microseconds where `Encrypted<TObject>` runs its slow password derivation. Give each kind of item its own purpose, because a block of one purpose never opens for another. An earlier key passed to the constructor still opens its blocks after a new key takes over. A block does not expire, so an item that should do so carries its own time.

```csharp
var key = new SealingKey(number: 1, secret); // 32 or more random bytes that stay on the server
var sealer = new ItemSealer<string>(new StringSerializer(), purpose: "Shop.Basket.v1", maxBlockLength: 4096, key);
var text = sealer.SealToText("3 apples");
if (sealer.TryOpenText(text, out var basket))
	Console.WriteLine(basket);
```

The types are in the `Sphere10.Framework` namespace, and `Tools.Crypto` is in the `Tools` namespace. The salt policy of `[EncryptedString]` members (`EncryptionSaltPolicy`) is in [Sphere10.Framework.Application](../../Sphere10.Framework.Application/Encryption/README.md). In `SecureBytes`, `Protected` currently reports `true` while an unprotected scope is open, so reading `Item` inside `EnterUnprotectedScope()` throws.

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`DigitalSignatureSchemeBase<TPrivateKey, TPublicKey>`](DigitalSignatureSchemeBase.cs) | abstract class | Base for typed signature schemes, with a message digest hash function, traits and the typed parse, derive, sign and verify hooks. |
| [`DigitalSignatureSchemeDecorator<TPrivateKey, TPublicKey, TScheme>`](DigitalSignatureSchemeDecorator.cs) | abstract class | Forwards every `IDigitalSignatureScheme` member to an inner scheme so a subclass can override selected steps. |
| [`DigitalSignatureSchemeTraits`](DigitalSignatureSchemeTraits.cs) | enum | Flags that describe a scheme: one-time, salted, stateless, stateful, IES support, ECDSA, Schnorr or post-quantum. |
| [`IDigitalSignatureScheme`](IDigitalSignatureScheme.cs) | interface | Untyped signature scheme contract for key parsing, creation and derivation, digest calculation, digest signing and verification. |
| [`IDigitalSignatureScheme<TPrivateKey, TPublicKey>`](IDigitalSignatureSchemeT.cs) | interface | Defines typed key operations and their non-generic signature-scheme adapters. |
| [`IDigitalSignatureSchemeExtensions`](IDigitalSignatureScheme.cs) | static class | Adds `GeneratePrivateKey`, `ParsePublicKey`, `ParsePrivateKey`, `Sign` and `Verify` over message bytes to `IDigitalSignatureScheme`. |
| [`IIESAlgorithm`](IIESAlgorithm.cs) | interface | Integrated encryption scheme that encrypts to a public key and decrypts with the private key. |
| [`IIESAlgorithmExtensions`](IIESAlgorithm.cs) | static class | Adds a throwing `Decrypt` to `IIESAlgorithm`. |
| [`IKey`](IKey.cs) | interface | Key material exposed as `RawBytes`. |
| [`IPrivateKey`](IPrivateKey.cs) | interface | Marker for private keys. |
| [`IPublicKey`](IPublicKey.cs) | interface | Marker for public keys. |
| [`SaltedSignatureScheme<TPrivateKey, TPublicKey, TScheme>`](SaltedSignatureScheme.cs) | class | Decorator that signs the inner scheme's message digest of a fresh salt followed by the message and appends the salt to the signature. Its own message digest is the message itself. |
| [`StatelessDigitalSignatureScheme<TPrivateKey, TPublicKey>`](StatelessDigitalSignatureScheme.cs) | abstract class | Base for schemes such as ECDSA, Schnorr and SPHINCS+ that never need the nonces of earlier signatures. |
| [`Tools.Crypto`](CryptoTool.cs) | tools | Secure erase, cryptographic GUIDs and random bytes, fixed-time comparison, password hashing and DES and AES string and stream encryption. |

### Checksums

| Type | Kind | Purpose |
|---|---|---|
| [`MURMUR3_32`](Checksums/MURMUR3_32.cs) | static class | 32-bit MurmurHash3 of a byte span with an optional seed, for non-cryptographic checksums. |
| [`SIPHASH_2_4`](Checksums/SIPHASH_2_4.cs) | static class | 64-bit SipHash-2-4 of a byte span under a 16-byte key, for hash tables whose keys an attacker may choose. |

### DataProtection

| Type | Kind | Purpose |
|---|---|---|
| [`ISecureItem`](DataProtection/ISecureItem.cs) | interface | Protected value with a `Protected` flag and `EnterUnprotectedScope()`. |
| [`ISecureItem<T>`](DataProtection/ISecureItemT.cs) | interface | Typed protected value exposed through `Item`. |
| [`SecureBytes`](DataProtection/SecureBytes.cs) | class | Keeps sensitive bytes in a `SecureString` and erases the plain copy when no unprotected scope is open. |
| [`SecureItem<T>`](DataProtection/SecureItemT.cs) | class | Protects a serialized object through `SecureBytes` and an `IItemSerializer<T>`. |

### Encryption

| Type | Kind | Purpose |
|---|---|---|
| [`Encrypted`](Encryption/Encrypted.cs) | class | Factory `For<T>` and the default key-derivation iteration count for `Encrypted<TObject>`. |
| [`Encrypted<TObject>`](Encryption/Encrypted.cs) | class | Stores serialized ciphertext with separate salt, counter and authentication metadata. |
| [`Encryptor`](Encryption/Encryptor.cs) | static class | DES and AES encryption of strings and streams, and preparation of a password-keyed `SymmetricAlgorithm`. |
| [`IEncrypted<TObject>`](Encryption/Encrypted.cs) | interface | Encrypted object contract with `TryDecrypt` by secret. |
| [`ItemSealer<TItem>`](Encryption/ItemSealer.cs) | class | Seals an item into a compressed, encrypted block with a keyed checksum, as bytes or base64 text, and refuses any other block before decrypting it. |
| [`SealingKey`](Encryption/SealingKey.cs) | class | Numbered secret of at least 32 bytes that an `ItemSealer<TItem>` derives its encryption and checksum keys from. |

### Hashing

| Type | Kind | Purpose |
|---|---|---|
| [`Blake2b`](Hashing/Blake2b.cs) | class | Managed Blake2b hash function with configurable output size, key, salt and personalization. |
| [`CHF`](Hashing/CHF.cs) | enum | Identifiers of the cryptographic hash functions known to `Hashers`. |
| [`HashAlgorithmAdapter`](Hashing/HashAlgorithmAdapter.cs) | class | Adapts a BCL `HashAlgorithm` to `IHashFunction`. |
| [`HashFunctionBase`](Hashing/HashFunctionBase.cs) | abstract class | Base `IHashFunction` with transform state and a `Finalize` hook. |
| [`Hashers`](Hashing/Hashers.cs) | static class | Registry and pooled static API for hashing, join-hashing, iterated hashing and digest aggregation by `CHF`. |
| [`IHashFunction`](Hashing/IHashFunction.cs) | interface | Incremental hash function with `Transform`, `GetResult`, `Compute` and `Reset`. |
| [`IHashFunctionExtensions`](Hashing/IHashFunction.cs) | static class | Adds array-returning `GetResult` and `Compute` to `IHashFunction`. |

### KDF

| Type | Kind | Purpose |
|---|---|---|
| [`IPasswordHasher`](KDF/IPasswordHasher.cs) | interface | Password hashing as a service: create, validate and `NeedsRehash`, so a host registers one hasher and a test can observe it. |
| [`PasswordHasher`](KDF/PasswordHasher.cs) | class | Creates salted PBKDF2-SHA512 password hashes, validates them and legacy PBKDF2-SHA1 hashes in constant time, reports `NeedsRehash` and offers a `PlaceholderHash` for timing-safe rejection of unknown accounts; an instance implements `IPasswordHasher`. |
| [`PBKDF2`](KDF/PBKDF2.cs) | static class | PBKDF2 key derivation from a string secret with SHA-1, or from bytes with a chosen hash algorithm. |

### Passwords

| Type | Kind | Purpose |
|---|---|---|
| [`PasswordGenerator`](Passwords/PasswordGenerator.cs) | static class | Generates cryptographically random passwords that meet a `PasswordPolicy`, with every required character class and no whitespace. |
| [`PasswordPolicy`](Passwords/PasswordPolicy.cs) | class | Configurable password rules (minimum length, required digit, lower case, upper case and symbol, whitespace) whose `Validate` returns a `Result` naming every broken rule. |

### PQC

| Type | Kind | Purpose |
|---|---|---|
| [`AMS`](PQC/AMS.cs) | class | Stateful post-quantum signature scheme that commits batches of one-time keys in a Merkle tree. |
| [`AMSOTS`](PQC/AMSOTS.cs) | enum | One-time signature algorithm used by an AMS key: W-OTS, W-OTS+ or W-OTS#. |
| [`IOTSAlgorithm`](PQC/IOTSAlgorithm.cs) | interface | One-time signature algorithm contract for key generation, key hashing, digest signing and verification. |
| [`IOTSAlgorithm<TConfig>`](PQC/IOTSAlgorithmT.cs) | interface | Defines a one-time signature algorithm with a specific configuration type. |
| [`IOTSAlgorithmExtensions`](PQC/IOTSAlgorithm.cs) | static class | Adds an array-returning `ComputeKeyHash` to `IOTSAlgorithm`. |
| [`OTSConfig`](PQC/OTSConfig.cs) | abstract class | Parameters of a one-time signature algorithm, including its hash function, the hash function and length of the message digest it signs, and key, public key and signature sizes. |
| [`OTSKeyPair`](PQC/OTSKeyPair.cs) | class | One-time private key, public key and a future that yields the public key hash. |
| [`OTSKeySize`](PQC/OTSKeySize.cs) | struct | Width and length of a two-dimensional one-time key or signature. |
| [`WAMS`](PQC/WAMS.cs) | class | AMS over Winternitz one-time signatures (`DSS.PQC_WAMS`). |
| [`WAMSSharp`](PQC/WAMSSharp.cs) | class | AMS over W-OTS# one-time signatures (`DSS.PQC_WAMSSharp`). |
| [`WOTS`](PQC/WOTS.cs) | class | Winternitz One-Time Signature scheme (W-OTS). |
| [`WOTSSharp`](PQC/WOTSSharp.cs) | class | W-OTS# scheme, a salt-hardened W-OTS variant that permits shorter and faster hash functions by signing the hash of a salt followed by the message itself. |

### RNG

| Type | Kind | Purpose |
|---|---|---|
| [`EntropyPolicy`](RNG/EntropyPolicy.cs) | enum | Entropy sources that `SeedGenerator` hashes: GUID, time, environment and byte order. |
| [`HashRandom`](RNG/HashRandom.cs) | class | Deterministic cryptographically secure generator that hashes a seed and counter. |
| [`IRandomNumberGenerator`](RNG/IRandomNumberGenerator.cs) | interface | Random byte source with `NextBytes(Span<byte>)`. |
| [`IRandomNumberGeneratorExtensions`](RNG/IRandomNumberGenerator.cs) | static class | Adds byte arrays, integers, floats and ASCII characters to `IRandomNumberGenerator`. |
| [`Mersenne32`](RNG/Mersenne32.cs) | class | Seeded Mersenne Twister generator for repeatable non-cryptographic sequences. |
| [`RandomNumberGeneratorDecorator`](RNG/RandomNumberGeneratorDecorator.cs) | class | Forwards `NextBytes` to an inner generator so a subclass can alter the output. |
| [`SeedGenerator`](RNG/SeedGenerator.cs) | static class | Produces a seed by hashing the entropy sources selected by an `EntropyPolicy`. |
| [`SystemCRNG`](RNG/SystemCRNG.cs) | class | Non-deterministic cryptographically secure generator backed by the system random number generator. |

### Signing

| Type | Kind | Purpose |
|---|---|---|
| [`DSS`](Signing/DSS.cs) | enum | Identifiers of the digital signature schemes known to `Signers`, covering ECDSA, Schnorr and the post-quantum AMS variants. |
| [`IItemSigner<TItem>`](Signing/IItemSigner.cs) | interface | Signs and verifies typed items through a digital signature scheme. |
| [`ItemSigner<TItem>`](Signing/ItemSigner.cs) | class | Signs the hash of a serialized item with a chosen scheme, or the serialized item itself for a scheme that salts the message. |
| [`ItemSignerExtensions`](Signing/IItemSigner.cs) | static class | Adds throwing `Sign` and `Verify` to `IItemSigner<T>`. |
| [`SignedItem`](Signing/SignedItem.cs) | abstract record | Untyped item and signature pair. |
| [`SignedItem<T>`](Signing/SignedItem.cs) | record | Typed item and signature pair with `Verify` overloads by serializer, hasher or signer. |
| [`Signers`](Signing/Signers.cs) | class | Registry and static API for key parsing, generation, derivation, signing and verification by `DSS`. |

### VRF

| Type | Kind | Purpose |
|---|---|---|
| [`CryptographicVRF`](VRF/CryptographicVRF.cs) | class | Verifiable random function that signs the seed digest as the proof and hashes the proof as the output. |
| [`IVRFAlgorithm`](VRF/IVRFAlgorithm.cs) | interface | Verifiable random function contract for running with a private key and verifying with a public key. |
| [`IVRFAlgorithmExtensions`](VRF/IVRFAlgorithm.cs) | static class | Adds array-returning `Run` and a throwing `VerifyProofOrThrow` to `IVRFAlgorithm`. |
| [`VerfiableRandom`](VRF/VerfiableRandom.cs) | class | `HashRandom` sequence seeded by a VRF output, built from a private key or by verifying a supplied proof against a public key. |
| [`VRF`](VRF/VRF.cs) | class | Static helpers that create a `CryptographicVRF` and generate or verify output by `CHF` and `DSS`. |
| [`VRFAlgorithmBase`](VRF/VRFAlgorithmBase.cs) | abstract class | Base VRF that checks output length and delegates running and verification to subclass hooks. |
