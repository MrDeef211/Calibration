using Core.Model.Exceptions;
using Core.Model.Pressure;
using Core.Model.Reports;
using System;
using System.Collections.Generic;
using System.Text;
using System.Timers;
using Tomlyn;
using Tomlyn.Model;
using Tomlyn.Serialization;
using Tomlyn.Syntax;

namespace Calibration.IO.toml
{
    public static class TomlBase
    {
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
