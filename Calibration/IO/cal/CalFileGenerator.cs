using Calibration.IO.toml;
using Core.Model.Data.Pressure;
using Core.Model.Data.Temperature;
using System.Text.RegularExpressions;
using Tomlyn;
using Tomlyn.Model;

namespace Calibration.IO.cal
{
    public class CalFileGenerator
    {

        public static void Write(PressureData? pData, PressureCalibrationResult? pResult, TemperatureData? tData, TemperatureCalibrationResult? tResult, string outputFile)
        {
            if (pResult is null && tResult is null)
                return;

            if (pResult?.Coefficients.Length != 12 && tResult?.Coefficients.Length > 3)
                return;

            var root = new TomlTable();

            if (pResult?.Coefficients.Length == 12 && pData is not null)
            {


                var P = new TomlTable
                {
                    ["C[0]"] = pResult.Coefficients[0, 0],
                    ["C[1]"] = pResult.Coefficients[0, 1],
                    ["C[2]"] = pResult.Coefficients[0, 2],
                    ["C[3]"] = pResult.Coefficients[0, 3],
                    ["C[4]"] = pResult.Coefficients[1, 0],
                    ["C[5]"] = pResult.Coefficients[1, 1]
                };
                root["P"] = P;

                var PT = new TomlTable
                {
                    ["C[0]"] = pResult.Coefficients[1, 2],
                    ["C[1]"] = pResult.Coefficients[1, 3],
                    ["C[2]"] = pResult.Coefficients[2, 0],
                    ["C[3]"] = pResult.Coefficients[2, 1],
                    ["C[4]"] = pResult.Coefficients[2, 2],
                    ["C[5]"] = pResult.Coefficients[2, 3],
                    ["C[6]"] = pData.Adc_Range_p[0],
                    ["C[7]"] = pData.Adc_Range_p[1],
                    ["C[8]"] = pData.Adc_Range_t[0],
                    ["C[9]"] = pData.Adc_Range_t[1],
                };
                root["P (T)"] = PT;
            }

            if (tResult?.Coefficients.Length <= 3 && tData is not null)
            {
                var T = new TomlTable
                {
                    ["K[0]"] = tResult.Coefficients.Length > 0 ? tResult.Coefficients[0] : 0,
                    ["K[1]"] = tResult.Coefficients.Length > 1 ? tResult.Coefficients[1] : 0,
                    ["K[2]"] = tResult.Coefficients.Length > 2 ? tResult.Coefficients[2] : 0,
                };
                root["T"] = T;
            }

            string tomlContent = TomlSerializer.Serialize(root, CalibrationTomlContext.Default.TomlTable);
            string withoutSectionQuotes = Regex.Replace(tomlContent, @"^\[""([^""]+)""\]", "[$1]", RegexOptions.Multiline);
            string withoutKeyQuotes = Regex.Replace(withoutSectionQuotes, @"^""([^""]+)""(\s*=)", "$1$2", RegexOptions.Multiline);
            string formattedToml = Regex.Replace(withoutKeyQuotes, @"(?<!\A)^(\[)", "\n$1", RegexOptions.Multiline);
            File.WriteAllText(outputFile, formattedToml);

        }

    }
}
