# STL and G-code preview checks

Run from the repository root on Windows x64 with the .NET 10 SDK.

```powershell
dotnet run --project tests/Preview
dotnet run --project tests/Preview -- --render
```

The first command compares ASCII and binary STL triangles and checks extrusion filtering and layer selection without a graphics device. The second opens a temporary off-screen WPF window, renders both types of geometry in sequence and checks for non-background pixels. It requires a graphical desktop and a Vulkan 1.3 driver with the Windows external-memory features required for WPF interop. No Vulkan SDK is required for end users.

## Compatibility checks for #420

- Tested on Windows 11 Pro 10.0.26300, NVIDIA GeForce RTX 3090 Ti, driver 32.0.16.2147.
- To simulate a missing Vulkan driver, launch a separate test process with `VK_DRIVER_FILES` pointing to a nonexistent JSON file. Keep the setting local to that process. Select an STL file, check for one localized MahApps notification, dismiss it, then switch to G-code. The preview should remain disabled with an inline explanation. Verify file import and cost calculation separately. Restart normally to retry graphics initialization.
- The driver hint covers missing or incompatible graphics support. A failed Vulkan initialization alone cannot establish that an installed driver is outdated.
- Until the next parser package is published, check out [GcodeParserSharp PR #81](https://github.com/AndreasReitberger/GcodeParserSharp/pull/81) alongside this repository or set the MSBuild property `GcodeParserProject` to its library project. To render a parsed file, run `dotnet run --project tests/Preview -- --render --gcode ../GcodeParserSharp/src/GcodeParser.Test/Gcodes/OrcaSlicer.gcode`.
