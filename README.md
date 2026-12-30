# 3D Print Cost Calculator

**3D Print Cost Calculator** is a Windows desktop application for estimating and managing the costs of 3D printing jobs. It brings print-job calculations, printer and material data, G-code and model inspection, exports, and supported print-server integrations together in one WPF application.

> **Project status:** This README describes the features and dependencies currently present in this repository. Availability of integrations and services may depend on their providers, credentials, configuration, and the edition or license you use.

## Features

### Costing and job management

- Create, review, and manage print-cost calculations.
- Maintain reusable records for printers, materials, customers, and work steps.
- Include printer operating costs through a machine-hour-rate calculator.
- Add work steps and additional charges to a print job.
- Calculate model volume or material weight using a selected material and unit.
- Record print-job and file information, and manage calculation-related files.

### 3D models and G-code

- View STL models in an interactive 3D viewer.
- Inspect G-code in a viewer and edit it in the built-in editor.
- Parse G-code to extract print information, with configurable parser settings for slicer-generated files.
- Configure slicers and use the application's STL slicing workflow.

### Printer and print-server connections

- Configure and manage OctoPrint servers.
- Browse server-side G-code, upload files, and use the OctoPrint control-panel views.
- Configure and manage Repetier-Server connections, including supported printer selection, file upload, and control-panel views.
- Display multiple server dashboards where supported.

Server features require a reachable, compatible server and valid connection details. They are optional; the core cost-calculation features can be used without connecting a print server.

### Data, exports, and customization

- Store application data locally using SQLite.
- Import and export tabular data using CSV support.
- Configure Excel and PDF export settings and templates.
- Optionally configure Firebase-backed account and data-sync features.
- Optionally enable customer synchronization with Lexoffice.
- Customize application appearance, language, company information, and other settings.
- Review application event logs.

Printer, material, and manufacturer presets come from the public preset catalog that is shared with the Flutter and MAUI apps. It is read without an account (`GET /presets/v1` of the Firebase Realtime Database), only when a newer version is published. The last download and a snapshot shipped with the app (`src/PrintCostCalculator3d/Resources/Presets/catalog_v1.json`) keep the presets available offline. Before a release, copy the current snapshot from `src/assets/presets/catalog_v1.json` of the Flutter repository. An account is only needed for the optional data sync.

Integrations that send data to third-party services require user configuration and are subject to those services' terms and privacy policies.

## Requirements

- Windows (64-bit).
- .NET 10 Windows Desktop Runtime to run a framework-dependent published build.
- To build from source: the .NET 10 SDK and Windows desktop development/build components.

The project targets `net10.0-windows10.0.19041.0` and `win-x64`, and uses WPF.

## Build from source

From a PowerShell terminal at the repository root:

```powershell
dotnet build .\src\PrintCostCalculator3d.sln -c Release
```

The tests of the preset catalog run on every platform:

```powershell
dotnet test .\tests\Presets
```

The repository also includes `build.ps1` for the release packaging workflow. It builds the application and can create ZIP archives and an Inno Setup installer when the required Inno Setup installation is available:

```powershell
.\build.ps1
```

## Direct NuGet dependencies

The following are direct package references declared by the application project. Versions are taken from `PrintCostCalculator3d.csproj`; transitive dependencies are not listed here.

| Area | Packages |
| --- | --- |
| 3D model viewing | `HelixToolkit` 2.27.3; `HelixToolkit.SharpDX.Assimp` 2.27.3; `HelixToolkit.SharpDX.Core` 2.27.3; `HelixToolkit.SharpDX.Core.Wpf` 2.27.3 |
| Cost calculation and data | `3dPrintCalculatorLibrary.SQLite` 1.2.3.1; `SQLitePCLRaw.lib.e_sqlite3` 2.1.14 |
| G-code, files, and data formats | `GcodeParserSharp` 1.1.4; `CsvHelper` 33.1.0; `Newtonsoft.Json` 13.0.4 |
| Print-server and business integrations | `RepetierServerSharpApi` 1.2.9; `LexOfficeSharpApi` 1.0.9 |
| Firebase | `FirebaseAuthentication.net` 4.1.0; `FirebaseAuthentication.WPF` 4.1.0; `FirebaseDatabase.net` 5.0.0 |
| Excel, PDF, and charts | `Syncfusion.ExcelToPdfConverter.Wpf` 36.1.28; `Syncfusion.SfChart.WPF` 36.1.28; `Syncfusion.Shared.WPF` 36.1.28 |
| WPF interface and editor | `MahApps.Metro` 3.0.0; `MahApps.Metro.IconPacks` 6.2.1; `Dragablz` 0.0.3.234; `AvalonEdit` 6.3.1.120 |
| Application framework and logging | `CommunityToolkit.Mvvm` 8.4.2; `Microsoft.Extensions.Configuration.UserSecrets` 11.0.1; `Microsoft.Extensions.Hosting` 11.0.1; `log4net` 3.6.0 |
| Windows device/system support | `DeviceId` 6.12.0; `DeviceId.Windows` 6.12.0; `DeviceId.Windows.Wmi` 6.12.0; `System.Management` 11.0.1 |
| Build and packaging support | `nulastudio.NetBeauty` 2.1.5.1 |

## Licensing and third-party notices

**The repository currently contains conflicting licensing information. Please resolve this before relying on or redistributing the project under a particular license.**

- The repository's [`LICENSE`](LICENSE) contains the GNU General Public License, version 3 (GPL-3.0).
- The application project's NuGet metadata declares `Apache-2.0` in `PackageLicenseExpression`.
- The packaged [End-User License Agreement](src/PrintCostCalculator3d/EULA/eula-3d-print-cost-calcualtor-english.txt) describes a limited personal, non-commercial license and includes restrictions that do not align with the repository's GPL license.

These statements should not be treated as interchangeable. The project owner should clarify the intended license and bring the repository license, project metadata, and application EULA into agreement. This README does not decide which terms control.

Third-party packages and bundled components are subject to their own license terms. Review the notices and license materials in [`src/PrintCostCalculator3d/Licenses`](src/PrintCostCalculator3d/Licenses), including the Syncfusion license document, as well as the license information distributed with each NuGet package. The direct-package list above is not a complete inventory of transitive dependencies or a substitute for their notices.

## Feedback and contributions

Use this software at your own risk. It is provided "as is", without warranties of any kind, to the extent permitted by applicable law.

Bug reports and suggestions for improvements are welcome. Please open a GitHub issue to report a problem or discuss an idea, and feel free to submit a pull request with a fix or enhancement.

## Repository layout

- `src/PrintCostCalculator3d/` — WPF application source and project.
- `src/PrintCostCalculator3d/Licenses/` — bundled third-party license and notice files.
- `src/PrintCostCalculator3d/EULA/` — application EULA distributed with the application.
- `InnoSetup.iss` and `setup/` — Windows installer configuration and assets.
- `build.ps1` — release build and packaging script.
