using static Core.MathTool;

namespace Core.Model.Reports
{
    public class Errors
    {
        /// <summary>
        /// Максимальная погрешность на всех точках
        /// </summary>
        public double ControlMaxError { get; init; }
        /// <summary>
        /// Среднеквадратичная погрешность на всех точках
        /// </summary>
        public double ControlStandardError { get; init; }
        /// <summary>
        /// Среднеквадратичный разброс погрешностей на всех точках
        /// </summary>
        public double ControlStandardDeviation { get; init; }
        /// <summary>
        /// Систематический сдвиг на всех точках
        /// </summary>
        public double ControlMeanError { get; init; }
        /// <summary>
        /// Максимальная приведённая погрешность на всех точках
        /// </summary>
        public double ControlMaxRelativeError { get; init; }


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

            ControlMaxError = dx.Where(double.IsFinite).MaxBy(Math.Abs);
            ControlStandardError = GetRMS(dx);
            ControlStandardDeviation = GetSTD(dx);
            ControlMeanError = dx.Where(double.IsFinite).Average();
            ControlMaxRelativeError = ex.Where(double.IsFinite).MaxBy(Math.Abs);

            CalibrationMaxError = cal_dx.Where(double.IsFinite).MaxBy(Math.Abs);
            CalibrationStandardError = GetRMS(cal_dx);
            CalibrationStandardDeviation = GetSTD(cal_dx);
            CalibrationMeanError = cal_dx.Where(double.IsFinite).Average();
            CalibrationMaxRelativeError = cal_ex.Where(double.IsFinite).MaxBy(Math.Abs);
        }

        public Errors()
        {
            ControlMaxError = 0;
            ControlStandardError = 0;
            ControlStandardDeviation = 0;
            ControlMeanError = 0;
            ControlMaxRelativeError = 0;

            CalibrationMaxError = 0;
            CalibrationStandardError = 0;
            CalibrationStandardDeviation = 0;
            CalibrationMeanError = 0;
            CalibrationMaxRelativeError = 0;
        }
    }
}