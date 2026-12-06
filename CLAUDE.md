# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

This is a fork of [NAPS2 (Not Another PDF Scanner)](https://github.com/cyanfish/naps2), maintained at
[github.com/micceo/naps2-n23](https://github.com/micceo/naps2-n23). NAPS2 is a document scanning app
(WIA/TWAIN/SANE/ESCL) with Windows/Mac/Linux GUIs plus a headless console app and an embeddable SDK.

**This fork's purpose:** extend `naps2.console.exe` with CLI flags for scan-profile settings that were
previously only reachable through the GUI's profile editor, driven by a downstream project that automates
scanning without the GUI. See [README.md](README.md) for the full list of what's been added/changed vs.
upstream and the motivation for each change (black-and-white threshold control, brightness/contrast/scale/
align/quality/blank-page flags, two bug fixes in the TWAIN driver and the image-scaling code, and a
transform-ordering fix so a "scan high-res, downscale, threshold" workflow actually stays black-and-white
instead of degrading to grayscale). Don't duplicate that content here — read it when you need the "why" behind
a specific piece of code.

For everything about NAPS2 itself (general docs, SDK usage, translations, the wider community project) see the
upstream README linked from this fork's README.md.

## Commands

### Day-to-day iteration (what's actually been used developing this fork)

Build/test individual projects directly with the SDK — faster than the full `NAPS2.Tools` pipeline below:

```
dotnet build NAPS2.App.Console/NAPS2.App.Console.csproj -c Debug
dotnet build NAPS2.App.Worker/NAPS2.App.Worker.csproj -c Debug   # TWAIN worker - see Architecture below
dotnet test NAPS2.Lib.Tests/NAPS2.Lib.Tests.csproj -c Debug
dotnet test NAPS2.Sdk.Tests/NAPS2.Sdk.Tests.csproj -c Debug
dotnet test NAPS2.Lib.Tests/NAPS2.Lib.Tests.csproj --filter "FullyQualifiedName~CommandLineIntegrationTests" -c Debug
```

Console app entry point after building: `NAPS2.App.Console\bin\Debug\net10.0-windows\win-x64\NAPS2.Console.exe`.

**`NAPS2.App.Console.csproj` has `SelfContained=true`**, so even a plain `dotnet build` (not just `publish`)
dumps the full .NET runtime plus ~300 files (including all language satellite-resource folders) into the
output directory - this is normal, not a broken build.

### Official build/test/package pipeline (what CI uses, `.github/workflows/dotnet.yml`)

There's a dedicated CLI tool project, `NAPS2.Tools`, for cross-platform build/test/packaging orchestration -
run it with `dotnet run --project NAPS2.Tools --`:

```
dotnet run --project NAPS2.Tools -- build {all|debug|release|msi|zip|sdk}
dotnet run --project NAPS2.Tools -- test [--nogui] [--nonetwork] [--images gdi|wpf|is|mac|gtk] [--scope app|lib|sdk]
dotnet run --project NAPS2.Tools -- package {exe|msi|msix|zip|deb|rpm|flatpak|pkg} [--no-sign]
```

`package` is the only way to reproduce the installer's/zip's actual folder layout (main exe(s) at the root,
everything else under `lib\`) - it byte-patches the published exe's embedded DLL search path and reorganizes
the publish output; there's no MSBuild property that does this alone.

### Producing a portable single-folder build (not the full installer)

`NAPS2.App.Console.csproj` and `NAPS2.App.Worker.csproj` both have `PublishSingleFile=true` +
`SelfContained=true`, so `dotnet publish` (not `build`) collapses each into one exe plus a handful of native
DLLs it can't embed (WPF interop DLLs for Console, `twaindsm.dll` for both):

```
dotnet publish NAPS2.App.Console/NAPS2.App.Console.csproj -r win-x64 -c Release -p:DebugType=None -p:DebugSymbols=false
dotnet publish NAPS2.App.Worker/NAPS2.App.Worker.csproj -c Release -p:DebugType=None -p:DebugSymbols=false
```

Copy both `.../publish/` output folders' contents into one directory to get a portable, copyable build (safe
to merge - the only overlapping filenames are identical `_win32`/`_win64` native DLLs). `-p:SatelliteResourceLanguages=en`
does **not** reliably suppress language folders for this project - NAPS2's own `ImageUsers.targets`/
`SdkUsers.targets` copy resource DLLs via explicit `CopyToOutputDirectory` items rather than the standard
MSBuild satellite-resource pipeline, so that property is only partially effective (works better on `build`
than `publish`, and even then doesn't reach zero).

## Architecture

### Project layering

`NAPS2.Sdk` (driver-agnostic scanning core: `ScanOptions`, `ScanController`, per-driver bridges under
`Scan/Internal/{Twain,Wia,Sane,Escl,Apple}`, image transforms) is consumed by `NAPS2.Lib` (app-level services:
profile persistence, the console automation engine, OCR, PDF/email export) which is in turn consumed by the
platform entry-point projects (`NAPS2.App.Console`, `NAPS2.App.WinForms`, `NAPS2.App.Mac`, `NAPS2.App.Gtk`,
`NAPS2.App.Worker`). Image handling is backend-pluggable: `NAPS2.Images.{Gdi,Wpf,Mac,ImageSharp,Gtk}` each
implement the same transform interfaces (`AbstractImageTransformer<T>`) for their platform's native image
type, wired up via DI per-platform.

**Global usings via nested namespaces, not `<Using>` items alone.** Most files compile without an explicit
`using NAPS2.Scan;`/`using NAPS2.Images;` etc. because (a) `NAPS2.Setup/targets/{ImageUsers,SdkUsers,
LibUsers}.targets` register global `<Using>` MSBuild items imported transitively by every project's `.csproj`,
and (b) many files live in a namespace nested under one of those (e.g. `NAPS2.Scan.Internal.Twain`), which
gets C#'s enclosing-namespace lookup for free. Don't be surprised by "missing" usings - check which
`*Users.targets` a project imports before adding one back.

### Console automation pipeline

`naps2.console.exe` args are parsed into `AutomatedScanningOptions` (`NAPS2.Lib/Automation/`) using
`CommandLineParser` - every `[Option(...)]` there is auto-documented by `--help`, there's no separate docs
file to keep in sync. `AutomatedScanning.SetProfileOverrides` applies any explicitly-set CLI options onto a
`ScanProfile` (cloned from the selected/default profile, or a fresh one for `--noprofile`).
`ScanPerformer.BuildOptions` (`NAPS2.Lib/Scan/ScanPerformer.cs`) then converts that `ScanProfile` into a
`ScanOptions` for the SDK layer - **this is usually a straight property copy**, so most new profile settings
already flow through automatically and only need a CLI flag + one line in `SetProfileOverrides` (see
`--brightness`/`--scale`/etc. for the pattern; `--threshold`/`--thresholdmode` for a case that needed real
plumbing since the feature didn't work at all before).

`ScanController` dispatches by `ScanOptions.Driver` to the matching bridge under `NAPS2.Sdk/Scan/Internal/`.
After the physical scan, `RemotePostProcessor.DoInitialTransforms` (`NAPS2.Sdk/Scan/Internal/RemotePostProcessor.cs`)
applies software-side transforms in a specific, load-bearing order - currently: crop/stretch, then scale,
then black/white threshold (crop/stretch first since upstream v8.6.0, because it derives page dimensions from
the full-resolution image's DPI). Scale is deliberately applied *before* thresholding so that scanning at a
higher DPI and downscaling acts as oversampling (antialiases before the final binarize) instead of just
producing a grayscale result; see the comment in that method before reordering anything there.

The revertible transforms that follow (`DoRevertibleTransforms`: brightness/contrast, rotation, deskew, auto-crop,
document correction) run on the already-thresholded image for `--bitdepth bw` with the global (`software`/`native`)
threshold. The default `--thresholdmode` (`auto` = `adaptive`, Sauvola) instead skips the threshold in
`DoInitialTransforms` and thresholds **last** (`RemotePostProcessor.ThresholdAdaptive`), baking those transforms
into the black-and-white image. Auto-crop goes through
`AutoCropper` (`NAPS2.Sdk/Scan/Internal/AutoCropper.cs`), which is shared with the console's `--import`
post-processing (`AutomatedScanning.PostProcessImportedImage`) and the GUI's "Optimize for Text" command
(`OptimizeForTextOperation`, which repeats the deskew -> auto-crop -> correction -> adaptive threshold chain as
revertible transforms, the threshold being `AdaptiveBlackWhiteTransform`) - change the mode logic there, not in each
caller. If the scan-time chain in `RemotePostProcessor` changes, check whether that operation should follow.

### TWAIN runs in a separate 32-bit worker process

TWAIN drivers are frequently 32-bit-only even on a 64-bit OS/app, so all TWAIN scanning (and some other
worker-eligible operations) is proxied through a **separate process**, `NAPS2.Worker.exe`
(`NAPS2.App.Worker`, always built `win-x86`), communicating over a named-pipe gRPC channel
(`NAPS2.Sdk/Remoting/Worker/WorkerFactory.cs`). **Any change to TWAIN-related code
(`NAPS2.Sdk/Scan/Internal/Twain/`) requires rebuilding `NAPS2.App.Worker`, not just `NAPS2.App.Console`** - a
stale worker build silently keeps running old logic and is easy to mistake for a code bug. In `DEBUG` builds
the worker is located via a relative path assuming the full repo layout (`WorkerFactory.cs`); in `Release`
publishes it's found next to the main exe or under `lib\`.

### Adding a new console flag that exposes an existing `ScanProfile` setting

1. Add an `[Option("...")]` property to `AutomatedScanningOptions` (`NAPS2.Lib/Automation/AutomatedScanningOptions.cs`).
   For enum-valued flags, prefer a small CLI-friendly enum in the `NAPS2.Automation` namespace (see
   `ConsoleBitDepth`, `ConsoleScale`, `ConsoleThresholdMode`) rather than reusing the internal enum directly,
   unless the internal enum's member names are already CLI-friendly (e.g. `ScanHorizontalAlign` is reused
   as-is for `--align`).
2. Apply it to the `ScanProfile` in `AutomatedScanning.SetProfileOverrides` (`NAPS2.Lib/Automation/AutomatedScanning.cs`).
3. Check `ScanPerformer.BuildOptions` (`NAPS2.Lib/Scan/ScanPerformer.cs`) - if the `ScanProfile` property isn't
   already copied to `ScanOptions` there, add it. Most settings already are.
4. Add/extend a case in `NAPS2.Lib.Tests/Automation/CommandLineIntegrationTests.cs` (`ScanWithProfileOverrides`
   is the catch-all test that exercises most flags at once against a mocked driver).

## On-demand changes (planned, not implemented)

Changes worked out in advance but deliberately left unbuilt until needed. Trigger phrase in quotes - when the
user says it, implement the change as described, then rebuild/republish per the steps above.

### `--nojbig2` - "Ja, lägg till --nojbig2"

**Why it might be needed:** since upstream v8.5, black-and-white pages in PDFs are compressed with JBIG2
(lossless, ~30% smaller than before). Some PDF viewers don't render JBIG2. If a downstream consumer can't
display them, this flag restores the pre-8.5 format: CCITT G4 (`CCITTFaxDecode`), with PDFsharp falling back to
`FlateDecode` where CCITT would be larger.

**Why a flag is needed:** `PdfCompression.AllowJbig2` (`NAPS2.Sdk/Pdf/PdfCompression.cs`, default `true`) is
only settable from the GUI's PDF settings (saved in the per-user `config.xml`). The console never sets it, and
`appsettings.xml` (old `AppConfig` format) can't express it.

**Implementation (PDF export setting, so it's *not* the `ScanProfile` recipe above):**
1. `AutomatedScanningOptions`: `[Option("nojbig2", HelpText = "Don't use JBIG2 compression for black-and-white
   images in PDFs (use CCITT G4 instead, as before NAPS2 8.5).")] public bool NoJbig2 { get; set; }` next to
   the other PDF options.
2. `AutomatedScanning.DoExportToPdf`: `if (_options.NoJbig2) _config.Run.Set(c => c.PdfSettings.Compression.AllowJbig2, false);`
   next to the Metadata/Encryption overrides.
3. Test in `CommandLineIntegrationTests`: scan B/W to PDF with and without `--nojbig2`, assert the filter with
   `PdfAsserts.AssertImageFilter(path, 0, "CCITTFaxDecode")` / `"JBIG2Decode"` (helper lives in
   `NAPS2.Sdk.Tests/Asserts/PdfAsserts.cs`; `SavePdfOperationTests.SingleFileWithoutJbig2` is a model).
4. Add the flag to `arguments.md` and `README.md`'s list of fork changes.
