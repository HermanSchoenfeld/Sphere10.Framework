# Secrets

A user's API keys, tokens and passwords, kept in one encrypted file outside the application's settings and its working folder.

`IUserSecrets` stores strings by name. A started Framework registers one implementation, which the Application module chooses: `ContainerUserSecrets`
when `DOTNET_RUNNING_IN_CONTAINER` is `true`, and `UserSettingsSecrets` elsewhere. A host that registered its own `IUserSecrets` keeps it. The
types are in the `Sphere10.Framework.Application` namespace.

```csharp
var secrets = Sphere10Framework.Instance.ServiceProvider.GetRequiredService<IUserSecrets>();
secrets.Set("notion_api_key", apiKey);
if (secrets.TryGet("notion_api_key", out var stored))
	Connect(stored);
secrets.Remove("notion_api_key");
```

- Names are case-sensitive and an empty value is kept. `Get` throws `KeyNotFoundException` for a missing name.
- Every member is synchronous and opens the file, so each call sees what other instances and processes stored before it.
- Reading creates nothing. The first `Set` creates the folder, the file and the key. A file whose key record is lost gets no new key, from a
  read or a write: the operation throws `CryptographicException` until the record is restored or the file is deleted.

## Where the secrets live

| Implementation | Secrets file | Key |
|---|---|---|
| `UserSettingsSecrets` | `user_secrets.dat` in the folder of the user settings provider, `{UserDataDir}/{ProductName}` by default | The `UserSecretsKey` settings record in the same folder |
| `ContainerUserSecrets` | The path in `SPHERE10_USER_SECRETS_FILE`, or `user_secrets.dat` in the user settings folder without it | `UserSecretsKey.setting` beside the secrets file |

`UserSettingsSecrets` needs a provider that keeps its records in a folder. It unwraps a `SettingsProviderDecorator`, such as the caching
provider the Application module registers, to reach a `DirectoryFileSettingsProvider`, and refuses any other provider with
`NotSupportedException`.

A container loses its own file system when it is replaced, so point `SPHERE10_USER_SECRETS_FILE` into a volume:

```dockerfile
ENV SPHERE10_USER_SECRETS_FILE=/var/lib/myapp/user_secrets.dat
VOLUME /var/lib/myapp
```

`ContainerUserSecrets` reads `/proc/self/mountinfo` when it resolves the path, and logs a warning when the folder is on no mount below the root,
because its secrets then go with the container.

## Protection

The secrets file is an [`EncryptedTransactionalDictionary<string, string>`](../../Sphere10.Framework/Transactions/README.md#encrypted-collections),
so it holds no name or value in plain text, and on its own, copied, backed up or committed by mistake, it is unreadable. Its key is 32 random
bytes, made by the first `Set`, which the `UserSecretsKey` record keeps in an `[EncryptedString]` member.

- The key record is encrypted with the application secret, as [Settings](../Settings/README.md#encryption) describes, and creating a key
  without an application secret throws `InvalidOperationException`. The application secret ships with the application, so it hides the key
  from a casual look only. Whoever can read both files can read the secrets.
- On macOS and Linux the secrets file, the key record and the lock file are made readable and writable by their owner only (mode 600).
  Windows gives the user's own profile folders that protection already.
- A secrets file whose key record was lost or replaced fails with a `CryptographicException` that names `UserSecretsKey`. Its secrets cannot be
  recovered, so delete the file and store them again.
- Nothing authenticates the ciphertext. A changed byte garbles what it belongs to.

## Several processes

Each operation holds an exclusive [`FileLockScope`](../../Sphere10.Framework/IO/README.md) on `user_secrets.lock` beside the secrets file, so two
processes, or two instances in one process, never open the file at the same time. An operation waits up to `LockTimeout` (30 seconds by default)
and then throws `TimeoutException`. On macOS and Linux the lock is advisory, so a process that does not take it is not stopped, and some
network file systems do not lock at all.

## Implement your own

Derive from `UserSecretsBase` and override its two hooks. `ResolveFilePath()` returns the secrets file's full path once, at the first operation,
and `LoadOrCreateKey(filePath, create)` returns the `StreamEncryptionKey` of that file. When there is no key yet, it creates and keeps one
if `create` is true and returns null otherwise: only the operation that creates the file asks for a new key, because a new key never opens
a file that exists, and a null key fails with a message to restore the key record. `UserSecretsKey.LoadOrCreate(provider, create)` keeps a
key in any `DirectoryFileSettingsProvider`.

## Tests

The fixtures are in [tests/Sphere10.Framework.Application.Tests/Secrets](../../../tests/Sphere10.Framework.Application.Tests/Secrets).

## Contents

| Type | Kind | Purpose |
|---|---|---|
| [`ContainerUserSecrets`](ContainerUserSecrets.cs) | class | Secrets at the path in `SPHERE10_USER_SECRETS_FILE`, with their key beside them, warning when the folder is on no mount. |
| [`IUserSecrets`](IUserSecrets.cs) | interface | `Names`, `TryGet`, `Get`, `Set`, `Remove` and `Contains` over named string secrets. |
| [`UserSecretsBase`](UserSecretsBase.cs) | abstract class | Encrypted secrets file under a cross-process lock, whose path and key its subclass supplies. |
| [`UserSecretsKey`](UserSecretsKey.cs) | class | Settings record that keeps the random key of a secrets file, encrypted with the application secret. |
| [`UserSettingsSecrets`](UserSettingsSecrets.cs) | class | Secrets in the folder of a directory-based user settings provider, with their key as a settings record there. |
