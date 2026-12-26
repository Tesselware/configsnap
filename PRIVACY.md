# Privacy note

ConfigSnap 0.1.0 is a local Windows application.

- It does not send telemetry.
- It does not make network requests.
- It does not require an account.
- It does not read the contents of configuration files during the MVP scan.
- It reads file names and sizes under the configured local paths to build a summary.
- Scan results stay in memory and are discarded when the application closes.
- The application does not write, delete, move or overwrite user configuration files.

Future versions that add archives, schedules, cloud storage or diagnostics will need a separate privacy review and an explicit update to this note.
