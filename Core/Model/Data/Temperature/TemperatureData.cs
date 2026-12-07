namespace Core.Model.Data.Temperature
{
    public class TemperatureData
    {
        public bool Normalize { get; init; }
        public int T_Pow { get; init; }
        public int[] CalibrationIndexes { get; init; }
        public string Unit_t { get; init; }
        public double[] T_Adc { get; init; }
        public double[] T_Values { get; init; }
        public double[] Range_t { get; init; }
        public double[] Adc_Range_t { get; init; }
        public int CheckCount {  get; init; }
        public double LimitMaxError { get; init; }
        public double LimitMaxRelativeError { get; init; }
        public double LimitStandardError { get; init; }
        public double LimitStandardRelativeError { get; init; }
        public IEnumerable<double> Calibration_T_Adc => CalibrationIndexes.Select(index => T_Adc[index]);
        public IEnumerable<double> Calibration_P_Values => CalibrationIndexes.Select(index => T_Values[index]);
        public int CalibrationCount => CalibrationIndexes.Length;
        public int TestCount => T_Values.Length;

        public TemperatureData(
            bool normalize,
            int pow,
            int[] calibrationIndexes,
            string unit_t,
            double[] adc,
            double[] values,
            double[] range_t,
            double[] adc_Range_t,
            int checkCount,
            double limitMaxError,
            double limitMaxRelativeError,
            double limitStandardError,
            double limitStandardRelativeError)
        {
            Normalize = normalize;
            T_Pow = pow;
            CalibrationIndexes = calibrationIndexes;
            Unit_t = unit_t;
            T_Adc = adc;
            T_Values = values;
            Range_t = range_t;
            Adc_Range_t = adc_Range_t;
            CheckCount = checkCount;
            LimitMaxError = limitMaxError;
            LimitMaxRelativeError = limitMaxRelativeError;
            LimitStandardError = limitStandardError;
            LimitStandardRelativeError = limitStandardRelativeError;
        }

        public TemperatureData()
        {
            Normalize = false;
            T_Pow = 0;
            CalibrationIndexes = [];
            Unit_t = "";
            T_Adc = [];
            T_Values = [];
            Range_t = [];
            Adc_Range_t = [];
            CheckCount = 0;
            LimitMaxError = 0;
            LimitMaxRelativeError = 0;
            LimitStandardError = 0;
            LimitStandardRelativeError = 0;
        }
    }
}
