using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Tomlyn.Model;

namespace Calibration.IO.toml
{
    public static class TomlTableExtensions
    {
        public static int GetInt(this TomlTable table, string key, int defaultValue = 0)
        {
            if (table.TryGetValue(key, out var raw) && raw is not null)
            {
                return Convert.ToInt32(raw, CultureInfo.InvariantCulture);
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

        public static double GetDouble(this TomlTable table, string key, double defaultValue = 0.0)
        {
            if (table.TryGetValue(key, out var raw) && raw is not null)
            {
                return Convert.ToDouble(raw, CultureInfo.InvariantCulture);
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
    }
}
