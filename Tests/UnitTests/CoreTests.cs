using Core.Model;
using Core.Model.Data.Pressure;
using Core.Model.Data.Temperature;

namespace Tests.UnitTests
{
    public class NormalizerTests
    {
        [Fact]
        public void MapsRangeToMinusOnePlusOne()
        {
            var u = new PointsNormalizer(0, 160);
            var v = new PointsNormalizer(2700, 3900);

            Assert.Equal(-1.0, u.Normalize(0), 12);
            Assert.Equal(1.0, u.Normalize(160), 12);
            Assert.Equal(0.0, u.Normalize(80), 12);

            Assert.Equal(-1.0, v.Normalize(2700), 12);
            Assert.Equal(1.0, v.Normalize(3900), 12);
            Assert.Equal(0.0, v.Normalize(3300), 12);
        }

        [Fact]
        public void MapsRangeToRawToMinToMax()
        {
            var u = new PointsNormalizer(0, 160);
            var v = new PointsNormalizer(2700, 3900);

            Assert.Equal(0, u.ToRaw(-1), 12);
            Assert.Equal(160, u.ToRaw(1), 12);
            Assert.Equal(80, u.ToRaw(0), 12);

            Assert.Equal(2700, v.ToRaw(-1), 12);
            Assert.Equal(3900, v.ToRaw(1), 12);
            Assert.Equal(3300, v.ToRaw(0), 12);
        }

        [Fact]
        public void UsesRangeMidpointAsCenter()
        {
            var u = new PointsNormalizer(10, 30);
            var v = new PointsNormalizer(100, 500);

            Assert.Equal(20.0, u.Center, 12);
            Assert.Equal(10.0, u.Half, 12);
            Assert.Equal(300.0, v.Center, 12);
            Assert.Equal(200.0, v.Half, 12);
        }

        [Fact]
        public void ThrowsOnEmptyRange()
        {
            Assert.Throws<ArgumentException>(() => new PointsNormalizer(5, 5));
        }

        [Fact]
        public void ThrowsOnNotFinite()
        {
            Assert.Throws<ArgumentException>(() => new PointsNormalizer(double.NaN, 5));
            Assert.Throws<ArgumentException>(() => new PointsNormalizer(double.NegativeInfinity, 5));
        }

        [Fact]
        public void ThrowsOnOutOfValidateRange()
        {
            var u = new PointsNormalizer(10, 30);
            Assert.Throws<ArgumentOutOfRangeException>(() => u.Normalize(40));
            Assert.False(u.TryNormalize(40, out _));
        }

        [Fact]
        public void ThrowsOnOutOfValidateRangeForArray()
        {
            var u = new PointsNormalizer(10, 30);
            Assert.Throws<ArgumentOutOfRangeException>(() => u.Normalize([10, 20, 30, 40]));
            Assert.False(u.TryNormalize([10, 20, 30, 40], out _));
        }
    }

    public class PressureAccuracyClassTests
    {
        private static PressureData Create(
            double accuracyClass,
            double referenceAccuracyClass = 0,
            double accuracyMarginFactor = 0.8,
            double temperatureCoefficient = 0.002,
            double[]? range_p = null,
            double[]? adc_range_t = null)
        {
            return new PressureData(
                normalize: true,
                p_pow: 1,
                t_pow: 1,
                calibrationIndexes: [0],
                unit_p: "kPa",
                unit_t: "C",
                p_adc: [0],
                t_adc: [0],
                refer_p: [0],
                refer_t: [0],
                adc_range_p: [0, 160],
                adc_range_t: adc_range_t ?? [2700, 3900],
                range_p: range_p ?? [0, 1000],
                range_t: [0, 100],
                checkGrid: [100, 100],
                accuracyClass: accuracyClass,
                accuracyMarginFactor: accuracyMarginFactor,
                referenceAccuracyClass: referenceAccuracyClass,
                temperatureCoefficient: temperatureCoefficient);
        }

        [Fact]
        public void ComputesLimitsFromAccuracyClassWithReference()
        {
            // accuracyClass = 0.5, reference = 0.3  ->  y = sqrt(0.25 - 0.09) = 0.4
            // range_p = [0, 1000]                  ->  k = 10
            // accuracyMarginFactor = 0.8
            var data = Create(accuracyClass: 0.5, referenceAccuracyClass: 0.3);

            double y = Math.Sqrt(0.5 * 0.5 - 0.3 * 0.3);
            double k = (1000.0 - 0.0) / 100.0;

            Assert.Equal(0.8 * y * k, data.LimitMaxError, 12);            // 3.2
            Assert.Equal(y * 0.8, data.LimitMaxRelativeError, 12);    // 0.32
            Assert.Equal(data.LimitMaxError / 3, data.LimitStandardError, 12);
            Assert.Equal(data.LimitStandardError * 0.75, data.LimitStandardDeviation, 12);
            Assert.Equal(data.LimitStandardError * 0.5, data.LimitMeanError, 12);
        }

        [Fact]
        public void ReferenceAccuracyClassReducesTolerance()
        {
            var noRef = Create(accuracyClass: 0.5, referenceAccuracyClass: 0);
            var withRef = Create(accuracyClass: 0.5, referenceAccuracyClass: 0.3);

            // noRef: y = 0.5, withRef: y = 0.4  ->  отношение 0.4 / 0.5
            Assert.Equal(0.4 / 0.5, withRef.LimitMaxError / noRef.LimitMaxError, 12);
            Assert.Equal(0.4 / 0.5, withRef.LimitMaxRelativeError / noRef.LimitMaxRelativeError, 12);
            Assert.True(withRef.LimitMaxError < noRef.LimitMaxError);
        }

        [Fact]
        public void AccuracyMarginFactorScalesMaxError()
        {
            // accuracyClass = 1.0, reference = 0  ->  y = 1.0
            // range_p = [0, 1000]                 ->  k = 10
            var loose = Create(accuracyClass: 1.0, accuracyMarginFactor: 0.5);
            var tight = Create(accuracyClass: 1.0, accuracyMarginFactor: 0.9);

            Assert.Equal(0.5 * 1.0 * 10, loose.LimitMaxError, 12);  // 5.0
            Assert.Equal(0.9 * 1.0 * 10, tight.LimitMaxError, 12);  // 9.0

            // LimitMaxRelativeError НЕ зависит от k, только от y и marginFactor
            Assert.Equal(1.0 * 0.5, loose.LimitMaxRelativeError, 12);  // 0.5
            Assert.Equal(1.0 * 0.9, tight.LimitMaxRelativeError, 12);  // 0.9
        }

        [Fact]
        public void MaxRelativeErrorDoesNotDependOnPressureRange()
        {
            var narrow = Create(accuracyClass: 1.0, range_p: [0, 100]);
            var wide = Create(accuracyClass: 1.0, range_p: [0, 1000]);

            // LimitMaxRelativeError = y * marginFactor — от диапазона не зависит
            Assert.Equal(narrow.LimitMaxRelativeError, wide.LimitMaxRelativeError, 12);

            // А LimitMaxError масштабируется диапазоном (k = span/100)
            Assert.Equal(1.0 / 10.0, narrow.LimitMaxError / wide.LimitMaxError, 12);
        }

        [Fact]
        public void TemperatureCoefficientIsStoredFromConstructor()
        {
            var data = Create(accuracyClass: 1.0, temperatureCoefficient: 0.005);
            Assert.Equal(0.005, data.TemperatureCoefficient);

            var withDefault = Create(accuracyClass: 1.0);
            Assert.Equal(0.002, withDefault.TemperatureCoefficient);
        }

        [Fact]
        public void AllDerivedLimitsFollowMaxError()
        {
            // Инвариант связи между допусками — не зависит от входных чисел.
            var data = Create(accuracyClass: 0.4, referenceAccuracyClass: 0.1,
                              accuracyMarginFactor: 0.7, range_p: [0, 250]);

            Assert.Equal(data.LimitMaxError / 3, data.LimitStandardError, 12);
            Assert.Equal(data.LimitStandardError * 0.75, data.LimitStandardDeviation, 12);
            Assert.Equal(data.LimitStandardError * 0.5, data.LimitMeanError, 12);
        }
    }

    public class TemperatureAccuracyClassTests
    {
        private static TemperatureData Create(
            double accuracyClass,
            double referenceAccuracyClass = 0,
            double[]? range_t = null,
            double[]? adc_range_t = null)
        {
            return new TemperatureData(
                normalize: true,
                pow: 2,
                calibrationIndexes: [0],
                unit_t: "C",
                adc: [2700],
                values: [0],
                range_t: range_t ?? [0, 100],
                adc_range_t: adc_range_t ?? [2700, 3900],
                checkCount: 100,
                accuracyClass: accuracyClass,
                referenceAccuracyClass: referenceAccuracyClass);
        }

        [Fact]
        public void ComputesLimitsFromAccuracyClassWithReference()
        {
            // accuracyClass = 0.5, reference = 0.3  ->  y = 0.4
            // adc_range_t = [2700, 3900]            ->  k = 12
            var data = Create(accuracyClass: 0.5, referenceAccuracyClass: 0.3);

            double y = Math.Sqrt(0.5 * 0.5 - 0.3 * 0.3);
            double k = (3900.0 - 2700.0) / 100.0;

            Assert.Equal(0.8 * y * k, data.LimitMaxError, 12);            // 3.84
            Assert.Equal(y * 0.8, data.LimitMaxRelativeError, 12);    // 0.32
            Assert.Equal(data.LimitMaxError / 3, data.LimitStandardError, 12);
            Assert.Equal(data.LimitStandardError * 0.75, data.LimitStandardDeviation, 12);
            Assert.Equal(data.LimitStandardError * 0.5, data.LimitMeanError, 12);
        }

        [Fact]
        public void UsesAdcRangeNotValueRangeForMaxError()
        {
            // k = (adc_range_t[1] - adc_range_t[0]) / 100, а НЕ (range_t[1] - range_t[0]) / 100
            var data = Create(accuracyClass: 1.0);

            double y = 1.0;
            double k = (3900.0 - 2700.0) / 100.0; // 12

            Assert.Equal(0.8 * y * k, data.LimitMaxError, 12);            // 9.6, а не 0.8
            Assert.Equal(y * 0.8, data.LimitMaxRelativeError, 12);    // 0.8
        }

        [Fact]
        public void ValueRangeDoesNotAffectMaxError()
        {
            var narrow = Create(accuracyClass: 1.0, range_t: [0, 100]);
            var wide = Create(accuracyClass: 1.0, range_t: [0, 500]);

            Assert.Equal(narrow.LimitMaxError, wide.LimitMaxError, 12);
            Assert.Equal(narrow.LimitStandardError, wide.LimitStandardError, 12);
            Assert.Equal(narrow.LimitMaxRelativeError, wide.LimitMaxRelativeError, 12);
        }

        [Fact]
        public void ReferenceAccuracyClassReducesTolerance()
        {
            var noRef = Create(accuracyClass: 0.5, referenceAccuracyClass: 0);
            var withRef = Create(accuracyClass: 0.5, referenceAccuracyClass: 0.3);

            Assert.Equal(0.4 / 0.5, withRef.LimitMaxError / noRef.LimitMaxError, 12);
            Assert.Equal(0.4 / 0.5, withRef.LimitMaxRelativeError / noRef.LimitMaxRelativeError, 12);
        }

        [Fact]
        public void AllDerivedLimitsFollowMaxError()
        {
            var data = Create(accuracyClass: 0.4, referenceAccuracyClass: 0.1);

            Assert.Equal(data.LimitMaxError / 3, data.LimitStandardError, 12);
            Assert.Equal(data.LimitStandardError * 0.75, data.LimitStandardDeviation, 12);
            Assert.Equal(data.LimitStandardError * 0.5, data.LimitMeanError, 12);
        }
    }
}
