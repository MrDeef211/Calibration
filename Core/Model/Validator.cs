using Core.Model.Data.Pressure;
using Core.Model.Data.Temperature;
using Core.Model.Reports;

namespace Core.Model
{
    public static class PressureValidator
    {
        public static bool CheckCalibrationError(PressureData data, PressureCalibrationResult result, out string errors)
        {
            var errorsList = new List<string>();
            if (result.Errors.CalibrationMaxError > data.LimitMaxError)
                errorsList.Add("Максимальная погрешность больше допустимой");
            if (result.Errors.CalibrationStandardError > data.LimitStandardError)
                errorsList.Add("Среднеквадратичная погрешность больше допустимой");
            if (result.Errors.CalibrationMaxRelativeError * 100 > data.LimitMaxRelativeError)
                errorsList.Add("Максимальная приведённая погрешность больше допустимой");
            if (result.Errors.CalibrationRelativeStandardError * 100 > data.LimitStandardRelativeError)
                errorsList.Add("Среднеквадратичная приведённая погрешность больше допустимой");

            if (errorsList.Count == 0)
                errors = "Ошибок нет";
            else
                errors = string.Join(", ", errorsList);
            return errorsList.Count == 0;
        }

        public static bool CheckTestError(PressureData data, PressureCalibrationResult result, out string errors)
        {
            var errorsList = new List<string>();
            if (result.Errors.TestMaxError > data.LimitMaxError)
                errorsList.Add("Максимальная погрешность больше допустимой");
            if (result.Errors.TestStandardError > data.LimitStandardError)
                errorsList.Add("Среднеквадратичная погрешность больше допустимой");
            if (result.Errors.TestMaxRelativeError * 100 > data.LimitMaxRelativeError)
                errorsList.Add("Максимальная приведённая погрешность больше допустимой");
            if (result.Errors.TestRelativeStandardError * 100 > data.LimitStandardRelativeError)
                errorsList.Add("Среднеквадратичная приведённая погрешность больше допустимой");

            if (errorsList.Count == 0)
                errors = "Ошибок нет";
            else
                errors = string.Join(", ", errorsList);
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
    }


    public static class TemperatureValidator
    {
        public static bool CheckCalibrationError(TemperatureData data, TemperatureCalibrationResult result, out string errors)
        {
            var errorsList = new List<string>();
            if (result.Errors.CalibrationMaxError > data.LimitMaxError)
                errorsList.Add("Максимальная погрешность больше допустимой");
            if (result.Errors.CalibrationStandardError > data.LimitStandardError)
                errorsList.Add("Среднеквадратичная погрешность больше допустимой");
            if (result.Errors.CalibrationMaxRelativeError * 100 > data.LimitMaxRelativeError)
                errorsList.Add("Максимальная приведённая погрешность больше допустимой");
            if (result.Errors.CalibrationRelativeStandardError * 100 > data.LimitStandardRelativeError)
                errorsList.Add("Среднеквадратичная приведённая погрешность больше допустимой");

            if (errorsList.Count == 0)
                errors = "Ошибок нет";
            else
                errors = string.Join(", ", errorsList);
            return errorsList.Count == 0;
        }

        public static bool CheckTestError(TemperatureData data, TemperatureCalibrationResult result, out string errors)
        {
            var errorsList = new List<string>();
            if (result.Errors.TestMaxError > data.LimitMaxError)
                errorsList.Add("Максимальная погрешность больше допустимой");
            if (result.Errors.TestStandardError > data.LimitStandardError)
                errorsList.Add("Среднеквадратичная погрешность больше допустимой");
            if (result.Errors.TestMaxRelativeError * 100 > data.LimitMaxRelativeError)
                errorsList.Add("Максимальная приведённая погрешность больше допустимой");
            if (result.Errors.TestRelativeStandardError * 100 > data.LimitStandardRelativeError)
                errorsList.Add("Среднеквадратичная приведённая погрешность больше допустимой");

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
