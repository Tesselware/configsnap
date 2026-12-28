# Privacy note

ConfigSnap 0.2.0 is a local Windows application.

- It does not send telemetry.
- It does not make network requests.
- It does not require an account.
- Scanning reads file names and sizes under configured local paths.
- Creating a snapshot copies selected configuration files into a local ZIP archive under the ConfigSnap storage root.
- Restore writes only to the paths shown in the preview and requires confirmation.
- Safety snapshots remain local and provide an undo point for restore.
- Jobs, profiles and snapshot metadata are stored in the local SQLite database.
- The application does not launch programs or request administrator rights.

Future versions that add cloud storage, diagnostics or encrypted synchronization will need a separate privacy review and an explicit update to this note.
