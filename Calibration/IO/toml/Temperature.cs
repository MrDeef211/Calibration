using Core.Model;
using Core.Model.Data;
using Core.Model.Data.Temperature;
using Core.Model.Exceptions;
using Core.Model.Reports;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Tomlyn;
using Tomlyn.Model;
using Tomlyn.Syntax;
using static Calibration.IO.toml.IOBase;

[assembly: InternalsVisibleTo("Tests")]
namespace Calibration.IO.toml
{
    internal static partial class Temperature
    {
        #region Чтение        

        public static TemperatureData? ReadFile(string path)
        {
            var text = File.ReadAllText(path);

            TomlTable root = TomlSerializer.Deserialize<TomlTable>(text, CalibrationTomlContext.Default.TomlTable)
                ?? throw new FileErrorException("Файл пустой или неверный формат");

            TomlTable paramsBlock;

            try
            {
                paramsBlock = (TomlTable)root["model_parameters_temperature"];
            }
            catch
            {
                return null;
            }

            var dataBlock = (TomlTable)root["data"];

            string data = (string)dataBlock["measurements_csv"];

            string[] lines = data.Split('\n');
            string[] dataLines = lines[1..];
            string[] cells;

            double[] t_adc = new double[dataLines.Length];
            double[] t_ref = new double[dataLines.Length];
            int[] indexes = new int[dataLines.Length];
            int calibratedPoints = 0;

            string[] headers = Separator().Split(lines[0].Replace(',', '.'));

            int? calibColumn = null;
            int? adc_tColumn = null;
            int? refColumn = null;

            for (int i = 0; i < headers.Length; i++)
            {
                switch (headers[i])
                {
                    case "callib": calibColumn = i; break;
                    case "adc_t": adc_tColumn = i; break;
                    case "reference_t": refColumn = i; break;
                }
            }

            if (adc_tColumn == null)
                throw new DataErrorException("Отсутствует столбец с АЦП температуры (adc_t)");
            if (refColumn == null)
                throw new DataErrorException("Отсутствует столбец с эталонной температурой (reference_t)");


            int index = 0;
            while (index < dataLines.Length)
            {
                string? line = dataLines[index];
                if (line == null || line == "") break;

                cells = Separator().Split(line.Replace(',', '.'));

                if (calibColumn != null && (cells[calibColumn.Value] == "*" || cells[calibColumn.Value] == "true"))
                {
                    indexes[calibratedPoints] = index;
                    calibratedPoints++;
                }

                if (double.TryParse(cells[adc_tColumn.Value], out double t))
                    t_adc[index] = t;
                else
                    break;

                if (double.TryParse(cells[refColumn.Value], out double p2))
                    t_ref[index] = p2;
                else
                    break;

                index++;
            }

            if (index < dataLines.Length)
            {
                Array.Resize(ref t_adc, index);
                Array.Resize(ref t_ref, index);
            }

            if (calibratedPoints == 0)
                for (calibratedPoints = 0; calibratedPoints < t_adc.Length; calibratedPoints++)
                    indexes[calibratedPoints] = calibratedPoints;

            if (calibratedPoints < indexes.Length)
                Array.Resize(ref indexes, calibratedPoints);

            bool normalize = (string)paramsBlock["normalize"] == "true";

            TomlArray adc_range_t = (TomlArray)paramsBlock["adc_range_t"];
            TomlArray range_t = (TomlArray)paramsBlock["range_t"];

            int check_count = paramsBlock.GetInt("check_count", 100);

            double accuracyMarginFactor = paramsBlock.GetDouble("accuracy_margin_factor", 0.8);

            TemperatureData temperatureData;

            if (paramsBlock.TryGetDouble("accuracy_class", out double? accuracy_class))
            {
                double reference_accuracy = paramsBlock.GetDouble("reference_accuracy");

                temperatureData = new TemperatureData(
                    normalize,
                    (int)(long)paramsBlock["polynomial_degree_t"],
                    indexes,
                    (string)paramsBlock["unit_t"],
                    t_adc,
                    t_ref,
                    [.. range_t.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    [.. adc_range_t.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    check_count,
                    accuracy_class.Value,
                    accuracyMarginFactor,
                    reference_accuracy
                );
            }
            else
            {
                temperatureData = new TemperatureData(
                    normalize,
                    (int)(long)paramsBlock["polynomial_degree_t"],
                    indexes,
                    (string)paramsBlock["unit_t"],
                    t_adc,
                    t_ref,
                    [.. range_t.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    [.. adc_range_t.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    check_count,
                    Convert.ToDouble(paramsBlock["max_error_limit"], CultureInfo.InvariantCulture),
                    Convert.ToDouble(paramsBlock["rms_error_limit"], CultureInfo.InvariantCulture),
                    Convert.ToDouble(paramsBlock["std_dev_limit"], CultureInfo.InvariantCulture),
                    Convert.ToDouble(paramsBlock["mean_error_limit"], CultureInfo.InvariantCulture),
                    Convert.ToDouble(paramsBlock["max_error_pct_limit"], CultureInfo.InvariantCulture)
                );
            }

            return temperatureData;
        }

        #endregion

        #region Запись

        public static void Write(Identification? id, Exception error, string path)
        {
            var doc = new DocumentSyntax();

            if (id != null)
            {
                var idTable = new TableSyntax("identification");
                idTable.AddLeadingTriviaNewLine();

                AddKeyValue(idTable, "timestamp", new StringValueSyntax(id.TimeStamp.ToString("yyyy-MM-ddTHH:mm:ss")), "Время калибровки");
                AddKeyValue(idTable, "model", new StringValueSyntax(id.Model), "Модель прибора");
                AddKeyValue(idTable, "serial_number", new StringValueSyntax(id.SerialNumber), "Серийный номер");
                AddKeyValue(idTable, "software_version", new StringValueSyntax(id.SoftwareVersion), "Версия ПО");
                AddKeyValue(idTable, "stand_id", new StringValueSyntax(id.StandId), "Идентификатор стенда");
                AddKeyValue(idTable, "user", new StringValueSyntax(id.User), "Пользователь");
                AddKeyValue(idTable, "type", new StringValueSyntax("Temperature"), "Тип калибровки");

                doc.Tables.Add(idTable);
            }

            var resultTable = new TableSyntax("result");
            resultTable.AddLeadingTriviaNewLine();
            AddKeyValue(resultTable, "status", new StringValueSyntax(FormatStatus(false)));
            AddKeyValue(resultTable, "error_info", new StringValueSyntax(error.Message));
            doc.Tables.Add(resultTable);

            string tomlText = doc.ToString();

            const string header =
                "#                ПРОТОКОЛ КАЛИБРОВКИ ТЕМПЕРАТУРЫ С ОШИБКОЙ\n" +
                "#==============================================================================\n";

            File.WriteAllText(path, header + tomlText);
            Console.WriteLine(header + tomlText);
        }

        public static void Write(Identification? id, string error, string path)
        {
            var doc = new DocumentSyntax();

            if (id != null)
            {
                var idTable = new TableSyntax("identification");
                idTable.AddLeadingTriviaNewLine();

                AddKeyValue(idTable, "timestamp", new StringValueSyntax(id.TimeStamp.ToString("yyyy-MM-ddTHH:mm:ss")), "Время калибровки");
                AddKeyValue(idTable, "model", new StringValueSyntax(id.Model), "Модель прибора");
                AddKeyValue(idTable, "serial_number", new StringValueSyntax(id.SerialNumber), "Серийный номер");
                AddKeyValue(idTable, "software_version", new StringValueSyntax(id.SoftwareVersion), "Версия ПО");
                AddKeyValue(idTable, "stand_id", new StringValueSyntax(id.StandId), "Идентификатор стенда");
                AddKeyValue(idTable, "user", new StringValueSyntax(id.User), "Пользователь");
                AddKeyValue(idTable, "type", new StringValueSyntax("Temperature"), "Тип калибровки");

                doc.Tables.Add(idTable);
            }

            var resultTable = new TableSyntax("result");
            resultTable.AddLeadingTriviaNewLine();
            AddKeyValue(resultTable, "status", new StringValueSyntax(FormatStatus(false)));
            AddKeyValue(resultTable, "error_info", new StringValueSyntax(error));
            doc.Tables.Add(resultTable);

            string tomlText = doc.ToString();

            const string header =
                "#                ПРОТОКОЛ КАЛИБРОВКИ ТЕМПЕРАТУРЫ С ОШИБКОЙ\n" +
                "#==============================================================================\n";

            File.WriteAllText(path, header + tomlText);
            Console.WriteLine(header + tomlText);
        }

        public static void Write(Identification id, TemperatureData data, TemperatureCalibrationResult result, string path)
        {
            var doc = new DocumentSyntax();

            // [identification]
            var idTable = new TableSyntax("identification");
            idTable.AddLeadingTriviaNewLine();
            AddKeyValue(idTable, "timestamp", new StringValueSyntax(id.TimeStamp.ToString("yyyy-MM-ddTHH:mm:ss")), "Время калибровки");
            AddKeyValue(idTable, "model", new StringValueSyntax(id.Model), "Модель прибора");
            AddKeyValue(idTable, "serial_number", new StringValueSyntax(id.SerialNumber), "Серийный номер");
            AddKeyValue(idTable, "software_version", new StringValueSyntax(id.SoftwareVersion), "Версия ПО");
            AddKeyValue(idTable, "stand_id", new StringValueSyntax(id.StandId), "Идентификатор стенда");
            AddKeyValue(idTable, "user", new StringValueSyntax(id.User), "Пользователь");
            AddKeyValue(idTable, "type", new StringValueSyntax("Temperature"), "Тип калибровки");
            doc.Tables.Add(idTable);

            // [model_parameters]
            var paramsTable = new TableSyntax("model_parameters_temperature");
            paramsTable.AddLeadingTriviaNewLine();
            AddKeyValue(paramsTable, "method", new StringValueSyntax("OLS"), "Метод калибровки");
            AddKeyValue(paramsTable, "unit_t", new StringValueSyntax(data.Unit_t), "Единица измерения температуры");
            AddKeyValue(paramsTable, "normalize", new StringValueSyntax(data.Normalize ? "true" : "false"), "Присутствует нормализация");
            AddKeyValue(paramsTable, "polynomial_degree_t", new IntegerValueSyntax(data.T_Pow), "Степень полинома по температуре");
            AddKeyValue(paramsTable, "range_t", CreateArray(data.Range_t), "Диапазон температуры");
            AddKeyValue(paramsTable, "adc_range_t", CreateArray(data.Adc_Range_t), "Диапазон АЦП температуры");
            AddKeyValue(paramsTable, "check_count", new IntegerValueSyntax(data.CheckCount), "Количество точек проверки монотонности");
            AddKeyValue(paramsTable, "max_error_limit", new FloatValueSyntax(data.LimitMaxError), "Допуск макс. погрешности");
            AddKeyValue(paramsTable, "rms_error_limit", new FloatValueSyntax(data.LimitStandardError), "Допуск общей среднеквадратичной погрешности");
            AddKeyValue(paramsTable, "std_dev_limit", new FloatValueSyntax(data.LimitStandardDeviation), "Допуск случайного разброса/шума");
            AddKeyValue(paramsTable, "mean_error_limit", new FloatValueSyntax(data.LimitMeanError), "Допуск систематического сдвига");
            AddKeyValue(paramsTable, "max_error_pct_limit", new FloatValueSyntax(data.LimitMaxRelativeError), "Допуск приведённой погрешности, %");
            doc.Tables.Add(paramsTable);



            bool calibOk = TemperatureValidator.CheckCalibrationError(data, result, out string calibError);

            bool testOk = TemperatureValidator.CheckTestError(data, result, out string testError);

            bool mathOk = TemperatureValidator.CheckMathError(data, result, out string mathError);


            // [metrology_calib_result]
            var calibTable = new TableSyntax("metrology_calib_result");
            calibTable.AddLeadingTriviaNewLine();
            AddKeyValue(calibTable, "status", new StringValueSyntax(FormatStatus(calibOk)));
            AddKeyValue(calibTable, "error_info", new StringValueSyntax(calibError));
            AddKeyValue(calibTable, "max_error", new FloatValueSyntax(result.Errors.CalibrationMaxError), "Максимальная погрешность");
            AddKeyValue(calibTable, "rms_error", new FloatValueSyntax(result.Errors.CalibrationStandardError), "Общая среднеквадратичная погрешность");
            AddKeyValue(calibTable, "std_dev", new FloatValueSyntax(result.Errors.CalibrationStandardDeviation), "Среднеквадратичный случайный разброс погрешностей");
            AddKeyValue(calibTable, "mean_error", new FloatValueSyntax(result.Errors.CalibrationMeanError), "Систематический сдвиг");
            AddKeyValue(calibTable, "max_error_pct", new FloatValueSyntax(result.Errors.CalibrationMaxRelativeError * 100), "Максимальная приведённая погрешность, %");
            doc.Tables.Add(calibTable);

            // [metrology_test_result]
            var testTable = new TableSyntax("metrology_test_result");
            testTable.AddLeadingTriviaNewLine();
            AddKeyValue(testTable, "status", new StringValueSyntax(FormatStatus(testOk)));
            AddKeyValue(testTable, "error_info", new StringValueSyntax(testError));
            AddKeyValue(testTable, "max_error", new FloatValueSyntax(result.Errors.ControlMaxError), "Максимальная погрешность");
            AddKeyValue(testTable, "rms_error", new FloatValueSyntax(result.Errors.ControlStandardError), "Общая среднеквадратичная погрешность");
            AddKeyValue(testTable, "std_dev", new FloatValueSyntax(result.Errors.ControlStandardDeviation), "Среднеквадратичный случайный разброс погрешностей");
            AddKeyValue(testTable, "mean_error", new FloatValueSyntax(result.Errors.ControlMeanError), "Систематический сдвиг");
            AddKeyValue(testTable, "max_error_pct", new FloatValueSyntax(result.Errors.ControlMaxRelativeError * 100), "Максимальная приведённая погрешность, %");
            doc.Tables.Add(testTable);

            // [math_stability]
            var mathTable = new TableSyntax("math_stability");
            mathTable.AddLeadingTriviaNewLine();
            AddKeyValue(mathTable, "status", new StringValueSyntax(FormatStatus(mathOk)));
            AddKeyValue(mathTable, "error_info", new StringValueSyntax(mathError));
            AddKeyValue(mathTable, "check_count", new IntegerValueSyntax(result.MonotonicityReport.Nt), "Количество точек проверки");
            AddKeyValue(mathTable, "monotonicity_ok", new BooleanValueSyntax(result.MonotonicityReport.Verdict == MonotonicityVerdict.Ok), "Монотонность соблюдена");
            AddKeyValue(mathTable, "monotonicity_violations", new IntegerValueSyntax(result.MonotonicityReport.ViolationsCount), "Количество нарушений монотонности");
            AddKeyValue(mathTable, "min_derivative_g", new FloatValueSyntax(result.MonotonicityReport.MinAbsG), "Минимальная производная");
            AddKeyValue(mathTable, "mean_derivative_g", new FloatValueSyntax(result.MonotonicityReport.MeanAbsG), "Средняя производная");
            doc.Tables.Add(mathTable);

            // [polynomial]
            var polyTable = new TableSyntax("polynomial");
            polyTable.AddLeadingTriviaNewLine();
            AddKeyValue(polyTable, "number_of_coefficients", new IntegerValueSyntax(
                result.Coefficients.Length), "Количество коэффициентов");
            AddKeyValue(polyTable, "formula", new StringValueSyntax(
                $"T(t) = sum a[i] * t^i,  i=0..{data.T_Pow}"), "Формула полинома");

            AddKeyValue(polyTable, "coefficients", CreateArray(result.Coefficients), "Коэффициенты полинома");

            doc.Tables.Add(polyTable);

            // [data]
            var dataTable = new TableSyntax("data");
            dataTable.AddLeadingTriviaNewLine();
            AddKeyValue(dataTable, "number_of_points", new IntegerValueSyntax(data.T_Adc.Length), "Общее количество точек");

            string rawText = CreateCsvContent(data, result);

            string escapedText = rawText.Replace("\"\"\"", "\\\"\"\"");

            var token = new SyntaxToken(TokenKind.StringMulti, $"\"\"\"\n{escapedText}\"\"\"");

            var csvString = new StringValueSyntax { Token = token };
            var csvItem = new KeyValueSyntax("measurements_csv", csvString);
            dataTable.Items.Add(csvItem);
            doc.Tables.Add(dataTable);

            string tomlText = doc.ToString();

            const string header =
                "#                ПРОТОКОЛ КАЛИБРОВКИ ТЕМПЕРАТУРЫ\n" +
                "#==============================================================================\n";

            File.WriteAllText(path, header + tomlText);
            Console.WriteLine(header + tomlText);
        }

        private static string CreateCsvContent(TemperatureData data, TemperatureCalibrationResult result)
        {
            var lines = new List<string>
            {
                "callib;    adc_t    ; reference_t ;   value_t   ;  abs.error_t"
            };
            for (int i = 0; i < data.T_Adc.Length; i++)
            {
                bool isCalib = data.CalibrationIndexes.Contains(i);
                lines.Add(
                    $"{(isCalib ? "true" : ""),-6};   " +
                    $"{data.T_Adc[i],-10:F3};   " +
                    $"{data.T_Values[i],-10:F3};   " +
                    $"{result.T[i],-10:F3};   " +
                    $"{result.DT[i]:F6}");
            }
            lines.Add("");
            return string.Join("\n", lines);
        }

        [GeneratedRegex(@"[\s;]+")]
        private static partial Regex Separator();

        #endregion
    }
}
