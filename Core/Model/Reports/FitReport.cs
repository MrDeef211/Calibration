using static Core.MathTool;

namespace Core.Model.Reports
{
    public sealed class FitReport
    {
        public double ConditionNumber { get; init; }
        public int Rank { get; init; }
        public int CalibrationPoints { get; init; }
        public int Coefficients { get; init; }

        public FitReport(
            double[] calibration_p_adc,
            double[] calibration_t_adc,
            double[,] coeffs)
        {
            var H = BuildDesignMatrix(coeffs.GetLength(0) - 1, coeffs.GetLength(1) - 1, calibration_p_adc, calibration_t_adc);

            var svd = H.Svd(computeVectors: false);
            double cond = svd.ConditionNumber;
            int rank = svd.Rank;

            ConditionNumber = cond;
            Rank = rank;
            CalibrationPoints = calibration_p_adc.Length;
            Coefficients = coeffs.GetLength(0) * coeffs.GetLength(1);
        }

        public FitReport()
        {
            ConditionNumber = 0;
            Rank = 0;
            CalibrationPoints = 0;
            Coefficients = 0;
        }
    }
}
