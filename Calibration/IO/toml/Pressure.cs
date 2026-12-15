using Core.Model;
using Core.Model.Data;
using Core.Model.Data.Pressure;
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
    internal static partial class Pressure
    {
        #region Чтение        

        public static PressureData? ReadFile(string path)
        {
            var text = File.ReadAllText(path);

            TomlTable root = TomlSerializer.Deserialize<TomlTable>(text, CalibrationTomlContext.Default.TomlTable)
                ?? throw new FileErrorException("Файл пустой или неверный формат");

            TomlTable paramsBlock;

            try
            {
                paramsBlock = (TomlTable)root["model_parameters_pressure"];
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

            double[] p_adc = new double[dataLines.Length];
            double[] t_adc = new double[dataLines.Length];
            double[] p_ref = new double[dataLines.Length];
            double[] t_ref = new double[dataLines.Length];
            int[] indexes = new int[dataLines.Length];
            int calibratedPoints = 0;

            string[] headers = Separator().Split(lines[0].Replace(',', '.'));

            int? calibColumn = null;
            int? adc_pColumn = null;
            int? adc_tColumn = null;
            int? refPColumn = null;
            int? refTColumn = null;

            for (int i = 0; i < headers.Length; i++)
            {
                switch (headers[i])
                {
                    case "callib": calibColumn = i; break;
                    case "adc_p": adc_pColumn = i; break;
                    case "adc_tp": adc_tColumn = i; break;
                    case "reference_p": refPColumn = i; break;
                    case "reference_t": refTColumn = i; break;
                }
            }

            if (adc_pColumn == null)
                throw new DataErrorException("Отсутствует столбец с АЦП давления (adc_p)");
            if (adc_tColumn == null)
                throw new DataErrorException("Отсутствует столбец с АЦП термокомпинсации (adc_tp)");
            if (refPColumn == null)
                throw new DataErrorException("Отсутствует столбец с эталонным давлением (reference_p)");
            if (refTColumn == null)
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

                if (double.TryParse(cells[adc_pColumn.Value], out double p1))
                    p_adc[index] = p1;
                else
                    break;

                if (double.TryParse(cells[adc_tColumn.Value], out double t1))
                    t_adc[index] = t1;
                else
                    break;

                if (double.TryParse(cells[refPColumn.Value], out double p2))
                    p_ref[index] = p2;
                else
                    break;

                if (double.TryParse(cells[refTColumn.Value], out double t2))
                    t_ref[index] = t2;
                else
                    break;

                index++;
            }

            if (index < dataLines.Length)
            {
                Array.Resize(ref p_adc, index);
                Array.Resize(ref t_adc, index);
                Array.Resize(ref p_ref, index);
                Array.Resize(ref t_ref, index);
            }

            if (calibratedPoints == 0)
                for (calibratedPoints = 0; calibratedPoints < p_adc.Length; calibratedPoints++)
                    indexes[calibratedPoints] = calibratedPoints;

            if (calibratedPoints < indexes.Length)
                Array.Resize(ref indexes, calibratedPoints);

            bool normalize = (string)paramsBlock["normalize"] == "true";

            TomlArray adc_range_p = (TomlArray)paramsBlock["adc_range_p"];
            TomlArray adc_range_t = (TomlArray)paramsBlock["adc_range_t"];
            TomlArray range_p = (TomlArray)paramsBlock["range_p"];
            TomlArray range_t = (TomlArray)paramsBlock["range_t"];
            int[] check_grid = [100, 100];

            try
            {
                TomlArray check_gridT = (TomlArray)paramsBlock["check_grid"];
                check_grid = [.. check_gridT.Select(x => Convert.ToInt32(x, CultureInfo.InvariantCulture))];
            }
            catch { }

            double accuracyMarginFactor = paramsBlock.GetDouble("accuracy_margin_factor", 0.8);
            double temperatureCoefficient = paramsBlock.GetDouble("temperature_coefficient", 0.002);

            PressureData pressureData;

            if (paramsBlock.TryGetDouble("accuracy_class", out double? accuracy_class))
            {
                double reference_accuracy = paramsBlock.GetDouble("reference_accuracy");
                pressureData = new PressureData(
                    normalize,
                    (int)(long)paramsBlock["polynomial_degree_p"],
                    (int)(long)paramsBlock["polynomial_degree_t"],
                    indexes,
                    (string)paramsBlock["unit_p"],
                    (string)paramsBlock["unit_t"],
                    p_adc,
                    t_adc,
                    p_ref,
                    t_ref,
                    [.. adc_range_p.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    [.. adc_range_t.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    [.. range_p.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    [.. range_t.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    check_grid,
                    accuracy_class.Value,
                    accuracyMarginFactor,
                    reference_accuracy,
                    temperatureCoefficient
                );
            }
            else
            {
                pressureData = new PressureData(
                    normalize,
                    (int)(long)paramsBlock["polynomial_degree_p"],
                    (int)(long)paramsBlock["polynomial_degree_t"],
                    indexes,
                    (string)paramsBlock["unit_p"],
                    (string)paramsBlock["unit_t"],
                    p_adc,
                    t_adc,
                    p_ref,
                    t_ref,
                    [.. adc_range_p.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    [.. adc_range_t.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    [.. range_p.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    [.. range_t.Select(x => Convert.ToDouble(x, CultureInfo.InvariantCulture))],
                    check_grid,
                    Convert.ToDouble(paramsBlock["max_error_limit"], CultureInfo.InvariantCulture),
                    Convert.ToDouble(paramsBlock["rms_error_limit"], CultureInfo.InvariantCulture),
                    Convert.ToDouble(paramsBlock["std_dev_limit"], CultureInfo.InvariantCulture),
                    Convert.ToDouble(paramsBlock["mean_error_limit"], CultureInfo.InvariantCulture),
                    Convert.ToDouble(paramsBlock["max_error_pct_limit"], CultureInfo.InvariantCulture),
                    temperatureCoefficient
                );
            }

            return pressureData;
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
                AddKeyValue(idTable, "type", new StringValueSyntax("Pressure"), "Тип калибровки");

                doc.Tables.Add(idTable);
            }

            var resultTable = new TableSyntax("result");
            resultTable.AddLeadingTriviaNewLine();
            AddKeyValue(resultTable, "status", new StringValueSyntax(FormatStatus(false)));
            AddKeyValue(resultTable, "error_info", new StringValueSyntax(error.Message));
            doc.Tables.Add(resultTable);

            string tomlText = doc.ToString();

            const string header =
                "#                ПРОТОКОЛ КАЛИБРОВКИ ДАВЛЕНИЯ С ОШИБКОЙ\n" +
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
                AddKeyValue(idTable, "type", new StringValueSyntax("Pressure"), "Тип калибровки");

                doc.Tables.Add(idTable);
            }

            var resultTable = new TableSyntax("result");
            resultTable.AddLeadingTriviaNewLine();
            AddKeyValue(resultTable, "status", new StringValueSyntax(FormatStatus(false)));
            AddKeyValue(resultTable, "error_info", new StringValueSyntax(error));
            doc.Tables.Add(resultTable);

            string tomlText = doc.ToString();

            const string header =
                "#                ПРОТОКОЛ КАЛИБРОВКИ ДАВЛЕНИЯ С ОШИБКОЙ\n" +
                "#==============================================================================\n";

            File.WriteAllText(path, header + tomlText);
            Console.WriteLine(header + tomlText);
        }

        public static void Write(Identification id, PressureData data, PressureCalibrationResult result, Recommendations recommendations, string path)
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
            AddKeyValue(idTable, "type", new StringValueSyntax("Pressure"), "Тип калибровки");
            doc.Tables.Add(idTable);

            // [model_parameters]
            var paramsTable = new TableSyntax("model_parameters_pressure");
            paramsTable.AddLeadingTriviaNewLine();
            AddKeyValue(paramsTable, "method", new StringValueSyntax("Direct QR"), "Метод калибровки");
            AddKeyValue(paramsTable, "unit_p", new StringValueSyntax(data.Unit_p), "Единица измерения давления");
            AddKeyValue(paramsTable, "unit_t", new StringValueSyntax(data.Unit_t), "Единица измерения температуры");
            AddKeyValue(paramsTable, "normalize", new StringValueSyntax(data.Normalize ? "true" : "false"), "Присутствует нормализация");
            AddKeyValue(paramsTable, "polynomial_degree_p", new IntegerValueSyntax(data.P_Pow), "Степень полинома по давлению");
            AddKeyValue(paramsTable, "polynomial_degree_t", new IntegerValueSyntax(data.T_Pow), "Степень полинома по температуре");
            AddKeyValue(paramsTable, "range_p", CreateArray(data.Range_p), "Диапазон давления");
            AddKeyValue(paramsTable, "range_t", CreateArray(data.Range_t), "Диапазон температуры");
            AddKeyValue(paramsTable, "adc_range_p", CreateArray(data.Adc_Range_p), "Диапазон АЦП давления");
            AddKeyValue(paramsTable, "adc_range_t", CreateArray(data.Adc_Range_t), "Диапазон АЦП температуры");
            AddKeyValue(paramsTable, "check_grid", CreateArray(data.CheckGrid), "Сетка проверки монотонности");
            AddKeyValue(paramsTable, "temperature_coefficient", new FloatValueSyntax(data.TemperatureCoefficient), "Коэффициент температурного дрейфа для расчёта порога погрешности на разных температурах, %");
            AddKeyValue(paramsTable, "max_error_limit", new FloatValueSyntax(data.LimitMaxError), "Допуск макс. погрешности");
            AddKeyValue(paramsTable, "rms_error_limit", new FloatValueSyntax(data.LimitStandardError), "Допуск общей среднеквадратичной погрешности");
            AddKeyValue(paramsTable, "std_dev_limit", new FloatValueSyntax(data.LimitStandardDeviation), "Допуск случайного разброса/шума");
            AddKeyValue(paramsTable, "mean_error_limit", new FloatValueSyntax(data.LimitMeanError), "Допуск систематического сдвига");
            AddKeyValue(paramsTable, "max_error_pct_limit", new FloatValueSyntax(data.LimitMaxRelativeError), "Допуск приведённой погрешности, %");            
            doc.Tables.Add(paramsTable);



            bool calibOk = PressureValidator.CheckCalibrationError(data, result, out string calibError);

            bool testOk = PressureValidator.CheckTestError(data, result, out string testError);

            bool mathOk = PressureValidator.CheckMathError(data, result, out string mathError);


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
            AddKeyValue(mathTable, "check_grid", CreateArray([result.MonotonicityReport.Nu, result.MonotonicityReport.Nv]), "Сетка проверки");
            AddKeyValue(mathTable, "monotonicity_ok", new BooleanValueSyntax(result.MonotonicityReport.Verdict == MonotonicityVerdict.Ok), "Монотонность соблюдена");
            AddKeyValue(mathTable, "monotonicity_violations", new IntegerValueSyntax(result.MonotonicityReport.ViolationsCount), "Количество нарушений монотонности");
            AddKeyValue(mathTable, "min_derivative_g", new FloatValueSyntax(result.MonotonicityReport.MinAbsG), "Минимальная производная");
            AddKeyValue(mathTable, "mean_derivative_g", new FloatValueSyntax(result.MonotonicityReport.MeanAbsG), "Средняя производная");
            AddKeyValue(mathTable, "condition_number", new FloatValueSyntax(result.FitReport.ConditionNumber), "Число обусловленности");
            AddKeyValue(mathTable, "matrix_rank", new IntegerValueSyntax(result.FitReport.Rank), "Ранг матрицы");
            doc.Tables.Add(mathTable);

            //[recommendations]
            var gaps = recommendations.CoverageGaps.Select(gap => new Dictionary<string, object?>
            {
                ["from"] = gap.From,
                ["to"] = gap.To,
                ["share_percent"] = gap.SharePercent,
                ["add_points"] = (long)gap.AddPoints
            });

            var edges = recommendations.CoverageEdges.Select(edge => new Dictionary<string, object?>
            {
                ["side"] = edge.Side,
                ["from"] = edge.From,
                ["to"] = edge.To,
                ["share_percent"] = edge.SharePercent
            });

            string rawDegreeText = CreateDegreeCsv(recommendations, data);

            string escapedDegreeText = rawDegreeText.Replace("\"\"\"", "\\\"\"\"");

            var DegreeToken = new SyntaxToken(TokenKind.StringMulti, $"\"\"\"\n{escapedDegreeText}\"\"\"");

            var csvDegreeString = new StringValueSyntax { Token = DegreeToken };
            var csvDegreeItem = new KeyValueSyntax("measurements_csv", csvDegreeString);            

            var recommendationsTable = new TableSyntax("recommendations");
            recommendationsTable.AddLeadingTriviaNewLine();
            AddKeyValue(recommendationsTable, "points_advice", new StringValueSyntax(recommendations.PointsAdvice), "Рекомендация по точкам");
            AddKeyValue(recommendationsTable, "degree_advice", new StringValueSyntax(recommendations.DegreeAdvice), "Рекомендация по степеням");
            AddKeyValue(recommendationsTable, "calibration_points", new IntegerValueSyntax(recommendations.CalibrationPointCount), "Калибровочных точек");
            AddKeyValue(recommendationsTable, "test_points", new IntegerValueSyntax(recommendations.ControlPointCount), "Тестовых точек");
            AddKeyValue(recommendationsTable, "temperature_levels", new IntegerValueSyntax(recommendations.TemperatureLevels), "Температурных уровней");
            AddKeyValue(recommendationsTable, "coverage_gaps", gaps.Any()
                ? ToValueSyntax(gaps, multilineArray: true) : new StringValueSyntax("Отсутствуют"), "Разрывы в покрытии по температуре");
            AddKeyValue(recommendationsTable, "coverage_edges", gaps.Any()
                ? ToValueSyntax(edges, multilineArray: true) : new StringValueSyntax("Отсутствуют"), "Непокрытые края диапазона");
            AddKeyValue(recommendationsTable, "Ppow_current", new IntegerValueSyntax(recommendations.PpowCurrent), "Текущая степень по давлению");
            AddKeyValue(recommendationsTable, "Tpow_current", new IntegerValueSyntax(recommendations.TpowCurrent), "Текущая степень по температуре");
            AddKeyValue(recommendationsTable, "Ppow_advised", new IntegerValueSyntax(recommendations.PpowAdvised), "Рекомендуемая степень по давлению");
            AddKeyValue(recommendationsTable, "Tpow_advised", new IntegerValueSyntax(recommendations.TpowAdvised), "Рекомендуемая степень по температуре");
            AddKeyValue(recommendationsTable, "error_current", new FloatValueSyntax(recommendations.ErrorCurrent), "Ошибка на контроле при текущих степенях");
            AddKeyValue(recommendationsTable, "error_advised", new FloatValueSyntax(recommendations.ErrorAdvised), "Ошибка на контроле при рекомендуемых степенях");
            recommendationsTable.Items.Add(csvDegreeItem);
            doc.Tables.Add(recommendationsTable);

            // [polynomial]
            var polyTable = new TableSyntax("polynomial");
            polyTable.AddLeadingTriviaNewLine();
            AddKeyValue(polyTable, "number_of_coefficients", new IntegerValueSyntax(
                result.FitReport.Coefficients > 0 ? result.FitReport.Coefficients : result.Coefficients.Length), "Количество коэффициентов");
            AddKeyValue(polyTable, "formula", new StringValueSyntax(
                $"P(u,v) = sum a[i,j] * u^i * v^j,  i=0..{data.P_Pow}, j=0..{data.T_Pow}"), "Формула полинома");

            int rows = result.Coefficients.GetLength(0);
            int cols = result.Coefficients.GetLength(1);

            var coeffsArray = new ArraySyntax
            {
                OpenBracket = new SyntaxToken(TokenKind.OpenBracket, "[")
                {
                    TrailingTrivia = [new(TokenKind.NewLine, "\n")]
                },
                CloseBracket = new SyntaxToken(TokenKind.CloseBracket, "]")
            };

            for (int i = 0; i < rows; i++)
            {
                var rowArray = new ArraySyntax
                {
                    OpenBracket = new SyntaxToken(TokenKind.OpenBracket, "[")
                    {
                        LeadingTrivia = [new(TokenKind.Whitespaces, "    ")]
                    },
                    CloseBracket = new SyntaxToken(TokenKind.CloseBracket, "]")
                };

                for (int j = 0; j < cols; j++)
                {
                    var item = new ArrayItemSyntax
                    {
                        Value = new FloatValueSyntax(result.Coefficients[i, j])
                    };

                    if (j < cols - 1)
                    {
                        SyntaxToken syntaxToken = new(TokenKind.Comma, ",")
                        {
                            TrailingTrivia = [new(TokenKind.Whitespaces, " ")]
                        };
                        item.Comma = syntaxToken;
                    }

                    rowArray.Items.Add(item);
                }

                var rowItem = new ArrayItemSyntax { Value = rowArray };

                if (i < rows - 1)
                {
                    rowItem.Comma = new SyntaxToken(TokenKind.Comma, ",")
                    {
                        TrailingTrivia = [new(TokenKind.NewLine, "\n")]
                    };
                }
                else
                {
                    rowArray.CloseBracket.TrailingTrivia =
                    [
                        new(TokenKind.NewLine, "\n")
                    ];
                }

                coeffsArray.Items.Add(rowItem);
            }

            var coeffsKeyValue = new KeyValueSyntax("coefficients", coeffsArray);
            polyTable.Items.Add(coeffsKeyValue);
            doc.Tables.Add(polyTable);

            // [data]
            var dataTable = new TableSyntax("data");
            dataTable.AddLeadingTriviaNewLine();
            AddKeyValue(dataTable, "number_of_points", new IntegerValueSyntax(data.P_Adc.Length), "Общее количество точек");

            string rawText = CreateDataCsv(data, result);

            string escapedText = rawText.Replace("\"\"\"", "\\\"\"\"");

            var token = new SyntaxToken(TokenKind.StringMulti, $"\"\"\"\n{escapedText}\"\"\"");

            var csvString = new StringValueSyntax { Token = token };
            var csvItem = new KeyValueSyntax("measurements_csv", csvString);
            dataTable.Items.Add(csvItem);
            doc.Tables.Add(dataTable);

            string tomlText = doc.ToString();

            const string header =
                "#                ПРОТОКОЛ КАЛИБРОВКИ ДАВЛЕНИЯ\n" +
                "#==============================================================================\n";

            File.WriteAllText(path, header + tomlText);
            Console.WriteLine(header + tomlText);
        }

        private static string CreateDataCsv(PressureData data, PressureCalibrationResult result)
        {
            var lines = new List<string>
            {
                "callib;   adc_p     ;    adc_tp   ; reference_p ;   value_p   ;    error_p    ;  norm_error_limit" 
            };
            for (int i = 0; i < data.P_Adc.Length; i++)
            {
                double norm_error_limit = 
                    data.LimitMaxError 
                    + Math.Abs(data.T_Values[i]) * data.TemperatureCoefficient * (data.Range_p[1] - data.Range_p[0]) / 100;
                bool isCalib = data.CalibrationIndexes.Contains(i);
                lines.Add(
                    $"{(isCalib ? "true" : ""),-6};   " +
                    $"{data.P_Adc[i],-10:F3};   " +
                    $"{data.T_Adc[i],-10:F3};   " +
                    $"{data.P_Values[i],-10:F3};   " +
                    $"{result.P[i],-10:F3};  " +
                    $"{result.DP[i],10:F6}   ;    " +
                    $"{norm_error_limit:F6}"); 
            }
            lines.Add("");
            return string.Join("\n", lines);
        }

        private static string CreateDegreeCsv(Recommendations recommendations, PressureData data)
        {
            var lines = new List<string>
            {
                "info     p_pow  t_pow  calib_rms_error  condition_number   rms_error    std_dev_error    mean_error"
            };
            foreach (var probe in recommendations.DegreeTable)
            {
                bool ok = PressureValidator.CheckDegreeError(data, probe, out _);

                bool current = probe.Ppow == data.P_Pow
                      && probe.Tpow == data.T_Pow;

                bool recomend = probe.Ppow == recommendations.PpowAdvised
                      && probe.Tpow == recommendations.TpowAdvised
                      && recommendations.DegreesAssessed;

                string info = $"{(current ? "current   " : recomend ? "recommend " : ok ? "          " : "fail      "),-8}";

                if (current && recomend)
                    lines.Insert(0, "Текущие степени являются лучшими");

                lines.Add(
                    info +
                    $"{probe.Ppow,2}     " +
                    $"{probe.Tpow,2}     " +
                    $"{probe.CalibrationStandardError,10:F5}          " +
                    $"{probe.ConditionNumber,-13:F3}   " +
                    $"{probe.ControlStandardError,7:F5}       " +
                    $"{probe.ControlStandardDeviation, 8:F5}      " +
                    $"{probe.ControlMeanError, 10:F5}");
            }
            lines.Add("");
            return string.Join("\n", lines);
        }

        [GeneratedRegex(@"[\s;]+")]
        private static partial Regex Separator();

        #endregion
    }
}