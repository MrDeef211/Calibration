using Calibration.IO.toml;
using Core;
using Core.Model.Data;
using Core.Model.Data.Pressure;
using Core.Model.Data.Temperature;
using Core.Model.Exceptions;
using Core.Model.Reports;
using System.Runtime.CompilerServices;
using Tomlyn;
using Tomlyn.Model;

[assembly: InternalsVisibleTo("Tests")]
internal class Program
{
    private enum CalibrateType
    {
        Pressure,
        Temperature,
        All, 
        Unknown
    }

    private sealed record RunOptions(bool Help, CalibrateType Type, string? InputFile, string? BaseOutputFile, bool GenerateCal = false, bool GenerateIni = false);

    private const string DefaultInputFile = "Data.toml";
    private const string DefaultOutputSuffix = " Report.toml";

    private static void Main(string[] args)
    {
        RunOptions? options;
        try
        {
            options = ParseArguments(args);
        }
        catch (Exception ex)
        {
            string fallbackName = args.Length > 0 ? args[0] : DefaultInputFile;
            Pressure.Write(null, null, ex, BuildErrorPath(fallbackName));
            return;
        }

        if (options is null)
        {
            IOBase.RecommendHelp();
            return;
        }

        if (options.Help)
        {
            IOBase.PrintHelp();
            return;
        }

        if (options.Type == CalibrateType.Unknown)
        {
            IOBase.RecommendHelp();
            return;
        }

        if (options.InputFile is null || options.BaseOutputFile is null)
        {
            Console.WriteLine("Внутренняя ошибка: Имена файлов не могут быть равны null");
            return;
        }

        bool runAll = options.Type == CalibrateType.All;
        bool skipTemp = false;

        if (runAll || options.Type == CalibrateType.Temperature)
        {
            string outputFile = BuildPrefixedPath(options.BaseOutputFile, "Temperature ");

            skipTemp = !RunTemperatureCalibration(options.InputFile, outputFile, !runAll, options.GenerateCal, options.GenerateIni);
        }

        if (runAll || options.Type == CalibrateType.Pressure)
        {
            string outputFile = BuildPrefixedPath(options.BaseOutputFile, "Pressure ");

            RunPressureCalibration(options.InputFile, outputFile, !runAll || skipTemp, options.GenerateCal, options.GenerateIni);
        }
    }

    private static RunOptions? ParseArguments(string[] args)
    {
        CalibrateType detectedType = CalibrateType.All;

        string? inputFile = null;
        string? outputFile = null;

        bool generateCal = false;
        bool generateIni = false;

        int flagsPosition = 0;

        if (args.Length == 0)
        {
            if (!File.Exists(DefaultInputFile))
                throw new FileErrorException($"Файл не существует: {DefaultInputFile}");

            detectedType = DetectTypeFromFile(DefaultInputFile);
            (generateCal, generateIni) = DetectFilesFromFile(DefaultInputFile);

            return new RunOptions(
                false, detectedType, DefaultInputFile, 
                BuildDefaultOutputName(DefaultInputFile), 
                generateCal, generateIni
            );
        }

        string firstArg = args[0];        

        if (IsHelp(firstArg))
            return new RunOptions(true, CalibrateType.Unknown, null, null);

        if (HasValidExtension(firstArg))
        {
            if (!File.Exists(firstArg))
                throw new FileErrorException($"Указанный файл не существует: {firstArg}");

            inputFile = firstArg;
            flagsPosition = 1;

            detectedType = DetectTypeFromFile(firstArg);
            (generateCal, generateIni) = DetectFilesFromFile(firstArg);

            outputFile = BuildDefaultOutputName(firstArg);
            if (args.Length > 1 && HasValidExtension(args[1]))
            {
                outputFile = args[1];
                flagsPosition = 2;
            }            
        }
        else
        {
            if (!File.Exists(DefaultInputFile))
                throw new FileErrorException($"Файл не существует: {DefaultInputFile}");

            detectedType = DetectTypeFromFile(DefaultInputFile);
            (generateCal, generateIni) = DetectFilesFromFile(DefaultInputFile);
        }

        CalibrateType flagType;
        if (args.Length <= flagsPosition + 1)
        {
            flagType = detectedType;
        }
        else
        {
            bool press = false;
            bool temp = false;
            foreach (string arg in args[flagsPosition..])
            {
                switch(arg)
                {
                    case "--temperature":
                    case "-temp":
                    case "-t":
                        temp = true;
                        break;
                    case "--pressure":
                    case "-press":
                    case "-p":
                        press = true;
                        break;
                    case "-cal":
                        generateCal = true;
                        break;
                    case "-ini":
                        generateIni = true;
                        break;
                    default:
                        return null;
                }
            }

            flagType = (press, temp) switch
            {
                (true, false) => CalibrateType.Pressure,
                (false, true) => CalibrateType.Temperature,
                (true, true) => CalibrateType.All,
                (_, _) => detectedType
            };

        }

        inputFile ??= DefaultInputFile;

        outputFile ??= BuildDefaultOutputName(inputFile);

        return new RunOptions(false, flagType, inputFile, outputFile, generateCal, generateIni);
    }

    private static (bool cal, bool ini) DetectFilesFromFile(string filePath)
    {
        TomlTable? root;

        try
        {
            string text = File.ReadAllText(filePath);
            root = TomlSerializer.Deserialize(text, CalibrationTomlContext.Default.TomlTable);
        }
        catch
        {
            return (false, false);
        }

        if (root?.TryGetValue("identification", out object? idObj) == true && idObj is TomlTable idBlock)
        {
            bool hasCal = idBlock.TryGetValue("generate_cal", out object? generate_cal_obj) &&
                generate_cal_obj is string generate_cal && generate_cal == "true";

            bool hasIni = idBlock.TryGetValue("generate_ini", out object? generate_ini_obj) &&
                generate_ini_obj is string generate_ini && generate_ini == "true";

            return (hasCal, hasIni);
        }
        return (false, false);
    }

    private static CalibrateType DetectTypeFromFile(string filePath)
    {
        TomlTable? root;

        try
        {
            string text = File.ReadAllText(filePath);
            root = TomlSerializer.Deserialize(text, CalibrationTomlContext.Default.TomlTable);
        }
        catch
        {
            return CalibrateType.All;
        }

        if (root?.TryGetValue("identification", out object? idObj) == true && idObj is TomlTable idBlock)
        {
            bool isPressure = idBlock.TryGetValue("calibrate_pressure", out object? calibrate_pressure_obj) &&
                calibrate_pressure_obj is string calibrate_pressure && calibrate_pressure == "true";

            bool isTemperature = idBlock.TryGetValue("calibrate_temperature", out object? calibrate_temperature_obj) &&
                calibrate_temperature_obj is string calibrate_temperature && calibrate_temperature == "true";


            return (isPressure, isTemperature) switch
            {
                (true, false) => CalibrateType.Pressure,
                (false, true) => CalibrateType.Temperature,
                _ => CalibrateType.All
            };
        }
        return CalibrateType.All;
    }

    private static bool RunPressureCalibration(string inputFile, string outputFile, bool solo, bool generateCal, bool generateIni)
    {
        PressureData? pressureData = null;
        Identification? id = null;

        try
        {
            id = IOBase.ReadId(inputFile);
            pressureData = Pressure.ReadFile(inputFile);
            if (pressureData == null && !solo)
            {
                Console.WriteLine("Блока давления в файле нет, пропуск");
                return false;
            }
            else if (pressureData == null)
            {
                throw new FileErrorException("Блока давления в файле нет.");
            }
            PressureCalibrationResult result = Calibrator.CalibratePressure(pressureData);
            Recommendations recommendations = Recommendations.Create(pressureData, result);
            Pressure.Write(id, pressureData, result, recommendations, outputFile);
            return true;
        }
        catch (Exception ex)
        {
            Pressure.Write(id, pressureData, ex, BuildErrorPath(outputFile));
            return false;
        }        
    }

    private static bool RunTemperatureCalibration(string inputFile, string outputFile, bool solo, bool generateCal, bool generateIni)
    {
        TemperatureData? temperatureData = null;
        Identification? id = null;

        try
        {
            id = IOBase.ReadId(inputFile);
            temperatureData = Temperature.ReadFile(inputFile);
            if (temperatureData == null && !solo)
            {
                Console.WriteLine("Блока температуры в файле нет, пропуск");
                return false;
            }
            else if (temperatureData == null)
            {
                throw new FileErrorException("Блока температуры в файле нет.");
            }
            TemperatureCalibrationResult result = Calibrator.CalibrateTemperature(temperatureData);
            Temperature.Write(id, temperatureData, result, outputFile);
            return true;
        }
        catch (Exception ex)
        {
            Temperature.Write(id, temperatureData, ex, BuildErrorPath(outputFile));
            return false;
        }
    }

    private static string BuildDefaultOutputName(string inputPath)
    {
        string dir = Path.GetDirectoryName(inputPath) ?? string.Empty;
        string nameWithoutExt = Path.GetFileNameWithoutExtension(inputPath);
        return Path.Combine(dir, nameWithoutExt + DefaultOutputSuffix);
    }

    private static string BuildErrorPath(string filePath)
    {
        string file = BuildPrefixedPath(filePath, "Error ");
        return BuildSuffixPath(file, " " + DateTime.Now.ToString("yy-MM-dd_HH-mm"));
    }

    private static string BuildPrefixedPath(string filePath, string prefix)
    {
        string dir = Path.GetDirectoryName(filePath) ?? string.Empty;
        string fileName = Path.GetFileName(filePath);
        return Path.Combine(dir, prefix + fileName);
    }

    private static string BuildSuffixPath(string filePath, string suffix)
    {
        string dir = Path.GetDirectoryName(filePath) ?? string.Empty;
        string fileName = Path.GetFileNameWithoutExtension(filePath);
        string ext = Path.GetExtension(filePath);
        return Path.Combine(dir, fileName + suffix + ext);
    }

    private static bool HasValidExtension(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName) &&
        (fileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ||
         fileName.EndsWith(".toml", StringComparison.OrdinalIgnoreCase) ||
        fileName.EndsWith(".calib", StringComparison.OrdinalIgnoreCase));

    private static bool IsHelp(string? arg) => 
        !string.IsNullOrWhiteSpace(arg) && arg.ToLowerInvariant() switch
        {
            "-h" or "-help" or "\\?" or "-?" or "?" => true,
            _ => false,
        };

}
