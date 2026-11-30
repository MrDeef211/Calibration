using static Core.MathTool;

namespace Core.Model.Reports
{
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

        public Errors(int[] calibration_indexes, double[] dx, double[] ex)
        {
            double[] cal_dx = new double[calibration_indexes.Length];
            double[] cal_ex = new double[calibration_indexes.Length];

            for (int i = 0; i < calibration_indexes.Length; i++)
            {
                cal_dx[i] = dx[calibration_indexes[i]];
                cal_ex[i] = ex[calibration_indexes[i]];
            }

            TestStandardError = GetStandardDeviation(dx);
            TestRelativeStandardError = GetStandardDeviation(ex);
            TestMaxError = dx.Where(double.IsFinite).MaxBy(Math.Abs);
            TestMaxRelativeError = ex.Where(double.IsFinite).MaxBy(Math.Abs);
            CalibrationStandardError = GetStandardDeviation(cal_dx);
            CalibrationRelativeStandardError = GetStandardDeviation(cal_ex);
            CalibrationMaxError = cal_dx.Where(double.IsFinite).MaxBy(Math.Abs);
            CalibrationMaxRelativeError = cal_ex.Where(double.IsFinite).MaxBy(Math.Abs);
        }
    }
}