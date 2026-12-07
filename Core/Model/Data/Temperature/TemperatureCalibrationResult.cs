using Core.Model.Data.Pressure;
using Core.Model.Reports;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Core.Model.Data.Temperature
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
}
