# Estado de implementación 0.2.0

Ver [alcance 0.2.0](v0.2.md) para las nuevas lecturas locales, menú, IP local separada, probes explícitos y ficha de revisión. La validación en destino sigue pendiente.

## Registro histórico 0.1.0

- EC-T01: contrato inicial, estados, documentación y clasificación de errores.
- EC-T02: runner/CLI y nueve lecturas locales básicas (EC-S01/02/03/04/07, EC-R01, EC-N01/02/03).
- EC-T03: solución y proyectos net48; compilación Windows, WPF y distribución autorizada pendientes.
- EC-T04: ficha HTML manual y checklist.
- EC-T08: reporte JSON/HTML y resumen parcial por consola; bitácora JSONL optativa con flush por resultado. Prueba de interrupción real pendiente.
- EC-T09: tests de código preparados. No afirmar ejecución positiva hasta disponer de toolchain.
- EC-T05/06/07 (activos) y EC-T10: pendientes.

## Desviaciones de la especificación completa

No hay timeout duro para llamadas bloqueantes al SO: se usa cancelación cooperativa
y presupuesto observado. No hay supervisor ni persistencia automática. La bitácora voluntaria conserva solo líneas completas; la última puede quedar incompleta si el proceso se interrumpe. La escritura
de dos informes es de tipo create-new, no una transacción multiarchivo; ante falla
el CLI conserva JSON parcial visible y no elimina archivos ajenos. La ficha manual
no recoge automáticamente detalles del PC ni del SO. El dato de autorización sigue
pendiente, incluso tras un resultado técnico favorable.
