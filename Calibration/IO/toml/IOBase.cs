using Core.Model.Data;
using Core.Model.Exceptions;
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Tomlyn;
using Tomlyn.Model;
using Tomlyn.Serialization;
using Tomlyn.Syntax;

[assembly: InternalsVisibleTo("Tests")]
namespace Calibration.IO.toml
{
    internal static class IOBase
    {
        public static void PrintHelp()
        {
            string? appName = Path.GetFileName(Environment.ProcessPath);
            Console.WriteLine($"""

                Команды:
                -h, -help, -? или \? - Помощь
                -p или --pressure - Калибровка давления
                -t или --temperature - Калибровка температуры 
                -cal - Генерировать коэффициенты в формате .cal
                -ini - Генерировать коэффициенты в формате .ini

                Форматы файлов:
                .toml
                .txt или .calib (с форматированием данных в виде Toml)

                Ввод:
                {appName} [входной.toml] [выходной.toml] [-флаг]

                Флаг не обязателен, если его нет тип соответствующая информация берётся из файла
                Можно использовать несколько флагов одновременно
                Если флаг -h, -help, -? или \?, то других параметров быть не должно

                Имя входного файла не обязательно, если его нет берётся имя по умолчанию (Data.toml)
                Имя выходного файла не обязательно, если его нет берётся: "имя_входного Report"

                Важно! Имя входного не может быть пропущено, если есть имя выходного: 
                первый встреченный параметр имени файла всегда считается именем входного

                Примеры ввода:
                {appName} -h (помощь)
                {appName} -p (запуск калибровки давления с файлами по умолчанию)
                {appName} input.toml -t (запуск калибровки температуры с указанным входным файлом)
                {appName} input.toml output.toml -t -ini (запуск калибровки температуры с указанными файлами и генерацией .ini коэффициентов)
                {appName} input.toml output.toml (запуск калибровки с указанными файлами, тип калибровки берётся из файла)

                """);
        }

        public static void RecommendHelp()
        {
            Console.WriteLine("Флаг не распознан. Введите -help для списка доступных действий.");
        }

        public static Identification ReadId(string path)
        {
            var text = File.ReadAllText(path);

            TomlTable root = TomlSerializer.Deserialize<TomlTable>(text, CalibrationTomlContext.Default.TomlTable)
                ?? throw new FileErrorException("Файл пустой или неверный формат");

            var identificationBlock = (TomlTable)root["identification"];

            TomlDateTime? time = null;
            try
            {
                time = (TomlDateTime)identificationBlock["timestamp"];
            }
            catch
            { }

            return new Identification(
                time?.DateTime,
                (string)identificationBlock["model"],
                (string)identificationBlock["serial_number"],
                (string)identificationBlock["software_version"],
                (string)identificationBlock["stand_id"],
                (string)identificationBlock["user"]
            );
        }

        internal static ArraySyntax CreateArray<T>(T[] values, bool multiline = false) where T : notnull
            => CreateArrayFromEnumerable(values, multiline);

        internal static ArraySyntax CreateArrayFromEnumerable(IEnumerable values, bool multiline = false)
        {
            var list = values.Cast<object?>().Where(x => x is not null).ToList();

            multiline = multiline && values.Cast<object?>().Count() > 1;

            var array = new ArraySyntax
            {
                OpenBracket = multiline
                    ? new SyntaxToken(TokenKind.OpenBracket, "[") { TrailingTrivia = [new(TokenKind.NewLine, "\n")] }
                    : new SyntaxToken(TokenKind.OpenBracket, "["),
                CloseBracket = new SyntaxToken(TokenKind.CloseBracket, "]")
            };

            for (int i = 0; i < list.Count; i++)
            {
                ValueSyntax valueSyntax = ToValueSyntax(list[i]!, multilineArray: false);

                if (multiline)
                {
                    valueSyntax.LeadingTrivia = [new(TokenKind.Whitespaces, "    ")];
                }

                var item = new ArrayItemSyntax { Value = valueSyntax };

                if (i < list.Count - 1)
                {
                    item.Comma = new SyntaxToken(TokenKind.Comma, ",")
                    {
                        TrailingTrivia = multiline
                            ? [new(TokenKind.NewLine, "\n")]
                            : [new(TokenKind.Whitespaces, " ")]
                    };
                }
                else if (multiline)
                {
                    valueSyntax.TrailingTrivia = [new(TokenKind.NewLine, "\n")];
                }

                array.Items.Add(item);
            }

            return array;
        }

        internal static InlineTableSyntax CreateInlineTable(IDictionary<string, object?> dict)
        {
            var inlineTable = new InlineTableSyntax
            {
                OpenBrace = new SyntaxToken(TokenKind.OpenBrace, "{")
                {
                    TrailingTrivia = [new(TokenKind.Whitespaces, " ")]
                },
                CloseBrace = new SyntaxToken(TokenKind.CloseBrace, "}")
                {
                    LeadingTrivia = [new(TokenKind.Whitespaces, " ")]
                }
            };

            var entries = dict.Where(kv => kv.Value is not null).ToList();

            for (int i = 0; i < entries.Count; i++)
            {
                var (key, val) = entries[i];

                var keySyntax = new KeySyntax(key)
                {
                    TrailingTrivia = [new(TokenKind.Whitespaces, " ")]
                };

                var equalToken = new SyntaxToken(TokenKind.Equal, "=")
                {
                    TrailingTrivia = [new(TokenKind.Whitespaces, " ")]
                };

                var valueSyntax = ToValueSyntax(val!, multilineArray: false);
                var kvSyntax = new KeyValueSyntax
                {
                    Key = keySyntax,
                    EqualToken = equalToken,
                    Value = valueSyntax
                };

                var item = new InlineTableItemSyntax { KeyValue = kvSyntax };

                if (i < entries.Count - 1)
                {
                    item.Comma = new SyntaxToken(TokenKind.Comma, ",")
                    {
                        TrailingTrivia = [new(TokenKind.Whitespaces, " ")]
                    };
                }

                inlineTable.Items.Add(item);
            }

            return inlineTable;
        }

        internal static ValueSyntax ToValueSyntax(object value, bool multilineArray = false)
        {
            return value switch
            {
                ValueSyntax syntax => syntax,
                double d => new FloatValueSyntax(d),
                float f => new FloatValueSyntax(f),
                int i => new IntegerValueSyntax(i),
                long l => new IntegerValueSyntax(l),
                string s => new StringValueSyntax(s),
                bool b => new BooleanValueSyntax(b),

                IDictionary<string, object?> dict => CreateInlineTable(dict),

                IEnumerable enumerable => CreateArrayFromEnumerable(enumerable, multilineArray),

                _ => throw new NotSupportedException($"Тип {value.GetType()} не поддерживается")
            };
        }

        internal static string FormatStatus(bool ok) => ok ? "✅️ - PASS" : "❌️ - FAIL";

        internal static void AddKeyValue(TableSyntax table, string key, ValueSyntax value, string? comment = null)
        {
            var item = new KeyValueSyntax(key, value);
            if (comment != null)
                item.AddTrailingComment(comment);
            table.Items.Add(item);
        }
    }

    public static partial class ExceptionParser
    {

        [GeneratedRegex("^The given key '(?<key>.+)' was not present in the dictionary\\.$")]
        private static partial Regex KeyRegex();

        public static string? ExtractMissingKey(string message)
        {
            var match = KeyRegex().Match(message);
            return match.Success ? match.Groups["key"].Value : null;
        }

        public static bool TryExtractMissingKey(string message, [NotNullWhen(true)] out string? key)
        {
            var match = KeyRegex().Match(message);
            key = match.Success ? match.Groups["key"].Value : null;
            return match.Success;
        }
    }

    [TomlSerializable(typeof(TomlTable))]
    internal partial class CalibrationTomlContext : TomlSerializerContext
    {
    }
}
