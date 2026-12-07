using Core.Model.Reports;
using System.Runtime.Intrinsics.Arm;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Core.Model.Data.Pressure
{
    public class PressureCalibrationResult
    {
        public double[,] Coefficients { get; init; }
        /// <summary>
        /// Вычисленные значения
        /// </summary>
        public double[] P { get; init; }
        /// <summary>
        /// Абсолютная погрешность в каждой точке
        /// </summary>
        public double[] DP { get; init; }
        /// <summary>
        /// Приведённая погрешность в каждой точке
        /// </summary>
        public double[] EP { get; init; }
        public Errors Errors { get; init; }
        public PointsNormalizer PNormalizer { get; init; }
        public PointsNormalizer TNormalizer { get; init; }
        public FitReport FitReport { get; init; }
        public PressureMonotonicityReport MonotonicityReport { get; init; }

        public PressureCalibrationResult(
            double[,] coefficients,
            double[] p,
            double[] dP,
            double[] eP,
            PointsNormalizer pNormalizer,
            PointsNormalizer tNormalizer,
            FitReport fitReport,
            PressureMonotonicityReport monotonicityReport,
            Errors errors)
        {
            Coefficients = coefficients;
            P = p;
            DP = dP;
            EP = eP;
            PNormalizer = pNormalizer;
            TNormalizer = tNormalizer;
            FitReport = fitReport;
            MonotonicityReport = monotonicityReport;
            Errors = errors;
        }

        public PressureCalibrationResult()
        {
            Coefficients = new double[0,0];
            P = [];
            DP = [];
            EP = [];
            PNormalizer = new(0,1);
            TNormalizer = new(0,1);
            FitReport = new();
            MonotonicityReport = new();
            Errors = new();
        }
    }
}
