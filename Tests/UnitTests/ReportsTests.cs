using Core;
using Core.Model;
using Core.Model.Data.Pressure;
using Core.Model.Data.Temperature;
using Core.Model.Exceptions;
using Core.Model.Reports;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.Metrics;
using System.Text;

namespace Tests.UnitTests
{
    public readonly record struct PressMeasurement(
        bool IsCalib,
        double AdcP,
        double AdcT,
        double Reference);

    public class PressureFitTests
    {
        private static readonly PointsNormalizer U = new(0, 160);
        private static readonly PointsNormalizer V = new(2700, 3900);

        private static double[,] Fit(List<PressMeasurement> points, int pow_p, int pow_t)
        {
            var calibPoints = points.Where(p => p.IsCalib).ToList();
            int count = calibPoints.Count;

            double[] p_adc = new double[count];
            double[] t_adc = new double[count];
            double[] p_ref = new double[count];

            for (int i = 0; i < count; i++)
            {
                p_adc[i] = calibPoints[i].AdcP;
                t_adc[i] = calibPoints[i].AdcT;
                p_ref[i] = calibPoints[i].Reference;
            }

            return MathTool.Polyfit2(1, 1, p_adc, t_adc, p_ref);
        }

        private static FitReport Report(double[,] A, List<PressMeasurement> points)
        {
            var calibPoints = points.Where(p => p.IsCalib).ToList();
            int count = calibPoints.Count;

            double[] p_adc = new double[count];
            double[] t_adc = new double[count];

            for (int i = 0; i < count; i++)
            {
                p_adc[i] = calibPoints[i].AdcP;
                t_adc[i] = calibPoints[i].AdcT;
            }

            return new FitReport(p_adc, t_adc, A);
        }

        private static FitReport Report(List<PressMeasurement> points, int pow_p, int pow_t)
        {
            var calibPoints = points.Where(p => p.IsCalib).ToList();
            int count = calibPoints.Count;

            double[] p_adc = new double[count];
            double[] t_adc = new double[count];
            double[] p_ref = new double[count];

            for (int i = 0; i < count; i++)
            {
                p_adc[i] = calibPoints[i].AdcP;
                t_adc[i] = calibPoints[i].AdcT;
                p_ref[i] = calibPoints[i].Reference;
            }

            double[,] A = MathTool.Polyfit2(1, 1, p_adc, t_adc, p_ref);

            return new FitReport(p_adc, t_adc, A);
        }

        [Fact]
        public void RecoversCrossTermModel()
        {
            var points = new List<PressMeasurement>();
            for (int i = 0; i <= 4; i++)
            {
                for (int j = 0; j <= 4; j++)
                {
                    double adcP = i * 40.0;
                    double adcT = 2700.0 + j * 300.0;
                    double u = U.Normalize(adcP);
                    double v = V.Normalize(adcT);
                    points.Add(new PressMeasurement(true, u, v, 100 + 50 * u + 20 * v + 10 * u * v));
                }
            }

            double[,] A = Fit(points, 1, 1);

            FitReport fit = Report(A, points);

            Assert.Equal(100.0, A[0, 0], 8);
            Assert.Equal(50.0, A[1, 0], 8);
            Assert.Equal(20.0, A[0, 1], 8);
            Assert.Equal(10.0, A[1, 1], 8);
            Assert.Equal(4, fit.Rank);
            Assert.Equal(4, fit.Coefficients);
            Assert.Equal(25, fit.CalibrationPoints);
        }

        [Fact]
        public void ReportsHighConditionNumberForRawBasis()
        {
            // Сырые сигналы АЦП: обусловленность катастрофическая.
            var rawPoints = new List<PressMeasurement>();
            var calibPoints = new List<PressMeasurement>();
            for (int i = 0; i <= 4; i++)
            {
                for (int j = 0; j <= 4; j++)
                {
                    double adcP = i * 40.0;
                    double adcT = 2700.0 + j * 300.0;
                    rawPoints.Add(new PressMeasurement(true, adcP, adcT, 6.25 * adcP));
                    calibPoints.Add(new PressMeasurement(true, U.Normalize(adcP), V.Normalize(adcT), 6.25 * adcP));
                }
            }

            FitReport raw = Report(rawPoints, 2, 2);
            FitReport normalized = Report(calibPoints, 2, 2);

            Assert.True(raw.ConditionNumber > 1e5);
            Assert.True(normalized.ConditionNumber < 1e3);
        }

        [Fact]
        public void ThrowsWhenTooFewPoints()
        {
            var points = new List<PressMeasurement> { new(true, 1, 2700, 5) };

            Assert.Throws<DataErrorException>(
                () => Report(points, 3, 2));
        }

        [Fact]
        public void ThrowsOnEmptyPointSet()
        {
            Assert.Throws<DataErrorException>(
                () => MathTool.Polyfit2(1, 1, [], [], []));
        }
    }

    public class TemperatureFitTests
    {
        private static readonly PointsNormalizer T = new(2700, 3900);

        public static TemperatureData Create(
            double[] adc,
            double[] values,
            int[]? calibrationIndexes = null,
            bool normalize = true,
            int pow = 2,
            double[]? range = null,
            double[]? adcRange = null,
            double limitMaxError = 1.0,
            double limitMaxRelativeError = 0.1,
            double limitStandardError = 1.0,
            double limitStandardRelativeError = 0.1)
        {
            calibrationIndexes ??= Enumerable.Range(0, adc.Length).ToArray();

            return new TemperatureData(
                normalize,
                pow,
                calibrationIndexes,
                "C",
                adc,
                values,
                range ?? [0, 100],
                adcRange ?? [2700, 3900],
                limitMaxError,
                limitMaxRelativeError,
                limitStandardError,
                limitStandardRelativeError);
        }

        [Fact]
        public void Polyfit1RecoversPolynomial()
        {
            double[] adc = [2700, 3000, 3300, 3600, 3900];
            double[] u = adc.Select(x => T.Normalize(x)).ToArray();
            double[] reference = u.Select(x => 20.0 + 3.0 * x + 0.5 * x * x).ToArray();

            double[] coefficients = MathTool.Polyfit1(2, u, reference);

            Assert.Equal(20.0, coefficients[0], 8);
            Assert.Equal(3.0, coefficients[1], 8);
            Assert.Equal(0.5, coefficients[2], 8);
        }

        [Fact]
        public void CalibrateTemperatureRecoversPolynomial()
        {
            double[] adc = [2700, 3000, 3300, 3600, 3900];
            double[] u = adc.Select(x => T.Normalize(x)).ToArray();
            double[] reference = u.Select(x => 20.0 + 3.0 * x + 0.5 * x * x).ToArray();

            var data = Create(
                adc,
                reference,
                normalize: true,
                pow: 2);

            var result = Calibrator.CalibrateTemperature(data);

            Assert.Equal(20.0, result.Coefficients[0], 8);
            Assert.Equal(3.0, result.Coefficients[1], 8);
            Assert.Equal(0.5, result.Coefficients[2], 8);

            Assert.All(result.DT, d => Assert.Equal(0.0, d, 8));
        }
    }

    public class PressureMetrologyTests
    {

        [Fact]
        public void ComputesErrorsAndPercentFromSpan()
        {
            // P(u) = 0.5u; при adc_p = 160 (u = 1) P = 0.5
            var poly = new[,] { { 0.0 }, { 0.5 } };

            var p = MathTool.Calculate(poly, 1, 1);
            var dp = MathTool.Difference([p], [0]);
            var ep = MathTool.Quotient(dp, 1000);
            var error = new Errors([0], dp, ep);

            Assert.Equal(0.5, error.CalibrationMaxError, 12);
            Assert.Equal(0.5, error.CalibrationStandardError, 12);
            Assert.Equal(0.0005, error.CalibrationMaxRelativeError, 12);   // 0.5 / 1000 * 100
            Assert.Equal(0.0005, error.CalibrationStandardRelativeError, 12);
        }

        [Fact]
        public void ZeroErrorGivesZeroMetrics()
        {
            var poly = new[,] { { 42.0 } };
            var points = new[] { new PressMeasurement(true, 80, 3300, 42.0) };

            var p = MathTool.Calculate(poly, 160, 3300);
            var dp = MathTool.Difference([42], [p]);
            var ep = MathTool.Quotient(dp, 1000);
            var error = new Errors([0], dp, ep);

            Assert.Equal(0.0, error.CalibrationMaxError);
            Assert.Equal(0.0, error.CalibrationStandardError);
        }

        [Fact]
        public void ThrowsOnEmptyErrors()
        {
            Assert.Throws<ArgumentException>(() => new Errors([], [1], [1]));
            Assert.Throws<ArgumentException>(() => new Errors([0], [], [1]));
            Assert.Throws<ArgumentException>(() => new Errors([0], [1], []));
        }
    }

    public class TemperatureMetrologyTests
    {
        [Fact]
        public void ComputesErrorsAndPercentFromSpan()
        {
            // T(u) = 0.5u; при u = 1 T = 0.5
            double[] poly = [0.0, 0.5];

            double p = MathTool.Calculate(poly, [1.0])[0];
            double[] dp = MathTool.Difference([p], [0]);
            double[] ep = MathTool.Quotient(dp, 1000);

            var error = new Errors([0], dp, ep);

            Assert.Equal(0.5, error.CalibrationMaxError, 12);
            Assert.Equal(0.5, error.CalibrationStandardError, 12);
            Assert.Equal(0.0005, error.CalibrationMaxRelativeError, 12);
            Assert.Equal(0.0005, error.CalibrationStandardRelativeError, 12);
        }

        [Fact]
        public void ZeroErrorGivesZeroMetrics()
        {
            double[] poly = [42.0];

            double p = MathTool.Calculate(poly, [3300.0])[0];
            double[] dp = MathTool.Difference([42.0], [p]);
            double[] ep = MathTool.Quotient(dp, 1000);

            var error = new Errors([0], dp, ep);

            Assert.Equal(0.0, error.CalibrationMaxError);
            Assert.Equal(0.0, error.CalibrationStandardError);
        }

        [Fact]
        public void ThrowsOnEmptyErrors()
        {
            Assert.Throws<ArgumentException>(() => new Errors([], [1], [1]));
            Assert.Throws<ArgumentException>(() => new Errors([0], [], [1]));
            Assert.Throws<ArgumentException>(() => new Errors([0], [1], []));
        }
    }


    public class PressureMonotonicityTests
    {

        [Fact]
        public void DetectsMonotonicPolynomial()
        {
            var poly = new[,] { { 0.0 }, { 500.0 } };
            var result = new PressureMonotonicityReport(poly, null, null, 100, 100);

            Assert.Equal(MonotonicityVerdict.Ok, result.Verdict);
            Assert.Equal(0, result.ViolationsCount);
            Assert.Equal(500.0, result.MinAbsG, 9);
            Assert.Equal(500.0, result.MeanAbsG, 9);
        }

        [Fact]
        public void DetectsNonMonotonicPolynomial()
        {
            // P(u) = 3u - 2u^2: производная 3 - 4u меняет знак при u = 0.75
            var poly = new[,] {
                { 0.0 },
                { 3.0 },
                { -2.0 }
            };

            var result = new PressureMonotonicityReport(poly, null, null,  100, 100);

            Assert.Equal(MonotonicityVerdict.Violated, result.Verdict);
            Assert.True(result.ViolationsCount > 0);
        }

        [Fact]
        public void DetectsWeakMarginWhenDerivativeNearlyZero()
        {
            // g = 500 - 495u: на u = 1 производная равна 5 при среднем ~500,
            // то есть запас 1% — ниже порога 2%. Знак при этом не меняется.
            var poly = new[,]
            {
                { 0.0 },
                { 500.0 },
                { -247.5 }
            };

            var result = new PressureMonotonicityReport(poly, null, null,  100, 100);

            Assert.Equal(MonotonicityVerdict.WeakMargin, result.Verdict);
            Assert.Equal(0, result.ViolationsCount);
        }

        [Fact]
        public void WeakMarginThresholdFollowsMean()
        {
            var poly = new[,]
            {
                { 0.0 },
                { 500.0 },
                { -247.5 }
            };

            // Строгий порог 0.1% — запас 1% его проходит.
            Assert.Equal(
                MonotonicityVerdict.Ok,
                new PressureMonotonicityReport(poly, null, null, 100, 100, deltaFraction: 0.001).Verdict);

            // Строгий порог 5% — запас 1% не проходит.
            Assert.Equal(
                MonotonicityVerdict.WeakMargin,
                new PressureMonotonicityReport(poly, null, null, 100, 100, deltaFraction: 0.05).Verdict);
        }

        [Fact]
        public void ExplicitMarginOverridesFraction()
        {
            var poly = new[,]
            {
                { 0.0 },
                { 500.0 },
                { -247.5 }
            };

            Assert.Equal(
                MonotonicityVerdict.Ok,
                new PressureMonotonicityReport(poly, null, null, 100, 100, delta: 2).Verdict);   // min|g| = 5 > 2
            Assert.Equal(
                MonotonicityVerdict.WeakMargin,
                new PressureMonotonicityReport(poly, null, null, 100, 100, delta: 6).Verdict);   // min|g| = 5 > 2
        }

        [Fact]
        public void GridIncludesBothEnds()
        {
            var poly = new[,]
            {
                { 0.0 },
                { 10.0 }
            };

            var result = new PressureMonotonicityReport(poly, null, null, 5, 5);

            Assert.Equal(5, result.Nu);
            Assert.Equal(5, result.Nv);
            Assert.Equal(MonotonicityVerdict.Ok, result.Verdict);
        }

        [Fact]
        public void RejectsDegenerateGrid()
        {
            var poly = new[,]
            {
                { 1.0 }
            };

            Assert.Throws<DataErrorException>(
                () => new PressureMonotonicityReport(poly, null, null, 1, 100));
            Assert.Throws<DataErrorException>(
                () => new PressureMonotonicityReport(poly, null, null, 100, 1));
        }

        [Fact]
        public void RejectsIncorrectRange()
        {
            var poly = new[,]
            {
                { 1.0 }
            };

            Assert.Throws<ArgumentException>(
                () => new PressureMonotonicityReport(poly, [1, 0], null));
            Assert.Throws<ArgumentException>(
                () => new PressureMonotonicityReport(poly, null, [1, 0]));
            Assert.Throws<ArgumentException>(
                () => new PressureMonotonicityReport(poly, [0], null));
            Assert.Throws<ArgumentException>(
                () => new PressureMonotonicityReport(poly, null, [1, 2, 3]));
        }

        [Fact]
        public void RejectsNoCoefficients()
        {
            var poly = new double[0,0];

            var result = new PressureMonotonicityReport(poly);

            Assert.Equal(MonotonicityVerdict.Violated, result.Verdict);
            Assert.Equal(0, result.Sign);
            Assert.Equal(0, result.MinAbsG);
        }
    }

    public class TemperatureMonotonicityTests
    {
        [Fact]
        public void DetectsMonotonicPolynomial()
        {
            double[] poly = [0.0, 500.0];

            var result = new TemperatureMonotonicityReport(poly, null, 100);

            Assert.Equal(MonotonicityVerdict.Ok, result.Verdict);
            Assert.Equal(0, result.ViolationsCount);
            Assert.Equal(500.0, result.MinAbsG, 9);
            Assert.Equal(500.0, result.MeanAbsG, 9);
        }

        [Fact]
        public void DetectsNonMonotonicPolynomial()
        {
            // T(t) = 3t - 2t^2: производная 3 - 4t меняет знак при t = 0.75
            double[] poly = [0.0, 3.0, -2.0];

            var result = new TemperatureMonotonicityReport(poly, null, 100);

            Assert.Equal(MonotonicityVerdict.Violated, result.Verdict);
            Assert.True(result.ViolationsCount > 0);
        }

        [Fact]
        public void DetectsWeakMarginWhenDerivativeNearlyZero()
        {
            // g = 500 - 495t: на t = 1 производная равна 5 при среднем ~500,
            // то есть запас 1% — ниже порога 2%. Знак при этом не меняется.
            double[] poly = [0.0, 500.0, -247.5];

            var result = new TemperatureMonotonicityReport(poly, null, 100);

            Assert.Equal(MonotonicityVerdict.WeakMargin, result.Verdict);
            Assert.Equal(0, result.ViolationsCount);
        }

        [Fact]
        public void WeakMarginThresholdFollowsMean()
        {
            double[] poly = [0.0, 500.0, -247.5];

            // Строгий порог 0.1% — запас 1% его проходит.
            Assert.Equal(
                MonotonicityVerdict.Ok,
                new TemperatureMonotonicityReport(
                    poly,
                    null,
                    100,
                    deltaFraction: 0.001).Verdict);

            // Строгий порог 5% — запас 1% не проходит.
            Assert.Equal(
                MonotonicityVerdict.WeakMargin,
                new TemperatureMonotonicityReport(
                    poly,
                    null,
                    100,
                    deltaFraction: 0.05).Verdict);
        }

        [Fact]
        public void ExplicitMarginOverridesFraction()
        {
            double[] poly = [0.0, 500.0, -247.5];

            Assert.Equal(
                MonotonicityVerdict.Ok,
                new TemperatureMonotonicityReport(poly, null, 100, delta: 2).Verdict); // min|g| = 5 > 2

            Assert.Equal(
                MonotonicityVerdict.WeakMargin,
                new TemperatureMonotonicityReport(poly, null, 100, delta: 6).Verdict); // min|g| = 5 < 6
        }

        [Fact]
        public void GridIncludesBothEnds()
        {
            double[] poly = [0.0, 10.0];

            var result = new TemperatureMonotonicityReport(poly, null, 5);

            Assert.Equal(5, result.Nt);
            Assert.Equal(MonotonicityVerdict.Ok, result.Verdict);
        }

        [Fact]
        public void RejectsDegenerateGrid()
        {
            double[] poly = [1.0];

            Assert.Throws<DataErrorException>(
                () => new TemperatureMonotonicityReport(poly, null, 1));
        }

        [Fact]
        public void RejectsIncorrectRange()
        {
            double[] poly = [1.0];

            Assert.Throws<ArgumentException>(
                () => new TemperatureMonotonicityReport(poly, [1, 0]));

            Assert.Throws<ArgumentException>(
                () => new TemperatureMonotonicityReport(poly, [0]));

            Assert.Throws<ArgumentException>(
                () => new TemperatureMonotonicityReport(poly, [1, 2, 3]));
        }

        [Fact]
        public void RejectsNoCoefficients()
        {
            double[] poly = [];

            var result = new TemperatureMonotonicityReport(poly);

            Assert.Equal(MonotonicityVerdict.Violated, result.Verdict);
            Assert.Equal(0, result.Sign);
            Assert.Equal(0, result.MinAbsG);
        }
    }    

    public class PressureValidatorTests
    {
        [Fact]
        public void CheckSuccessfulValidation()
        {
            var poly = new[,]
            {
                { 0.0 },
                { 500.0 },
                { -247.5 }
            };

            var data = new PressureData() { 
                Normalize = true,
                LimitMaxError = 1.0,
                LimitStandardError = 1.0,
                LimitMaxRelativeError = 0.1,
                LimitStandardRelativeError = 0.1
            };

            var metrics = new Errors([0, 1, 2, 3], [1, 1, 1, 0], [0, 0.001, 0.001, 0]);
            var result = new PressureCalibrationResult()
            {
                FitReport = new FitReport() { ConditionNumber = 1000, Rank = 25 },
                Coefficients = poly,
                Errors = metrics
            };

            var verdict = PressureValidator.CheckMathError(data, result, out string error);

            Assert.True(verdict);
            Assert.Equal("Ошибок нет", error);

            verdict = PressureValidator.CheckTestError(data, result, out error);

            Assert.True(verdict);
            Assert.Equal("Ошибок нет", error);

            verdict = PressureValidator.CheckCalibrationError(data, result, out error);

            Assert.True(verdict);
            Assert.Equal("Ошибок нет", error);
        }

        [Fact]
        public void RejectsIllConditionedMatrix()
        {
            var poly = new[,]
            {
                { 0.0 },
                { 500.0 },
                { -247.5 }
            };

            var data = new PressureData() { Normalize = true };
            var result = new PressureCalibrationResult()
            {
                FitReport = new FitReport() { ConditionNumber = 1000000, Rank = 25 },
                Coefficients = poly
            };

            var verdict = PressureValidator.CheckMathError(data, result, out string error);

            Assert.False(verdict);
            Assert.Equal("Число обусловленности больше 10^5, решение нестабильное", error);
        }

        [Fact]
        public void RejectsRankDeficientMatrix()
        {
            var poly = new[,]
            {
                { 0.0 },
                { 500.0 }
            };

            var data = new PressureData() { Normalize = true };
            var result = new PressureCalibrationResult()
            {
                FitReport = new FitReport() { ConditionNumber = 1000000, Rank = 1 },
                Coefficients = poly
            };

            var verdict = PressureValidator.CheckMathError(data, result, out string error);

            Assert.False(verdict);
            Assert.Contains($"rank(H)={result.FitReport.Rank} < {result.Coefficients.Length}: матрица вырождена", error);
        }

        [Fact]
        public void RejectsMonotonicity()
        {
            var poly = new[,]
            {
                { 0.0 },
                { 500.0 }
            };

            var data = new PressureData() { Normalize = true };
            var result = new PressureCalibrationResult()
            {
                FitReport = new FitReport() { ConditionNumber = 10000, Rank = 10 },
                MonotonicityReport = new() { Verdict = MonotonicityVerdict.Violated },
                Coefficients = poly
            };

            var verdict = PressureValidator.CheckMathError(data, result, out string error);

            Assert.False(verdict);
            Assert.Equal("Нарушение монотонности", error);

            result = new PressureCalibrationResult()
            {
                FitReport = new FitReport() { ConditionNumber = 10000, Rank = 10 },
                MonotonicityReport = new() { Verdict = MonotonicityVerdict.WeakMargin },
                Coefficients = poly
            };

            verdict = PressureValidator.CheckMathError(data, result, out error);

            Assert.False(verdict);
            Assert.Equal("Малый запас по монотонности", error);
        }

        [Fact]
        public void ReportsEveryExceededLimit()
        {
            var parameters = new PressureData
            {
                LimitMaxError = 1.0,
                LimitStandardError = 1.0,
                LimitMaxRelativeError = 0.1,
                LimitStandardRelativeError = 0.1
            };
            var metrics = new Errors([0, 1, 2, 3], [0, 1, 2, 3], [0, 1, 2, 3]);

            var result = new PressureCalibrationResult()
            {
                Errors = metrics
            };


            var verdict = PressureValidator.CheckTestError(parameters, result, out string error);

            Assert.False(verdict);
            Assert.Contains("Максимальная погрешность больше допустимой", error);
            Assert.Contains("Среднеквадратичная погрешность больше допустимой", error);
            Assert.Contains("Максимальная приведённая погрешность больше допустимой", error);
            Assert.Contains("Среднеквадратичная приведённая погрешность больше допустимой", error);

            verdict = PressureValidator.CheckCalibrationError(parameters, result, out error);

            Assert.False(verdict);
            Assert.Contains("Максимальная погрешность больше допустимой", error);
            Assert.Contains("Среднеквадратичная погрешность больше допустимой", error);
            Assert.Contains("Максимальная приведённая погрешность больше допустимой", error);
            Assert.Contains("Среднеквадратичная приведённая погрешность больше допустимой", error);
        }
    }

    public class TemperatureValidatorTests
    {
        private static TemperatureCalibrationResult Result(
            Errors errors,
            TemperatureMonotonicityReport? monotonicityReport = null)
        {
            return new TemperatureCalibrationResult(
                [0.0, 500.0],
                [],
                [],
                [],
                new PointsNormalizer(0, 1),
                monotonicityReport ?? new TemperatureMonotonicityReport([0.0, 500.0]),
                errors);
        }

        public static TemperatureData Create(
            double[] adc,
            double[] values,
            int[]? calibrationIndexes = null,
            bool normalize = true,
            int pow = 2,
            double[]? range = null,
            double[]? adcRange = null,
            double limitMaxError = 1.0,
            double limitMaxRelativeError = 0.1,
            double limitStandardError = 1.0,
            double limitStandardRelativeError = 0.1)
        {
            calibrationIndexes ??= Enumerable.Range(0, adc.Length).ToArray();

            return new TemperatureData(
                normalize,
                pow,
                calibrationIndexes,
                "C",
                adc,
                values,
                range ?? [0, 100],
                adcRange ?? [2700, 3900],
                limitMaxError,
                limitMaxRelativeError,
                limitStandardError,
                limitStandardRelativeError);
        }

        [Fact]
        public void CheckSuccessfulValidation()
        {
            var data = Create(
                [2700.0],
                [0.0],
                normalize: true,
                limitMaxError: 1.0,
                limitStandardError: 1.0,
                limitMaxRelativeError: 0.1,
                limitStandardRelativeError: 0.1);

            var metrics = new Errors(
                [0, 1, 2, 3],
                [1, 1, 1, 0],
                [0, 0.001, 0.001, 0]);

            var result = Result(metrics);

            var verdict = TemperatureValidator.CheckMathError(data, result, out string error);

            Assert.True(verdict);
            Assert.Equal("Ошибок нет", error);

            verdict = TemperatureValidator.CheckTestError(data, result, out error);

            Assert.True(verdict);
            Assert.Equal("Ошибок нет", error);

            verdict = TemperatureValidator.CheckCalibrationError(data, result, out error);

            Assert.True(verdict);
            Assert.Equal("Ошибок нет", error);
        }

        [Fact]
        public void RejectsMonotonicity()
        {
            var data = Create(
                [2700.0],
                [0.0],
                normalize: true);

            var violated = new TemperatureMonotonicityReport([0.0, 3.0, -2.0]);
            var result = Result(
                new Errors([0], [0], [0]),
                violated);

            var verdict = TemperatureValidator.CheckMathError(data, result, out string error);

            Assert.False(verdict);
            Assert.Equal("Нарушение монотонности", error);

            var weakMargin = new TemperatureMonotonicityReport([0.0, 500.0, -247.5]);
            result = Result(
                new Errors([0], [0], [0]),
                weakMargin);

            verdict = TemperatureValidator.CheckMathError(data, result, out error);

            Assert.False(verdict);
            Assert.Equal("Малый запас по монотонности", error);
        }

        [Fact]
        public void ReportsEveryExceededLimit()
        {
            var parameters = Create(
                [2700.0],
                [0.0],
                normalize: true,
                limitMaxError: 1.0,
                limitStandardError: 1.0,
                limitMaxRelativeError: 0.1,
                limitStandardRelativeError: 0.1);

            var metrics = new Errors(
                [0, 1, 2, 3],
                [0, 1, 2, 3],
                [0, 1, 2, 3]);

            var result = Result(metrics);

            var verdict = TemperatureValidator.CheckTestError(parameters, result, out string error);

            Assert.False(verdict);
            Assert.Contains("Максимальная погрешность больше допустимой", error);
            Assert.Contains("Среднеквадратичная погрешность больше допустимой", error);
            Assert.Contains("Максимальная приведённая погрешность больше допустимой", error);
            Assert.Contains("Среднеквадратичная приведённая погрешность больше допустимой", error);

            verdict = TemperatureValidator.CheckCalibrationError(parameters, result, out error);

            Assert.False(verdict);
            Assert.Contains("Максимальная погрешность больше допустимой", error);
            Assert.Contains("Среднеквадратичная погрешность больше допустимой", error);
            Assert.Contains("Максимальная приведённая погрешность больше допустимой", error);
            Assert.Contains("Среднеквадратичная приведённая погрешность больше допустимой", error);
        }
    }

    public class CalibrationRecommendationTests
    {
        private static readonly PointsNormalizer U = new(0, 160);
        private static readonly PointsNormalizer V = new(2700, 3900);

        /// <summary>
        /// Набор с разрывом по температуре: уровни 2800, 3300 и 3800,
        /// между первым и вторым — большой разрыв.
        /// </summary>
        private static PressureData GappedData(double noise = 0.0)
        {
            var random = new Random(7);
            double[] adc_p = new double[30];
            double[] adc_t = new double[30];
            double[] ref_p = new double[30];
            int[] indexes = new int[18];
            int indexer = 0;

            foreach (double adcT in new[] { 2900.0, 3300.0, 3700.0 })
            {
                for (int i = 0; i <= 5; i++)
                {
                    double adcP = i * 32.0;
                    double u = U.Normalize(adcP);
                    double v = V.Normalize(adcT);
                    double target = 500 * u + 300 * u * u + 40 * v
                                    + (noise == 0 ? 0 : (random.NextDouble() - 0.5) * noise);
                    adc_p[indexer] = adcP;
                    adc_t[indexer] = adcT;
                    ref_p[indexer] = target;
                    indexes[indexer] = indexer;
                    indexer++;
                }
            }

            // Контрольные точки в промежуточных температурах.
            foreach (double adcT in new[] { 3050.0, 3550.0 })
            {
                for (int i = 0; i <= 5; i++)
                {
                    double adcP = i * 32.0;
                    double u = U.Normalize(adcP);
                    double v = V.Normalize(adcT);
                    double target = 500 * u + 300 * u * u + 40 * v;
                    adc_p[indexer] = adcP;
                    adc_t[indexer] = adcT;
                    ref_p[indexer] = target;
                    indexer++;
                }
            }

            return new PressureData(
                true,
                2, 1,
                indexes,
                "", "",
                adc_p,
                adc_t,
                ref_p,
                [0, 160],
                [2700, 3900],
                [0, 1000],
                [0, 100],
                0, 0, 0, 0
            );

        }

        [Fact]
        public void DetectsCoverageGap()
        {
            var data = GappedData();
            var result = Calibrator.CalibratePressure(data);
            var recomendation = Recommendations.Create(data, result);

            Assert.NotNull(recomendation);
            Assert.True(recomendation.CoverageGaps.Count >= 1);
            Assert.Equal(3, recomendation.TemperatureLevels);
        }

        [Fact]
        public void DetectsUncoveredEdges()
        {
            var data = GappedData();
            var result = Calibrator.CalibratePressure(data);
            var recomendation = Recommendations.Create(data, result);

            Assert.NotNull(recomendation);
            // Диапазон АЦП 2700..3900, калибровка 2800..3800 — оба края не покрыты.
            Assert.Equal(2, recomendation.CoverageEdges.Count);
        }

        [Fact]
        public void BuildsReadableTextAdvice()
        {
            var data = GappedData();
            var result = Calibrator.CalibratePressure(data);
            var recomendation = Recommendations.Create(data, result);

            Assert.NotNull(recomendation);
            Assert.False(string.IsNullOrWhiteSpace(recomendation.PointsAdvice));
            Assert.False(string.IsNullOrWhiteSpace(recomendation.DegreeAdvice));
            Assert.Contains("добавить", recomendation.PointsAdvice);
            Assert.Contains("Степени:", recomendation.DegreeAdvice);
        }

        [Fact]
        public void DegreeTableCoversNeighborhood()
        {
            var data = GappedData();
            var result = Calibrator.CalibratePressure(data);
            var recomendation = Recommendations.Create(data, result);

            Assert.NotNull(recomendation);
            Assert.NotEmpty(recomendation.DegreeTable);

            // Все проверенные варианты должны иметь ошибки в разумных пределах.
            Assert.All(recomendation.DegreeTable, probe =>
            {
                Assert.True(probe.Ppow >= 1);
                Assert.True(probe.Tpow >= 0);
                Assert.True(probe.CalibrationError >= 0);
                Assert.True(probe.ControlError >= 0);
            });
        }

        [Fact]
        public void AdvisedDegreeIsInTable()
        {
            var data = GappedData(noise: 3);
            var result = Calibrator.CalibratePressure(data);
            var recomendation = Recommendations.Create(data, result);

            Assert.NotNull(recomendation);

            Assert.Contains(recomendation.DegreeTable,
                probe => probe.Ppow == recomendation.PpowAdvised && probe.Tpow == recomendation.TpowAdvised);
        }

        [Fact]
        public void SimpleDegreePreferredOverComplexWhenErrorSimilar()
        {
            // Модель строго квадратична по u и линейна по v:
            // лишние степени не должны рекомендоваться.
            var data = GappedData(noise: 2);
            var result = Calibrator.CalibratePressure(data);
            var recomendation = Recommendations.Create(data, result);

            Assert.True(recomendation.PpowAdvised <= 3);
            Assert.True(recomendation.TpowAdvised <= 2);
        }

        [Fact]
        public void UniformCoverageReportsNoGaps()
        {
            // Пять равномерных температурных уровней, диапазон соответствует АЦП.
            double[] adc_p = new double[30];
            double[] adc_t = new double[30];
            double[] ref_p = new double[30];
            int[] indexes = new int[30];
            int indexer = 0;

            foreach (double adcT in new[] { 2700.0, 3000.0, 3300.0, 3600.0, 3900.0 })
            {
                for (int i = 0; i <= 5; i++)
                {
                    double adcP = i * 32.0;
                    double u = U.Normalize(adcP);
                    double v = V.Normalize(adcT);
                    adc_p[indexer] = adcP;
                    adc_t[indexer] = adcT;
                    ref_p[indexer] = 500 * u + 40 * v;
                    indexes[indexer] = indexer;
                    indexer++;
                }
            }

            var data = new PressureData(
                true,
                1, 1,
                indexes,
                "", "",
                adc_p,
                adc_t,
                ref_p,
                [0, 160],
                [2700, 3900],
                [0, 1000],
                [0, 100],
                0, 0, 0, 0
            );

            var result = Calibrator.CalibratePressure(data);
            var recomendation = Recommendations.Create(data, result);

            Assert.NotNull(recomendation);
            Assert.Empty(recomendation.CoverageGaps);
            Assert.Empty(recomendation.CoverageEdges);
            Assert.Contains("равномерное", recomendation.PointsAdvice);
        }
    }
}
