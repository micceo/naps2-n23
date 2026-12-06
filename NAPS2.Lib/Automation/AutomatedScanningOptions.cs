using CommandLine;
using NAPS2.Scan;

namespace NAPS2.Automation;

public class AutomatedScanningOptions
{
    #region General Options

    [Option('o', "output", HelpText = "The name and path of the file to save." +
                                      " The extension determines the output type (e.g. .pdf for a PDF file, .jpg for a JPEG)." +
                                      " Placeholders can be used (e.g. $(YYYY)-$(MM)-$(DD) for the date, $(hh)_$(mm)_$(ss) for the time, $(nnnn) for an auto-incrementing number).")]
    public string? OutputPath { get; set; }

    [Option('a', "autosave", HelpText = "Use the Auto Save settings from the selected profile." +
                                        " Only works if the profile has Auto Save enabled.")]
    public bool AutoSave { get; set; }

    [Option("install", HelpText = "Use this option to download and install optional components" +
                                  " (e.g. \"ocr-eng\", \"generic-import\").")]
    public string? Install { get; set; }

    [Option('i', "import", HelpText = "The name and path of one or more pdf/image files to import." +
                                      " Imported files are prepended to the output in the order they are specified." +
                                      " Multiple files are separated by a semicolon (\";\")." +
                                      " Slice notation can be used to only import some pages (e.g. \"[0]\" for the first page or \"[:2]\" for the first two pages).")]
    public string? ImportPath { get; set; }

    [Option("importpassword", HelpText = "The password to use to import one or more encrypted PDF files.")]
    public string? ImportPassword { get; set; }

    [Option("progress", HelpText = "Display a graphical window for scanning progress.")]
    public bool Progress { get; set; }

    [Option('v', "verbose", HelpText = "Display progress information in the console." +
                                       " If not specified, no output is displayed if the scan is successful.")]
    public bool Verbose { get; set; }

    [Option('n', "number", Default = 1, HelpText = "The number of scans to perform.")]
    public int Number { get; set; } = 1;

    [Option('d', "delay", Default = 0, HelpText = "The delay (in milliseconds) before each scan.")]
    public int Delay { get; set; }

    [Option("waitscan", HelpText = "Wait for user input (enter/return) before each scan.")]
    public bool WaitScan { get; set; }

    [Option("firstnow", HelpText = "When using --delay or --waitscan in combination with multiple scans (-n), don't wait before the first scan.")]
    public bool FirstNow { get; set; }

    [Option('f', "force", HelpText = "Overwrite existing files." +
                                     " If not specified, any files that already exist will not be changed.")]
    public bool ForceOverwrite { get; set; }

    [Option('w', "wait", HelpText = "After finishing, wait for user input (enter/return) before exiting.")]
    public bool WaitForEnter { get; set; }

    #endregion

    #region Profile Options

    [Option('p', "profile", HelpText = "The name of the profile to use for scanning." +
                                       " If not specified, the most-recently-used profile from the GUI is selected.")]
    public string? ProfileName { get; set; }

    [Option("noprofile", HelpText = "Use default profile settings instead of a GUI profile.")]
    public bool NoProfile { get; set; }

    [Option("driver", HelpText = "Scanning driver (wia/twain/escl/sane/apple).")]
    public string? Driver { get; set; }

    [Option("device", HelpText = "Scanning device name (can be inexact) or exact ID.")]
    public string? Device { get; set; }

    [Option("listdevices", HelpText = "Instead of scanning, list available devices.")]
    public bool ListDevices { get; set; }

    #endregion

    #region Scan Options

    [Option("source", HelpText = "The paper source (glass/feeder/duplex) to use when scanning.")]
    public ScanSource? Source { get; set; }

    [Option("pagesize", HelpText = "The page size to use when scanning. Either a well-known size" +
                                   " (\"letter\", \"legal\", \"a4\", etc.) or a dimension (e.g. \"8.5x11in\").")]
    public string? PageSize { get; set; }

    [Option("dpi", HelpText = "The resolution (dots per inch) to use when scanning.")]
    public int? Dpi { get; set; }

    [Option("bitdepth", HelpText = "The bit depth (color/gray/bw) to use when scanning.")]
    public ConsoleBitDepth? BitDepth { get; set; }

    [Option("threshold", HelpText = "The black and white threshold to use when scanning with --bitdepth bw," +
                                    " in the range -1000 (more white) to 1000 (more black), default 0. With the" +
                                    " adaptive --thresholdmode it scales the local threshold instead (0 = none," +
                                    " +/-1000 = +/-20 %).")]
    public int? BlackWhiteThreshold { get; set; }

    [Option("thresholdmode", HelpText = "How --bitdepth bw pages are made black and white. \"adaptive\" scans in" +
                                        " grayscale and uses a local threshold per pixel (Sauvola) after deskew" +
                                        " and auto-crop: thin and faint strokes stay whole and a gray background" +
                                        " becomes white; not suited to photos. Only the twain and wia drivers scan" +
                                        " in grayscale for this. \"native\" uses the scanner/driver's own" +
                                        " threshold capability (twain and wia only; falls back to software if" +
                                        " unsupported). \"software\" scans in grayscale and applies one global" +
                                        " threshold. \"auto\" (default) is currently the same as adaptive.")]
    public ConsoleThresholdMode? ThresholdMode { get; set; }

    [Option("brightness", HelpText = "A brightness adjustment to use when scanning, in the range -1000 (all" +
                                     " black) to +1000 (all white).")]
    public int? Brightness { get; set; }

    [Option("contrast", HelpText = "A contrast adjustment to use when scanning, in the range -1000 (no" +
                                   " contrast) to +1000 (max contrast).")]
    public int? Contrast { get; set; }

    [Option("brightnesscontrastafterscan", HelpText = "Apply --brightness/--contrast as a post-processing step" +
                                                       " after scanning instead of during the scan itself.")]
    public bool BrightnessContrastAfterScan { get; set; }

    [Option("scale", HelpText = "Shrinks the scanned image's resolution by the given factor (x1/x2/x4/x8) to" +
                                " reduce file size. The physical page size (--pagesize) is unchanged; only the" +
                                " pixel density (effective DPI) is reduced.")]
    public ConsoleScale? Scale { get; set; }

    [Option("align", HelpText = "The horizontal alignment of the page within the scan area (left/center/right).")]
    public ScanHorizontalAlign? Align { get; set; }

    [Option("quality", HelpText = "The quality (0-100, default 75) used to internally encode the scanned image" +
                                  " before further processing. Distinct from --jpegquality, which only affects" +
                                  " the final output file.")]
    public int? Quality { get; set; }

    [Option("maxquality", HelpText = "Scan at the highest quality supported by the scanner. Results in larger" +
                                     " files.")]
    public bool MaxQuality { get; set; }

    [Option("excludeblankpages", HelpText = "Automatically detect and exclude blank pages.")]
    public bool ExcludeBlankPages { get; set; }

    [Option("blankpagewhitethreshold", HelpText = "How white a pixel needs to be to count as blank for" +
                                                   " --excludeblankpages (0-100, default 70). Higher values" +
                                                   " require the pixel to be closer to pure white.")]
    public int? BlankPageWhiteThreshold { get; set; }

    [Option("blankpagecoveragethreshold", HelpText = "How much of the page can be covered by non-white pixels" +
                                                      " and still count as blank for --excludeblankpages" +
                                                      " (0-100, default 15).")]
    public int? BlankPageCoverageThreshold { get; set; }

    [Option("wiaoffsetwidth", HelpText = "Offset the scan area width based on the page alignment. Only" +
                                         " applicable to the wia driver.")]
    public bool WiaOffsetWidth { get; set; }

    [Option("twainprogress", HelpText = "Show the native TWAIN progress UI while scanning. Only applicable to" +
                                        " the twain driver.")]
    public bool TwainProgress { get; set; }

    #endregion

    #region Post-Processing Options

    [Option("deskew", HelpText = "Automatically deskew scanned pages.")]
    public bool Deskew { get; set; }

    [Option("autocrop", HelpText = "Automatically crop scanned pages to the document, e.g. a receipt on a" +
                                   " flatbed. See --autocropmode.")]
    public bool AutoCrop { get; set; }

    [Option("autocropmode", HelpText = "How --autocrop finds what to crop to. \"edge\" looks for the paper's edge" +
                                       " against the scanner background. \"content\" crops to the content (the" +
                                       " ink) plus a 4 mm margin, if the content is narrower than half an A4" +
                                       " (105 mm), e.g. a receipt; it works when the paper and the lid are" +
                                       " equally white, but very light content along the paper's edge can end up" +
                                       " outside. \"auto\" (default) tries edge first and falls back to content," +
                                       " except when scanning from a feeder.")]
    public AutoCropMode? AutoCropMode { get; set; }

    [Option("documentcorrection", HelpText = "Automatically correct the white and black points of scanned" +
                                             " documents, e.g. to make a faint or grayish scan crisper. Has no" +
                                             " effect on --bitdepth bw pages, which are already black and white.")]
    public bool DocumentCorrection { get; set; }

    [Option("rotate", HelpText = "Rotates pages clockwise by the specified number of degrees.")]
    public double? RotateDegrees { get; set; }

    [Option("forcepagesize", HelpText = "Stretch the scanned image to match --pagesize.")]
    public bool ForcePageSize { get; set; }

    [Option("croptopagesize", HelpText = "Crop the scanned image to match --pagesize.")]
    public bool ForcePageSizeCrop { get; set; }

    [Option("flipduplexpages", HelpText = "Flip the back side of duplex-scanned pages.")]
    public bool FlipDuplexedPages { get; set; }

    #endregion

    #region Order Options

    [Option("interleave", HelpText = "Interleave pages before saving.")]
    public bool Interleave { get; set; }

    [Option("altinterleave", HelpText = "Alternate Interleave pages before saving.")]
    public bool AltInterleave { get; set; }

    [Option("deinterleave", HelpText = "Deinterleave pages before saving.")]
    public bool Deinterleave { get; set; }

    [Option("altdeinterleave", HelpText = "Alternate Deinterleave pages before saving.")]
    public bool AltDeinterleave { get; set; }

    [Option("reverse", HelpText = "Reverse pages before saving.")]
    public bool Reverse { get; set; }

    #endregion

    #region Split Options

    [Option("split", HelpText = "Split the pages into individual PDF/TIFF files.")]
    public bool Split { get; set; }

    [Option("splitscans", HelpText = "Split the pages into multiple PDF/TIFF files, one for each scan.")]
    public bool SplitScans { get; set; }

    [Option("splitpatcht", HelpText = "Split the pages into multiple PDF/TIFF files, separating by Patch-T.")]
    public bool SplitPatchT { get; set; }

    [Option("splitsize",
        HelpText = "Split the pages into multiple PDF/TIFF files with the given number of pages per file.")]
    public int SplitSize { get; set; }

    #endregion

    #region PDF Options

    [Option("pdftitle", HelpText = "The title for generated PDF metadata.")]
    public string? PdfTitle { get; set; }

    [Option("pdfauthor", HelpText = "The author for generated PDF metadata.")]
    public string? PdfAuthor { get; set; }

    [Option("pdfsubject", HelpText = "The subject for generated PDF metadata.")]
    public string? PdfSubject { get; set; }

    [Option("pdfkeywords", HelpText = "The keywords for generated PDF metadata.")]
    public string? PdfKeywords { get; set; }

    [Option("usesavedmetadata", HelpText = "Use the metadata (title, author, subject, keywords) configured" +
                                           " in the GUI, if any, for the generated PDF.")]
    public bool UseSavedMetadata { get; set; }

    [Option("encryptconfig",
        HelpText = "The name and path of an XML file to configure encryption for the generated PDF.")]
    public string? EncryptConfig { get; set; }

    [Option("usesavedencryptconfig",
        HelpText = "Use the encryption configured in the GUI, if any, for the generated PDF.")]
    public bool UseSavedEncryptConfig { get; set; }

    [Option("pdfcompat",
        HelpText = "The standard to use for the generated PDF. Possible values: default, A1-b, A2-b, A3-b, A3-u")]
    public string? PdfCompat { get; set; }

    #endregion

    #region OCR Options

    [Option("enableocr", HelpText = "Enable OCR for generated PDFs.")]
    public bool EnableOcr { get; set; }

    [Option("disableocr", HelpText = "Disable OCR for generated PDFs. Overrides --enableocr.")]
    public bool DisableOcr { get; set; }

    [Option("ocrlang", HelpText = "The three-letter code for the language used for OCR (e.g. 'eng' for" +
                                  " English, 'fra' for French, etc.). Implies --enableocr.")]
    public string? OcrLang { get; set; }

    #endregion

    #region Email Options

    [Option('e', "email", HelpText = "The name of the file to attach to an email." +
                                     " The extension determines the output type (e.g. .pdf for a PDF file, .jpg for a JPEG).")]
    //" You can use \"<date>\" and/or \"<time>\" to insert the date/time of the scan.")]
    public string? EmailFileName { get; set; }

    [Option("subject", HelpText = "The email message's subject." +
                                  //" You can use \"<date>\" and/or \"<time>\" to insert the date/time of the scan." +
                                  " Requires -e/--email.")]
    public string? EmailSubject { get; set; }

    [Option("body", HelpText = "The email message's body text." +
                               //" You can use \"<date>\" and/or \"<time>\" to insert the date/time of the scan." +
                               " Requires -e/--email.")]
    public string? EmailBody { get; set; }

    [Option("to", HelpText = "A comma-separated list of email addresses of the recipients." +
                             " Requires -e/--email.")]
    public string? EmailTo { get; set; }

    [Option("cc", HelpText = "A comma-separated list of email addresses of the recipients." +
                             " Requires -e/--email.")]
    public string? EmailCc { get; set; }

    [Option("bcc", HelpText = "A comma-separated list of email addresses of the recipients." +
                              " Requires -e/--email.")]
    public string? EmailBcc { get; set; }

    [Option("autosend", HelpText =
        "Actually send the email immediately after scanning completes without prompting the user for changes." +
        " However, this may prompt the user to login. To avoid that, use --silentsend." +
        " Note that Outlook may still require user interaction to send an email, regardless of --autosend or --silentsend options." +
        " Requires -e/--email.")]
    public bool EmailAutoSend { get; set; }

    [Option("silentsend", HelpText = "Doesn't prompt the user to login when --autosend is specified." +
                                     " This may result in failure if authentication is required." +
                                     " Note that Outlook may still require user interaction to send an email, regardless of --autosend or --silentsend options." +
                                     " Requires --autosend.")]
    public bool EmailSilentSend { get; set; }

    #endregion

    #region Image Options

    [Option("jpegquality", Default = 75, HelpText = "The quality of saved JPEG files (0-100, default 75).")]
    public int JpegQuality { get; set; } = 75;

    [Option("tiffcomp", HelpText = "The compression to use for TIFF files. Possible values: auto, lzw, ccitt4, none")]
    public string? TiffComp { get; set; }

    #endregion
}