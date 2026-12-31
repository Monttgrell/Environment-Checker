# Environment Checker · especificación técnica pública v0.3

Utilidad independiente de diagnóstico de compatibilidad de aplicaciones Windows. Especificación de diseño: el catálogo completo todavía no está implementado ni validado en un equipo administrado.

Objetivo: obtener la máxima evidencia técnicamente útil y autorizada sobre el equipo Windows y su conectividad, con una utilidad de bajo impacto, sin instalación obligatoria, sin privilegios, sin dependencia de Internet y sin recopilar datos operacionales. Si una modalidad está bloqueada, se registra y se detiene. La evidencia del fallo es un entregable prioritario incluso cuando no sea viable desplegar la aplicación evaluada; se conserva un protocolo manual de captura autorizado e independiente del ejecutable.
## 11.1 · Problema, alcance y resultados

La herramienta permite evaluar si un equipo Windows autorizado soporta aplicaciones de escritorio, almacenamiento local, importación de archivos, monitorización y visores estáticos; las decisiones técnicas se toman a partir de la evidencia obtenida.

### Entregables y límites

- Utilidad local de diagnóstico con modalidades independientes; reporte HTML legible, JSON estructurado, checklist manual imprimible, guía de uso y código fuente.
- Matriz de compatibilidad por capacidad, problemas observados, alternativa y autorización pendiente. No incluye reglas de negocio, datos de clientes ni funciones operativas de ninguna aplicación externa.
- Inventario centrado en compatibilidad del equipo y conectividad del propio dispositivo, no de la infraestructura corporativa. No es auditoría de seguridad ni inventario empresarial integral.
- Priorizar una demostración reproducible en equipo propio con datos sintéticos antes de cualquier validación autorizada en destino.
- La autorización del responsable y políticas corporativas prevalecen sobre cualquier resultado técnico. No existe garantía de ejecución de software propio en un PC administrado.

## 11.2 · Estrategia de ejecución multiplataforma de diagnóstico (Windows)

**Máxima compatibilidad ≠ sortear políticas.**

El objetivo es entregar una ruta válida incluso cuando no se admita software externo. Si un archivo es bloqueado, no insistir, no cambiar su extensión, no desactivar protección, no cambiar política de PowerShell, no usar intérpretes para evitar un bloqueo y no elevar permisos. Solo usar modalidades previamente autorizadas de forma independiente.
| Modalidad | Implementación candidata | Utilidad / condición |
| --- | --- | --- |
| C — ejecutable principal | C# de consola .NET Framework 4.8 (candidato compatible con 4.8.1); x64 y x86 solo si justifican soporte. | Diagnóstico local completo permitido y prueba de arranque del software propio. Entregar binario pequeño, sin instalador ni runtime incluido; usar distribución/firma aprobada. Si no hay runtime o permiso, registrar. |
| B — PowerShell | Script de lectura, firmado si lo exige la política, compatible con host autorizado. | Diagnóstico local independiente cuando se autorice expresamente; no sustituye el resultado de arranque del EXE. No instalar módulos, no modificar directivas, no ejecutar dinámicamente texto descargado. |
| A — navegador | Un HTML autocontenido con CSS/JS local y datos ficticios. | Comprueba capacidades del navegador, filtros, apertura y guardado voluntario de una muestra. No tiene acceso libre a inventario del PC, IP privada, VPN, programas ni permisos de archivos. |
| D — manual | Checklist PDF/HTML imprimible, conversación con responsable y pantallas de Windows ya accesibles. | Siempre disponible como documento de trabajo, incluso sin permiso de ejecutar utilidades; las comprobaciones sin evidencia quedan pendientes. No realizar acciones corporativas sin consentimiento. |
| P — pruebas auxiliares | Pequeños artefactos WPF, XLSX, SQLite y visor estático con datos sintéticos; componentes separados. | Pruebas optativas del stack concreto, solo con autorización y dependencias ya aprobadas. No descargar ni instalar automáticamente. |

**Distribución:** un ZIP o carpeta de entrega transparentemente nombrada, con ejecutable principal, HTML, script opcional y README de origen/versiones/huellas. Publicar y transferir artefactos únicamente por un canal permitido. No empaquetar Python, Electron, Docker, motor web completo, ni runtime moderno autocontenido como parte del MVP del Checker. El runtime definitivo de la aplicación evaluada sigue pendiente de evidencia.

### Arquitectura ligera

- Core: catálogo de comprobaciones, resultados tipados, reglas de clasificación y sanitización.
- Collectors: adaptadores pequeños por capacidad; operaciones de lectura locales primero; sin servicio residente, sin listener HTTP ni tareas programadas.
- Probes: pruebas de comportamiento explícitas, aisladas, optativas y con límite temporal; un fallo no detiene otras comprobaciones.
- Reports: agregación de resultados, vista previa, JSON y HTML estático que no necesita servidor, CDN ni fuente externa.
- Runner: CLI guiada (iniciar, elegir alcance, revisar resultados, guardar o salir). No requiere crear interfaz WPF para el Checker; la prueba WPF es un artefacto separado.
- Manual: checklist y evidencia ingresada por operador, distinguida claramente de resultados automáticos.
- No usar concurrencia ilimitada: ejecución secuencial por defecto; cancelar con cierre limpio; cualquier comprobación no concluida queda identificada.

### Presupuesto técnico preliminar (metas de diseño, no mediciones)

| Métrica | Objetivo del Checker básico |
| --- | --- |
| Tamaño EXE C# sin runtime | ≤ 2 MB; medir binario final. |
| HTML / script | ≤ 500 KB combinados como objetivo; sin recursos remotos. |
| Paquete básico comprimido | ≤ 5 MB; probes con dependencias SQLite pueden distribuirse aparte si se autorizan. |
| Memoria pico del ejecutable | ≤ 50 MB como meta inicial; medir en equipo propio. |
| Tiempo diagnóstico básico offline | ≤ 30 s en equipo de referencia; cada comprobación acotada, no bloquear por datos ausentes. |
| Pruebas opcionales | ≤ 120 s en total por sesión salvo interacción manual; tiempos de espera claramente visibles. |
| Escrituras | 0 por defecto; con consentimiento, archivos sintéticos propios y reportes locales elegidos. |
| Conexiones | 0 por defecto; prueba puntual HTTPS solo con destino aprobado y de forma explícita. |
| Privilegios, instalación, servicio en segundo plano | Ninguno; ejecutar como usuario estándar; no persistir tras cerrar. |

## 11.3 · Catálogo técnico de comprobaciones

**Convenciones:** L = lectura local mínima, P = prueba controlada con consentimiento, M = manual con permiso, H = prueba HTML local. Prioridad M = indispensable para el Checker básico o para determinar la decisión; S = complementaria si es autorizada. Un catálogo completo no implica ejecutar todos los chequeos de una vez. Los campos exactos se limitan a la necesidad del diagnóstico; solo se exportan valores permitidos y no identificativos.

### A · Equipo, Windows y condiciones de ejecución

| ID | Comprobación | Evidencia mínima / método | Prioridad |
| --- | --- | --- | --- |
| EC-S01 | Sistema operativo | Familia, edición general, versión/build compatible y arquitectura; L. | M |
| EC-S02 | Arquitectura real del proceso | x86/x64/ARM64 y arquitectura del SO; L. | M |
| EC-S03 | CPU | Familia general, arquitectura, núcleos lógicos; L. | M |
| EC-S04 | RAM | Total y disponible aproximados; L. | M |
| EC-S05 | Almacenamiento | Espacio libre y tipo de volumen en ubicación elegida; L. No inventario de volúmenes corporativos. | M |
| EC-S06 | Pantalla | Resolución y escalado visibles; L/M; estima compatibilidad WPF. | S |
| EC-S07 | Fecha local | Zona horaria y fecha/hora del sistema, sin sincronización ni consulta externa; L. | M |
| EC-S08 | Contexto de ejecución | Usuario estándar / sesión interactiva, sin identificar persona ni grupos; L/M. No solicitar elevación. | M |
| EC-S09 | Cierre y reinicio | Capacidad de cerrar la utilidad; reinicio del equipo solo si acordado, manual; P/M. | S |
| EC-S10 | Disponibilidad energética | Condiciones de suspensión y apagado comunicadas por usuario; M. No alterar energía ni impedir suspensión. | S |

### B · Runtimes y compatibilidad de software

| ID | Comprobación | Evidencia mínima / método | Prioridad |
| --- | --- | --- | --- |
| EC-R01 | .NET Framework | Versión general de runtime disponible (4.8 / 4.8.1 u otra) desde información admitida de Windows; L. | M |
| EC-R02 | .NET moderno | Presencia y versión de runtime de escritorio compatible; L solo fuentes instaladas y autorizadas. | M |
| EC-R03 | WPF | Arrancar ventana mínima firmada/autorizada, mostrar texto, cerrar; P. | M |
| EC-R04 | Aplicación propia | Intento autorizado, etapa alcanzada (entrega, inicio, carga CLR, inicialización, función o cierre), código nativo disponible, mensaje saneado, evidencia y causa clasificada; P/M. Si no inicia, captura manual independiente. | M |
| EC-R05 | PowerShell | Disponibilidad/versionado del host aprobado; L/M. No modificar directivas. | S |
| EC-R06 | Python | Presencia/versión si disponible y permitido; L. No ejecutar instalaciones ni buscar paquetes privados. | S |
| EC-R07 | Node.js | Presencia/versión si disponible y permitido; L. | S |
| EC-R08 | Navegador | Familia y versión general del navegador autorizado, sin historial ni perfiles; H/M. | M |
| EC-R09 | Excel/Open XML | Disponibilidad general de ofimática y prueba de XLSX sintético sin macro ni Office automation; P/M. | M |
| EC-R10 | Arquitectura y dependencias nativas | Carga del proveedor SQLite específico del paquete de prueba y arquitectura correspondiente; P. | M |
| EC-R11 | Distribución autorizada | Confirmar método aprobado para ZIP/EXE, firma/allowlist o instalación solo por responsable/TI; M. | M |
| EC-R12 | Antivirus/controles empresariales | Registrar el rechazo de nuestro artefacto y código/mensaje visible, si existe, con evidencia manual autorizada; no inferir mecanismo concreto, inventariar agentes, reglas/excepciones ni acceder a registros de seguridad no autorizados. | M |

### C · Archivos, persistencia y rendimiento

| ID | Comprobación | Evidencia mínima / método | Prioridad |
| --- | --- | --- | --- |
| EC-F01 | Carpeta de importación | Usuario elige una ubicación expresamente permitida para pruebas; L/M. No listar otros archivos. | M |
| EC-F02 | Lectura | Abrir únicamente archivo XLSX sintético incluido; P. | M |
| EC-F03 | Escritura | Crear archivo propio único en carpeta elegida, leer y comparar bytes; P. | M |
| EC-F04 | Renombrado y reemplazo | Renombrar/reemplazar archivos propios para evaluar publicación local atómica; P. | S |
| EC-F05 | Eliminación segura | Borrar solo los archivos creados por la ejecución actual; informar residuos; P. | M |
| EC-F06 | Persistencia | Guardar marcador sintético, cerrar/reabrir y verificar; P; limpieza tras prueba. | M |
| EC-F07 | SQLite | Crear BD temporal propia; tabla mínima, INSERT/SELECT, transacción y reapertura; P; sin datos reales. | M |
| EC-F08 | Recuperación | Rollback controlado en BD propia y conservar versión confirmada ficticia; P. | S |
| EC-F09 | Watcher | Crear archivo sintético en subcarpeta de prueba y recibir un evento dentro de plazo; P. | M |
| EC-F10 | Estabilidad de archivos | Simular escritura parcial del fichero propio y validar espera por estabilidad; P. | S |
| EC-F11 | Hash y duplicados | Calcular huella de archivo propio y comparar dos copias idénticas; P. | S |
| EC-F12 | Rendimiento | Medir duración/RAM de prueba pequeña y opcional de 10.000 filas sintéticas; P; no benchmark agresivo. | S |

### D · Conectividad del propio equipo y contexto de red

No se busca descubrir infraestructura, hosts o servicios internos. La red se diagnostica solo desde el equipo autorizado para escoger el medio de publicación. Configuración local básica se observa mediante capacidades normales del SO, no escaneo. Direcciones privadas, MAC, nombres de red, sufijos, servidores DNS, puertas de enlace, rutas, nombres de host y dominios internos no se copian al reporte ni a plataformas externas. Si el responsable necesita revisar un dato exacto del equipo, que lo consulte localmente por medios autorizados, sin captura ni transferencia.
| ID | Comprobación | Evidencia mínima / método | Prioridad |
| --- | --- | --- | --- |
| EC-N01 | Conectividad general | Estado conectado, desconectado, limitado o desconocido del dispositivo; L. | M |
| EC-N02 | Interfaces del equipo | Tipo general (Ethernet/Wi‑Fi/virtual) y estado; cantidad de interfaces activas si útil; L. Sin nombres, MAC ni redes detectadas. | M |
| EC-N03 | IP local | Indicar si el dispositivo tiene asignación IPv4/IPv6 y si es autoconfigurada cuando sea observable; L. No exportar direcciones ni subred. | M |
| EC-N04 | Configuración de red básica | Presencia de configuración de gateway/DNS/DHCP, solo como sí/no/desconocido; L. No consultar tablas de rutas, DNS internos ni topología. | S |
| EC-N05 | Perfil general | Contexto/red corporativa, privada/pública/desconocido si se muestra de forma ordinaria; L/M; no asumir confianza. | S |
| EC-N06 | VPN | Indicio de conexión VPN ya activa cuando se pueda determinar sin inspección detallada; L/M. No conectar, desconectar ni modificar. | M |
| EC-N07 | Proxy | Indicio configurado/no detectado/desconocido y posible necesidad de proxy; L/M; no recopilar dirección, credenciales ni reglas. | M |
| EC-N08 | HTTPS permitido | Una petición mínima a un único destino corporativo ya conocido y autorizado, ingresado por el responsable, sin credenciales propias ni datos de informe; P. Registrar éxito/error general/tiempo, no URL interna. | M |
| EC-N09 | Resolución del destino aprobado | Si la conexión HTTPS autorizada falla, distinguir resolución, conexión o TLS cuando sea posible sin pruebas adicionales de red; P. No consultas masivas ni enumeración. | S |
| EC-N10 | Autenticación/certificado | Navegación manual al destino aprobado con el perfil corporativo existente; comprobar si acceso autorizado funciona; M. No capturar cookies/tokens, no ignorar certificados. | M |
| EC-N11 | Disponibilidad con PC apagado | Desde otro equipo autorizado, abrir publicación ficticia confirmada con PC administrador apagado, de forma coordinada; M. Es prueba del canal, no conectividad entre equipos. | M |
| EC-N12 | Diferencia de estado por acceso | Registrar contexto general: en red/VPN autorizada, fuera de alcance o no comprobado; M. Solo verificar escenarios permitidos, sin intentar atravesar restricciones. | S |

### E · Visor estático y canal de publicación

| ID | Comprobación | Evidencia mínima / método | Prioridad |
| --- | --- | --- | --- |
| EC-V01 | HTML local | Abrir HTML autocontenido con 5 registros ficticios en navegador autorizado; H/M. | M |
| EC-V02 | Interactividad | JavaScript local, búsqueda, filtrado, agrupación y cambio de estado de demo; H. | M |
| EC-V03 | Código de barras | Visualizar un código EAN-13 sintético válido; escaneo físico opcional con equipo autorizado y muestra ficticia; H/M. | S |
| EC-V04 | Reporte local | Guardado voluntario/lectura de JSON y HTML en ubicación elegida, verificar ausencia de campos sensibles; H/P. | M |
| EC-P01 | Canal disponible | Confirmación humana de plataforma existente autorizada: una plataforma de publicación autorizada; M. | M |
| EC-P02 | Permisos de publicación | Confirmar rol, permisos para cargar/actualizar recurso de prueba y compartir con destinatarios explícitos; M. Sin cambiar políticas corporativas. | M |
| EC-P03 | HTML interactivo alojado | Publicar muestra ficticia solo en ubicación de prueba aprobada; verificar que filtros funcionan, no solo descarga; M. | M |
| EC-P04 | URL y actualización | Actualizar misma referencia tras publicación ficticia v2; verificar v1/v2 y frescura; M. | M |
| EC-P05 | Acceso de lector y no autorizado | Prueba coordinada con cuentas de prueba autorizadas por sus titulares; acceso lectura permitido y no autorizado denegado; M. No probar credenciales ajenas. | M |
| EC-P06 | Fallo de publicación | Simulación local controlada de fallo; conservar última publicación válida; M/P. No provocar fallo en sistemas corporativos. | M |
| EC-P07 | Retención y almacenamiento | Acordar ubicación de BD, logs, exportaciones, backup, eliminación y autorización de datos reales; M. | M |
| EC-P08 | Autorización final | Registrar decisión general del responsable competente, fecha y alcance: aprobada, pendiente o denegada; M. | M |

## 11.4 · Requisitos propios del Checker

| ID | Requisito funcional | Criterio de aceptación |
| --- | --- | --- |
| EC-RF01 | Mostrar propósito, alcance, modalidad y consentimiento antes de recolectar. | Sin consentimiento solo mostrar información/menú; ninguna prueba de escritura o red automática. |
| EC-RF02 | Ejecutar catálogo seleccionable de lecturas generales. | Ausencia de runtime/herramienta se informa; no se instala ni se busca superar restricción. |
| EC-RF03 | Distinguir detección de disponibilidad, prueba funcional y autorización. | .NET detectado no equivale a WPF iniciado ni a despliegue autorizado. |
| EC-RF04 | Probar capacidades de archivo, persistencia y SQLite en datos ficticios. | Solo directorio autorizado y archivos con nombre único; si falla se conserva evidencia mínima. |
| EC-RF05 | Probar monitoreo, HTML y capacidades de consulta. | Recibir evento sintético y filtrar/agrupación sin depender del administrador ni de Internet. |
| EC-RF06 | Diagnosticar conectividad general del propio PC y checklist de canal. | Cero comunicaciones por defecto; destino permitido explícito solo si se autoriza; no se explora red corporativa. |
| EC-RF07 | Mostrar progreso, omitir/cancelar y capturar fallos categorizados en cada frontera. | Cada prueba tiene etapa, tipo de fallo, código exacto disponible, descripción sanitizada, fuente, nivel de certeza y siguiente acción; continúa el resto cuando sea seguro. |
| EC-RF08 | Generar informe estructurado y legible, con previsualización. | JSON y HTML locales consistentes; usuario elige destino y confirma. |
| EC-RF09 | Formular matriz de compatibilidad y próximas acciones. | Recomendación derivada de evidencias, nunca de ausencia de errores o de suposiciones. |
| EC-RF10 | Permitir checklist manual y combinación de resultados opcional. | Modo, evidencia, fecha, no comprobado y origen diferenciado; no presentar un dato manual como automático. |
| EC-RF11 | Capturar y conservar evidencia diagnóstica de arranque y de todas las funciones probadas, incluso cuando la ejecución completa fracase. | Para cada fallo observado, existe una ficha de diagnóstico con código/mensaje si está disponible, etapa, fuente y confianza, causa o desconocido y acción. Si no inicia, ficha manual independiente; si no guarda, muestra datos para anotación autorizada. |

| ID | Requisito no funcional | Criterio de aceptación |
| --- | --- | --- |
| EC-RNF01 | Ligereza, offline y no instalación obligatoria. | Medir tamaño, RAM, duración; comparar metas de 11.2. |
| EC-RNF02 | Mínimo privilegio y respeto de políticas. | Usuario estándar; no UAC, servicios, tareas programadas ni cambios de configuración. |
| EC-RNF03 | Minimización de datos y privacidad. | Reporte no contiene identidad, direcciones, rutas, secretos, datos del negocio ni inventario corporativo. |
| EC-RNF04 | No telemetría ni transferencia. | Prueba en red propia/aislada confirma cero conexiones en modo base; fuera de ella, solo destino aprobado explícito. |
| EC-RNF05 | Robustez, límites temporales y preservación de evidencia parcial. | Prueba de timeout, cancelación, permisos denegados, interrupción, fallo de exportación y cierre inesperado; información previa visible o conservada si guardar fue autorizado. |
| EC-RNF06 | Reproducibilidad y mantenimiento. | Código versionado, catálogo estable, fixture sintético y build documentada, huellas de paquetes. |
| EC-RNF07 | Accesibilidad operativa. | Mensajes en español, texto y no solo color; guía de uso de 1 página. |
| EC-RNF08 | Aislamiento y limpieza segura. | Rutas seleccionadas, escritura exclusiva del run propio, no seguir enlaces/reparse points para limpieza, no borrar directorios ajenos. No dejar procesos residentes. |
| EC-RNF09 | Evidencia confiable y clasificación conservadora. | No inferir permisos a partir de funcionamiento; estado desconocido si evidencia insuficiente. |
| EC-RNF10 | Diagnóstico sin dependencia circular del ejecutable y sin información sensible. | Aun si el EXE está bloqueado antes de iniciarse, el operador puede completar ficha manual en papel/HTML autorizado; los fallos sin código explícito se marcan indeterminados. No activar otro programa para sortear bloqueo. |

## 11.5 · Reportes y manejo de evidencia

### Flujo de ejecución

1. Presentar utilidad, alcance y versión. Confirmar que el uso está permitido. Si no, usar solo checklist manual autorizado o finalizar.
2. Seleccionar diagnóstico básico (lectura offline), pruebas opcionales locales o checklist de conectividad/publicación.
3. Ejecutar lectura general y mostrar estado de cada prueba. Registrar qué pruebas se omitieron.
4. Solicitar consentimiento específico antes de cada conjunto que escriba, ejecute probe adicional o realice la única conexión HTTPS seleccionada.
5. Mostrar matriz de compatibilidad, pendientes y recomendaciones. Revisar antes de exportar.
6. Guardar exclusivamente el reporte saneado si el usuario elige una ubicación permitida; limpiar temporales propios; cerrar sin persistencia.
7. Validar manualmente permisos y canal. Tras autorización, compartir únicamente el resumen mínimo permitido. Actualizar la documentación de decisiones con conclusiones generales, no con datos corporativos.

### Estados y semántica

| Estado | Significado |
| --- | --- |
| DETECTADO | Indicio/presencia; aún no se prueba el comportamiento. |
| FUNCIONA | Prueba funcional ejecutada y criterio satisfecho. |
| NO FUNCIONA | Prueba ejecutada, pero no cumplió criterio. |
| NO DISPONIBLE | Capacidad no encontrada mediante método admisible; no descarta toda alternativa. |
| BLOQUEADO | Operación rechazada o constancia de restricción; no intentar sortearla. |
| NO COMPROBADO | Prueba omitida, cancelada o sin evidencia. |
| REQUIERE VALIDACIÓN MANUAL | Es una decisión de autorización, política o capacidad que el programa no puede determinar. |

La autorización se registra aparte como pendiente, aprobada o denegada, únicamente por evidencia humana. Un resultado FUNCIONA no concede autorización. Timeout y error se registran con categoría, duración y sugerencia (sin mensaje crudo sensible).

### Diagnóstico de fallos obligatorio · prioridad Must

**La evidencia del fallo es un producto, no un residuo de la prueba.** El objetivo es que una sesión de diagnóstico produzca información útil aunque ninguna función de la aplicación evaluada pueda desplegarse. No confundir «no arrancó», «arrancó pero falló», «se rechazó una operación», «no probado» y «causa desconocida». El Checker no puede capturar por sí mismo un bloqueo que ocurre antes de que exista su proceso; la ficha manual independiente cubre ese caso en la medida en que Windows o el responsable muestren información. No se garantiza obtener la causa exacta si el sistema no la revela.
#### 1. Fronteras y evidencia por etapa

| Etapa | Qué se debe identificar | Fuente admisible |
| --- | --- | --- |
| Entrega | Archivo inaccesible, transferencia rechazada, artefacto incompleto o discrepancia de huella del propio paquete. | Mensaje mostrado por canal autorizado; comprobación del paquete propio si accesible; anotación manual. |
| Antes de crear proceso | No inicia, diálogo de Windows, ejecución denegada, archivo no accesible o formato incompatible, si el error lo dice. | Mensaje/código en pantalla; ficha manual. No asumir que se trata de antivirus o política sin evidencia. |
| Carga de runtime/dependencias | Runtime o DLL necesaria no disponible, arquitectura incompatible o fallo de carga, si es identificable. | Mensaje oficial mostrado por el arranque / excepción del propio artefacto de prueba. |
| Inicialización | Error antes de completar el primer paso, cierre inesperado, tiempo límite. | Primer marcador de ejecución visible y error propio disponible. |
| Capacidad individual | Operación exacta rechazada: leer, crear, escribir, renombrar, abrir SQLite, monitorizar, abrir HTML o probar destino HTTPS aprobado. | Resultado y excepción devueltos por la llamada de prueba, código nativo si existe, contexto mínimo, sin datos reales. |
| Exportación/cierre | Fallo de escritura de informe, interrupción, limpieza parcial o proceso acabado. | Resumen en pantalla, resultados anteriores en memoria o bitácora consentida; anotación manual si guardar no funciona. |

#### 2. Ficha de incidente por cada operación fallida o bloqueada

| Campo | Contenido obligatorio |
| --- | --- |
| Identificador | check\_id, incident\_id, run\_id, versión del propio artefacto y modalidad. |
| Etapa / operación | Paso exacto, por ejemplo arranque, load\_runtime, file\_write, sqlite\_open, html\_render, https\_connect o report\_save. |
| Resultado observado | Rechazo, error, cierre, fallo de condición, timeout o desconocido. No probado es un estado distinto. |
| Código real | Tipo de excepción y HRESULT, código Win32, salida del proceso, código SQLite o HTTP cuando sea devuelto por la propia operación. Conservar código exacto, incluido formato hexadecimal si existe; nulo si no se proporciona. No interpretar automáticamente un código como causa raíz. |
| Mensaje | Texto del error suficientemente preciso para diagnosticar, saneado de identificadores de personas, rutas, URLs internas, credenciales y datos corporativos. No volcar eventos, stack traces o logs crudos. |
| Evidencia / procedencia | Automática, observación manual, mensaje del SO o confirmación del responsable; fecha/hora, duración, último paso confirmado, fuente y si el artefacto inició. |
| Clasificación de causa | Categoría observada y breve explicación; causa confirmada, probable o indeterminada. Si no hay evidencia, declarar qué dato falta. |
| Impacto | Componente afectado de la aplicación evaluada y si bloquea prueba, modalidad o despliegue real. |
| Siguiente acción | Revisar compatibilidad/paquete propio, solicitar aclaración al responsable o TI mediante canal formal, esperar autorización o registrar pendiente. No intentar evadir controles. |

#### 3. Taxonomía de causas (no presumir causa por ausencia de ejecución)

| Categoría | Evidencia requerida |
| --- | --- |
| DELIVERY\_OR\_INTEGRITY | Canal rechaza entrega o huella comprobada del artefacto difiere de la esperada. |
| EXECUTION\_DENIED | Mensaje explícito de denegación o código de acceso denegado; mecanismo concreto solo si el mensaje/autoridad lo confirma. |
| RUNTIME\_MISSING | Mensaje o comprobación autorizada que evidencia ausencia del runtime requerido. |
| DEPENDENCY\_LOAD | Excepción de carga de biblioteca propia y dependencia concreta no sensible; contrastar con paquete de referencia. |
| ARCHITECTURE\_MISMATCH | Error de compatibilidad observado y contraste con arquitectura SO/paquete. |
| FILE\_ACCESS / STORAGE | Error en operación autorizada de archivo propio, lectura/escritura, falta de espacio o bloqueo de fichero; no examinar ACL ajenas. |
| DATABASE\_PROVIDER / DATABASE\_IO | Error de carga del proveedor SQLite o operación en base de prueba propia; código de proveedor si existe. |
| WATCHER / BROWSER\_CAPABILITY | Evento no recibido o comportamiento JS local no satisfecho; diferenciar timeout de política confirmada. |
| NETWORK\_RESOLUTION / CONNECTIVITY / TLS / HTTP | Resultado de la única petición aprobada si se realizó; error DNS/conexión/TLS/HTTP propio disponible. Código HTTP no prueba firewall. |
| REPORT\_EXPORT / CLEANUP | Guardado o limpieza de archivo propio rechazado; resultados anteriores permanecen disponibles cuando técnicamente posible. |
| CANCELLED / TIMEOUT / UNKNOWN | Cancelación, tiempo límite o evidencia insuficiente; no atribuir un fallo a políticas empresariales sin confirmación. |

En todos los casos: estado técnico separado de estado de autorización. Certeza CONFIRMADA si código/mensaje y evidencia lo sustentan, PROBABLE si la hipótesis es consistente pero no comprobada, INDETERMINADA si no se puede concluir. El método no busca identificar controles internos, descubrir excepciones de seguridad ni cambiar configuración.

#### 4. Cobertura cuando el Checker falla

- Antes de intentar: tener ficha manual impresa o documento previamente autorizado e independiente del EXE. Preguntar si se permite el intento; si la respuesta es negativa, no ejecutar.
- Si el EXE no inicia: registrar hora, versión/arquitectura de nuestro paquete, etapa, acción realizada, mensaje/código visible y si se abrió alguna ventana. Registrar la causa como indeterminada si Windows no aporta información. Si es necesario, solicitar al operador/TI evidencia del evento específico de nuestro propio artefacto por canal autorizado; no inspeccionar registros generales ni ejecutar herramientas alternativas para superar la restricción.
- Si inicia: emitir un marcador de inicio y de comienzo/fin/error por prueba. Cada colector captura sus propias excepciones esperadas y entrega resultado al runner. La frontera superior presenta fallo fatal y últimos resultados disponibles cuando el proceso aún puede responder. Retornar un código de salida documentado del Checker separado del código nativo subyacente.
- Recuperación parcial: por defecto, conservar resultados en memoria y mostrar texto copiable/anotable. Si el usuario autoriza escritura en la ubicación elegida, habilitar bitácora JSONL de resultados saneados con una entrada por prueba y flush tras cada resultado; no requiere base de datos, no genera archivos sin consentimiento ni persiste fuera del run. Reporte final usa esas entradas. Si falla el guardado, mostrar resumen y código/etapa del fallo sin intentar escribir en otras ubicaciones no autorizadas.
- Si el proceso termina inesperadamente, el último marcador guardado indica la etapa conocida, no la causa de la terminación. Si no se pudo guardar, completar ficha manual. No instalar servicios, watchers residentes ni un supervisor del sistema para capturar bloqueos.
- Si solo está permitido el checklist manual, documentar todo lo que el responsable pueda verificar de manera legítima, marcar lo restante NO COMPROBADO y conservar los resultados generales.
- No enviar información automáticamente; la ficha e informes permanecen en ubicación autorizada, y únicamente el resumen permitido se transfiere.

#### 5. Ejemplos sintéticos de la ficha

| Resultado | Código / evidencia | Causa | Decisión |
| --- | --- | --- | --- |
| EXE no inicia | Diálogo de denegación visible, no hay código numérico. | Ejecución denegada confirmada; mecanismo no identificado. | Detener intento y pedir aclaración al responsable competente. |
| Prueba de archivos falla al crear | Excepción de acceso denegado en archivo sintético; código nativo si disponible. | Operación de escritura denegada confirmada; razón administrativa desconocida. | No cambiar permisos; revisar ubicación autorizada. |
| SQLite no inicializa | Excepción de carga de proveedor del paquete propio. | Fallo de carga confirmado; causa raíz pendiente de validar en equipo propio. | Revisar dependencias y arquitectura del paquete. |
| HTTPS aprobado falla | Categoría de error devuelta por la consulta, sin URL ni respuesta cruda. | Causa de conexión según evidencia; no afirmar bloqueo específico si no lo dice. | Registrar y solicitar validación del canal. |
| Exportación fallida | Mensaje de error saneado; resultados visibles en consola. | Fallo de guardado; origen indeterminado si no hay código. | Conservar anotación manual autorizada. |

#### 6. Extensión del contrato de resultados

Por cada comprobación fallida añadir un objeto diagnostic (o lista si una operación genera múltiples incidencias) con stage, operation, native\_code (nulo si no existe), code\_system, exception\_type, message\_sanitized, observed\_at, evidence\_source, last\_completed\_step, cause\_category, confidence, cause\_summary, missing\_evidence y next\_action. El código de salida del proceso propio va en process\_exit\_code, diferenciado de native\_code. Agregar run\_state: not\_started / running / partial / completed / aborted. Si el proceso nunca inició, la ficha manual contiene run\_state = not\_started y método manual; no se crea un resultado automático ficticio. El HTML debe tener una sección visible «Diagnóstico de fallos» con filtros por módulo, etapa y nivel de certeza, y una tabla de pruebas no ejecutadas con su motivo. El resumen podrá incluir cobertura = comprobadas / solicitadas e incidencias con causa confirmada / incidencias registradas; nunca mostrar el porcentaje como autorización.

### Contrato JSON v1.0

```json
{
  "schema_version": "1.0",
  "checker_version": "0.1.0",
  "run_id": "demo-01",
  "mode": "manual",
  "timestamp": "2000-01-01T00:00:00Z",
  "synthetic": true,
  "checks": [
    {
      "id": "EC-R01",
      "status": "detected",
      "method": "local_read",
      "evidence": "Runtime candidato detectado (ejemplo)",
      "duration_ms": 50,
      "authorization": "pending",
      "impact": "desktop_runtime",
      "next_action": "Validar arranque WPF autorizado"
    },
    {
      "id": "EC-N08",
      "status": "not_tested",
      "method": "manual",
      "authorization": "pending",
      "impact": "publication",
      "next_action": "Confirmar destino permitido"
    }
  ]
}
```

Datos ficticios de ejemplo, no resultados del PC corporativo. Cada ID tendrá un estado final, método, modalidad, momento, duración cuando corresponda, evidencia mínima, código de error sanitizado, impacto, estado de autorización y acción siguiente. El reporte HTML usa los mismos datos, resumen por categoría y colores con etiquetas; incluye fecha y versión de Checker y límites del método. Si no se ejecutan pruebas, la cobertura muestra pendientes, no un porcentaje de éxito ficticio.

### Política de datos

- En memoria: solo datos necesarios, sin secretos ni información identificable. Excluir variables de entorno completas, command lines, credenciales, tokens, cookies, seriales, GUID de equipo, nombre de usuario/hostname, inventario de seguridad, información de otras máquinas, rutas sensibles, IP/MAC exactas, nombres de redes, URLs internas y contenido de archivos reales.
- Informe exportado: valores técnicos agregados (SO, arquitectura, RAM/espacio aproximados, versiones candidatas, presencia, semáforos de compatibilidad). Rutas o destinos elegidos no se incluyen en el informe. No anexar stdout/stderr crudo ni capturas de Windows.
- No incluir usuario real, IP, tokens, datos del negocio ni reporte corporativo en repositorios personales o plataformas externas. Nunca enviar automáticamente a repositorios, correo ni servicios externos.
- Almacenar únicamente en rutas corporativas permitidas. Retención por confirmar; temporales propios se limpian al finalizar. Si se interrumpe, ofrecer revisión de su propia carpeta de prueba en siguiente ejecución autorizada.

## 11.6 · Matriz de decisión de compatibilidad

| Evidencia necesaria | Decisión si resulta favorable y autorizada | Si no funciona / pendiente |
| --- | --- | --- |
| EC-R01 + R03 + R04 | C# / WPF .NET Framework 4.8 como candidato inicial. | Evaluar runtime moderno disponible/autorizado; no cambiar política. Si no autorizan EXE, detener despliegue real. |
| EC-R02 + R03/R04 del paquete concreto | Evaluar .NET moderno para producto si ofrece ventajas y está permitido. | Mantener candidato Framework o solicitar aprobación por canal formal. |
| EC-F02 + R09 | Importación XLSX directa con Open XML y archivos autorizados. | Validar otro formato autorizado (por ejemplo CSV) o ajustar proveedor; no automatizar servicios de datos sin autorización. |
| EC-F03/F06/F07/F08 + R10 + P07 | SQLite local privada, transacciones y ruta aprobada. | Identificar proveedor/ruta alternativa autorizada; no degradar historial a un método inconsistente. |
| EC-F09/F10 | Monitoreo automático de carpeta. | Mantener importación manual para demo y revisar disponibilidad de watcher. |
| EC-V01/V02/V03 | Visor HTML autónomo; probar filtros y barcode. | Ajustar JS/navegador o explorar visor corporativo nativo autorizado. |
| EC-N01/N08/N10 + P01–05 + N11 | Canal compartido persistente y posible adaptador de publicación; solo después de aprobación. | Demo HTML local con datos ficticios; no sustituye requisito de último visor disponible con PC apagado. |
| EC-P06/P07/P08 | Procedimiento de recuperación, privacidad y operación final aprobados. | Estado no apto para producción; conservar demo sintética y registrar pendiente. |

Clasificación de salida: CANDIDATO COMPATIBLE (prueba técnica superada, autorización aparte), CONDICIONAL, NO COMPATIBLE o NO EVALUADO. Un bloqueo es condición para no ejecutar esa modalidad, no una invitación a intentar otras sin permiso.

## 11.7 · Plan de implementación y trazabilidad

El plan técnico se descompone en tareas EC-T. Alcance mínimo: catálogo básico, HTML/checklist, ejecutable candidato y reporte; las pruebas auxiliares pueden incorporarse después sin bloquear una demostración con datos sintéticos.

| Tarea | Entregable verificable | Dependencia técnica |
| --- | --- | --- |
| EC-T01 | Catálogo de IDs, estados, contrato y política de datos. | fundamento. |
| EC-T02 | Runner CLI, consultas generales Windows/arquitectura/RAM y runtimes; errores aislados. | T01. |
| EC-T03 | Build reproducible Framework, versión/huella, prueba WPF y protocolo de evidencia cuando un artefacto no arranca; ficha pre-ejecución independiente. | T02. |
| EC-T04 | HTML offline y checklist manual imprimible. | T01. |
| EC-T05 | Pruebas controladas XLSX, disco, persistencia, SQLite. | T02–03. |
| EC-T06 | Watcher sintético y visor de prueba. | T04–05. |
| EC-T07 | Lectura mínima de red, consentimiento de conectividad, checklist de canal. | T01–02, aprobación explícita. |
| EC-T08 | JSON/HTML saneados y sección de diagnóstico por incidente, marcadores, bitácora parcial optativa, matriz y ficha manual. | T01–07 según alcance. |
| EC-T09 | QA en equipo propio, escenarios negativos, privacidad y empaquetado. | Todas; T01–08. |
| EC-T10 | Prueba autorizada por responsable en destino y soporte de decisión. | Todas; T09 y permiso; no bloquea MVP demo. |

### Estructura propuesta del repositorio (en equipo propio)

- src/Checker.Core: catálogo, contratos, sanitización, decisor.
- src/Checker.Cli: runner estándar, collectors autorizados, previsualización.
- probes/: fixtures XLSX, prueba WPF y SQLite separadas.
- fallback/: HTML estático, PowerShell opcional autorizado, checklist.
- tests/: pruebas unitarias, fixtures sintéticos, pruebas de integración propias y esquema de reporte.
- docs/: alcance, guía, matriz, protocolo y reporte ficticio.
- dist/: artefactos reproducibles, versiones y hashes. Excluir reportes de equipos reales de control de versiones.

## 11.8 · QA, protocolo y Definition of Done

| Prueba QA | Aceptación |
| --- | --- |
| EC-Q01 · Windows propio | Arranque en usuario estándar, catálogo básico produce resultados en plazo. |
| EC-Q02 · Herramientas ausentes | Detector retorna NO DISPONIBLE o NO COMPROBADO y continúa. |
| EC-Q03 · Bloqueo y timeout simulado | Ficha de fallo con etapa, código si existe, mensaje, fuente y certeza correctos; sin reintentos invasivos ni petición de elevación. |
| EC-Q04 · Solo lectura | Sin escritura, descarga, conectividad o cambios no consentidos en modo base. |
| EC-Q05 · Pruebas locales | XLSX ficticio, SQLite, watcher y recuperación cuando autorizados; temporales propios eliminados. |
| EC-Q06 · Reporte | JSON válido, HTML coherente, campos restringidos ausentes, previsualización y exportación optativa. |
| EC-Q07 · Offline / conectividad | Sin red, resultado parcial y reporte local; prueba puntual solo si autorizada. Comprobar en entorno de prueba propio. |
| EC-Q08 · Rendimiento | Medir bytes, memoria y duración; registrar diferencias de metas y optimizar sin ampliar alcance. |
| EC-Q09 · Manual | Simular EXE que nunca inicia y comprobar que se registra etapa, mensaje/código visibles o desconocido, versión y acción sin ejecutar software. |
| EC-Q10 · Destino y publicación | Solo si autorizado: resultado real, acceso lector y prueba de persistencia con PC apagado. Si no, queda pendiente. |
| EC-Q11 · Diagnóstico parcial | Simular caída de un colector y de exportación; resultados anteriores visibles, código de fallo y motivo de prueba no realizada. Con consentimiento, probar recuperación de las entradas propias guardadas antes de interrupción. |
| EC-Q12 · Diagnóstico indeterminado | Fallo sin mensaje/código no se atribuye falsamente a antivirus o políticas; indica evidencia faltante y acción autorizada. |

### Guion de sesión con un responsable autorizado (10–15 minutos estimados, sujeto a permiso)

- Antes: preparar artefactos con datos ficticios, comprobar que se permite cada modalidad y destino de reportes. Si no hay autorización, presentar demo en equipo propio.
- 0–2 min: explicar qué se mide, qué no se recoge, no requiere privilegios ni cambios de configuración.
- 2–5 min: diagnóstico básico o checklist manual; revisar hardware/Windows/runtime y estado general de red.
- 5–9 min: pruebas opcionales de arranque, escritura en ubicación elegida y visor local, si permitidas y sin interferir con trabajo.
- 9–12 min: revisar resultados, estado de autorización y canal de publicación disponible; registrar pendientes, no probar infraestructura.
- 12–15 min: previsualizar informe sanitizado, guardarlo únicamente si procede; cerrar y limpiar prueba propia. Programar prueba persistente con otro equipo autorizado aparte si es necesaria.

### Definition of Done

- [ ] Catálogo y criterios aprobados para implementación; alcance y privacidad revisados.
- [ ] El modo básico y el HTML/checklist funcionan en equipo propio; se entrega guía.
- [ ] Compilación reproducible, artefacto ligero y métricas registrados; firma/distribución según autorización.
- [ ] Errores, cancelación y bloqueos se gestionan sin cambios de configuración; pruebas de privacidad superadas.
- [ ] Se valida EC-RF11/EC-RNF10: evidencia de fallos por etapa, código disponible, causa/certeza, último paso y ruta manual aun si el EXE no inicia; probar exportación fallida y resultado parcial.
- [ ] Reportes JSON/HTML revisados y sin datos sensibles; no hay transferencias automáticas.
- [ ] Evidencia del equipo corporativo recogida solo con autorización, o estado pendiente claramente documentado.
- [ ] ADR de runtime, proveedor SQLite, ubicación, empaquetado y canal de publicación actualizado tras evidencia.

### Riesgos y decisiones abiertas

| Riesgo | Mitigación / siguiente decisión |
| --- | --- |
| EXE y scripts bloqueados | No intentar eludir; utilizar checklist manual autorizado; considerar aprobación formal de software. |
| Framework disponible pero paquete WPF/SQLite incompatible | Probar artefacto exacto, arquitectura y dependencias; mantener escenarios de demo independientes. |
| Carpeta escribible pero no autorizada para datos | Autorización de almacenamiento separada; solo fixtures hasta confirmar. |
| HTML se descarga pero no se ejecuta en canal | Prueba manual de interactividad y actualización misma referencia; explorar alternativas permitidas. |
| VPN/proxy o red imponen restricciones | Usar solo acceso existente autorizado; confirmar con responsable; no modificar políticas. |
| Reporte contiene datos sensibles | Sanitización de origen, allowlist de campos, revisión antes de guardado; exclusión de repositorios personales. |
| No hay tiempo para el Checker completo | Priorizar T01–04 y T08–09; dejar probes avanzadas pendientes y proteger la demostración sintética. |

## 11.9 · Fuera de alcance y control de cambios

- No escaneo de puertos, hosts, redes Wi-Fi ni dispositivos; no enumeración de infraestructura, AD/Entra, recursos compartidos, usuarios, grupos, servicios o controles de seguridad; no búsqueda de vulnerabilidades.
- No extracción de credenciales, tokens, claves, información de negocio, historial de navegación ni archivos reales. No consulta a servicios externos de IP pública.
- No desactivar/alterar firewall, proxy, VPN, políticas, antivirus, permisos, firma, allowlists, servicios o cualquier configuración corporativa.
- No instalación automática, persistencia, elevación, ejecución remota, servicio HTTP, escucha de red, telemetría, pruebas de carga sobre sistemas externos ni sincronización de informes.
- No afirmar que una aplicación corre en cualquier equipo; una prohibición debe respetarse.

| Versión | Cambio | Estado |
| --- | --- | --- |
| 0.1 | Alcance inicial, tres modalidades, informe y checklist. | Especificación previa. |
| 0.2 | Catálogo de equipo/runtimes/archivos/conectividad/visor, modalidad manual explícita, arquitectura, RF/RNF, QA, tareas y trazabilidad. | Plan preparado. |
| 0.3 | Diagnóstico obligatorio por frontera, evidencia precisa de error, fallback manual pre-arranque, contrato diagnostic, bitácora parcial con consentimiento, EC-RF11/EC-RNF10 y QA11–12. | Especificación actualizada; implementación y validación pendientes. |