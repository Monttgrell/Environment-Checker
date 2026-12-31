# Integración continua y empaquetado

El workflow `.github/workflows/windows-ci.yml` se ejecuta al cambiar main, en solicitudes de cambio dirigidas a main y manualmente. Utiliza un runner estándar Windows 2025, .NET Framework 4.8 y los SDK instalados, sin dependencias adicionales del núcleo.

## Etapas y criterios

1. Control preventivo de código público: busca patrones comunes de secretos, enlaces privados, rutas sensibles y archivos excluidos. No imprime valores encontrados. Es un control heurístico, **no sustituye la revisión previa a publicar ni la detección de secretos en todo el historial**.
2. Compila toda la solución en Release con `dotnet build`.
3. Ejecuta el arnés C# con fixtures sintéticos y las pruebas JavaScript de la ficha manual.
4. Prueba la ayuda y el rechazo de ejecución sin consentimiento. No inicia el diagnóstico real ni recolecta información del runner.
5. Solo si las pruebas pasan, en main y fuera de pull requests, construye el ZIP portable con el ejecutable, DLL necesaria, configuración si existe, ficha manual y guía. Genera SHA-256, extrae y verifica la ayuda del ejecutable empaquetado.
6. Conserva el ZIP y el archivo .sha256 como artefactos de Actions durante 14 días. No publica una Release ni distribuye a PCs corporativos automáticamente.

## Descarga

En GitHub, entra a Actions, abre una ejecución exitosa de Windows CI y descarga el artefacto environment-checker-portable. Dentro encontrarás el ZIP candidato y su checksum. En PowerShell, comparar el resultado de `Get-FileHash -Algorithm SHA256` sobre el ZIP con el archivo .sha256.

## Seguridad y limitaciones

El token del workflow tiene solo permiso de lectura del contenido, no se conservan credenciales de checkout, ambas acciones oficiales están fijadas por SHA y el job tiene un máximo de 15 minutos. No se utilizan secretos, self-hosted runners ni despliegues. El binario es **un candidato sin firma digital**, requiere .NET Framework 4.8 o compatible y no garantiza autorización ni ejecución en equipos administrados. Debe probarse primero en equipo propio; los informes reales nunca deben subirse a GitHub.
