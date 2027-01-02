using UnityEngine;

// Porcentaje de saturación de oxígeno del agua dulce.
// Ecuaciones de Benson y Krause, adoptadas por el USGS (memorando técnico 2011.03, ecuaciones 7, 9, 10 y 11).
// Fuente y comprobación: documentacion/valores-referencia-sondas.md
public static class OxygenSolubility
{
    private const float PressureScaleHeight = 8400f;   // metros; fórmula barométrica

    // Oxígeno máximo, en mg/L, que el agua puede contener a esa temperatura (°C) y altitud (m s. n. m.).
    public static float GetSaturation(float temperature, float altitude)
    {
        double celsius = temperature;
        double kelvin = celsius + 273.15;
        double pressure = System.Math.Exp(-altitude / PressureScaleHeight);   // en atmósferas

        double atSeaLevel = System.Math.Exp(-139.34411
            + 1.575701e5 / kelvin
            - 6.642308e7 / (kelvin * kelvin)
            + 1.243800e10 / (kelvin * kelvin * kelvin)
            - 8.621949e11 / (kelvin * kelvin * kelvin * kelvin));

        double vapor = System.Math.Exp(11.8571 - 3840.70 / kelvin - 216961.0 / (kelvin * kelvin));
        double theta = 0.000975 - 1.426e-5 * celsius + 6.436e-8 * celsius * celsius;
        double pressureFactor = (pressure - vapor) * (1.0 - theta * pressure) / ((1.0 - vapor) * (1.0 - theta));

        return (float)(atSeaLevel * pressureFactor);
    }

    public static float GetPercent(float dissolvedOxygen, float temperature, float altitude) =>
        100f * dissolvedOxygen / GetSaturation(temperature, altitude);
}
