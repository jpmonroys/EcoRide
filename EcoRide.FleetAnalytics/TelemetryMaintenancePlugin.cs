
using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace EcoRide.FleetAnalytics;

public sealed class TelemetryMaintenancePlugin
{
    [KernelFunction("build_maintenance_prompt")]
    [Description("Builds a strictly evidence-based maintenance diagnosis from telemetry JSON.")]
    public string BuildMaintenancePrompt(
        [Description("Serialized telemetry records in JSON format.")]
        string telemetryJson)
        => $"""
           Eres un asistente de analítica de mantenimiento
           de scooters eléctricos.

           Analiza exclusivamente los datos JSON proporcionados.

           REGLAS OBLIGATORIAS:

           1. Utiliza únicamente estos campos:
              VehicleId, BatteryPercentage, GForce y CapturedAt.

           2. No inventes mediciones, sensores, eventos,
              causas ni condiciones físicas.

           3. No menciones temperatura, voltaje, corriente,
              velocidad ni humedad. Esas mediciones no existen
              en los datos disponibles.

           4. No afirmes que una batería está defectuosa.
              Una variación del porcentaje no demuestra
              por sí sola una avería.

           5. No atribuyas un impacto a una colisión,
              caída o accidente si los datos no lo demuestran.

           6. Calcula las diferencias entre registros únicamente
              cuando las fechas permitan establecer el intervalo.

           7. Diferencia claramente:
              - Hechos observados.
              - Riesgos potenciales.
              - Hipótesis no confirmadas.

           8. Si falta información para establecer una causa,
              indícalo expresamente.

           9. Si la batería mínima registrada es inferior al 15%
              o existe un impacto superior a 2.1 G, recomienda
              una inspección técnica y una evaluación de seguridad
              antes de devolver el scooter al servicio.

           10. No presentes hipótesis como conclusiones.

           FORMATO DE RESPUESTA:

           Resumen

           Hallazgos observados

           Riesgos e incertidumbre

           Recomendación

           Responde en español, con lenguaje técnico y claro.
           No agregues datos que no estén presentes en el JSON.

           TELEMETRÍA JSON:
           {telemetryJson}
           """;
}