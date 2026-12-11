using static Core.MathTool;

namespace Core.Model.Reports
{
    public class Errors
    {
        /// <summary>
        /// Максимальная погрешность на всех точках
        /// </summary>
        public double TestMaxError { get; init; }
        /// <summary>
        /// Среднеквадратичная погрешность на всех точках
        /// </summary>
        public double TestStandardError { get; init; }
        /// <summary>
        /// Среднеквадратичный разброс погрешностей на всех точках
        /// </summary>
        public double TestStandardDeviation { get; init; }
        /// <summary>
        /// Систематический сдвиг на всех точках
        /// </summary>
        public double TestMeanError { get; init; }
        /// <summary>
        /// Максимальная приведённая погрешность на всех точках
        /// </summary>
        public double TestMaxRelativeError { get; init; }


        /// <summary>
        /// Максимальная погрешность на калибровочных точках
        /// </summary>
        public double CalibrationMaxError { get; init; }
        /// <summary>
        /// Среднеквадратичная погрешность на калибровочных точках
        /// </summary>
        public double CalibrationStandardError { get; init; }
        /// <summary>
        /// Среднеквадратичный разброс погрешностей на калибровочных точках
        /// </summary>
        public double CalibrationStandardDeviation { get; init; }
        /// <summary>
        /// Систематический сдвиг на калибровочных точках
        /// </summary>
        public double CalibrationMeanError { get; init; }
        /// <summary>
        /// Максимальная приведённая погрешность н калибровочных точках
        /// </summary>
        public double CalibrationMaxRelativeError { get; init; }

        public Errors(int[] calibration_indexes, double[] dx, double[] ex)
        {
            if (calibration_indexes.Length == 0)
                throw new ArgumentException("Нет калибровочных точек");
            if (dx.Length == 0 || ex.Length == 0)
                throw new ArgumentException("Массив погрешностей не должен быть пустым");

            double[] cal_dx = new double[calibration_indexes.Length];
            double[] cal_ex = new double[calibration_indexes.Length];

            for (int i = 0; i < calibration_indexes.Length; i++)
            {
                cal_dx[i] = dx[calibration_indexes[i]];
                cal_ex[i] = ex[calibration_indexes[i]];
            }

            TestMaxError = dx.Where(double.IsFinite).MaxBy(Math.Abs);
            TestStandardError = GetRMS(dx);
            TestStandardDeviation = GetSTD(dx);
            TestMeanError = dx.Where(double.IsFinite).Average();
            TestMaxRelativeError = ex.Where(double.IsFinite).MaxBy(Math.Abs);

            CalibrationMaxError = cal_dx.Where(double.IsFinite).MaxBy(Math.Abs);
            CalibrationStandardError = GetRMS(cal_dx);
            CalibrationStandardDeviation = GetSTD(cal_dx);
            CalibrationMeanError = cal_dx.Where(double.IsFinite).Average();
            CalibrationMaxRelativeError = cal_ex.Where(double.IsFinite).MaxBy(Math.Abs);
        }

        public Errors()
        {
            TestMaxError = 0;
            TestStandardError = 0;
            TestStandardDeviation = 0;
            TestMeanError = 0;
            TestMaxRelativeError = 0;

            CalibrationMaxError = 0;
            CalibrationStandardError = 0;
            CalibrationStandardDeviation = 0;
            CalibrationMeanError = 0;
            CalibrationMaxRelativeError = 0;
        }
    }
}