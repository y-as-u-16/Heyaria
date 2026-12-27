using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Heyaria.Rules
{
    /// <summary>JSON のオブジェクトから、型を確かめながら値を取り出す。</summary>
    internal sealed class JsonObjectReader
    {
        // Json.NET は 010 を 8、0x10 を 16 と読む。文字列とコメントの中は読み飛ばす
        private static readonly Regex AmbiguousNumber = new Regex(
            @"""(?:\\[\s\S]?|[^""\\])*""?|'(?:\\[\s\S]?|[^'\\])*'?|//[^\r\n]*|/\*[\s\S]*?(?:\*/|$)|(?<![\w.+-])(-?0[0-9xX][0-9a-fA-F]*)");

        private readonly JObject source;

        private JsonObjectReader(JToken token)
        {
            source = token as JObject ?? throw Error(token, "オブジェクト { } にしてください");
        }

        public static JsonObjectReader Parse(string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));

            RejectAmbiguousNumbers(json);
            var settings = new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error };
            try
            {
                // 既定では、日付に見える文字列が日付の型に変わる
                using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
                var root = JToken.ReadFrom(reader, settings);
                RequireEnd(reader);
                return new JsonObjectReader(root);
            }
            catch (JsonException error)
            {
                throw new RoomDataException($"JSON を読めません: {error.Message}", error);
            }
        }

        public void RejectUnknown(params string[] knownNames)
        {
            foreach (var property in source.Properties().Where(property => !knownNames.Contains(property.Name)))
            {
                throw Error(property, $"知らない項目です。使えるのは {string.Join("、", knownNames)} です");
            }
        }

        public string Text(string name) => AsText(Require(name));

        /// <summary>省くと null になる。</summary>
        public string OptionalText(string name) => Has(name) ? Text(name) : null;

        public int Integer(string name)
        {
            var token = Require(name);
            var isInt = token is JValue { Value: long value } && value >= int.MinValue && value <= int.MaxValue;
            return isInt ? (int)token : throw Error(token, "整数にしてください");
        }

        /// <summary>省くと null になる。</summary>
        public int? OptionalInteger(string name) => Has(name) ? Integer(name) : (int?)null;

        /// <summary>省くと false になる。</summary>
        public bool Flag(string name)
        {
            if (!source.TryGetValue(name, StringComparison.Ordinal, out var token)) return false;

            return token.Type == JTokenType.Boolean ? (bool)token : throw Error(token, "true か false にしてください");
        }

        public JsonObjectReader Object(string name) => new JsonObjectReader(Require(name));

        public IReadOnlyList<JsonObjectReader> Objects(string name) => Array(name).Select(token => new JsonObjectReader(token)).ToList();

        /// <summary>省くと空になる。</summary>
        public IReadOnlyList<JsonObjectReader> OptionalObjects(string name) => Has(name) ? Objects(name) : new List<JsonObjectReader>();

        /// <summary>省くと空になる。</summary>
        public IReadOnlyList<string> OptionalRows(string name) => Has(name) ? Rows(name) : new List<string>();

        public IReadOnlyList<string> Rows(string name)
        {
            return Array(name).Select(token => token.Type == JTokenType.String ? (string)token : throw Error(token, "文字列にしてください")).ToList();
        }

        /// <summary>値を組み立てる。値がおかしければ、その項目の場所を付けたエラーにする。</summary>
        public T Build<T>(Func<T> build)
        {
            try
            {
                return build();
            }
            catch (RoomDataException error)
            {
                throw Error(source.SelectToken(error.Field) ?? source, error.Message, error);
            }
        }

        public RoomDataException Error(string name, string reason) => Error(Require(name), reason);

        private static void RejectAmbiguousNumbers(string json)
        {
            foreach (var match in AmbiguousNumber.Matches(json).Cast<Match>().Where(match => match.Groups[1].Success))
            {
                var line = json.Take(match.Index).Count(symbol => symbol == '\n') + 1;
                throw new RoomDataException($"JSON を読めません（{line} 行目）: {match.Value} は、0 で始めずに 10 進数で書いてください");
            }
        }

        private static void RequireEnd(JsonReader reader)
        {
            // 続きに余分な文字があると、Read が例外を投げる
            while (reader.Read())
            {
            }
        }

        private static string AsText(JToken token)
        {
            if (token.Type != JTokenType.String) throw Error(token, "文字列にしてください");

            var text = (string)token;
            return string.IsNullOrWhiteSpace(text) ? throw Error(token, "空にできません") : text;
        }

        private bool Has(string name) => source.ContainsKey(name);

        private JArray Array(string name)
        {
            var token = Require(name);
            return token as JArray ?? throw Error(token, "配列 [ ] にしてください");
        }

        private JToken Require(string name)
        {
            if (source.TryGetValue(name, StringComparison.Ordinal, out var token)) return token;

            var path = source.Path.Length == 0 ? name : $"{source.Path}.{name}";
            throw Error(source, path, "この項目がありません");
        }

        private static RoomDataException Error(JToken token, string reason, Exception cause = null)
        {
            return Error(token, token.Path.Length == 0 ? "全体" : token.Path, reason, cause);
        }

        private static RoomDataException Error(IJsonLineInfo line, string path, string reason, Exception cause = null)
        {
            return new RoomDataException($"{path}（{line.LineNumber} 行目）: {reason}", cause);
        }
    }
}
