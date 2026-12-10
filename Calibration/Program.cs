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
        Unknown
    }

    private sealed record RunOptions(bool Help, CalibrateType? Type, string? InputFile, string? BaseOutputFile);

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
            return;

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

        bool runAll = options.Type is null;
        bool skipTemp = false;

        if (runAll || options.Type == CalibrateType.Temperature)
        {
            string outputFile = runAll
                ? BuildPrefixedPath(options.BaseOutputFile, "Temperature ")
                : options.BaseOutputFile;

            skipTemp = !RunTemperatureCalibration(options.InputFile, outputFile, !runAll);
        }

        if (runAll || options.Type == CalibrateType.Pressure)
        {
            string outputFile = runAll
                ? BuildPrefixedPath(options.BaseOutputFile, "Pressure ")
                : options.BaseOutputFile;

            RunPressureCalibration(options.InputFile, outputFile, !runAll || skipTemp);
        }
    }

    private static RunOptions? ParseArguments(string[] args)
    {
        if (args.Length == 0)
        {
            return new RunOptions(false, null, DefaultInputFile, BuildDefaultOutputName(DefaultInputFile));
        }

        string firstArg = args[0];

        if (HasValidExtension(firstArg))
        {
            if (!File.Exists(firstArg))
                throw new FileErrorException($"Указанный файл не существует: {firstArg}");

            CalibrateType? detectedType = DetectTypeFromFile(firstArg);
            string outputFile = args.Length > 1 && HasValidExtension(args[1])
                ? args[1]
                : BuildDefaultOutputName(firstArg);

            return new RunOptions(false, detectedType, firstArg, outputFile);
        }

        bool help = firstArg.ToLowerInvariant() switch
        {
            "-h" or "-help" or "\\?" or "-?" or "?" => true,
            _ => false,
        };

        if (help && args.Length == 1)
            return new RunOptions(true, null, null, null);
        else if (help && args.Length > 1)
            return null;

        CalibrateType? flagType = firstArg.ToLowerInvariant() switch
        {
            "--temperature" or "-temp" or "-t" => CalibrateType.Temperature,
            "--pressure" or "-press" or "-p" => CalibrateType.Pressure,
            _ => CalibrateType.Unknown
        };

        if (flagType is null)
            return new RunOptions(false, flagType, null, null);

        string inputFile = args.Length > 1 && HasValidExtension(args[1])
            ? args[1]
            : DefaultInputFile;

        string flagOutputFile = args.Length > 2 && HasValidExtension(args[2])
            ? args[2]
            : BuildDefaultOutputName(inputFile);

        return new RunOptions(false, flagType, inputFile, flagOutputFile);
    }

    private static CalibrateType? DetectTypeFromFile(string filePath)
    {
        TomlTable? root;

        try
        {
            string text = File.ReadAllText(filePath);
            root = TomlSerializer.Deserialize(text, CalibrationTomlContext.Default.TomlTable);
        }
        catch
        {
            return null;
        }

        if (root?.TryGetValue("identification", out object? idObj) == true &&
            idObj is TomlTable idBlock &&
            idBlock.TryGetValue("type", out object? typeObj) &&
            typeObj is string rawType)
        {
            return rawType.ToLowerInvariant() switch
            {
                "p" or "press" or "pressure" => CalibrateType.Pressure,
                "t" or "temp" or "temperature" => CalibrateType.Temperature,
                _ => null
            };
        }

        return null;
    }

    private static bool RunPressureCalibration(string inputFile, string outputFile, bool solo)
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

    private static bool RunTemperatureCalibration(string inputFile, string outputFile, bool solo)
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
}
