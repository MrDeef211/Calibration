// Ignore Spelling: tpow ppow

using Core.Model.Data.Pressure;
using System.Globalization;

namespace Core.Model.Reports
{
    public class Recommendations
    {
        /// <summary>
        /// Доля диапазона, начиная с которой разрыв в покрытии считается значимым.
        /// </summary>
        private const double SignificantGapShare = 0.25;

        /// <summary>
        /// Допустимое ухудшение ошибки на контроле относительно лучшего варианта,
        /// чтобы рекомендовать более простую степень. 1.10 = 110% от лучшей.
        /// </summary>
        private const double DegreeToleranceFactor = 1.10;

        /// <summary>Число калибровочных точек.</summary>
        public int CalibrationPointCount { get; init; }

        /// <summary>Число контрольных точек (по ним оценивается качество).</summary>
        public int ControlPointCount { get; init; }

        /// <summary>Число различных температурных уровней в калибровке.</summary>
        public int TemperatureLevels { get; init; }

        /// <summary>Разрывы в покрытии по температуре (значимые).</summary>
        public required IReadOnlyList<CoverageGap> CoverageGaps { get; init; }

        /// <summary>Непокрытые края рабочего диапазона.</summary>
        public required IReadOnlyList<CoverageEdge> CoverageEdges { get; init; }

        /// <summary>Текущая степень по давлению.</summary>
        public int PpowCurrent { get; init; }

        /// <summary>Текущая степень по температуре.</summary>
        public int TpowCurrent { get; init; }

        /// <summary>Рекомендуемая степень по давлению.</summary>
        public int PpowAdvised { get; init; }

        /// <summary>Рекомендуемая степень по температуре.</summary>
        public int TpowAdvised { get; init; }

        /// <summary>Ошибка на контроле при текущих степенях.</summary>
        public double ErrorCurrent { get; init; }

        /// <summary>Ошибка на контроле при рекомендуемых степенях.</summary>
        public double ErrorAdvised { get; init; }

        /// <summary>Проверенные варианты степеней.</summary>
        public required IReadOnlyList<DegreeProbe> DegreeTable { get; init; }

        /// <summary>Рекомендация по точкам в текстовом виде.</summary>
        public required string PointsAdvice { get; init; }

        /// <summary>Рекомендация по степеням в текстовом виде.</summary>
        public required string DegreeAdvice { get; init; }

        /// <summary>Оценка степеней возможна только при наличии контрольных точек.</summary>
        public bool DegreesAssessed => ControlPointCount > 0;

        /// <summary>Строит рекомендации по данным калибровки и результату расчёта.</summary>
        /// <param name="data">Исходные данные.</param>
        /// <param name="result">Результат калибровки.</param>
        public static Recommendations Create(PressureData data, PressureCalibrationResult result)
        {
            ArgumentNullException.ThrowIfNull(data);
            ArgumentNullException.ThrowIfNull(result);

            (IReadOnlyList<CoverageGap> gaps, IReadOnlyList<CoverageEdge> edges, int levels) =
                AnalyzeCoverage(data);

            var degrees = AnalyzeDegrees(data, result);

            string pointsAdvice = BuildPointsAdvice(gaps, edges, levels);
            string degreeAdvice = BuildDegreeAdvice(
                degrees.AdvisedP, degrees.AdvisedT,
                degrees.ErrorBest, degrees.ErrorCurrent,
                degrees.HasControl);

            return new()
            {
                CalibrationPointCount = data.CalibrationIndexes.Length,
                ControlPointCount = data.TestCount,
                TemperatureLevels = levels,
                CoverageGaps = gaps,
                CoverageEdges = edges,
                PpowCurrent = data.P_Pow,
                TpowCurrent = data.T_Pow,
                PpowAdvised = degrees.AdvisedP,
                TpowAdvised = degrees.AdvisedT,
                ErrorCurrent = degrees.ErrorCurrent,
                ErrorAdvised = degrees.ErrorBest,
                DegreeTable = degrees.Table,
                PointsAdvice = pointsAdvice,
                DegreeAdvice = degreeAdvice
            };
        }

        /// <summary>
        /// Анализ покрытия по температуре: уровни, разрывы между ними, непокрытые края.
        /// </summary>
        private static (IReadOnlyList<CoverageGap>, IReadOnlyList<CoverageEdge>, int) AnalyzeCoverage(
            PressureData data)
        {
            if (data.CalibrationIndexes.Length == 0)
                return (Array.Empty<CoverageGap>(), Array.Empty<CoverageEdge>(), 0);

            // Группируем точки по температурным уровням: округление до 1/120 диапазона АЦП.
            double adcSpan = data.Adc_Range_t[1] - data.Adc_Range_t[0];
            double bucket = adcSpan > 0 ? adcSpan / 120.0 : 1.0;

            var levels = data.Calibration_T_Adc
                .GroupBy(m => Math.Round(m / bucket) * bucket)
                .OrderBy(g => g.Key)
                .Select(g => g.Key)
                .ToList();

            double low = levels[0];
            double high = levels[^1];
            double covered = high - low;

            var gaps = new List<CoverageGap>();
            if (covered > 0)
            {
                for (int i = 1; i < levels.Count; i++)
                {
                    double from = levels[i - 1];
                    double to = levels[i];
                    double share = (to - from) / covered;
                    if (share <= SignificantGapShare) continue;

                    int add = Math.Max(1, (int)Math.Ceiling(share * 5));
                    gaps.Add(new CoverageGap(from, to, share * 100.0, add));
                }
            }

            var edges = new List<CoverageEdge>();
            if (adcSpan > 0)
            {
                double belowShare = (low - data.Adc_Range_t[0]) / adcSpan;
                if (belowShare > 0.1)
                    edges.Add(new CoverageEdge("ниже", data.Adc_Range_t[0], low, belowShare * 100.0));

                double aboveShare = (data.Adc_Range_t[1] - high) / adcSpan;
                if (aboveShare > 0.1)
                    edges.Add(new CoverageEdge("выше", high, data.Adc_Range_t[1], aboveShare * 100.0));
            }

            return (gaps, edges, levels.Count);
        }

        // ---------------------------------------------------------------- степени

        private readonly record struct DegreeAnalysis(
            int AdvisedP,
            int AdvisedT,
            double ErrorCurrent,
            double ErrorBest,
            bool HasControl,
            IReadOnlyList<DegreeProbe> Table);

        /// <summary>
        /// Перебор степеней: находит простейшую, при которой ошибка на контроле
        /// не хуже 110% от лучшей. Без контрольных точек оценка невозможна.
        /// </summary>
        private static DegreeAnalysis AnalyzeDegrees(
            PressureData data,
            PressureCalibrationResult result)
        {
            var table = new List<DegreeProbe>();
            double errorCurrent = result.Errors.ControlStandardError;

            if (data.CalibrationIndexes.Length == 0)
            {
                return new DegreeAnalysis(
                    data.P_Pow, data.T_Pow, errorCurrent, errorCurrent, false, table);
            }

            // Проверяем варианты вокруг текущих степеней.
            int pFrom = Math.Max(1, data.P_Pow - 1);
            int pTo = Math.Min(4, data.P_Pow + 1);
            int tFrom = Math.Max(0, data.T_Pow - 1);
            int tTo = Math.Min(4, data.T_Pow + 1);

            double bestError = double.MaxValue;
            int bestP = data.P_Pow;
            int bestT = data.T_Pow;

            for (int pid = pFrom; pid <= pTo; pid++)
            {
                for (int tid = tFrom; tid <= tTo; tid++)
                {
                    int coefficients = (pid + 1) * (tid + 1);
                    if (data.CalibrationIndexes.Length <= coefficients) continue;

                    PressureCalibrationResult currentResult;
                    try
                    {
                        currentResult = Calibrator.CalibratePressure(pid, tid, data);
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
                    {
                        continue;
                    }

                    table.Add(new DegreeProbe(pid, tid, 
                        currentResult.Errors.CalibrationStandardError, 
                        currentResult.FitReport.ConditionNumber, 
                        currentResult.Errors.ControlStandardError,
                        currentResult.Errors.ControlStandardDeviation,
                        currentResult.Errors.ControlMeanError));

                    if (Math.Abs(currentResult.Errors.ControlStandardError) < bestError)
                    {
                        bestError = Math.Abs(currentResult.Errors.ControlStandardError);
                        bestP = pid;
                        bestT = tid;
                    }
                }
            }

            if (table.Count == 0 || bestError == double.MaxValue)
            {
                return new DegreeAnalysis(data.P_Pow, data.T_Pow, errorCurrent, errorCurrent, true, table);
            }

            // Простейшая степень, укладывающаяся в допуск от лучшей.
            double threshold = bestError * DegreeToleranceFactor;
            DegreeProbe advised = table
                .Where(t => t.ControlStandardError <= threshold)
                .OrderBy(t => t.Ppow + t.Tpow)
                .ThenBy(t => t.ControlStandardError)
                .First();

            return new DegreeAnalysis(
                advised.Ppow,
                advised.Tpow,
                errorCurrent,
                advised.ControlStandardError,
                true,
                table);
        }

        // ---------------------------------------------------------------- тексты

        private static string BuildPointsAdvice(
            IReadOnlyList<CoverageGap> gaps, IReadOnlyList<CoverageEdge> edges, int levels)
        {
            if (levels == 0)
                return "Нет калибровочных точек — анализ покрытия невозможен.";

            var parts = new List<string>(4);

            foreach (CoverageGap gap in gaps)
            {
                parts.Add(string.Format(CultureInfo.InvariantCulture,
                    "добавить {0} точки в интервале adc_t {1:F0}..{2:F0} (разрыв {3:F0}% диапазона)",
                    gap.AddPoints, gap.From, gap.To, gap.SharePercent));
            }

            foreach (CoverageEdge edge in edges)
            {
                parts.Add(string.Format(CultureInfo.InvariantCulture,
                    "проверить край диапазона {0} {1:F0} (не покрыто {2:F0}%)",
                    edge.Side, edge.Side == "ниже" ? edge.To : edge.From, edge.SharePercent));
            }

            if (parts.Count == 0)
                return $"Покрытие равномерное ({levels} температурных уровней) — добавлять точки не требуется.";

            return "Точки: " + string.Join("; ", parts) + ".";
        }

        private static string BuildDegreeAdvice(
            int ppowAdvised, int tpowAdvised,
            double errorAdvised, double errorCurrent, bool hasControl)
        {
            if (!hasControl)
                return "Степени: контрольных точек нет — оценить степень невозможно.";

            if (ppowAdvised == 0 && tpowAdvised == 0)
                return "Степени: оценка не дала результата.";

            bool worse = errorAdvised >= errorCurrent;

            return string.Format(CultureInfo.InvariantCulture,
                "Степени: рекомендуется Ppow={0}, Tpow={1} — ошибка на контроле {2:F3}{3}.",
                ppowAdvised, tpowAdvised, errorAdvised,
                worse ? "" : $" (сейчас {errorCurrent:F3})");
        }
    }

    /// <summary>Разрыв в покрытии калибровочными точками.</summary>
    /// <param name="From">Нижняя граница интервала (в единицах АЦП температуры).</param>
    /// <param name="To">Верхняя граница интервала.</param>
    /// <param name="SharePercent">Разрыв как доля рабочего диапазона АЦП температуры, %.</param>
    /// <param name="AddPoints">Сколько точек рекомендуется добавить.</param>
    public readonly record struct CoverageGap(
        double From,
        double To,
        double SharePercent,
        int AddPoints);

    /// <summary>Непокрытый край рабочего диапазона.</summary>
    /// <param name="Side">Сторона: "ниже" или "выше".</param>
    /// <param name="From">Граница рабочего диапазона АЦП.</param>
    /// <param name="To">Ближайшая калибровочная температура.</param>
    /// <param name="SharePercent">Непокрытая часть диапазона, %.</param>
    public readonly record struct CoverageEdge(
        string Side,
        double From,
        double To,
        double SharePercent);

    /// <summary>Один вариант степеней полинома с измеренной ошибкой.</summary>
    /// <param name="Ppow">Степень по давлению.</param>
    /// <param name="Tpow">Степень по температуре.</param>
    /// <param name="CalibrationError">Максимальная ошибка на калибровочных точках.</param>
    /// <param name="ControlError">Максимальная ошибка на контрольных точках.</param>
    public readonly record struct DegreeProbe(
        int Ppow,
        int Tpow,
        double CalibrationStandardError,
        double ConditionNumber,
        double ControlStandardError,
        double ControlStandardDeviation,
        double ControlMeanError);
}
