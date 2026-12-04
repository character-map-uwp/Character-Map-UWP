using System.IO;
using System.Globalization;
using Windows.ApplicationModel;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation.Metadata;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.Text;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Media;

namespace CharacterMap.Core;

public class VSM : VisualStateManager
{
    protected override bool GoToStateCore(Control control, FrameworkElement templateRoot, string stateName, VisualStateGroup group, VisualState state, bool useTransitions)
    {
        if (ResourceHelper.AppSettings.UseSelectionAnimations is false)
            useTransitions = false;

        try
        {
            return base.GoToStateCore(control, templateRoot, stateName, group, state, useTransitions);
        }
        catch
        {
            return base.GoToStateCore(control, templateRoot, stateName, group, state, false);
        }
    }
}

public class Pool<T> where T : new()
{
    Queue<T> _pool { get; } = new();

    public T Request()
    {
        if (_pool.TryDequeue(out T item))
            return item;

        return new();
    }

    public virtual void Return(T value)
    {
        _pool.Enqueue(value);
    }
}

public class StringBuilderPool : Pool<StringBuilder>
{
    public override void Return(StringBuilder value)
    {
        value.Clear();
        base.Return(value);
    }
}

public static class Utils
{
    public static NativeInterop GetInterop() => Ioc.Default.GetService<NativeInterop>();

    public static StringBuilderPool BuilderPool { get; } = new();

    public static string GetSafeFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return string.Empty;

        char[] invalidChars = Path.GetInvalidFileNameChars();
        StringBuilder sb = new(fileName.Length);
        foreach (char c in fileName)
        {
            if (Array.IndexOf(invalidChars, c) < 0)
                sb.Append(c);
        }

        string cleanName = sb.ToString().Trim('.', ' ');
        if (string.IsNullOrWhiteSpace(cleanName))
            return "file";

        return cleanName;
    }

    public static void RunOnDispatcher(this DependencyObject d, Action a)
    {
        if (d.HasThreadAccess())
            a();
        else
            d.Enqueue(a);
    }

    public static DispatcherQueuePriority AsQueuePriority(this CoreDispatcherPriority p)
    {
        return p switch
        {
            CoreDispatcherPriority.High => DispatcherQueuePriority.High,
            CoreDispatcherPriority.Normal => DispatcherQueuePriority.Normal,
            _ => DispatcherQueuePriority.Low
        };
    }

    /// <summary>
    /// Queues a method to start asynchronously on the Dependency Object's associated <see cref="DependencyObject.Dispatcher"/>
    /// </summary>
    /// <param name="d"></param>
    /// <param name="a"></param>
    public static void Enqueue(this DependencyObject d, Action a, CoreDispatcherPriority priority = CoreDispatcherPriority.Normal)
    {
        d.GetDispatcherQueue().Enqueue(a, priority);
    }

    public static void Enqueue(this DispatcherQueue d, Action a, CoreDispatcherPriority priority = CoreDispatcherPriority.Normal)
    {
        d.TryEnqueue(priority.AsQueuePriority(), a.Invoke);
    }

    public static Task EnqueueAsync(this DependencyObject d, Action action, CoreDispatcherPriority p = CoreDispatcherPriority.Normal)
    {
        return d.GetDispatcherQueue().EnqueueAsync(action, p);
    }

    public static Task EnqueueAsync(this DispatcherQueue q, Action action, CoreDispatcherPriority p = CoreDispatcherPriority.Normal)
    {
        TaskCompletionSource<bool> tcs = new();

        var b = q.TryEnqueue(p.AsQueuePriority(), () =>
        {
            try
            {
                action();
                tcs.SetResult(true);
            }
            catch (Exception e)
            {
                tcs.SetException(e);
            }
        });

        if (b is false)
            tcs.TrySetResult(false);

        return tcs.Task;
    }

    public static Task EnqueueAsync(this DispatcherQueue d, Func<Task> action, CoreDispatcherPriority p = CoreDispatcherPriority.Normal)
    {
        TaskCompletionSource<bool> tcs = new();

        var b = d.TryEnqueue(p.AsQueuePriority(), async () =>
        {
            try
            {
                await action();
                tcs.SetResult(true);
            }
            catch (Exception e)
            {
                tcs.SetException(e);
            }
        });

        if (b is false)
            tcs.TrySetResult(false);

        return tcs.Task;
    }

    public static void ToggleFullScreenMode()
    {
        var view = ApplicationView.GetForCurrentView();
        if (view.IsFullScreenMode)
            view.ExitFullScreenMode();
        else
            view.TryEnterFullScreenMode();
    }

    public static bool IsKeyDown(VirtualKey key)
    {
        var state = ViewService.Current.GetKeyState(key);
        return (state & CoreVirtualKeyStates.Down) == CoreVirtualKeyStates.Down;
    }

    public static Color GetAccentColor()
    {
        if (ApiInformation.IsTypePresent("Windows.UI.ViewManagement.StatusBar"))
        {
            return (Color)Application.Current.Resources["SystemAccentColor"];
        }
        return new UISettings().GetColorValue(UIColorType.Accent);
    }

    public static void CopyToClipboard(string str)
    {
        DataPackage dp = new() { RequestedOperation = DataPackageOperation.Copy };
        dp.SetText(str);
        Clipboard.SetContent(dp);
    }

    public static async Task<bool> TryCopyToClipboardAsync(CopyToClipboardMessage msg, FontMapViewModel viewModel)
    {
        string c = msg.RequestedItem.GetClipboardString(msg.FaceAnalysis);

        if (msg.DataType == CopyDataType.Text)
        {
            var str = msg.RequestedItem is GlyphCharacter { IsValidUnicode: false } ? c : msg.RequestedItem.Char;
            return await TryCopyToClipboardInternalAsync(str, c, viewModel);
        }

        CharacterRenderingOptions renderOpts = msg.Analysis is not null
            ? viewModel.RenderingOptions with
            {
                Analysis = msg.Analysis,
                Typography = viewModel.GetEffectiveCharFeatureInfos(),
                ActiveFontFace = msg.FaceAnalysis?.ActiveFace ?? viewModel.SelectedFaceAnalysis?.ActiveFace ?? viewModel.RenderingOptions.ActiveFontFace,
                Axis = msg.FaceAnalysis?.VariationAxis ?? viewModel.SelectedFaceAnalysis?.VariationAxis ?? viewModel.RenderingOptions.Axis
            }
            : viewModel.RenderingOptions with
            {
                ActiveFontFace = msg.FaceAnalysis?.ActiveFace ?? viewModel.SelectedFaceAnalysis?.ActiveFace ?? viewModel.RenderingOptions.ActiveFontFace,
                Axis = msg.FaceAnalysis?.VariationAxis ?? viewModel.SelectedFaceAnalysis?.VariationAxis ?? viewModel.RenderingOptions.Axis
            };
        
        if (msg.DataType == CopyDataType.SVG)
        {
            ExportOptions ops = new(ExportFormat.Svg, msg.Style) { PreferredColorType = msg.PreferredColorType, Options = renderOpts };
            var svg = ExportManager.GetSVG(ops, msg.RequestedItem);
            return await TryCopyToClipboardInternalAsync(svg, c, viewModel, msg.DataType);
        }
        else if (msg.DataType == CopyDataType.PNG)
        {
            ExportOptions ops = new(ExportFormat.Png, msg.Style) { PreferredColorType = msg.PreferredColorType, Options = renderOpts };
            IRandomAccessStream data = await ExportManager.GetGlyphPNGStreamAsync(ops, msg.RequestedItem);
            return await TryCopyToClipboardInternalAsync(null, c, viewModel, msg.DataType, data);
        }
        else
            return false;
    }

    public static Task<bool> TryCopyToClipboardAsync(Character character, FontMapViewModel viewModel)
    {
        string c = character.GetClipboardString(viewModel.SelectedFaceAnalysis);
        return TryCopyToClipboardInternalAsync(character.Char, c, viewModel);
    }

    public static Task<bool> TryCopyToClipboardAsync(string s, FontMapViewModel viewModel)
    {
        string c = string.Join(string.Empty, s.Select(ch => @$"\u{(uint)ch}?"));
        return TryCopyToClipboardInternalAsync(s, c, viewModel);
    }

    public static CMFontFace GetDefaultFace(IEnumerable<CMFontFace> faces)
    {
        if (faces is null)
            return null;

        return faces.FirstOrDefault(v => v.DirectWriteProperties.Weight.Weight == FontWeights.Normal.Weight && v.DirectWriteProperties.Style == FontStyle.Normal && v.DirectWriteProperties.Stretch == FontStretch.Normal)
                ?? faces.FirstOrDefault(v => v.DirectWriteProperties.Weight.Weight == FontWeights.Normal.Weight && v.DirectWriteProperties.Style == FontStyle.Normal)
                ?? faces.FirstOrDefault(v => v.DirectWriteProperties.Weight.Weight == FontWeights.Normal.Weight && v.DirectWriteProperties.Stretch == FontStretch.Normal)
                ?? faces.FirstOrDefault(v => v.DirectWriteProperties.Weight.Weight == FontWeights.Normal.Weight)
                ?? faces.FirstOrDefault();
    }

    public static string ToRtfEscaped(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;
        StringBuilder sb = new();
        foreach (char ch in text)
        {
            if (ch is '\\' or '{' or '}')
                sb.Append('\\').Append(ch);
            else if (ch <= 0x7F)
                sb.Append(ch);
            else
                sb.Append(@$"\u{(short)ch}?");
        }
        return sb.ToString();
    }

    public static async Task<bool> TryCopyToClipboardInternalAsync(string rawString, string formattedString, FontMapViewModel viewModel, CopyDataType type = CopyDataType.Text, IRandomAccessStream data = null)
    {
        if (viewModel is null)
            return false;

        // Internal helper method to set clipboard
        static void TrySetClipboard(string raw, string formatted, FontMapViewModel v, CopyDataType copyType, IRandomAccessStream stream = null)
        {
            DataPackage dp = new() { RequestedOperation = DataPackageOperation.Copy };

            if (raw != null)
                dp.SetText(raw);

            if (copyType == CopyDataType.SVG)
                AddSVGToPackage(raw, dp);
            else if (copyType == CopyDataType.PNG)
            {
                dp.SetBitmap(RandomAccessStreamReference.CreateFromStream(stream));
                dp.SetData("image/png", stream);
                dp.SetData("PNG", stream);
            }
            else if (!v.SelectedFace.IsImported)
            {
                // We can allow users to also copy the glyph with the font meta-data included,
                // so when they paste into a supported program like Microsoft Word or 
                // Adobe Photoshop the correct font is automatically applied to the paste.
                // This can't include any Typographic variations unfortunately.

                var src = v.SelectedFaceAnalysis.FontFamily.Source;
                var rtf = $@"{{\rtf1\fbidis\ansi\ansicpg1252\deff0\nouicompat\deflang2057{{\fonttbl{{\f0\fnil {src};}}}} " +
                           $@"{{\colortbl;\red0\green0\blue0; }}\pard\plain\f0 {formatted}}}";
                dp.SetRtf(rtf);

                var longName = src;
                if (v.SelectedFace.TryGetInfo(DWriteFontInformation.FullName) is { } info
                    && info.Value != longName)
                {
                    longName = $"{src}, {info.Value}";
                }
                dp.SetHtmlFormat($"<p style=\"font-family:'{longName}'; \">{raw}</p>");
            }

            Clipboard.SetContent(dp);

            // Possibly causing crashes.
            //Clipboard.Flush();
        }

        // Clipboard can fail when setting. 
        // We will try 5 times. If that fails, we must 
        int i = 0;
        while (i < 5)
        {
            try
            {
                TrySetClipboard(rawString, formattedString, viewModel, type, data);
                return true;
            }
            catch (Exception ex) when (i < 4)
            {
                Utils.AppendDiagnostics("Utils TryCopyToClipboardInternalAsync", ex);
                await Task.Delay(150);
                i++;
            }
        }

        return false;
    }

    private static void AddSVGToPackage(string raw, DataPackage dp)
    {
        InMemoryRandomAccessStream svgData = new();
        StreamWriter writer = new(svgData.AsStream(), Encoding.UTF8, 1024, true);
        writer.Write(raw);
        writer.Flush();
        dp.SetData("image/svg+xml", svgData);
    }

    public static bool TryParseHexString(string hexNumber, out int hex)
    {
        if (hexNumber.StartsWith("U+", StringComparison.OrdinalIgnoreCase))
            hexNumber = hexNumber.Remove(0, 2);
        hexNumber = hexNumber.Replace("x", string.Empty);
        if (int.TryParse(hexNumber, NumberStyles.HexNumber, null, out int result))
        {
            hex = result;
            return true;
        }
        hex = 0;
        return false;
    }

    private static string AsHex(this Color c)
    {
        return $"#{c.R:x2}{c.G:x2}{c.B:x2}";
    }

    public static FrameworkElement GetPresenter(this FlyoutBase flyout)
    {
        return flyout switch
        {
            Flyout f => f.GetPresenter(),
            MenuFlyout m => m.GetPresenter(),
            _ => null
        };
    }

    public static FrameworkElement GetRoot(this FlyoutBase flyout)
    {
        return flyout switch
        {
            Flyout f => f.GetPresenter() ?? f.Content as FrameworkElement,
            MenuFlyout m => m.GetPresenter(),
            _ => null
        };
    }

    public static FlyoutPresenter GetPresenter(this Flyout flyout)
    {
        return flyout.Content?.GetFirstAncestorOfType<FlyoutPresenter>();
    }

    public static MenuFlyoutPresenter GetPresenter(this MenuFlyout flyout)
    {
        if (flyout.Items.Count == 0)
            return null;

        return flyout.Items[0].GetFirstAncestorOfType<MenuFlyoutPresenter>();
    }

    public static bool IsAccentColorDark()
    {
        var uiSettings = new UISettings();
        var c = uiSettings.GetColorValue(UIColorType.Accent);
        var isDark = (5 * c.G + 2 * c.R + c.B) <= 8 * 128;
        return isDark;
    }

    public static string RemoveInvalidChars(string s)
    {
        var chars = Path.GetInvalidFileNameChars();

        foreach (var c in chars)
            s = s.Replace(c.ToString(), "");

        return s;
    }

    public static string GetAppDescription()
    {
        var package = Package.Current;
        var packageId = package.Id;
        var version = packageId.Version;
        var architecture = Package.Current.Id.Architecture.ToString();

        return $"{package.DisplayName} - {version.Major}.{version.Minor}.{version.Build}.{version.Revision} ({architecture})";
    }

    public static string GetVariantDescription(DWriteFontFace fontFace)
    {
        StringBuilder s = new StringBuilder();
        s.Append(GetWeightName(fontFace.Properties.Weight));

        if (fontFace.Properties.Style != FontStyle.Normal)
            s.AppendFormat(", {0}", fontFace.Properties.Style);

        if (fontFace.Properties.Stretch != FontStretch.Normal)
            s.AppendFormat(", {0}", fontFace.Properties.Stretch);

        return s.ToString();
    }

    public static bool TryGetVersion(CMFontFace variant, out double version)
    {
        /*
         * A non-exhaustive, best attempt, minimum effort approach to wrangling 
         * out a version number from a Font File. If it fails, it fails.
         * There is no defined format for version strings so we try our best
         * to support what we can.
         * 
         * Examples of version strings:
         *   1.0 of this spazzed out Caps Set!
         *   Version 1.002;Fontself Maker 1.1.0
         *   Version 001.000 
         *   Version 1.00 February 1, 2017, initial release
         *   2.3
         *   v1 by Andrew Hart - Dirt2.com/SickCapital.com - 10/14/2014
         *   sabrina star version 1.0
         *   Macromedia Fontographer 4.1 13/01/2000                             <-- NO ACTUAL VERSION NUMBER!
         *   http://moorstation.org/typoasis/designers/insanitype/              <-- NO ACTUAL VERSION NUMBER!
         *   fenotypefaces 4.1 30.3.2005                                        <-- NO ACTUAL VERSION NUMBER!
         *   04-07-93                                                           <-- NO ACTUAL VERSION NUMBER!
         *   
         *   
         *   We should try not to catch strings that do not contain
         *   actual version numbers
         */

        var verStr = variant.TryGetInfo(DWriteFontInformation.VersionStrings)?.Value;
        if (string.IsNullOrWhiteSpace(verStr) is false)
        {
            if (verStr.StartsWith("Version ", StringComparison.InvariantCultureIgnoreCase))
            {
                // This tends to be the most common format
                verStr = verStr.Remove(0, "Version ".Length)
                               .RemoveFrom(";")
                               .RemoveFrom(" ");

                return double.TryParse(verStr, out version);
            }
            else
            {
                // Handle version strings that are just numbers or start with just numbers
                // e.g. '2.0' becomes '2'
                // e.g. '1.0 of this spazzed out Caps Set!' becomes '1'
                // e.g. 'v1 by Andrew Hart - Dirt2.com/SickCapital.com - 10/14/2014' becomes '1'
                // e.g. 'sabrina star version 1.0' becomes '1'

                if (verStr.Length > 1 && char.ToLower(verStr[0]) == 'v' && char.IsDigit(verStr[1]))
                    verStr = verStr.Substring(1);

                if (verStr.IndexOf("version ", StringComparison.InvariantCultureIgnoreCase) is int vidx && vidx > 0)
                    verStr = verStr.Remove(0, vidx + "version ".Length);

                verStr = verStr.Replace("OTF ", string.Empty)
                               .Replace("v. ", string.Empty)
                               .RemoveFrom(",")
                               .RemoveFrom(" ")
                               .RemoveFrom(";");

                return double.TryParse(verStr, out version);
            }

        }

        version = 0;
        return false;
    }

    public static string Humanise(this Enum e)
    {
        return Humanise(e.ToString(), true);
    }

    public static FlowDirection GetFlowDirection(TextBox box)
    {
        if (box.Text is not null && box.Text.Length > 0)
        {
            try
            {
                // We detect LTR or RTL by checking where the first character is
                var rect = box.GetRectFromCharacterIndex(0, false);

                // Note: Probably we can check if rect.X == 0, but I haven't properly tested it.
                //       The current logic will fail with a small width TextBox with small fonts,
                //       but that's not a concern for our current use cases.
                return rect.X <= box.ActualWidth / 4.0 ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
            }
            catch
            {
                // Don't care
            }
        }

        return FlowDirection.LeftToRight;
    }

    /// <summary>
    /// Not thread safe.
    /// </summary>
    public static string Humanise(string input, bool title)
    {
        var sb = BuilderPool.Request();

        try
        {
            char prev = char.MinValue;
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];

                if ((char.IsLower(prev) && char.IsUpper(c))
                    || ((char.IsPunctuation(c) || char.IsSeparator(c)) && c != ')')
                    || (sb.Length > 0 && char.IsDigit(c) && !char.IsDigit(prev))
                    || (char.IsDigit(prev) && char.IsLetter(c)))
                {
                    if (c != 32)
                        sb.Append(' ');

                    if (!title)
                        c = char.ToLowerInvariant(c);
                }

                sb.Append(c);
                prev = c;
            }

            return sb.ToString();
        }
        finally
        {
            sb.Clear();
            BuilderPool.Return(sb);
        }
    }

    public static string GetWeightName(FontWeight weight)
    {
        return weight.Weight switch
        {
            100 => nameof(FontWeights.Thin),
            150 => "SemiThin",
            200 => nameof(FontWeights.ExtraLight),
            250 => "SemiExtraLight",
            300 => nameof(FontWeights.Light),
            350 => nameof(FontWeights.SemiLight),
            400 => nameof(FontWeights.Normal),
            450 => "SemiMedium",
            500 => nameof(FontWeights.Medium),
            550 => "ExtraMedium",
            600 => nameof(FontWeights.SemiBold),
            650 => "ExtraSemiBold",
            700 => nameof(FontWeights.Bold),
            750 => "SemiExtraBold",
            800 => nameof(FontWeights.ExtraBold),
            850 => "SemiBlack",
            900 => nameof(FontWeights.Black),
            950 => nameof(FontWeights.ExtraBlack),
            _ => weight.Weight.ToString(),
        };
    }

    public static string GenerateSvgString(
        Rect rect,
        string path,
        Color color)
    {
        return GenerateSvgString(rect, [path], [color]);
    }

    /// <summary>
    /// Generates an SVG string for multi-layered glyphs, where each layer has separate colours.
    /// COLR glyphs are an example of this.
    /// </summary>
    public static string GenerateSvgString(
        Rect rect,
        IList<string> paths,
        IList<Color> colors)
    {
        double right = Math.Ceiling(rect.Width);
        double bottom = Math.Ceiling(rect.Height);
        StringBuilder sb = BuilderPool.Request();

        try
        {
            sb.AppendFormat(
                CultureInfo.InvariantCulture,
                "<svg width=\"100%\" height=\"100%\" viewBox=\"{2} {3} {0} {1}\" xmlns=\"http://www.w3.org/2000/svg\">",
                right,
                bottom,
                Math.Floor(rect.Left),
                Math.Floor(rect.Top));

            for (int i = 0; i < paths.Count; i++)
            {
                string p = paths[i];
                if (p.StartsWith("F1 "))
                    p = p.Remove(0, 3);

                if (string.IsNullOrWhiteSpace(p))
                    continue;

                Color c = (colors != null && i < colors.Count) ? colors[i] : Colors.Black;
                sb.AppendFormat("<path d=\"{0}\" style=\"fill: {1}; fill-opacity: {2}\" />",
                    p,
                    c.AsHex(),
                    (double)c.A / 255d);
            }
            sb.Append("</svg>");
            return sb.ToString();
        }
        finally
        {
            sb.Clear();
            BuilderPool.Return(sb);
        }
    }

    public static Task WriteSvgAsync(string xml, IStorageFile file)
    {
        StringBuilder sb = new ();
        sb.AppendLine("<!-- Exported by Character Map UWP -->");
        sb.Append(xml);
        return FileIO.WriteTextAsync(file, sb.ToString()).AsTask();
    }

    public static Random Random { get; } = new();

    //public static async Task DeleteAsync(this StorageFolder folder, bool deleteFolder = false)
    //{
    //    // 1. Delete all child folders
    //    var folders = await folder.GetFoldersAsync().AsTask().ConfigureAwait(false);
    //    if (folders.Count > 0)
    //    {
    //        var tasks = folders.Select(f => DeleteAsync(f, true));
    //        await Task.WhenAll(tasks).ConfigureAwait(false);
    //    }

    //    // 2. Delete child files
    //    var files = await folder.GetFilesAsync().AsTask().ConfigureAwait(false);
    //    if (files.Count > 0)
    //    {
    //        var tasks = files.Select(f => f.DeleteAsync(StorageDeleteOption.PermanentDelete).AsTask());
    //        await Task.WhenAll(tasks).ConfigureAwait(false);
    //    }

    //    // 3. Delete folder
    //    if (deleteFolder)
    //        await folder.DeleteAsync(StorageDeleteOption.PermanentDelete).AsTask().ConfigureAwait(false);
    //}




    /* Optional diagnostic logging */

    public static void AppendDiagnostics(string source, Exception ex)
    {
        AppendDiagnostics("DIAGNOSTICS.txt", $"[{source}]: {ex.Message}\r\n{ex.StackTrace}\r\n");
    }

    public static void AppendDiagnostics(string file, string message)
    {
        if (!ResourceHelper.EnableDiagnostics)
            return;

        try
        {
            using var sw = File.CreateText(Path.Combine(StorageHelper.CurrentTempPath, file));
            sw.WriteLine($"[{DateTimeOffset.Now}] {message}\r\n");
        }
        catch { }
    }

    public static bool Supports1809 { get; } = ApiInformation.IsApiContractPresent("Windows.Foundation.UniversalApiContract", 7);

    public static bool Supports1903 { get; } = ApiInformation.IsApiContractPresent("Windows.Foundation.UniversalApiContract", 8);

    /// <summary>
    /// 23H2 Windows 11 builds introduce COLRv1 font format support to DirectWrite
    /// </summary>
    public static bool Supports23H2 { get; } = ApiInformation.IsApiContractPresent("Windows.Foundation.UniversalApiContract", 17);

    public static bool SupportsColrV1 => Supports23H2;
}
