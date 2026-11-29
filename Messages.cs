using System.Globalization;

namespace EncodingSwitcher
{
    internal static class Messages
    {
        private static bool Chinese => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh";

        internal static string Tooltip => Chinese
            ? "文件编码：重新打开或保存"
            : "File encoding: reopen or save";

        internal static string Reopen => Chinese
            ? "以编码重新打开"
            : "Reopen with Encoding";

        internal static string Save => Chinese
            ? "以编码保存"
            : "Save with Encoding";

        internal static string Other => Chinese
            ? "其他编码"
            : "Other Encodings";

        internal static string Title => Chinese
            ? "文件编码"
            : "File Encoding";

        internal static string Discard => Chinese
            ? "重新打开会丢弃当前文件的未保存修改。继续吗？"
            : "Reopening will discard unsaved changes to this file. Continue?";

        internal static string CannotReload => Chinese
            ? "当前编辑器不允许重新载入文本。"
            : "This editor does not allow the text to be reloaded.";

        internal static string ReloadCanceled => Chinese
            ? "编辑器取消了重新载入。"
            : "The editor canceled the reload.";

        internal static string BufferTooSmall => Chinese
            ? "输出缓冲区不足。"
            : "The output buffer is too small.";

        internal static string Unencodable(int ch, int i) => Chinese
            ? $"GB2312 无法表示字符 U+{ch:X4}（位置 {i}）。"
            : $"GB2312 cannot encode U+{ch:X4} at position {i}.";

        internal static string InvalidPair(int lead, int b, int i) => Chinese
            ? $"无效的 GB2312 字节 {lead:X2} {b:X2}（结束位置 {i}）。"
            : $"Invalid GB2312 bytes {lead:X2} {b:X2} ending at position {i}.";

        internal static string InvalidByte(int b, int i) => Chinese
            ? $"无效的 GB2312 字节 {b:X2}（位置 {i}）。"
            : $"Invalid GB2312 byte {b:X2} at position {i}.";

        internal static string Incomplete(int lead) => Chinese
            ? $"文件末尾的 GB2312 字节 {lead:X2} 不完整。"
            : $"Incomplete GB2312 sequence at end of file (lead byte {lead:X2}).";
    }
}