namespace Core.Model.Data.Temperature
{
    public class TemperatureData
    {
        public bool Normalize { get; init; }
        public int T_Pow { get; init; }
        public int[] CalibrationIndexes
        {
            get;
            init
            {
                if (value.Length < 1)
                    throw new ArgumentException("Массив CalibrationIndexes должен содержать не менее 1 элемента.", nameof(CalibrationIndexes));
                field = value;
            }
        }
        public string Unit_t { get; init; }
        public double[] T_Adc
        {
            get;
            init
            {
                if (value.Length < 1)
                    throw new ArgumentException("Массив T_Adc должен содержать не менее 1 элемента.", nameof(T_Adc));
                field = value;
            }
        }
        public double[] T_Values { get; init; }
        public double[] Range_t
        {
            get;
            init
            {
                if (value.Length != 2)
                    throw new ArgumentException("Массив range должен содержать ровно 2 элемента.", nameof(Range_t));
                if (value[0] >= value[1])
                    throw new ArgumentException("Нижняя граница должна быть меньше верхней.", nameof(Range_t));
                field = value;
            }
        }
        public double[] Adc_Range_t
        {
            get;
            init
            {
                if (value.Length != 2)
                    throw new ArgumentException("Массив range должен содержать ровно 2 элемента.", nameof(Adc_Range_t));
                if (value[0] >= value[1])
                    throw new ArgumentException("Нижняя граница должна быть меньше верхней.", nameof(Adc_Range_t));
                field = value;
            }
        }
        public int CheckCount
        {
            get;
            init
            {
                if (value <= 0)
                    throw new ArgumentException("Количество точек должно быть больше 0", nameof(CheckCount));
                field = value;
            }
        }
        /// <summary>
        /// Порог максимальной погрешности
        /// </summary>
        public double LimitMaxError { get; init; }
        /// <summary>
        /// Порог среднеквадратичной погрешности
        /// </summary>
        public double LimitStandardError { get; init; }
        /// <summary>
        /// Порог среднеквадратичного разброса погрешности
        /// </summary>
        public double LimitStandardDeviation { get; init; }
        /// <summary>
        /// Порог систематического сдвига
        /// </summary>
        public double LimitMeanError { get; init; }
        /// <summary>
        /// Порог максимальной приведённой погрешности в процентах
        /// </summary>
        public double LimitMaxRelativeError { get; init; }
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
            double[]? adc_range_t,
            double[] range_t,
            int? checkCount,
            double limitMaxError,
            double limitStandardError,
            double limitStandardDeviation,
            double limitMeanError,
            double limitMaxRelativeError)
        {
            Normalize = normalize;
            T_Pow = pow;
            CalibrationIndexes = calibrationIndexes;
            Unit_t = unit_t;
            T_Adc = adc;
            T_Values = values;
            Range_t = range_t;
            Adc_Range_t = adc_range_t ?? [Calibration_T_Adc.Min() - 10, Calibration_T_Adc.Max() + 10];
            CheckCount = checkCount ?? 100;
            LimitMaxError = limitMaxError;
            LimitStandardError = limitStandardError;
            LimitStandardDeviation = limitStandardDeviation;
            LimitMeanError = limitMeanError;
            LimitMaxRelativeError = limitMaxRelativeError;
        }

        public TemperatureData(
            bool normalize,
            int pow,
            int[] calibrationIndexes,
            string unit_t,
            double[] adc,
            double[] values,
            double[]? adc_range_t,
            double[] range_t,
            int? checkCount,
            double accuracyClass,
            double accuracyMarginFactor = 0.8,
            double referenceAccuracyClass = 0)
        {
            Normalize = normalize;
            T_Pow = pow;
            CalibrationIndexes = calibrationIndexes;
            Unit_t = unit_t;
            T_Adc = adc;
            T_Values = values;
            Range_t = range_t;
            Adc_Range_t = adc_range_t ?? [Calibration_T_Adc.Min() - 10, Calibration_T_Adc.Max() + 10];
            CheckCount = checkCount ?? 100;
            double y = Math.Sqrt(accuracyClass * accuracyClass - referenceAccuracyClass * referenceAccuracyClass);
            double k = (range_t[1] - range_t[0]) / 100;
            LimitMaxError = accuracyMarginFactor * y * k;
            LimitStandardError = LimitMaxError / 3;
            LimitStandardDeviation = LimitStandardError * 0.75;
            LimitMeanError = LimitStandardError * 0.5;
            LimitMaxRelativeError = y * accuracyMarginFactor;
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
            LimitStandardError = 0;
            LimitStandardDeviation = 0;
            LimitMeanError = 0;
            LimitMaxRelativeError = 0;
        }
    }
}
