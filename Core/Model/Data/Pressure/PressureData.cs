namespace Core.Model.Data.Pressure
{
    public class PressureData
    {
        public bool Normalize { get; init; }
        public int P_Pow { get; init; }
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
        public string Unit_p { get; init; }
        public string Unit_t { get; init; }
        public double[] P_Adc
        {
            get;
            init
            {
                if (value.Length < 1)
                    throw new ArgumentException("Массив P_Adc должен содержать не менее 1 элемента.", nameof(P_Adc));
                field = value;
            }
        }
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
        public double[] P_Values
        {
            get;
            init
            {
                if (value.Length < 1)
                    throw new ArgumentException("Массив P_Values должен содержать не менее 1 элемента.", nameof(P_Values));
                field = value;
            }
        }
        public double[] T_Values
        {
            get;
            init
            {
                if (value.Length < 1)
                    throw new ArgumentException("Массив T_Values должен содержать не менее 1 элемента.", nameof(T_Values));
                field = value;
            }
        }
        public double[] Range_p
        {
            get;
            init
            {
                if (value.Length != 2)
                    throw new ArgumentException("Массив range должен содержать ровно 2 элемента.", nameof(Range_p));
                if (value[0] >= value[1])
                    throw new ArgumentException("Нижняя граница должна быть меньше верхней.", nameof(Range_p));
                field = value;
            }
        }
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
        public double[] Adc_Range_p
        {
            get;
            init
            {
                if (value.Length != 2)
                    throw new ArgumentException("Массив range должен содержать ровно 2 элемента.", nameof(Adc_Range_p));
                if (value[0] >= value[1])
                    throw new ArgumentException("Нижняя граница должна быть меньше верхней.", nameof(Adc_Range_p));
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
        public int[] CheckGrid
        {
            get;
            init
            {
                if (value.Length != 2)
                    throw new ArgumentException("Массив должен содержать ровно 2 элемента.", nameof(CheckGrid));
                if (value[0] <= 0 || value[1] <= 0)
                    throw new ArgumentException("Количество точек должно быть больше 0", nameof(CheckGrid));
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
        /// <summary>
        /// Коэффициент температурного дрейфа для расчёта порога погрешности на разных температурах
        /// </summary>
        public double TemperatureCoefficient { get; init; }
        public IEnumerable<double> Calibration_P_Adc => CalibrationIndexes.Select(index => P_Adc[index]);
        public IEnumerable<double> Calibration_T_Adc => CalibrationIndexes.Select(index => T_Adc[index]);
        public IEnumerable<double> Calibration_P_Values => CalibrationIndexes.Select(index => P_Values[index]);
        public int CalibrationCount => CalibrationIndexes.Length;
        public int TestCount => P_Values.Length;

        public double NormalRmsLimit
        {
            get
            {
                double sumSquares = 0.0;

                for (int i = 0; i < T_Values.Length; i++)
                {
                    double deltaT = Math.Abs(T_Values[i]);
                    double pointMaxLimit = LimitMaxRelativeError + (TemperatureCoefficient * deltaT);
                    sumSquares += pointMaxLimit * pointMaxLimit;
                }

                double rmsMaxLimit = Math.Sqrt(sumSquares / (T_Values.Length * 100));
                rmsMaxLimit *= (Range_p[1] - Range_p[0]); 
                return rmsMaxLimit / 3.0;
            }
        }

        public PressureData(
            bool normalize,
            int p_pow,
            int t_pow,
            int[] calibrationIndexes,
            string unit_p,
            string unit_t,
            double[] p_adc,
            double[] t_adc,
            double[] refer_p,
            double[] refer_t,
            double[]? adc_range_p,
            double[]? adc_range_t,
            double[] range_p,
            double[] range_t,
            int[]? checkGrid,
            double limitMaxError,
            double limitStandardError,
            double limitStandardDeviation,
            double limitMeanError,
            double limitMaxRelativeError,
            double temperatureCoefficient = 0.002)
        {
            Normalize = normalize;
            P_Pow = p_pow;
            T_Pow = t_pow;
            CalibrationIndexes = calibrationIndexes;
            Unit_p = unit_p;
            Unit_t = unit_t;
            P_Adc = p_adc;
            T_Adc = t_adc;
            P_Values = refer_p;
            T_Values = refer_t;
            Adc_Range_p = adc_range_p ?? [Calibration_P_Adc.Min() - 10, Calibration_P_Adc.Max() + 10];
            Adc_Range_t = adc_range_t ?? [Calibration_T_Adc.Min() - 10, Calibration_T_Adc.Max() + 10];
            Range_p = range_p;
            Range_t = range_t;
            CheckGrid = checkGrid ?? [100, 100];
            LimitMaxError = limitMaxError;
            LimitStandardError = limitStandardError;
            LimitStandardDeviation = limitStandardDeviation;
            LimitMeanError = limitMeanError;
            LimitMaxRelativeError = limitMaxRelativeError;
            TemperatureCoefficient = temperatureCoefficient;
        }

        public PressureData(
            bool normalize,
            int p_pow,
            int t_pow,
            int[] calibrationIndexes,
            string unit_p,
            string unit_t,
            double[] p_adc,
            double[] t_adc,
            double[] refer_p,
            double[] refer_t,
            double[]? adc_range_p,
            double[]? adc_range_t,
            double[] range_p,
            double[] range_t,
            int[]? checkGrid,
            double accuracyClass,
            double accuracyMarginFactor = 0.8,
            double referenceAccuracyClass = 0,
            double temperatureCoefficient = 0.002)
        {
            Normalize = normalize;
            P_Pow = p_pow;
            T_Pow = t_pow;
            CalibrationIndexes = calibrationIndexes;
            Unit_p = unit_p;
            Unit_t = unit_t;
            P_Adc = p_adc;
            T_Adc = t_adc;
            P_Values = refer_p;
            T_Values = refer_t;
            Adc_Range_p = adc_range_p ?? [Calibration_P_Adc.Min() - 10, Calibration_P_Adc.Max() + 10];
            Adc_Range_t = adc_range_t ?? [Calibration_T_Adc.Min() - 10, Calibration_T_Adc.Max() + 10];
            Range_p = range_p;
            Range_t = range_t;
            CheckGrid = checkGrid ?? [100, 100];
            double y = Math.Sqrt(accuracyClass * accuracyClass - referenceAccuracyClass * referenceAccuracyClass);
            double k = (range_p[1] - range_p[0]) / 100;
            LimitMaxError = accuracyMarginFactor * y * k;
            LimitStandardError = LimitMaxError / 3;
            LimitStandardDeviation = LimitStandardError * 0.75;
            LimitMeanError = LimitStandardError * 0.5;
            LimitMaxRelativeError = y * accuracyMarginFactor;
            TemperatureCoefficient = temperatureCoefficient;
        }

        public PressureData()
        {
            Normalize = false;
            P_Pow = 0;
            T_Pow = 0;
            CalibrationIndexes = [0, 1, 2, 3];
            Unit_p = "";
            Unit_t = "";
            P_Adc = [0, 1, 2, 3];
            T_Adc = [0, 1, 2, 3];
            P_Values = [0];
            T_Values = [0];
            Adc_Range_p = [0, 100];
            Adc_Range_t = [0, 100];
            Range_p = [0, 100];
            Range_t = [0, 100];
            CheckGrid = [100, 100];
            LimitMaxError = 0;
            LimitStandardError = 0;
            LimitStandardDeviation = 0;
            LimitMeanError = 0;
            LimitMaxRelativeError = 0;
        }
    }
}
