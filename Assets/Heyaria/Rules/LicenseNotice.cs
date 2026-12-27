using System;
using System.Collections.Generic;

namespace Heyaria.Rules
{
    /// <summary>アプリに入っているソフトウェア 1 つ分の、著作権表示とライセンス文。</summary>
    public sealed class LicenseNotice
    {
        private const string TitleMark = "# ";
        private const string YearMark = "{year}";

        private LicenseNotice(string title, IReadOnlyList<string> paragraphs)
        {
            Title = title;
            Paragraphs = paragraphs;
        }

        /// <summary>見出しより前に書いてある文では、空になる。</summary>
        public string Title { get; }

        public IReadOnlyList<string> Paragraphs { get; }

        /// <summary>「# 」で始まる行を見出し、ほかの行を 1 行 1 段落として読む。中身が無ければ空の一覧を返す。</summary>
        /// <param name="text">一覧の文。ファイルが無ければ null。</param>
        /// <param name="year">「{year}」に入れる、今の年。</param>
        public static IReadOnlyList<LicenseNotice> ReadAll(string text, int year)
        {
            var notices = new List<LicenseNotice>();
            var title = "";
            var paragraphs = new List<string>();
            foreach (var rawLine in (text ?? "").Replace(YearMark, year.ToString()).Split('\n'))
            {
                var line = rawLine.Trim();
                if (line.StartsWith(TitleMark, StringComparison.Ordinal))
                {
                    AddTo(notices, title, paragraphs);
                    title = line.Substring(TitleMark.Length);
                    paragraphs = new List<string>();
                }
                else if (line.Length > 0)
                {
                    paragraphs.Add(line);
                }
            }

            AddTo(notices, title, paragraphs);
            return notices;
        }

        private static void AddTo(List<LicenseNotice> notices, string title, List<string> paragraphs)
        {
            if (title.Length > 0 || paragraphs.Count > 0) notices.Add(new LicenseNotice(title, paragraphs));
        }
    }
}
