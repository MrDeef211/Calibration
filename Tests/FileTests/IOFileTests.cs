using Calibration;
using Core;
using Core.Model.Data;
using Core.Model.Reports;
using IO.toml;
using System.Reflection;

namespace Tests.FileTests
{
    public class IOFileTests : IDisposable
    {
        private readonly string _tempDir;

        public IOFileTests()
        {
            _tempDir = Path.Combine(
                Path.GetTempPath(),
                "CalibIOFileTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch { }
        }

        private string TempPath(string name)
            => Path.Combine(_tempDir, name);

        // Входные TOML-документы
        private static string PressureInputToml() => """"
            [identification]
            timestamp = "2024-05-01T10:00:00"
            model = "TestModel"
            serial_number = "SN-1"
            software_version = "1.0.0"
            stand_id = "STAND-1"
            user = "tester"
            type = "Pressure"

            [model_parameters_pressure]
            method = "Direct QR"
            unit_p = "kPa"
            unit_t = "C"
            normalize = "true"
            polynomial_degree_p = 1
            polynomial_degree_t = 1
            range_p = [0.0, 100.0]
            range_t = [0.0, 100.0]
            adc_range_p = [0.0, 160.0]
            adc_range_t = [2700.0, 3900.0]
            check_grid = [100, 100]
            temperature_coefficient = 0.002
            max_error_limit = 0.75
            rms_error_limit = 0.25
            std_dev_limit = 0.2
            mean_error_limit = 0.1
            max_error_pct_limit = 0.05

            [data]
            measurements_csv = """
            callib; adc_p; adc_tp; reference_p; reference_t
            true;   0;     2700;   0;           20
            true;   80;    2700;   50;          20
            true;   160;   2700;   100;         20
            true;   0;     3900;   10;          80
            true;   80;    3900;   60;          80
            true;   160;   3900;   110;         80
            false;  40;    3300;   30;          50
            """
            """";

        private static string TemperatureInputToml() => """"
            [identification]
            timestamp = "2024-05-01T10:00:00"
            model = "TempModel"
            serial_number = "SN-2"
            software_version = "1.0.0"
            stand_id = "STAND-1"
            user = "tester"
            type = "Temperature"

            [model_parameters_temperature]
            method = "OLS"
            unit_t = "C"
            normalize = "true"
            polynomial_degree_t = 2
            range_t = [0.0, 100.0]
            adc_range_t = [2700.0, 3900.0]
            check_count = 100
            max_error_limit = 1.0
            rms_error_limit = 1.0
            max_error_pct_limit = 0.1
            rms_error_pct_limit = 0.1
            std_dev_limit = 0.75
            mean_error_limit = 0.5

            [data]
            measurements_csv = """
            callib; adc_t; reference_t
            true; 2700; 0
            true; 3000; 20
            true; 3300; 40
            true; 3600; 60
            true; 3900; 80
            """
            """";

        private static string MinimalTypeToml(string type) => $"""
            [identification]
            timestamp = "2024-01-01T00:00:00"
            model = "M"
            serial_number = "S"
            software_version = "1"
            stand_id = "ST"
            user = "U"
            type = "{type}"
            """;

        // ---------- Тесты Pressure.ReadFile / Pressure.Write ----------

        [Fact]
        public void PressureReadFile_ParsesParametersAndData()
        {
            string path = TempPath("pressure_input.toml");
            File.WriteAllText(path, PressureInputToml());

            var data = Pressure.ReadFile(path);

            Assert.NotNull(data);
            Assert.True(data!.Normalize);
            Assert.Equal(1, data.P_Pow);
            Assert.Equal(1, data.T_Pow);
            Assert.Equal("kPa", data.Unit_p);
            Assert.Equal("C", data.Unit_t);
            Assert.Equal([0.0, 100.0], data.Range_p);
            Assert.Equal([0.0, 100.0], data.Range_t);
            Assert.Equal([0.0, 160.0], data.Adc_Range_p);
            Assert.Equal([2700.0, 3900.0], data.Adc_Range_t);
            Assert.Equal(0.75, data.LimitMaxError);
            Assert.Equal(0.25, data.LimitStandardError);
            Assert.Equal(0.2, data.LimitStandardDeviation);
            Assert.Equal(0.1, data.LimitMeanError);
            Assert.Equal(0.05, data.LimitMaxRelativeError);
            Assert.Equal(0.002, data.TemperatureCoefficient);

            Assert.Equal(7, data.P_Adc.Length);
            Assert.Equal(7, data.T_Adc.Length);
            Assert.Equal(7, data.P_Values.Length);
            Assert.Equal(7, data.T_Values.Length);
            Assert.Equal(6, data.CalibrationIndexes.Length);
        }

        [Fact]
        public void PressureReadFile_ReturnsNullWhenSectionMissing()
        {
            string path = TempPath("pressure_missing.toml");
            File.WriteAllText(path, MinimalTypeToml("Pressure"));

            Assert.Null(Pressure.ReadFile(path));
        }

        [Fact]
        public void PressureReadFile_ThrowsWhenColumnsMissing()
        {
            string path = TempPath("pressure_badcsv.toml");
            File.WriteAllText(path, """"
                [identification]
                type = "Pressure"

                [model_parameters_pressure]
                unit_p = "kPa"
                unit_t = "C"
                normalize = "true"
                polynomial_degree_p = 1
                polynomial_degree_t = 1
                range_p = [0.0, 100.0]
                range_t = [0.0, 100.0]
                adc_range_p = [0.0, 160.0]
                adc_range_t = [2700.0, 3900.0]
                check_grid = [100, 100]
                max_error_limit = 1.0
                rms_error_limit = 1.0
                std_dev_limit = 1.0
                mean_error_limit = 1.0
                max_error_pct_limit = 0.1

                [data]
                measurements_csv = """
                callib; adc_p; reference_p
                true; 0; 0
                """
                """");

            Assert.Throws<Core.Model.Exceptions.DataErrorException>(
                () => Pressure.ReadFile(path));
        }

        [Fact]
        public void PressureWrite_CreatesReportWithAllSections()
        {
            string inPath = TempPath("pressure_in.toml");
            File.WriteAllText(inPath, PressureInputToml());

            var data = Pressure.ReadFile(inPath)!;
            var result = Calibrator.CalibratePressure(data);
            var recommendations = Recommendations.Create(data, result);

            var id = new Identification(
                new DateTime(2024, 5, 1, 10, 0, 0, DateTimeKind.Utc),
                "TestModel", "SN-1", "1.0.0", "STAND-1", "tester");

            string outPath = TempPath("pressure_out.toml");
            Pressure.Write(id, data, result, recommendations, outPath);

            Assert.True(File.Exists(outPath));

            string content = File.ReadAllText(outPath);
            Assert.StartsWith("#", content);
            Assert.Contains("ПРОТОКОЛ КАЛИБРОВКИ ДАВЛЕНИЯ", content);
            Assert.Contains("[identification]", content);
            Assert.Contains("type = \"Pressure\"", content);
            Assert.Contains("[model_parameters_pressure]", content);
            Assert.Contains("[metrology_calib_result]", content);
            Assert.Contains("[metrology_test_result]", content);
            Assert.Contains("[math_stability]", content);
            Assert.Contains("[recommendations]", content);
            Assert.Contains("[polynomial]", content);
            Assert.Contains("measurements_csv", content);
            Assert.Contains("condition_number", content);
            Assert.Contains("matrix_rank", content);
            Assert.Contains("temperature_coefficient", content);
        }

        [Fact]
        public void PressureWrite_ErrorReport_HasErrorStatus()
        {
            var id = new Identification(
                new DateTime(2024, 5, 1, 10, 0, 0, DateTimeKind.Utc),
                "M", "S", "1", "ST", "U");

            string outPath = TempPath("pressure_err.toml");
            Pressure.Write(id, new InvalidOperationException("boom"), outPath);

            string content = File.ReadAllText(outPath);
            Assert.Contains("ПРОТОКОЛ КАЛИБРОВКИ ДАВЛЕНИЯ С ОШИБКОЙ", content);
            Assert.Contains("error_info", content);
            Assert.Contains("boom", content);
            Assert.Contains("FAIL", content);
        }

        // ---------- Тесты Temperature.ReadFile / Temperature.Write ----------

        [Fact]
        public void TemperatureReadFile_ParsesParametersAndData()
        {
            string path = TempPath("temperature_input.toml");
            File.WriteAllText(path, TemperatureInputToml());

            var data = Temperature.ReadFile(path);

            Assert.NotNull(data);
            Assert.True(data!.Normalize);
            Assert.Equal(2, data.T_Pow);
            Assert.Equal("C", data.Unit_t);
            Assert.Equal([0.0, 100.0], data.Range_t);
            Assert.Equal([2700.0, 3900.0], data.Adc_Range_t);
            Assert.Equal(1.0, data.LimitMaxError);
            Assert.Equal(0.1, data.LimitMaxRelativeError);
            Assert.Equal(5, data.T_Adc.Length);
            Assert.Equal(5, data.T_Values.Length);
            Assert.Equal(5, data.CalibrationIndexes.Length);
        }

        [Fact]
        public void TemperatureReadFile_ReturnsNullWhenSectionMissing()
        {
            string path = TempPath("temperature_missing.toml");
            File.WriteAllText(path, MinimalTypeToml("Temperature"));

            Assert.Null(Temperature.ReadFile(path));
        }

        [Fact]
        public void TemperatureWrite_CreatesReportWithAllSections()
        {
            string inPath = TempPath("temperature_in.toml");
            File.WriteAllText(inPath, TemperatureInputToml());

            var data = Temperature.ReadFile(inPath)!;
            var result = Calibrator.CalibrateTemperature(data);

            var id = new Identification(
                new DateTime(2024, 5, 1, 10, 0, 0, DateTimeKind.Utc),
                "TempModel", "SN-2", "1.0.0", "STAND-1", "tester");

            string outPath = TempPath("temperature_out.toml");
            Temperature.Write(id, data, result, outPath);

            Assert.True(File.Exists(outPath));
            string content = File.ReadAllText(outPath);
            Assert.StartsWith("#", content);
            Assert.Contains("ПРОТОКОЛ КАЛИБРОВКИ ТЕМПЕРАТУРЫ", content);
            Assert.Contains("[identification]", content);
            Assert.Contains("type = \"Temperature\"", content);
            Assert.Contains("[model_parameters_temperature]", content);
            Assert.Contains("[metrology_calib_result]", content);
            Assert.Contains("[metrology_test_result]", content);
            Assert.Contains("[math_stability]", content);
            Assert.Contains("[polynomial]", content);
            Assert.Contains("measurements_csv", content);
        }

        [Fact]
        public void TemperatureWrite_ErrorReport_HasErrorStatus()
        {
            var id = new Identification(
                new DateTime(2024, 5, 1, 10, 0, 0, DateTimeKind.Utc),
                "M", "S", "1", "ST", "U");

            string outPath = TempPath("temperature_err.toml");
            Temperature.Write(id, new InvalidOperationException("boom"), outPath);

            string content = File.ReadAllText(outPath);
            Assert.Contains("ПРОТОКОЛ КАЛИБРОВКИ ТЕМПЕРАТУРЫ С ОШИБКОЙ", content);
            Assert.Contains("boom", content);
            Assert.Contains("FAIL", content);
        }

        // ---------- Тесты IOBase.ReadId ----------

        [Fact]
        public void ReadId_ParsesIdentification()
        {
            string path = TempPath("id.toml");
            File.WriteAllText(path, MinimalTypeToml("Pressure"));

            var id = IOBase.ReadId(path);

            Assert.Equal("M", id.Model);
            Assert.Equal("S", id.SerialNumber);
            Assert.Equal("1", id.SoftwareVersion);
            Assert.Equal("ST", id.StandId);
            Assert.Equal("U", id.User);
        }

        // ---------- Тесты Program.ParseArguments (через рефлексию) ----------

        [Fact]
        public void ParseArguments_NoArgs_UsesDefaults()
        {
            var opts = Unwrap(CallParseArguments([]));
            Assert.NotNull(opts);
            Assert.False(opts!.Value.Help);
            // Тип детектируется из Data.toml; если там нет calibrate_* — будет All.
            Assert.NotNull(opts.Value.Type);
            Assert.Equal("Data.toml", opts.Value.Input);
            Assert.EndsWith("Data Report.toml", opts.Value.Output);
        }

        [Fact]
        public void ParseArguments_HelpAlone_ReturnsHelp()
        {
            var opts = Unwrap(CallParseArguments(["-h"]));
            Assert.NotNull(opts);
            Assert.True(opts!.Value.Help);
            Assert.Null(opts.Value.Input);
        }

        [Fact]
        public void ParseArguments_HelpWithExtra_ReturnsHelp()
        {
            // IsHelp проверяет только первый аргумент, остальные игнорируются.
            var opts = Unwrap(CallParseArguments(["-h", "extra.toml"]));
            Assert.NotNull(opts);
            Assert.True(opts!.Value.Help);
        }

        [Fact]
        public void ParseArguments_TemperatureFlag_DefaultsInput()
        {
            var opts = Unwrap(CallParseArguments(["-t"]));
            Assert.NotNull(opts);
            Assert.Equal("Temperature", opts!.Value.Type);
            Assert.Equal("Data.toml", opts.Value.Input);
            Assert.EndsWith("Data Report.toml", opts.Value.Output);
        }

        [Fact]
        public void ParseArguments_TemperatureFlag_WithInput()
        {
            // Текущий ParseArguments читает сначала позиционный файл, потом флаги.
            string input = TempPath("input.toml");
            File.WriteAllText(input, MinimalTypeToml("Pressure"));

            var opts = Unwrap(CallParseArguments([input, "-t"]));
            Assert.NotNull(opts);
            Assert.Equal("Temperature", opts!.Value.Type);
            Assert.Equal(input, opts.Value.Input);
            Assert.EndsWith("input Report.toml", opts.Value.Output);
        }

        [Fact]
        public void ParseArguments_TemperatureFlag_WithBothFiles()
        {
            string input = TempPath("input.toml");
            string output = TempPath("output.toml");
            File.WriteAllText(input, MinimalTypeToml("Pressure"));

            var opts = Unwrap(CallParseArguments([input, output, "-t"]));
            Assert.NotNull(opts);
            Assert.Equal("Temperature", opts!.Value.Type);
            Assert.Equal(input, opts.Value.Input);
            Assert.Equal(output, opts.Value.Output);
        }

        [Theory]
        [InlineData("-p", "Pressure")]
        [InlineData("-press", "Pressure")]
        [InlineData("--pressure", "Pressure")]
        [InlineData("-t", "Temperature")]
        [InlineData("-temp", "Temperature")]
        [InlineData("--temperature", "Temperature")]
        public void ParseArguments_FlagVariants_DetectType(string flag, string expectedType)
        {
            var opts = Unwrap(CallParseArguments([flag]));
            Assert.NotNull(opts);
            Assert.Equal(expectedType, opts!.Value.Type);
        }

        [Fact]
        public void ParseArguments_UnknownFlag_ReturnsNull()
        {
            // Неизвестный флаг в текущей реализации попадает в default: return null.
            var opts = CallParseArguments(["-x"]);
            Assert.Null(opts);
        }

        [Fact]
        public void ParseArguments_FileWithPressureType_DetectedFromFile()
        {
            string path = TempPath("detect_pressure.toml");
            File.WriteAllText(path, MinimalTypeToml("Pressure"));

            var opts = Unwrap(CallParseArguments([path]));
            Assert.NotNull(opts);
            // Без calibrate_pressure="true" DetectTypeFromFile вернёт All.
            Assert.Equal("All", opts!.Value.Type);
            Assert.Equal(path, opts.Value.Input);
            Assert.EndsWith("detect_pressure Report.toml", opts.Value.Output);
        }

        [Fact]
        public void ParseArguments_FileWithTemperatureType_DetectedFromFile()
        {
            string path = TempPath("detect_temp.toml");
            File.WriteAllText(path, MinimalTypeToml("Temperature"));

            var opts = Unwrap(CallParseArguments([path, "out.toml"]));
            Assert.NotNull(opts);
            // Без calibrate_temperature="true" DetectTypeFromFile вернёт All.
            Assert.Equal("All", opts!.Value.Type);
            Assert.Equal(path, opts.Value.Input);
            Assert.Equal("out.toml", opts.Value.Output);
        }

        [Fact]
        public void ParseArguments_MissingFile_Throws()
        {
            var ex = Assert.Throws<TargetInvocationException>(
                () => CallParseArguments(["does-not-exist.toml"]));
            Assert.IsType<Core.Model.Exceptions.FileErrorException>(ex.InnerException);
        }

        // ---------- Сквозные тесты Program.Main ----------

        [Fact]
        public void Main_HelpFlag_WritesHelpToConsole()
        {
            var (exception, output) = CaptureMainOutput(["-h"]);

            Assert.Null(exception);
            Assert.Contains("Команды", output);
            Assert.Contains("--temperature", output);
        }

        [Fact]
        public void Main_UnknownType_PrintsRecommendation()
        {
            var (exception, output) = CaptureMainOutput(["-x"]);

            Assert.Null(exception);
            Assert.Contains("Флаг не распознан", output);
        }

        [Fact]
        public void Main_TemperatureCalibration_ProducesOutputFile()
        {
            string input = TempPath("main_temp_in.toml");
            File.WriteAllText(input, TemperatureInputToml());
            string output = TempPath("main_temp_out.toml");

            // Main пишет вывод с префиксом типа через BuildPrefixedPath.
            string expectedOutput = Path.Combine(_tempDir, "Temperature main_temp_out.toml");

            var (exception, _) = CaptureMainOutput([input, output, "-t"]);

            Assert.Null(exception);
            Assert.True(File.Exists(expectedOutput),
                $"Ожидался файл '{expectedOutput}'. Файлы в каталоге: {string.Join(", ", Directory.GetFiles(_tempDir))}");

            string content = File.ReadAllText(expectedOutput);
            Assert.Contains("ПРОТОКОЛ КАЛИБРОВКИ ТЕМПЕРАТУРЫ", content);
            Assert.Contains("[model_parameters_temperature]", content);
            Assert.Contains("[polynomial]", content);
        }

        [Fact]
        public void Main_PressureCalibration_ProducesOutputFile()
        {
            string input = TempPath("main_press_in.toml");
            File.WriteAllText(input, PressureInputToml());
            string output = TempPath("main_press_out.toml");

            string expectedOutput = Path.Combine(_tempDir, "Pressure main_press_out.toml");

            var (exception, _) = CaptureMainOutput([input, output, "-p"]);

            Assert.Null(exception);
            Assert.True(File.Exists(expectedOutput),
                $"Ожидался файл '{expectedOutput}'. Файлы в каталоге: {string.Join(", ", Directory.GetFiles(_tempDir))}");

            string content = File.ReadAllText(expectedOutput);
            Assert.Contains("ПРОТОКОЛ КАЛИБРОВКИ ДАВЛЕНИЯ", content);
            Assert.Contains("[model_parameters_pressure]", content);
            Assert.Contains("[recommendations]", content);
        }

        [Fact]
        public void Main_BadInput_ProducesErrorReport()
        {
            string input = TempPath("main_bad_in.toml");
            File.WriteAllText(input, "[identification]\ntype = \"Temperature\"\n");
            string output = TempPath("main_bad_out.toml");

            CaptureMainOutput([input, output, "-t"]);

            string[] produced = Directory.GetFiles(_tempDir, "Error *", SearchOption.TopDirectoryOnly);
            Assert.NotEmpty(produced);
            string errorContent = File.ReadAllText(produced[0]);
            Assert.Contains("С ОШИБКОЙ", errorContent);
            Assert.Contains("FAIL", errorContent);
        }

        // ---------- Вспомогательные методы ----------

        private static Type ProgramType()
        {
            var asm = typeof(CalibrationAssemblyPointer).Assembly;
            return asm.GetTypes().First(t => t.Name == "Program" && t.Namespace is null or "");
        }

        private static object? CallParseArguments(string[] args)
        {
            var method = ProgramType()
                .GetMethod("ParseArguments", BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException("ParseArguments не найден");

            return method.Invoke(null, [args]);
        }

        private static (bool Help, string? Type, string? Input, string? Output)? Unwrap(object? options)
        {
            if (options is null) return null;
            var t = options.GetType();
            bool help = (bool)t.GetProperty("Help")!.GetValue(options)!;
            string? type = t.GetProperty("Type")!.GetValue(options)?.ToString();
            string? input = (string?)t.GetProperty("InputFile")!.GetValue(options);
            string? output = (string?)t.GetProperty("BaseOutputFile")!.GetValue(options);
            return (help, type, input, output);
        }

        private static (Exception? Exception, string ConsoleOutput) CaptureMainOutput(string[] args)
        {
            var method = ProgramType()
                .GetMethod("Main", BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException("Main не найден");

            var originalOut = Console.Out;
            var writer = new StringWriter();
            Console.SetOut(writer);
            Exception? caught = null;
            try
            {
                method.Invoke(null, [args]);
            }
            catch (TargetInvocationException ex)
            {
                caught = ex.InnerException ?? ex;
            }
            finally
            {
                Console.SetOut(originalOut);
            }

            return (caught, writer.ToString());
        }
    }
}