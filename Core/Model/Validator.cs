using Core.Model.Data.Pressure;
using Core.Model.Data.Temperature;
using Core.Model.Reports;

namespace Core.Model
{
    public static class PressureValidator
    {
        public static bool CheckCalibrationError(
            PressureData data,
            PressureCalibrationResult result,
            out string errors)
        {
            var errorsList = new List<string>();

            var maxAbsOk = true;
            var maxRelOk = true;
            string? maxAbsDetails = null;
            string? maxRelDetails = null;

            foreach (var index in data.CalibrationIndexes)
            {
                var temperatureC = data.T_Values[index];

                var allowedAbs = GetAllowedAbsoluteError(data, temperatureC);
                var absError = Math.Abs(result.DP[index]);

                if (absError > allowedAbs && maxAbsOk)
                {
                    maxAbsOk = false;
                    maxAbsDetails =
                        $" (точка {index}: погрешность {absError:G}, допуск {allowedAbs:G})";
                }

                var allowedRelPercent = GetAllowedRelativePercent(data, temperatureC);
                var relErrorPercent = Math.Abs(result.EP[index]) * 100.0;

                if (relErrorPercent > allowedRelPercent && maxRelOk)
                {
                    maxRelOk = false;
                    maxRelDetails =
                        $" (точка {index}: погрешность {relErrorPercent:G} %, допуск {allowedRelPercent:G} %)";
                }

                if (!maxAbsOk && !maxRelOk)
                    break;
            }

            if (!maxAbsOk)
                errorsList.Add("Абсолютная погрешность больше допустимой " + maxAbsDetails);

            if (Math.Abs(result.Errors.CalibrationStandardError) > data.LimitStandardError)
                errorsList.Add("Среднеквадратичная погрешность больше допустимой");

            if (Math.Abs(result.Errors.CalibrationStandardDeviation) > data.LimitStandardDeviation)
                errorsList.Add("Среднеквадратичный случайный разброс больше допустимого");

            if (Math.Abs(result.Errors.CalibrationMeanError) > data.LimitMeanError)
                errorsList.Add("Систематический сдвиг больше допустимого");

            if (!maxRelOk)
                errorsList.Add("Приведённая погрешность больше допустимой " + maxRelDetails);

            errors = errorsList.Count == 0
                ? "Ошибок нет"
                : string.Join(", ", errorsList);

            return errorsList.Count == 0;
        }

        public static bool CheckTestError(
            PressureData data,
            PressureCalibrationResult result,
            out string errors)
        {
            var errorsList = new List<string>();

            var maxAbsOk = true;
            var maxRelOk = true;
            string? maxAbsDetails = null;
            string? maxRelDetails = null;

            for (var index = 0; index < result.DP.Length; index++)
            {
                var temperatureC = data.T_Values[index];

                var allowedAbs = GetAllowedAbsoluteError(data, temperatureC);
                var absError = Math.Abs(result.DP[index]);

                if (absError > allowedAbs && maxAbsOk)
                {
                    maxAbsOk = false;
                    maxAbsDetails =
                        $" (точка {index}: погрешность {absError:G}, допуск {allowedAbs:G})";
                }

                var allowedRelPercent = GetAllowedRelativePercent(data, temperatureC);
                var relErrorPercent = Math.Abs(result.EP[index]) * 100.0;

                if (relErrorPercent > allowedRelPercent && maxRelOk)
                {
                    maxRelOk = false;
                    maxRelDetails =
                        $" (точка {index}: погрешность {relErrorPercent:G} %, допуск {allowedRelPercent:G} %)";
                }

                if (!maxAbsOk && !maxRelOk)
                    break;
            }

            if (!maxAbsOk)
                errorsList.Add("Абсолютная погрешность больше допустимой " + maxAbsDetails);

            if (Math.Abs(result.Errors.ControlStandardError)  > data.LimitStandardError)
                errorsList.Add("Среднеквадратичная погрешность больше допустимой");

            if (Math.Abs(result.Errors.ControlStandardDeviation) > data.LimitStandardDeviation)
                errorsList.Add("Среднеквадратичный случайный разброс больше допустимого");

            if (Math.Abs(result.Errors.ControlMeanError) > data.LimitMeanError)
                errorsList.Add("Систематический сдвиг больше допустимого");

            if (!maxRelOk)
                errorsList.Add("Приведённая погрешность больше допустимой " + maxRelDetails);

            errors = errorsList.Count == 0
                ? "Ошибок нет"
                : string.Join(", ", errorsList);

            return errorsList.Count == 0;
        }

        public static bool CheckDegreeError(
            PressureData data,
            DegreeProbe probe,
            out string errors)
        {
            var errorsList = new List<string>();

            if (Math.Abs(probe.CalibrationStandardError) > data.LimitStandardError)
                errorsList.Add("Среднеквадратичная погрешность калибровочных данных больше допустимой");

            if (Math.Abs(probe.ControlStandardError) > data.LimitStandardError)
                errorsList.Add("Среднеквадратичная погрешность больше допустимой");

            if (Math.Abs(probe.ControlStandardDeviation) > data.LimitStandardDeviation)
                errorsList.Add("Среднеквадратичный случайный разброс больше допустимого");

            if (Math.Abs(probe.ControlMeanError) > data.LimitMeanError)
                errorsList.Add("Систематический сдвиг больше допустимого");

            errors = errorsList.Count == 0
                ? "Ошибок нет"
                : string.Join(", ", errorsList);

            return errorsList.Count == 0;
        }


        public static bool CheckMathError(PressureData data, PressureCalibrationResult result, out string errors)
        {
            var errorsList = new List<string>();
            if (result.MonotonicityReport.Verdict == MonotonicityVerdict.WeakMargin)
                errorsList.Add("Малый запас по монотонности");
            if (result.MonotonicityReport.Verdict == MonotonicityVerdict.Violated)
                errorsList.Add("Нарушение монотонности");
            if (result.FitReport.Rank < result.Coefficients.Length)
                errorsList.Add($"rank(H)={result.FitReport.Rank} < {result.Coefficients.Length}: матрица вырождена");
            if (result.FitReport.ConditionNumber > 100000)
                errorsList.Add($"Число обусловленности больше 10^5, решение нестабильное{(data.Normalize ? "" : ", примените нормировку")}");

            if (errorsList.Count == 0)
                errors = "Ошибок нет";
            else
                errors = string.Join(", ", errorsList);
            return errorsList.Count == 0;
        }

        private static double GetAllowedAbsoluteError(PressureData data, double temperatureC)
        {
            var pressureSpan = data.Range_p[1] - data.Range_p[0];
            var tempRelativePercent = data.TemperatureCoefficient * Math.Abs(temperatureC);

            return data.LimitMaxError
                   + tempRelativePercent / 100.0 * pressureSpan;
        }

        private static double GetAllowedRelativePercent(PressureData data, double temperatureC)
        {
            return data.LimitMaxRelativeError
                   + data.TemperatureCoefficient * Math.Abs(temperatureC);
        }
    }


    public static class TemperatureValidator
    {
        public static bool CheckCalibrationError(TemperatureData data, TemperatureCalibrationResult result, out string errors)
        {
            var errorsList = new List<string>();
            if (Math.Abs(result.Errors.CalibrationMaxError) > data.LimitMaxError)
                errorsList.Add("Максимальная погрешность больше допустимой");
            if (Math.Abs(result.Errors.CalibrationStandardError) > data.LimitStandardError)
                errorsList.Add("Среднеквадратичная погрешность больше допустимой");
            if (Math.Abs(result.Errors.CalibrationStandardDeviation) > data.LimitStandardDeviation)
                errorsList.Add("Среднеквадратичный случайный разброс больше допустимого");
            if (Math.Abs(result.Errors.CalibrationMeanError) > data.LimitMeanError)
                errorsList.Add("Систематический сдвиг больше допустимого");
            if (Math.Abs(result.Errors.CalibrationMaxRelativeError * 100) > data.LimitMaxRelativeError)
                errorsList.Add("Максимальная приведённая погрешность больше допустимой");

            if (errorsList.Count == 0)
                errors = "Ошибок нет";
            else
                errors = string.Join(", ", errorsList);
            return errorsList.Count == 0;
        }

        public static bool CheckTestError(TemperatureData data, TemperatureCalibrationResult result, out string errors)
        {
            var errorsList = new List<string>();
            if (Math.Abs(result.Errors.ControlMaxError) > data.LimitMaxError)
                errorsList.Add("Максимальная погрешность больше допустимой");
            if (Math.Abs(result.Errors.ControlStandardError) > data.LimitStandardError)
                errorsList.Add("Среднеквадратичная погрешность больше допустимой");
            if (Math.Abs(result.Errors.ControlStandardDeviation) > data.LimitStandardDeviation)
                errorsList.Add("Среднеквадратичный случайный разброс больше допустимого");
            if (Math.Abs(result.Errors.ControlMeanError) > data.LimitMeanError)
                errorsList.Add("Систематический сдвиг больше допустимого");
            if (Math.Abs(result.Errors.ControlMaxRelativeError) * 100 > data.LimitMaxRelativeError)
                errorsList.Add("Максимальная приведённая погрешность больше допустимой");

            if (errorsList.Count == 0)
                errors = "Ошибок нет";
            else
                errors = string.Join(", ", errorsList);
            return errorsList.Count == 0;
        }

        public static bool CheckMathError(TemperatureData data, TemperatureCalibrationResult result, out string errors)
        {
            var errorsList = new List<string>();
            if (result.MonotonicityReport.Verdict == MonotonicityVerdict.WeakMargin)
                errorsList.Add("Малый запас по монотонности");
            if (result.MonotonicityReport.Verdict == MonotonicityVerdict.Violated)
                errorsList.Add("Нарушение монотонности");

            if (errorsList.Count == 0)
                errors = "Ошибок нет";
            else
                errors = string.Join(", ", errorsList);
            return errorsList.Count == 0;
        }
    }
}
