# NAPS2-n23 (fork of NAPS2)

This is a fork of [NAPS2 (Not Another PDF Scanner)](https://github.com/cyanfish/naps2), maintained at
[github.com/micceo/naps2-n23](https://github.com/micceo/naps2-n23).

For everything about NAPS2 itself — what it does, downloads, documentation, system requirements, the SDK, build
instructions, translations, support — see the **[upstream README](https://github.com/cyanfish/naps2/blob/master/README.md)**.
This file only documents what's different in this fork.

See also [CLAUDE.md](CLAUDE.md) for build/test commands and architecture notes if you're working on this code
(with an AI coding assistant or otherwise).

## Why this fork exists

The goal is to extend `naps2.console.exe` with more command-line control over scan profile settings that were
previously only available in the GUI's profile editor, plus fix a couple of bugs found along the way while doing
that.

**Current scope is console-only** (no GUI changes) — it's driving a headless scanning integration. There's a
longer-term intention to eventually turn this into a complete, fully-functional build (GUI included) suitable
for contributing back to the upstream project, but that's future work, not started yet.

## Changes vs. upstream

### New console flags: black-and-white threshold

`--threshold <int>` and `--thresholdmode <auto|native|software>` were added to control the black/white cutoff for
`--bitdepth bw` scans.

**Motivation:** there was previously no way to control this at all. Worse, the existing (unused) plumbing for it
was silently broken: TWAIN and WIA were always asking the driver to deliver an already-binarized 1-bit image using
the driver's own internal default threshold, so even a manual code change to the old brightness-reused-as-threshold
software step had no visible effect — by the time the software step ran, the image had no grayscale gradient left
to threshold.

- `--thresholdmode software` scans in grayscale and does the binarization itself afterwards, using the full
  gradient. Works with any driver.
- `--thresholdmode native` sets the actual driver/scanner capability (TWAIN `ICAP_THRESHOLD`, WIA
  `WIA_IPS_THRESHOLD`), when supported. Falls back to `software` with a logged warning if not.
- `--thresholdmode auto` (default) prefers native, falling back to software automatically.

### New console flags: other profile settings

The following existing `ScanProfile` settings were already fully wired up internally (used by the GUI's profile
editor) but had no console equivalent. All of them just needed a flag added — no other plumbing changes:

| Flag | Profile setting |
|---|---|
| `--brightness` / `--contrast` | Brightness / Contrast |
| `--brightnesscontrastafterscan` | Apply brightness/contrast as post-processing instead of during the scan |
| `--scale` | Shrink the scanned image's resolution (x1/x2/x4/x8) to reduce file size, keeping the physical page size |
| `--align` | Horizontal alignment of the page within the scan area |
| `--quality` / `--maxquality` | Internal image encode quality |
| `--excludeblankpages`, `--blankpagewhitethreshold`, `--blankpagecoveragethreshold` | Blank page detection/exclusion |
| `--forcepagesize` / `--croptopagesize` | Stretch/crop the scan to match `--pagesize` |
| `--flipduplexpages` | Flip the back side of duplex-scanned pages |
| `--wiaoffsetwidth` | WIA-specific scan area offset |
| `--twainprogress` | Show the native TWAIN progress UI |

Run `naps2.console.exe --help` for full descriptions of each.

### Bug fix: TWAIN scans could fail with a cryptic error if the page size exceeded the scanner's physical bed

Unlike the WIA driver (which already clamped to the physical scan area), the TWAIN driver never checked
`--pagesize` against the scanner-reported physical scan area (`ICAP_PHYSICALWIDTH`/`ICAP_PHYSICALHEIGHT`) before
building the scan frame. Requesting a page size larger than the scanner's bed (e.g. Letter on an A4-only flatbed)
produced an out-of-range TWAIN frame, which could surface as an opaque `"Parameter is not valid."` error with zero
pages scanned, instead of a clear diagnostic.

`NAPS2.Sdk/Scan/Internal/Twain/TwainScanRunner.cs` now validates this upfront and throws a clear
`DeviceException` naming the requested size and the scanner's actual physical scan area.

### Bug fix: the `Scale` setting shrank the physical page size instead of just the resolution

`ScanProfile.AfterScanScale` (exposed above as `--scale`) is meant to reduce a scanned image's pixel resolution
(and therefore file size) while preserving its physical page size — e.g. a page scanned at 600dpi and then scaled
`x2` should still report as the same physical page size in the output PDF, just at an effective 300dpi.

The resize/DPI-adjustment formula in every image backend (`NAPS2.Images.Gdi`, `.Wpf`, `.Mac`, `.ImageSharp`,
`.Gtk` — all five had the identical copy-pasted bug) inverted this: it *increased* resolution metadata when
shrinking pixel dimensions instead of decreasing it proportionally. The pixel shrink and the (wrongly-directed)
DPI change compounded, so the physical page size shrank by the *square* of the scale factor instead of staying
constant — e.g. `--scale x2` produced a page 1/4 the size instead of the same size at half the resolution.

Fixed in all five `*ImageTransformer.cs` `PerformTransform(..., ResizeTransform)` implementations, with a
regression test (`Scale50PercentPreservesPhysicalSize` in `NAPS2.Sdk.Tests/Images/TransformTests.cs`).

### Bug fix: combining `--bitdepth bw` with `--scale` produced a grayscale file instead of black-and-white

This combination is useful as an oversampling technique — scan at a high DPI, downscale, and get smoother
edges than scanning natively at the lower target DPI. But `RemotePostProcessor` thresholded to black-and-white
*before* scaling, not after. Downscaling an already-binarized 1-bit image via interpolation inevitably blends
black/white pixels into intermediate gray values (that's the antialiasing), and nothing re-thresholded the
result afterwards — so the final output was silently grayscale, not black-and-white, regardless of
`--thresholdmode`.

`RemotePostProcessor.DoInitialTransforms` (`NAPS2.Sdk/Scan/Internal/RemotePostProcessor.cs`) now scales first
and thresholds afterwards, so the threshold is applied once at the final target resolution against the
antialiased data. This also means `--thresholdmode software` combined with `--scale` now retains the full
grayscale gradient all the way through to the final threshold step (native mode still discards it at capture
time), giving the cleanest result of the available combinations for this technique.

Upstream v8.6.0 independently moved crop/stretch (`--forcepagesize`/`--croptopagesize`) ahead of scaling,
so the full order is now: crop/stretch, then scale, then black-and-white threshold.

### Portable single-file builds

`NAPS2.App.Console.csproj` now sets `PublishSingleFile=true` (matching what `NAPS2.App.Worker.csproj` already
had), so `dotnet publish` produces a single `NAPS2.Console.exe` instead of a folder of ~300 files. See
[CLAUDE.md](CLAUDE.md) for the exact commands to produce a portable, copyable build combining the published
Console and Worker outputs.

## License

Same as upstream — see the [upstream README](https://github.com/cyanfish/naps2/blob/master/README.md#license).
