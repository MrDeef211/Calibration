using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Tomlyn;
using Tomlyn.Model;

namespace Calibration.IO.toml
{
    public static class TomlTableExtensions
    {
        public static int GetIntOrDefault(this TomlTable table, string key, int defaultValue = 0)
        {
            if (table.TryGetInt(key, out var value) && value is not null)
            {
                return value.Value;
            }
            return defaultValue;
        }

        public static bool TryGetInt(this TomlTable table, string key, [NotNullWhen(true)] out int? value)
        {
            if (table.TryGetValue(key, out var raw) && raw is not null)
            {
                value = Convert.ToInt32(raw, CultureInfo.InvariantCulture);
                return true;
            }
            value = null;
            return false;
        }

        public static double GetDoubleOrDefault(this TomlTable table, string key, double defaultValue = 0.0)
        {
            if (table.TryGetDouble(key, out var value) && value is not null)
            {
                return value.Value;
            }
            return defaultValue;
        }

        public static bool TryGetDouble(this TomlTable table, string key, [NotNullWhen(true)] out double? value)
        {
            if (table.TryGetValue(key, out var raw) && raw is not null)
            {
                value = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
                return true;
            }
            value = null;
            return false;
        }

        public static T[]? GetArrayOrDefault<T>(this TomlTable table, string key, T[]? defaultValue = null)
        {
            if (table.TryGetArray<T>(key, out var value) && value is not null)
            {
                return value;
            }
            return defaultValue;
        }

        public static bool TryGetArray<T>(this TomlTable table, string key, [NotNullWhen(true)] out T[]? value)
        {
            value = null;

            if (!table.TryGetValue(key, out object? obj) || obj is not TomlArray array)
                return false;

            T[] result = new T[array.Count];

            for (int i = 0; i < array.Count; i++)
            {
                object? item = array[i];

                if (item is T typedItem)
                {
                    result[i] = typedItem;
                }

                else if (typeof(T) == typeof(double) && item is long l)
                {
                    result[i] = (T)(object)(double)l;
                }
                else if (typeof(T) == typeof(int) && item is long l2)
                {
                    result[i] = (T)(object)(int)l2;
                }
                else if (typeof(T) == typeof(DateTime) && item is TomlDateTime tomlDt)
                {
                    result[i] = (T)(object)tomlDt.DateTime;
                }
                else
                {
                    return false; 
                }
            }

            value = result;
            return true;
        }
    }
}
