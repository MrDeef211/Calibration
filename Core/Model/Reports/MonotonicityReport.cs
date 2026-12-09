using Core.Model.Exceptions;

namespace Core.Model.Reports
{
    public enum MonotonicityVerdict
    {
        Ok,
        WeakMargin,
        Violated
    }

    public sealed class TemperatureMonotonicityReport
    {
        public MonotonicityVerdict Verdict { get; init; }
        public int Sign { get; init; }
        public double MinAbsG { get; init; }
        public double TAtMin { get; init; }
        public double Delta { get; init; }
        public double MeanAbsG { get; init; }
        public int Nt { get; init; }
        public int ViolationsCount { get; init; }
        public double TAtFirstViolation { get; init; }
        public double[] Coefficients { get; init; }

        public TemperatureMonotonicityReport(
        double[] A,
        double[]? t_range = null,
        int nt = 100,
        int expectedSign = 0,
        double delta = double.NaN,
        double deltaFraction = 0.02)
        {
            ArgumentNullException.ThrowIfNull(A);
            if (nt < 2)
                throw new DataErrorException("Размерность сетки не может быть меньше 2");

            t_range ??= [-1, 1];
            
            

            if (t_range.Length != 2)
                throw new ArgumentException("Массив range должен содержать ровно 2 элемента.", nameof(t_range));
            if (t_range[0] >= t_range[1])
                throw new ArgumentException("Нижняя граница должна быть меньше верхней.", nameof(t_range));

            int n = A.Length - 1;

            if (n < 1)
            {
                Verdict = MonotonicityVerdict.Violated;
                Sign = 0;
                MinAbsG = 0;
                TAtMin = 0;
                Delta = delta;
                MeanAbsG = 0;
                Nt = nt;
                ViolationsCount = nt;
                TAtFirstViolation = double.NaN;
                Coefficients = [];
                return;
            }

            double tStep = (t_range[1] - t_range[0]) / (nt - 1);

            double minAbsG = double.PositiveInfinity;
            double sumAbsG = 0.0;
            long count = 0;
            double tAtMin = 0.0;

            int sign = expectedSign;
            int violations = 0;
            double tFirstViol = double.NaN;

            for (int it = 0; it < nt; it++)
            {
                double t = t_range[0] + it * tStep;
                if (it == nt - 1) t = t_range[1];

                double g = n * A[n];
                for (int i = n - 1; i >= 1; i--)
                    g = g * t + i * A[i];

                double ag = Math.Abs(g);
                sumAbsG += ag;
                count++;

                if (ag < minAbsG)
                {
                    minAbsG = ag;
                    tAtMin = t;
                }

                if (sign == 0 && ag > 0)
                    sign = g > 0 ? +1 : -1;

                if (sign != 0 && (g > 0 ? +1 : -1) != sign)
                {
                    violations++;
                    if (double.IsNaN(tFirstViol))
                        tFirstViol = t;
                }
            }

            double meanAbsG = sumAbsG / count;

            double d = double.IsNaN(delta)
                ? deltaFraction * meanAbsG
                : delta;

            MonotonicityVerdict verdict;
            if (violations > 0)
                verdict = MonotonicityVerdict.Violated;
            else if (minAbsG < d)
                verdict = MonotonicityVerdict.WeakMargin;
            else
                verdict = MonotonicityVerdict.Ok;

            Verdict = verdict;
            Sign = sign;
            MinAbsG = minAbsG;
            TAtMin = tAtMin;
            Delta = d;
            MeanAbsG = meanAbsG;
            Nt = nt;
            ViolationsCount = violations;
            TAtFirstViolation = tFirstViol;
            Coefficients = A;
        }
    }

    public sealed class PressureMonotonicityReport
    {
        public MonotonicityVerdict Verdict { get; init; }
        public int Sign { get; init; }
        public double MinAbsG { get; init; }
        public double UAtMin { get; init; }
        public double VAtMin { get; init; }
        public double Delta { get; init; }
        public double MeanAbsG { get; init; }
        public int Nu { get; init; }
        public int Nv { get; init; }
        public int ViolationsCount { get; init; }
        public double UAtFirstViolation { get; init; }
        public double VAtFirstViolation { get; init; }
        public double[,] Coefficients { get; init; }

        public PressureMonotonicityReport(
            double[,] A,
            double[]? u_range = null,
            double[]? v_range = null,
            int nu = 100,
            int nv = 100,
            int expectedSign = 0,
            double delta = double.NaN,
            double deltaFraction = 0.02)
        {
            if (nv < 2 || nu < 2)
                throw new DataErrorException("Размерность сетки не может быть меньше 2");

            u_range ??= [-1, 1];
            v_range ??= [-1, 1];

            if (u_range.Length != 2)
                throw new ArgumentException("Массив range должен содержать ровно 2 элемента.", nameof(u_range));
            if (u_range[0] >= u_range[1])
                throw new ArgumentException("Нижняя граница должна быть меньше верхней.", nameof(u_range));

            if (v_range.Length != 2)
                throw new ArgumentException("Массив range должен содержать ровно 2 элемента.", nameof(v_range));
            if (v_range[0] >= v_range[1])
                throw new ArgumentException("Нижняя граница должна быть меньше верхней.", nameof(v_range));

            int n = A.GetLength(0) - 1;
            int m = A.GetLength(1) - 1;

            if (n < 1)
            {
                Verdict = MonotonicityVerdict.Violated;
                Sign = 0;
                MinAbsG = 0;
                Delta = delta;
                Nu = nu;
                Nv = nv;
                ViolationsCount = nu * nv;
                Coefficients = A;
                return;
            }

            double uStep = (u_range[1] - u_range[0]) / (nu - 1);
            double vStep = (v_range[1] - v_range[0]) / (nv - 1);

            double minAbsG = double.PositiveInfinity;
            double sumAbsG = 0.0;
            long count = 0;
            double uAtMin = 0, vAtMin = 0;

            int sign = expectedSign;
            int violations = 0;
            double uFirstViol = double.NaN, vFirstViol = double.NaN;

            Span<double> c = stackalloc double[n + 1];
            for (int iv = 0; iv < nv; iv++)
            {
                double v = v_range[0] + iv * vStep;
                if (iv == nv - 1) v = v_range[1];

                for (int i = 0; i <= n; i++)
                {
                    double ci = A[i, m];
                    for (int j = m - 1; j >= 0; j--)
                        ci = ci * v + A[i, j];
                    c[i] = ci;
                }

                for (int iu = 0; iu < nu; iu++)
                {
                    double u = u_range[0] + iu * uStep;
                    if (iu == nu - 1) u = u_range[1];

                    double g = n * c[n];
                    for (int i = n - 1; i >= 1; i--)
                        g = g * u + i * c[i];

                    double ag = Math.Abs(g);
                    sumAbsG += ag;
                    count++;

                    if (ag < minAbsG)
                    {
                        minAbsG = ag;
                        uAtMin = u;
                        vAtMin = v;
                    }

                    if (sign == 0 && ag > 0)
                        sign = g > 0 ? +1 : -1;

                    if (sign != 0 && (g > 0 ? +1 : -1) != sign)
                    {
                        violations++;
                        if (double.IsNaN(uFirstViol))
                        {
                            uFirstViol = u;
                            vFirstViol = v;
                        }
                    }
                }
            }

            double meanAbsG = sumAbsG / count;

            double d = double.IsNaN(delta) ? deltaFraction * meanAbsG : delta;

            MonotonicityVerdict verdict;
            if (violations > 0)
                verdict = MonotonicityVerdict.Violated;
            else if (minAbsG < d)
                verdict = MonotonicityVerdict.WeakMargin;
            else
                verdict = MonotonicityVerdict.Ok;

            Verdict = verdict;
            Sign = sign;
            MinAbsG = minAbsG;
            UAtMin = uAtMin;
            VAtMin = vAtMin;
            Delta = d;
            MeanAbsG = meanAbsG;
            Nu = nu;
            Nv = nv;
            ViolationsCount = violations;
            UAtFirstViolation = uFirstViol;
            VAtFirstViolation = vFirstViol;
            Coefficients = A;
        }

        public PressureMonotonicityReport()
        {
            Verdict = MonotonicityVerdict.Ok;
            Sign = 0;
            MinAbsG = 0;
            UAtMin = 0;
            VAtMin = 0;
            Delta = 0;
            MeanAbsG = 0;
            Nu = 1;
            Nv = 1;
            ViolationsCount = 0;
            UAtFirstViolation = 0;
            VAtFirstViolation = 0;
            Coefficients = new double[0,0];
        }
    }
}
