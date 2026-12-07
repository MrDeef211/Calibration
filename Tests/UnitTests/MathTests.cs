using Core;
using System;
using System.Collections.Generic;
using System.Text;

namespace Tests.UnitTests
{
    public class PressureMathTests
    {
        /// <summary>P(u,v) = 2 + 3u + 4v + 5uv.</summary>
        private static double[,] Sample => new double[,]
        {
            { 2.0, 4.0 },
            { 3.0, 5.0 }
        };

        [Fact]
        public void EvaluatesConstantTerm()
        {
            Assert.Equal(2.0, MathTool.Calculate(Sample, 0, 0), 12);
        }

        [Fact]
        public void EvaluatesFullPolynomial()
        {
            // u=2, v=3 -> 2 + 6 + 12 + 30 = 50
            Assert.Equal(50.0, MathTool.Calculate(Sample, 2, 3), 12);
        }

        [Fact]
        public void StandardDeviationNotSumNotFinite()
        {
            double[] a = [double.NaN, 5, double.NegativeInfinity, double.PositiveInfinity];

            Assert.Equal(5, MathTool.GetStandardDeviation(a));
        }

    }
}
