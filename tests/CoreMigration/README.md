# Core 2.0 migration checks

Run these commands in PowerShell from the repository root. Each project runs
in a separate process so the two versions of the SQLite library stay isolated.

```powershell
$fixture = Join-Path ([System.IO.Path]::GetTempPath()) "core-$([Guid]::NewGuid()).db"
dotnet run --project tests/CoreMigration/Legacy -- "$fixture"
dotnet run --project tests/CoreMigration/Verify -- "$fixture"
```

Legacy uses version 1.2.3.1 to create a sample database and a matching
`.3dcx` export. Verify runs the app's migration and storage code with 2.0.0
on temporary copies. Expect a total of 34 in both processes and a final
`PASS`. The two fixture files remain in the temporary directory for inspection.

The checks cover repeated initialization, backup readability, rollback on
conflicting tables, presets, missing workstep links, file import and export,
and saving, updating and deleting the migrated calculation.

## Recovery

Before upgrading a real installation, close the app and keep a separate
copy of the main and presets databases. The app also creates a SQLite backup
beside each unkeyed legacy database as `<database>.pre-core2-<guid>.bak`.
Keyed databases skip this automatic copy to avoid exposing plaintext.

To roll back, close the app, retain the upgraded files and their SQLite
sidecars separately, then restore matching pre-upgrade copies under their
original names in a clean data directory. Open those copies with the previous
app version. Changes made after the backup only exist in the upgraded files.
