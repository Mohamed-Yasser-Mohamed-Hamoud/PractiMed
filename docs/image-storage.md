# Provider image storage

Uploads are stored outside the deployed content root, in the private folder the host keeps next to
`wwwroot`. Nothing in the site is served from that folder directly: the API hands files out by key.

## Settings (panel environment variables)

| Setting | Value | Meaning |
| --- | --- | --- |
| `Uploads:Store` | `FileSystem` (default) | Files go to the upload root. |
| `Uploads:Store` | `Database` | Files go into the `StoredImages` table instead. Switch to this if the probe reports the folder is not writable. No rebuild or redeploy needed; the table already exists from the migration script. |
| `Uploads:Root` | `../private/uploads` (default) | Upload root, resolved against the content root. Only change it if the host's private folder sits elsewhere. |

The probe at startup writes and deletes `probe-<guid>.tmp` in the root and logs one line: `Image
storage ready (filesystem): ...` or `Image storage NOT writable (filesystem): ...`. The same result is
returned by `GET /api/provider/images/status`, and while it says not writable the upload endpoint
answers 503 with an Arabic message instead of pretending to save.

## Limits

- 5 MB per image, enforced in the endpoint and again at Kestrel, at `FormOptions`, and by the
  `requestLimits` entry in `web.config` (6 MB including multipart framing).
- 8000 px on either side, and 40 megapixels in total. Read from the file header only; no pixels are
  decoded, and no native image library is used.
- 10 images per facility, 5 per equipment item, 5 per training opportunity.

## Visibility

`GET /api/images/{key}` serves a file only while its owning facility is `Approved` and `IsActive`.
The owner of a pending facility sees their own uploads through their signed-in cookie, with
`Cache-Control: no-store, private`. Everyone else, including anonymous callers, gets 404.

## Rollback

The uploads folder and the database `.bak` are the rollback path. Deleting rows does not delete files;
the API deletes a file when its image row is deleted, and equipment or training deletion removes the
files after the row delete commits.
