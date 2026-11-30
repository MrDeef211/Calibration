using Core.Model.Reports;
using static Core.MathTool;

namespace Core.Model.Temperature
{
    public class TemperatureCalibrationResult
    {
        public double[] Coefficients { get; init; }
        /// <summary>
        /// Вычисленные значения
        /// </summary>
        public double[] T { get; init; }
        /// <summary>
        /// Абсолютная погрешность в каждой точке
        /// </summary>
        public double[] DT { get; init; }
        /// <summary>
        /// Приведённая погрешность в каждой точке
        /// </summary>
        public double[] ET { get; init; }

        public Errors Errors { get; init; }
        public PointsNormalizer Normalizer { get; init; }
        public TemperatureMonotonicityReport MonotonicityReport { get; init; }

        public TemperatureCalibrationResult(
            double[] coefficients,
            double[] t,
            double[] dT,
            double[] eT,
            PointsNormalizer normalizer,
            TemperatureMonotonicityReport monotonicityReport,
            Errors errors)
        {
            Coefficients = coefficients;
            T = t;
            DT = dT;
            ET = eT;
            Normalizer = normalizer;
            MonotonicityReport = monotonicityReport;
            Errors = errors;
        }
    }

    public class Errors
    {
        public double TestStandardError { get; init; }
        public double TestRelativeStandardError { get; init; }
        public double TestMaxError { get; init; }
        public double TestMaxRelativeError { get; init; }
        public double CalibrationStandardError { get; init; }
        public double CalibrationRelativeStandardError { get; init; }
        public double CalibrationMaxError { get; init; }
        public double CalibrationMaxRelativeError { get; init; }

        public Errors(int[] calibration_indexes, double[] dt, double[] et)
        {
            double[] cal_dt = new double[calibration_indexes.Length];
            double[] cal_et = new double[calibration_indexes.Length];

            for (int i = 0; i < calibration_indexes.Length; i++)
            {
                cal_dt[i] = dt[calibration_indexes[i]];
                cal_et[i] = et[calibration_indexes[i]];
            }

            TestStandardError = GetStandardDeviation(dt);
            TestRelativeStandardError = GetStandardDeviation(et);
            TestMaxError = dt.Max(d => double.IsFinite(d) ? Math.Abs(d) : 0);
            TestMaxRelativeError = et.Max(d => double.IsFinite(d) ? Math.Abs(d) : 0);
            CalibrationStandardError = GetStandardDeviation(cal_dt);
            CalibrationRelativeStandardError = GetStandardDeviation(cal_et);
            CalibrationMaxError = cal_dt.Max(d => double.IsFinite(d) ? Math.Abs(d) : 0);
            CalibrationMaxRelativeError = cal_et.Max(d => double.IsFinite(d) ? Math.Abs(d) : 0);
        }
    }
}
