// Ignore Spelling: maxt tmax tmin

using System.Buffers;
using System.Diagnostics.CodeAnalysis;

namespace Core.Model;

public class PointsNormalizer
{
    public double Max { get; }
    public double Min { get; }
    public double Tolerance { get; }
    public double Center { get; }
    public double Half { get; }
    public double InvHalf { get; }

    private readonly double _mint;
    private readonly double _maxt;
    private const string _tmaxStr = "maximum";
    private const string _tminStr = "minimum";

    public PointsNormalizer(double min, double max, double tolerance = 0)
    {
        if (max <= min || !double.IsFinite(max) || !double.IsFinite(min))
            throw new ArgumentException($"max ({max}) должен быть больше min ({min})");
        Max = max;
        Min = min;
        Tolerance = tolerance;
        Center = (min + max) / 2;
        Half = (max - min) / 2;
        InvHalf = 2 / (max - min);
        _mint = min - tolerance * (max - min);
        _maxt = max + tolerance * (max - min);
    }
    public double Normalize(double value)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, _maxt, _tmaxStr);
        ArgumentOutOfRangeException.ThrowIfLessThan(value, _mint, _tminStr);
        return (value - Center) * InvHalf;
    }

    public double ForceNormalize(double value)
    {
        return (value - Center) * InvHalf;
    }
    public double[] Normalize(double[] vals) => [.. vals.Select(Normalize)];
    public double[] ForceNormalize(double[] vals) => [.. vals.Select(ForceNormalize)];
    public bool TryNormalize(double val, [NotNullWhen(true)] out double? nval)
    {
        try
        {
            nval = Normalize(val);
            return true;
        }
        catch (ArgumentOutOfRangeException ex)
        when (ex.Message.ContainsAny(SearchValues.Create([_tminStr, _tmaxStr]
                                    , StringComparison.OrdinalIgnoreCase)))
        { }
        nval = null;
        return false;
    }
    public bool TryNormalize(double[] vals, [NotNullWhen(true)] out double[]? narray)
    {
        try
        {
            narray = Normalize(vals);
            return true;
        }
        catch (ArgumentOutOfRangeException ex)
        when (ex.Message.ContainsAny(SearchValues.Create([_tminStr, _tmaxStr]
                                    , StringComparison.OrdinalIgnoreCase)))
        { }
        narray = null;
        return false;
    }

    public double ToRaw(double u) => Center + u * Half;
}
