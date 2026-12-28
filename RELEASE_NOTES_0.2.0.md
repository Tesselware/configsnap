# Release notes 0.2.0

## Added

- SQLite persistence in %LOCALAPPDATA%\Tesselware\ConfigSnap\configsnap.db
- custom profiles with native Windows folder picker
- ZIP snapshots with manifest and SHA-256 file hashes
- snapshot history with retention settings
- restore preview with create, overwrite and unchanged counts
- automatic safety snapshot before restore
- atomic same-directory file replacement
- undo flow by restoring the generated safety snapshot
- persisted job history
- delete snapshot confirmation
- release packaging for portable ZIP and Inno Setup source

## Safety

- restore blocks paths inside ConfigSnap storage
- source paths are not copied into the storage tree during scan
- reparse points are skipped during snapshot creation
- per-path file and size limits apply to snapshot creation
- restore requires a visible preview and user confirmation
- safety snapshots are enabled by default

## Compatibility

ConfigSnap 0.2.0 remains Windows-first and requires the .NET 8 Desktop Runtime for the framework-dependent portable build.
