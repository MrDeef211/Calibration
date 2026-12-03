using Core.Model.Exceptions;
using Core.Model.Reports;
using Tomlyn;
using Tomlyn.Model;
using Tomlyn.Serialization;
using Tomlyn.Syntax;

namespace Calibration.IO.toml
{
    public static class IOBase
    {
        public static void PrintHelp()
        {
            string? appName = Path.GetFileName(Environment.ProcessPath);
            Console.WriteLine($"""
                Команды:
                -h, -help, -? или \? - Помощь
                -p, -press или --pressure - Калибровка давления
                -t, -temp или --temperature - Калибровка температуры 

                Форматы файлов:
                .toml
                .txt (с форматированием данных в виде Toml)

                Ввод:
                {appName} [-флаг] [входной.toml] [выходной.toml]

                Флаг не обязателен, если его нет тип калибровки берётся из файла
                Если флаг -h, -help, -? или \?, то других параметров быть не должно

                Имя входного файла не обязательно, если его нет берётся имя по умолчанию (Data.toml)
                Имя выходного файла не обязательно, если его нет берётся: "имя_входного Report"

                Важно! Имя входного не может быть пропущено: первый параметр имени файла считается входным

                Примеры ввода:
                {appName} -h (помощь)
                {appName} -p (запуск калибровки давления с файлами по умолчанию)
                {appName} -t imput.toml (запуск калибровки температуры с указанным входным файлом)
                {appName} -t imput.toml output.toml (запуск калибровки температуры с указанными файлами)
                {appName} imput.toml output.toml (запуск калибровки с указанными файлами, тип калибровки берётся из файла)
                """);
        }

        public static void RecommendHelp()
        {
            Console.WriteLine("Не распознанная команда. Введите -help для списка доступных команд.");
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

        internal static ArraySyntax CreateArray<T>(T[] values) where T : notnull
        {
            var array = new ArraySyntax
            {
                OpenBracket = new SyntaxToken(TokenKind.OpenBracket, "["),
                CloseBracket = new SyntaxToken(TokenKind.CloseBracket, "]")
            };

            for (int i = 0; i < values.Length; i++)
            {
                ValueSyntax valueSyntax = values[i] switch
                {
                    double d => new FloatValueSyntax(d),
                    int i2 => new IntegerValueSyntax(i2),
                    long l => new IntegerValueSyntax(l),
                    string s => new StringValueSyntax(s),
                    bool b => new BooleanValueSyntax(b),
                    _ => throw new NotSupportedException($"Тип {typeof(T)} не поддерживается")
                };

                var item = new ArrayItemSyntax { Value = valueSyntax };

                if (i < values.Length - 1)
                {
                    item.Comma = new SyntaxToken(TokenKind.Comma, ",")
                    {
                        TrailingTrivia =
                        [
                            new(TokenKind.Whitespaces, " ")
                        ]
                    };
                }

                array.Items.Add(item);
            }

            return array;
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

    [TomlSerializable(typeof(TomlTable))]
    internal partial class CalibrationTomlContext : TomlSerializerContext
    {
    }
}
