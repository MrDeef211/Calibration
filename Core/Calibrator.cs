using Core.Model;
using Core.Model.Data.Pressure;
using Core.Model.Data.Temperature;
using Core.Model.Reports;
using static Core.MathTool;

namespace Core;

public static class Calibrator
{
    public static TemperatureCalibrationResult CalibrateTemperature(TemperatureData temperatureData)
        => CalibrateTemperature(temperatureData.T_Pow, temperatureData);

    internal static TemperatureCalibrationResult CalibrateTemperature(int pow, TemperatureData temperatureData)
    {
        int[] t_calibrationIndexes;
        double[] t_adc, t_ref;

        t_calibrationIndexes = temperatureData.CalibrationIndexes;
        t_adc = temperatureData.T_Adc;
        t_ref = temperatureData.T_Values;


        double[] calibrationt_adc = [.. temperatureData.Calibration_T_Adc];
        double[] calibrationt_ref = [.. temperatureData.Calibration_P_Values];

        double[] t;
        double[] dt;
        double[] et;

        double min = temperatureData.Adc_Range_t[0];
        double max = temperatureData.Adc_Range_t[1];

        double[] coefficients;

        PointsNormalizer normalizer;

        normalizer = new PointsNormalizer(min, max, 0);

        if (temperatureData.Normalize)
        {
            calibrationt_adc = normalizer.Normalize(calibrationt_adc);
            t_adc = normalizer.ForceNormalize(t_adc);
        }

        coefficients = Polyfit1(
            pow,
            calibrationt_adc,
            calibrationt_ref
        );

        t = Calculate(
            coefficients,
            t_adc
        );

        dt = Difference(t, t_ref);
        et = Quotient(dt, temperatureData.Range_t[1] - temperatureData.Range_t[0]);

        TemperatureMonotonicityReport report = new(coefficients);

        return new TemperatureCalibrationResult(
            coefficients,
            t,
            dt,
            et,
            normalizer,
            report,
            new Errors(t_calibrationIndexes, dt, et)
        );
    }

    public static PressureCalibrationResult CalibratePressure(PressureData pressureData) 
        => CalibratePressure(pressureData.P_Pow, pressureData.T_Pow, pressureData);

    public static PressureCalibrationResult CalibratePressure(int p_pow, int t_pow, PressureData pressureData)
    {
        double[] calibrationt_p_adc = [.. pressureData.Calibration_P_Adc];
        double[] calibrationt_t_adc = [.. pressureData.Calibration_T_Adc];
        double[] calibrationt_ref = [.. pressureData.Calibration_P_Values];

        double[] p;
        double[] dp;

        double p_adcMin = pressureData.Adc_Range_p[0];
        double p_adcMax = pressureData.Adc_Range_p[1];

        double t_adcMin = pressureData.Adc_Range_t[0];
        double t_adcMax = pressureData.Adc_Range_t[1];

        double[,] coefficients;

        PointsNormalizer p_normalizer;
        PointsNormalizer t_normalizer;


        p_normalizer = new(p_adcMin, p_adcMax, 0);
        t_normalizer = new(t_adcMin, t_adcMax, 0);

        double[] p_adc = pressureData.P_Adc;
        double[] t_adc = pressureData.T_Adc;

        if (pressureData.Normalize)
        {
            calibrationt_p_adc = p_normalizer.Normalize(calibrationt_p_adc);
            calibrationt_t_adc = t_normalizer.Normalize(calibrationt_t_adc);
            p_adc = p_normalizer.ForceNormalize(pressureData.P_Adc);
            t_adc = t_normalizer.ForceNormalize(pressureData.T_Adc);
        }

        coefficients = Polyfit2(
            p_pow,
            t_pow,
            calibrationt_p_adc,
            calibrationt_t_adc,
            calibrationt_ref);

        p = Calculate(
            coefficients,
            p_adc,
            t_adc
        );

        dp = Difference(p, pressureData.P_Values);

        double[] ep = Quotient(dp, pressureData.Range_p[1] - pressureData.Range_p[0]);

        PressureMonotonicityReport monotonicityReport = new(
            coefficients,
            pressureData.Normalize ? null : pressureData.Adc_Range_p,
            pressureData.Normalize ? null : pressureData.Adc_Range_t
        );

        FitReport fitReport = new(
            calibrationt_p_adc,
            calibrationt_t_adc,
            coefficients
        );

        Errors errors = new(pressureData.CalibrationIndexes, dp, ep);

        return new PressureCalibrationResult(coefficients, p, dp, ep, p_normalizer, t_normalizer, fitReport, monotonicityReport, errors);
    }
}
