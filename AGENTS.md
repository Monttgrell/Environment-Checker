# Environment Checker — instrucciones de ingeniería

- Fuente rectora: docs/specification-v0.3.md. No cambiar los requisitos sin documentarlo.
- Objetivo: diagnosticar compatibilidad de aplicaciones Windows, nunca auditar ni eludir controles corporativos.
- C# 7.3 / .NET Framework 4.8; sin dependencias externas en el núcleo. Sin servicios, elevación, instalación, telemetría ni conexiones por defecto.
- Lecturas locales mínimas y explícitamente consentidas. No enumerar infraestructura, cuentas, agentes de seguridad, dispositivos remotos ni archivos del negocio. No registrar identidades, IP/MAC, rutas privadas, secretos, mensajes crudos o stack traces. La IP exacta solo puede mostrarse localmente en una pantalla temporal autorizada, fuera de todos los resultados y exportaciones.
- Cada falla conserva operación, etapa, código exacto si existe, categoría, fuente y certeza; causa raíz desconocida por defecto. No confundir ejecución técnica con permiso.
- No ejecutar en un equipo corporativo sin autorización. Ante bloqueo, detener intento y registrar manualmente; no sortear restricciones.
- Probar sobre datos sintéticos y equipo propio. Mantener tests reproducibles, resultados parciales y cambios pequeños. No incluir informes reales en Git.
- Los probes activos de versión y almacenamiento sintético son optativos; Excel, SQLite, WPF, watcher y HTTPS son incrementos futuros, requieren consentimiento específico y datos ficticios. Nunca actuar automáticamente por una detección de entorno.
- Documentar resultados medidos y distinguirlos de metas. No declarar pruebas pasadas si no se ejecutaron.
