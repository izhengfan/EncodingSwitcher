using System;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Utilities;

namespace EncodingSwitcher
{
    [Export(typeof(IWpfTextViewMarginProvider))]
    [Name(EncodingMargin.Name)]
    [MarginContainer(PredefinedMarginNames.BottomControl)]
    [Order(After = PredefinedMarginNames.HorizontalScrollBarContainer)]
    [ContentType("text")]
    [TextViewRole(PredefinedTextViewRoles.Document)]
    internal sealed class Provider : IWpfTextViewMarginProvider
    {
        [Import] internal ITextDocumentFactoryService Documents { get; set; }

        public IWpfTextViewMargin CreateMargin(IWpfTextViewHost host, IWpfTextViewMargin container)
        {
            ITextDocument document;
            return Documents.TryGetTextDocument(host.TextView.TextDataModel.DocumentBuffer, out document)
                ? new EncodingMargin(document) : null;
        }
    }

    internal sealed class EncodingMargin : IWpfTextViewMargin
    {
        internal const string Name = "EncodingSwitcher.Margin";
        private readonly ITextDocument document;
        private readonly Button button;
        private bool disposed;

        internal EncodingMargin(ITextDocument document)
        {
            this.document = document;
            button = new Button { VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(6, 0, 6, 0), BorderThickness = new Thickness(0),
                Background = Brushes.Transparent, ToolTip = Messages.Tooltip };
            button.SetResourceReference(Control.ForegroundProperty, SystemColors.ControlTextBrushKey);
            button.Click += OpenMenu;
            document.EncodingChanged += Refresh;
            Refresh(null, EventArgs.Empty);
        }

        private void Refresh(object sender, EventArgs args)
        {
            if (!button.Dispatcher.CheckAccess())
            {
                button.Dispatcher.BeginInvoke(new Action(() => Refresh(null, EventArgs.Empty)));
                return;
            }
            if (!disposed) button.Content = Codecs.Label(document.Encoding);
        }

        private void OpenMenu(object sender, RoutedEventArgs args)
        {
            var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Top };
            menu.Items.Add(CreateChoices(Messages.Reopen, false));
            menu.Items.Add(CreateChoices(Messages.Save, true));
            menu.IsOpen = true;
        }

        private MenuItem CreateChoices(string title, bool save)
        {
            var group = new MenuItem { Header = title };
            var common = new[] { 65001, 936, 54936, 950, 1200, 1201, 1252, 932 };
            foreach (int cp in common)
            {
                AddChoice(group, Codecs.Get(cp, false), save);
                if (cp == 936) AddChoice(group, new Gb2312Encoding(), save);
                if (cp == 65001 && save) AddChoice(group, Codecs.Get(cp, true), true);
            }
            var more = new MenuItem { Header = Messages.Other };
            foreach (var info in Encoding.GetEncodings().Where(e => !common.Contains(e.CodePage)).OrderBy(e => e.DisplayName))
                AddChoice(more, Codecs.Get(info.CodePage, false), save);
            group.Items.Add(more);
            return group;
        }

        private void AddChoice(MenuItem parent, Encoding encoding, bool save)
        {

            var item = new MenuItem { Header = Codecs.Label(encoding) };
            item.Click += (sender, args) =>
            {
                try
                {
                    if (save) Save(encoding);
                    else Reopen(encoding);
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                    error is ArgumentException || error is InvalidOperationException || error is NotSupportedException)
                {
                    MessageBox.Show(Window.GetWindow(button), error.Message, Messages.Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            };
            parent.Items.Add(item);
        }

        private void Reopen(Encoding encoding)
        {
            if (document.IsDirty && MessageBox.Show(Window.GetWindow(button),
                Messages.Discard, Messages.Reopen,
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;

            string path = document.FilePath;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var modified = File.GetLastWriteTimeUtc(path);
                var content = Codecs.Read(stream, ref encoding);
                var buffer = document.TextBuffer;
                if (buffer.CurrentSnapshot.GetText() != content)
                {
                    using (var edit = buffer.CreateEdit())
                    {
                        if (!edit.Replace(0, edit.Snapshot.Length, content) || edit.HasFailedChanges)
                            throw new InvalidOperationException(Messages.CannotReload);
                        edit.Apply();
                        if (edit.Canceled) throw new InvalidOperationException(Messages.ReloadCanceled);
                    }
                }
                document.Encoding = encoding;
                document.UpdateDirtyState(false, modified);
            }
        }

        private void Save(Encoding encoding)
        {
            // Check representability before Visual Studio opens the destination file.
            encoding.GetByteCount(document.TextBuffer.CurrentSnapshot.GetText());
            var previous = document.Encoding;
            try
            {
                document.Encoding = encoding;
                document.Save();
            }
            catch
            {
                document.Encoding = previous;
                throw;
            }
        }

        public FrameworkElement VisualElement => button;
        public double MarginSize => button.ActualWidth;
        public bool Enabled => !disposed;
        public ITextViewMargin GetTextViewMargin(string name) =>
            string.Equals(name, Name, StringComparison.OrdinalIgnoreCase) ? this : null;

        public void Dispose()
        {
            disposed = true;
            document.EncodingChanged -= Refresh;
            button.Click -= OpenMenu;
        }
    }

    internal static class Codecs
    {
        internal static Encoding Get(int cp, bool bom)
        {
            if (cp == 65001) return new UTF8Encoding(bom, true);
            return Encoding.GetEncoding(cp, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
        }

        internal static string Label(Encoding encoding)
        {
            if (encoding is Gb2312Encoding) return "GB2312";
            switch (encoding.CodePage)
            {
                case 65001: return encoding.GetPreamble().Length == 0 ? "UTF-8" : "UTF-8 with BOM";
                case 936: return "GBK (936)";
                case 950: return "Big5 (950)";
                case 1200: return "UTF-16 LE";
                case 1201: return "UTF-16 BE";
                default: return encoding.WebName.ToUpperInvariant() + " (" + encoding.CodePage + ")";
            }
        }

        internal static string Read(Stream stream, ref Encoding encoding)
        {
            // Honor the selected code page. Only strip a signature matching that code page.
            var signature = encoding.CodePage == 65001 ? Encoding.UTF8.GetPreamble() : encoding.GetPreamble();
            long start = stream.Position;
            bool signed = signature.Length > 0 && signature.All(b => stream.ReadByte() == b);
            if (!signed) stream.Position = start;
            if (encoding.CodePage == 65001) encoding = Get(65001, signed);
            if (encoding.CodePage == 1200 || encoding.CodePage == 1201)
                encoding = new UnicodeEncoding(encoding.CodePage == 1201, signed, true);
            // Suppress StreamReader's independent BOM handling by decoding the payload directly.
            using (var payload = new MemoryStream())
            {
                stream.CopyTo(payload);
                if (encoding is Gb2312Encoding)
                    return encoding.GetString(payload.GetBuffer(), 0, checked((int)payload.Length));
                var reader = (Encoding)encoding.Clone();
                reader.DecoderFallback = new DecoderReplacementFallback("\uFFFD");
                var bytes = payload.GetBuffer();
                int length = checked((int)payload.Length);
                return reader.CodePage == 936 ? DecodeGbk(reader, bytes, length) : reader.GetString(bytes, 0, length);
            }
        }

        // Windows code page 936 consumes the next ASCII byte when a lead byte has an
        // invalid trail. Decode that ASCII byte again so digits and line breaks survive.
        private static string DecodeGbk(Encoding reader, byte[] bytes, int length)
        {
            StringBuilder result = null;
            int start = 0;
            for (int i = 0; i + 1 < length; i++)
            {
                if (bytes[i] < 0x81 || bytes[i] > 0xFE) continue;
                byte trail = bytes[i + 1];
                if (trail < 0x40 || trail == 0x7F)
                {
                    if (result == null) result = new StringBuilder();
                    result.Append(reader.GetString(bytes, start, i - start));
                    result.Append('\uFFFD');
                    start = i + 1;
                }
                else if (trail <= 0xFE)
                {
                    i++;
                }
            }
            if (result == null) return reader.GetString(bytes, 0, length);
            return result.Append(reader.GetString(bytes, start, length - start)).ToString();
        }
    }
}
