# NAPS2.Console CLI Arguments

Quick reference for `NAPS2.Console.exe` command-line arguments (generated from `--help`).
Boolean flags take no value; other flags take one value. All flags have a long form; some also have a short form.

```
NAPS2.Console.exe [options]
```

## General

| Flag | Type | Default | Description |
|------|------|---------|-------------|
| `-o, --output` | string | — | Name/path of the file to save. Extension determines type (`.pdf`, `.jpg`, ...). Placeholders: `$(YYYY)-$(MM)-$(DD)` (date), `$(hh)_$(mm)_$(ss)` (time), `$(nnnn)` (auto-increment). |
| `-a, --autosave` | bool | — | Use the Auto Save settings from the selected profile (only works if that profile has Auto Save enabled). |
| `--install` | string | — | Download and install optional components (e.g. `ocr-eng`, `generic-import`). |
| `-i, --import` | string | — | Import one or more pdf/image files, prepended to the output in order. Separate multiple files with `;`. Slice notation selects pages (e.g. `[0]` = first page, `[:2]` = first two). |
| `--importpassword` | string | — | Password used to import encrypted PDF files. |
| `--progress` | bool | — | Display a graphical window for scanning progress. |
| `-v, --verbose` | bool | — | Print progress information to the console (otherwise nothing is printed on success). |
| `-n, --number` | int | 1 | Number of scans to perform. |
| `-d, --delay` | int (ms) | 0 | Delay before each scan. |
| `--waitscan` | bool | — | Wait for Enter/Return before each scan. |
| `--firstnow` | bool | — | With `--delay`/`--waitscan` and multiple scans (`-n`), don't wait before the first scan. |
| `-f, --force` | bool | — | Overwrite existing files (without it, existing files are left unchanged). |
| `-w, --wait` | bool | — | After finishing, wait for Enter/Return before exiting. |

## Profile

| Flag | Type | Default | Description |
|------|------|---------|-------------|
| `-p, --profile` | string | — | Name of the profile to use. If not given, the most-recently-used GUI profile is selected. |
| `--noprofile` | bool | — | Use default profile settings instead of a GUI profile. |
| `--driver` | string | — | Scanning driver: `wia`, `twain`, `escl`, `sane`, `apple`. |
| `--device` | string | — | Scanning device name (can be inexact). |
| `--listdevices` | bool | — | List available devices instead of scanning. |

## Scan

| Flag | Type | Default | Description |
|------|------|---------|-------------|
| `--source` | string | — | Paper source: `glass`, `feeder`, `duplex`. |
| `--pagesize` | string | — | Page size: a well-known size (`letter`, `legal`, `a4`, ...) or a dimension (`8.5x11in`). |
| `--dpi` | int | — | Scan resolution in dots per inch. |
| `--bitdepth` | string | — | Bit depth: `color`, `gray`, `bw`. |
| `--threshold` | int | 0 | Black-and-white threshold (with `--bitdepth bw`), range -1000 (more white) to 1000 (more black). With the adaptive mode it scales the local threshold instead (0 = none, ±1000 = ±20 %). |
| `--thresholdmode` | string | auto | How `--bitdepth bw` pages are made black and white: `adaptive` (scan grayscale, local Sauvola threshold per pixel after deskew/auto-crop; best for text, not photos; grayscale scanning only with twain/wia), `native` (driver capability; twain/wia only, falls back to software), `software` (scan grayscale + one global threshold), `auto` (default; currently the same as adaptive). |
| `--brightness` | int | — | Brightness adjustment, range -1000 (all black) to +1000 (all white). |
| `--contrast` | int | — | Contrast adjustment, range -1000 (no contrast) to +1000 (max contrast). |
| `--brightnesscontrastafterscan` | bool | — | Apply `--brightness`/`--contrast` after scanning (post-processing) instead of during the scan. |
| `--scale` | string | — | Shrink resolution by factor `x1`/`x2`/`x4`/`x8` to reduce file size. Physical page size (`--pagesize`) unchanged; only effective DPI is reduced. |
| `--align` | string | — | Horizontal alignment of the page within the scan area: `left`, `center`, `right`. |
| `--quality` | int | 75 | Quality (0-100) used to internally encode the image before further processing. Distinct from `--jpegquality`, which only affects the final output file. |
| `--maxquality` | bool | — | Scan at the highest quality the scanner supports (larger files). |
| `--excludeblankpages` | bool | — | Automatically detect and exclude blank pages. |
| `--blankpagewhitethreshold` | int | 70 | How white a pixel must be to count as blank for `--excludeblankpages` (0-100; higher = closer to pure white). |
| `--blankpagecoveragethreshold` | int | 15 | How much of the page can be covered by non-white pixels and still count as blank (0-100). |
| `--wiaoffsetwidth` | bool | — | Offset the scan area width based on page alignment (WIA driver only). |
| `--twainprogress` | bool | — | Show the native TWAIN progress UI while scanning (TWAIN driver only). |

## Post-processing

| Flag | Type | Default | Description |
|------|------|---------|-------------|
| `--deskew` | bool | — | Automatically deskew scanned pages. |
| `--autocrop` | bool | — | Automatically crop pages to the document, e.g. a receipt on a flatbed. See `--autocropmode`. Also applies to `--import`. |
| `--autocropmode` | enum | `auto` | How `--autocrop` finds what to crop to: `edge` (the paper's edge against the scanner background), `content` (the ink plus a 4 mm margin, if narrower than 105 mm), `auto` (edge first, then content, except from a feeder). |
| `--documentcorrection` | bool | — | Automatically correct the white and black points of documents (crisper faint/grayish scans). No effect on `--bitdepth bw`. Also applies to `--import`. |
| `--rotate` | double | — | Rotate pages clockwise by the given number of degrees. |
| `--forcepagesize` | bool | — | Stretch the scanned image to match `--pagesize`. |
| `--croptopagesize` | bool | — | Crop the scanned image to match `--pagesize`. |
| `--flipduplexpages` | bool | — | Flip the back side of duplex-scanned pages. |

## Order

| Flag | Type | Default | Description |
|------|------|---------|-------------|
| `--interleave` | bool | — | Interleave pages before saving. |
| `--altinterleave` | bool | — | Alternate interleave pages before saving. |
| `--deinterleave` | bool | — | Deinterleave pages before saving. |
| `--altdeinterleave` | bool | — | Alternate deinterleave pages before saving. |
| `--reverse` | bool | — | Reverse the page order before saving. |

## Split

| Flag | Type | Default | Description |
|------|------|---------|-------------|
| `--split` | bool | — | Split pages into individual PDF/TIFF files. |
| `--splitscans` | bool | — | Split pages into multiple PDF/TIFF files, one per scan. |
| `--splitpatcht` | bool | — | Split pages into multiple PDF/TIFF files, separating by Patch-T. |
| `--splitsize` | int | — | Split pages into multiple PDF/TIFF files with this many pages per file. |

## PDF

| Flag | Type | Default | Description |
|------|------|---------|-------------|
| `--pdftitle` | string | — | Title for generated PDF metadata. |
| `--pdfauthor` | string | — | Author for generated PDF metadata. |
| `--pdfsubject` | string | — | Subject for generated PDF metadata. |
| `--pdfkeywords` | string | — | Keywords for generated PDF metadata. |
| `--usesavedmetadata` | bool | — | Use metadata (title, author, subject, keywords) configured in the GUI, if any. |
| `--encryptconfig` | string | — | Path to an XML file configuring encryption for the generated PDF. |
| `--usesavedencryptconfig` | bool | — | Use the encryption configured in the GUI, if any. |
| `--pdfcompat` | string | — | PDF standard: `default`, `A1-b`, `A2-b`, `A3-b`, `A3-u`. |

## OCR

| Flag | Type | Default | Description |
|------|------|---------|-------------|
| `--enableocr` | bool | — | Enable OCR for generated PDFs. |
| `--disableocr` | bool | — | Disable OCR for generated PDFs (overrides `--enableocr`). |
| `--ocrlang` | string | — | Three-letter OCR language code (e.g. `eng`, `fra`). Implies `--enableocr`. |

## Email

| Flag | Type | Default | Description |
|------|------|---------|-------------|
| `-e, --email` | string | — | Name of the file to attach to an email; extension determines output type (`.pdf`, `.jpg`, ...). |
| `--subject` | string | — | Email subject (requires `-e/--email`). |
| `--body` | string | — | Email body text (requires `-e/--email`). |
| `--to` | string | — | Comma-separated recipient addresses (requires `-e/--email`). |
| `--cc` | string | — | Comma-separated CC addresses (requires `-e/--email`). |
| `--bcc` | string | — | Comma-separated BCC addresses (requires `-e/--email`). |
| `--autosend` | bool | — | Send the email immediately after scanning without prompting. May prompt for login (use `--silentsend` to avoid). Outlook may still require interaction (requires `-e/--email`). |
| `--silentsend` | bool | — | Don't prompt for login with `--autosend`. May fail if authentication is required (requires `--autosend`). |

## Image

| Flag | Type | Default | Description |
|------|------|---------|-------------|
| `--jpegquality` | int | 75 | Quality of saved JPEG files (0-100). |
| `--tiffcomp` | string | — | TIFF compression: `auto`, `lzw`, `ccitt4`, `none`. |

## Built-in

| Flag | Description |
|------|-------------|
| `--help` | Display this help screen. |
| `--version` | Display version information. |
