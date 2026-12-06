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

**The scope is mainly the console**, since it's driving a headless scanning integration. The GUI only gets the
image-editing side of the console's features (see "Optimize for Text" below). There's a longer-term intention to eventually turn this into a complete, fully-functional build (GUI included) suitable
for contributing back to the upstream project, but that's future work, not started yet.

## Changes vs. upstream

### New console flags: black-and-white threshold

`--threshold <int>` and `--thresholdmode <auto|native|software|adaptive>` were added to control the black/white
cutoff for `--bitdepth bw` scans.

**Motivation:** there was previously no way to control this at all. Worse, the existing (unused) plumbing for it
was silently broken: TWAIN and WIA were always asking the driver to deliver an already-binarized 1-bit image using
the driver's own internal default threshold, so even a manual code change to the old brightness-reused-as-threshold
software step had no visible effect — by the time the software step ran, the image had no grayscale gradient left
to threshold.

- `--thresholdmode software` scans in grayscale and does the binarization itself afterwards, using the full
  gradient. Works with any driver.
- `--thresholdmode native` sets the actual driver/scanner capability (TWAIN `ICAP_THRESHOLD`, WIA
  `WIA_IPS_THRESHOLD`), when supported. Falls back to `software` with a logged warning if not.
- `--thresholdmode adaptive` scans in grayscale and uses a local threshold per pixel (Sauvola), see below.
- `--thresholdmode auto` (default) is **the same as adaptive** in this fork. (It used to prefer native, falling back
  to software; upstream has no such setting.)

### New: adaptive black-and-white (Sauvola), the default

With one global threshold, thin and faint strokes break up (thermal paper receipts are the worst case: digits lose
segments, dashed lines vanish), and a gray or uneven background turns into black noise. `SauvolaImageOp`
(`NAPS2.Images/Bitwise/`) instead picks a threshold per pixel from its surroundings: T = m · (1 + k · (s / R − 1)),
with the mean m and standard deviation s in a window of 81 px at 300 dpi (≈7 mm, scaled with the resolution),
k = 0.2 and R = 128. These values come from a separate WIA/PowerShell scanning tool, where they were compared on a
thermal paper receipt with 46 fields that had to come out exactly right after OCR: the scanner's own threshold and
global thresholds got 25–26/46, Sauvola 31/46. `--threshold` scales the local threshold (±1000 = ±20 %) instead of
setting a cutoff.

The adaptive threshold runs **last** in `RemotePostProcessor.PostProcess`, after deskew, auto-crop and document
correction, unlike the global threshold (which still runs first, in `DoInitialTransforms`). Deskewing and
auto-cropping work much better on the grayscale image: the faint paper edge disappears in black and white, and
rotating a 1-bit image makes strokes jagged. Those transforms are rendered on the full-quality grayscale image and
baked into the thresholded one, which then replaces the page's image: only black and white is stored (so the
GUI can't revert those transforms for such a page).

Limitations: large uniform gray areas (wider than the window) become white inside, so it's not for photos. Only
the TWAIN and WIA drivers switch to grayscale scanning for it; ESCL, SANE and Apple still deliver the scanner's
own black-and-white image, which is passed through unchanged.

### New in the GUI: "Optimize for Text" and adaptive "Black and White"

The adaptive threshold above only applies when scanning. For pages that are already in the list (scanned in color
or grayscale, or imported), the GUI's Image menu and the image viewer's toolbar have a new command, **Optimize for
Text** (`OptimizeForTextOperation`, `NAPS2.Lib/Images/`). It does what a black-and-white scan with deskew,
auto-crop and document correction does: deskew, auto-crop (mode `auto`, so the content fallback is used if there's
no paper edge), document correction, and the adaptive threshold, each detection done on the image with the earlier
steps applied. Upstream's **Document Correction** command is left as it was (white/black point only, color kept).

The adaptive threshold is a new transform, `AdaptiveBlackWhiteTransform`, so unlike a scan everything is stored as
transforms on the original image: **Undo** and **Reset** bring back the grayscale or color image. Pages scanned in
black and white are already 1-bit, so for them only deskew and crop can still change anything.

The **Black and White** dialog has a new "Adaptive (best for text)" check box (on by default, remembered per user
as `BlackWhiteAdaptive`); the slider then scales the local threshold as `--threshold` does.

Both have English and Swedish texts; other languages show the English text.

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
| `--autocrop` | Crop the scan to the document, e.g. a receipt on a flatbed (upstream v8.6 auto-crop, plus a content-based mode, see below) |
| `--documentcorrection` | Correct white/black points of documents (upstream v8.6 document correction) |

Run `naps2.console.exe --help` for full descriptions of each.

`--autocrop` and `--documentcorrection` also apply to `--import`ed images, as `--deskew` already did. With
`--bitdepth bw` document correction runs after the image has been thresholded, so it has nothing left to correct.

### New: content-based auto-crop (`--autocropmode`)

Upstream's auto-crop (`EdgeDetectionImageOp`) looks for the paper's edge against the scanner background, e.g. a
faint shadow or highlight along it. Some scanners make that impossible: a Canon MF633/635 in grayscale clips both
a white receipt and the lid to exactly the same value (254), with no shadow at all, so nothing was ever cropped.
Edge detection also can't work on a black-and-white image, where any faint shadow is gone after thresholding.

`ContentCropImageOp` (`NAPS2.Images/Bitwise/`) crops to the content instead: ink (luma below 160) is split into
chunks (gaps up to 25 mm are bridged, chunks with under 0.5 % of the ink are ignored as dust), and if what's left
is narrower than half an A4 (105 mm) the page is cropped to it plus a 4 mm margin. Receipts (57-80 mm) and
business cards (85 mm) are cropped; a sparse A4 letter almost always has lines wider than 105 mm and is left
alone. The approach and the limits come from a separate WIA/PowerShell scanning tool, where they were tested
against real receipts. Trade-offs: very light content along the paper's edge (e.g. a faint logo) can end up
outside the crop, and a full page whose content is narrower than 105 mm (a single narrow column) is cropped too.

`ScanOptions.AutoCropMode` / `--autocropmode` selects `edge` (upstream behavior), `content`, or `auto` (the
default): edge first, falling back to content when no edge is found, but only from the flatbed (or an unknown
source, e.g. `--import`), since a feeder delivers whole pages. **This changes the default for the GUI's
"Auto-crop scanned pages" checkbox as well** (it has no mode selector; profiles default to `auto`).

### Bug fix: a blank page was deskewed by 20 degrees

`Deskewer` (`NAPS2.Sdk/Images/`) counts edges along candidate lines and picks the best ones. On a page with no edges
at all every count is 0, and all the "best" lines ended up at the first angle tried, so the page was rotated by 20
degrees (both "Auto Deskew" in the GUI and deskew while scanning, unless the blank page was excluded first). It now
returns 0 when there are no edges.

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
