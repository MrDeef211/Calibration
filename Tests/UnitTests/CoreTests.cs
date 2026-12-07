using Core.Model;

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
}
