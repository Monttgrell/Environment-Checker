# Environment Checker

Versión 0.2.0 de la utilidad, conforme a la especificación técnica pública v0.3.
Es una utilidad CLI offline de diagnóstico de compatibilidad, no una herramienta de auditoría ni de evasión de controles.

## Estado actual

Implementados en código: contrato de evidencia, runner secuencial, clasificación de fallos,
captura de códigos HRESULT/Win32, resultados parciales, reporte JSON/HTML opcional,
lecturas locales básicas de Windows, arquitectura, CPU lógica, memoria, zona horaria,
runtime Framework y estado de conectividad/IPv4/IPv6 (sin direcciones ni conexiones).
Incluye formulario manual independiente para los casos en que el EXE no inicia.

Pendientes: validación de esta versión en equipo propio y destino autorizado, pruebas WPF/SQLite/XLSX/watcher y HTTPS expresamente autorizado.
No confundir el catálogo completo de 58 comprobaciones con el subconjunto implementado. La ampliación 0.2.0 incluye menú, red local, candidatos de runtimes, pruebas explícitas y ficha manual de seguridad; consulta [alcance y límites](docs/v0.2.md).

## Compilación en equipo propio (Windows)

Requiere Visual Studio / Build Tools con MSBuild y targeting pack .NET Framework 4.8.
Desde Developer Command Prompt:

```bat
msbuild EnvironmentChecker.sln /p:Configuration=Release
tests\Checker.Tests\bin\Release\net48\Checker.Tests.exe
src\Checker.Cli\bin\Release\net48\Checker.Cli.exe --help
```

Si el layout de salida es distinto, localizar el ejecutable bajo bin/Release.
No instalar dependencias en el equipo corporativo sin aprobación.

## Uso

- Sin argumentos en consola interactiva se abre el menú; requiere confirmación antes de recolectar. Con entrada/salida redirigidas, se muestra ayuda sin recolectar.
- `Checker.Cli.exe --run --consent`: lectura local básica autorizada, solo consola.
- `Checker.Cli.exe --run --consent --extended`: lectura local ampliada.
- `Checker.Cli.exe --run --consent --json`: resultados saneados por consola.
- `Checker.Cli.exe --run --consent --output "C:\ruta\autorizada"`: solicitud explícita de guardar JSON/HTML nuevos en una carpeta existente autorizada. No se sobrescriben archivos existentes.
- `Checker.Cli.exe --run --consent --journal "C:\ruta\autorizada"`: bitácora JSONL optativa de marcadores y resultados, conservando los registros completos si termina inesperadamente. No se usa carpeta alternativa si falla.
- Ctrl+C solicita cancelación cooperativa entre comprobaciones. Una llamada al SO no interrumpible puede exceder el presupuesto; se registra duración si retorna. No se mata el proceso ni se usan servicios.
- Si el EXE no puede iniciarse, usar `fallback/checker.html` o `fallback/manual-checklist.md` solamente como registro manual autorizado. No usar otros intérpretes para sortear el bloqueo.

La autorización se registra por separado como pendiente, no se deduce del arranque.
Códigos de salida del Checker: 0 diagnóstico completado sin fallos, 2 parcial/fallos, 3 solicitud
inválida o error de inicio, 4 exportación fallida, 130 cancelado. El código nativo del
incidente se guarda en campos distintos. Un resultado parcial conserva los checks realizados.

## Informe y privacidad

El JSON sigue schema_version 1.0. No se exportan nombres de usuario, hostname, direcciones,
MAC, rutas sensibles, mensajes de excepción crudos, credenciales ni contenido de archivos
corporativos. El texto de diagnóstico es una descripción controlada del tipo de error;
la evidencia manual exacta visible se transcribe saneada. Sin salida a Internet ni persistencia
por defecto; nunca transferir resultados corporativos a repositorios o servicios personales.

Especificación: [v0.3](docs/specification-v0.3.md).

## Publicación responsable

Este repositorio contiene exclusivamente código, especificación técnica general y ejemplos sintéticos. Nunca confirmar en Git resultados de diagnósticos reales ni datos internos, aunque estén parcialmente saneados. La ficha manual depende de la revisión humana: los campos de texto libre no se anonimizan automáticamente. Los patrones de exclusión de Git son una protección adicional, no sustituyen revisar cada futuro commit.

## Integración continua

El workflow Windows CI compila, verifica las pruebas sintéticas y empaqueta un candidato portable sin firma con su checksum SHA-256 cuando finaliza correctamente en main. Consulta [configuración, descarga y limitaciones](docs/CI.md). No se recopilan informes reales en el runner; el control de datos sensibles en CI es adicional a la revisión antes de publicar.
