# Provider sessions and the data protection key ring

The provider session is a cookie encrypted with ASP.NET Core's data protection keys. Those keys must
live outside the deployed content root, or every app-pool recycle generates a new ring and signs every
provider out. On this host the app recycles often, so this is not a nicety.

## Where the keys live

| Setting | Default | Meaning |
| --- | --- | --- |
| `DataProtection:KeysPath` | `../private/keys` | Key ring folder, resolved against the content root the same way as `Uploads:Root`. |

The application name is fixed (`PractiMed`), so the keys are used under the same purpose chain across
deploys. The folder is created if it is missing.

At startup the app logs one line:

- `Data protection keys: <path>` when the folder was created and probed successfully.
- `Data protection keys could not be stored at <path> (<error>); running on ephemeral keys, so every provider session ends when the app restarts.` when it could not. Startup still succeeds.

## What this means in practice

- Keys persist across restarts, recycles and deploys that leave `private/` alone.
- Deleting the folder signs every provider out once; that is the safe way to revoke all sessions.
- If the log shows the ephemeral-keys line, the folder is not writable and providers will be logged out
  on every recycle. Fix the folder permissions, or point `DataProtection:KeysPath` somewhere writable
  outside `wwwroot`, and restart.
