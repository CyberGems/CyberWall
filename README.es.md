<p align="center">
  <a href="./README.md">English</a> · Español
</p>

<p align="center">
  <a href="https://cybergems.org/es/apps/cyberwall/">
    <img src="https://cybergems.org/banners/es/cyberwall.png" alt="Controla qué apps pueden conectarse" />
  </a>
</p>

<p align="center">
  <a href="https://github.com/CyberGems/CyberWall/releases/latest"><img src="https://img.shields.io/badge/Descargar-última-0891B2?style=for-the-badge" alt="Descargar la última versión" /><img src="https://img.shields.io/badge/Windows_10%2F11_(64--bit)-2563EB?style=for-the-badge" alt="Windows 10/11 (64 bits)" /></a>
  &nbsp;<a href="https://github.com/CyberGems/CyberWall/releases"><img src="https://img.shields.io/badge/Todas_las_versiones-30363D?style=for-the-badge&logo=github&logoColor=white" alt="Todas las versiones" /></a>&nbsp;<a href="https://github.com/CyberGems/CyberWall/blob/master/CHANGELOG.md"></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Licencia-GPL--3.0-1F2428.svg?style=flat-square&color=334155" alt="Licencia" />&nbsp;
  <img src="https://img.shields.io/badge/Plataforma-Windows_10%2F11-1F2428.svg?style=flat-square&color=334155" alt="Plataforma" />&nbsp;
  <img src="https://img.shields.io/badge/.NET-10.0-1F2428.svg?style=flat-square&logo=dotnet&logoColor=white&color=334155" alt=".NET" />&nbsp;
  <a href="https://github.com/CyberGems/CyberWall/wiki/Home-es"><img src="https://img.shields.io/badge/Wiki-Documentaci%C3%B3n-1F2428?style=flat-square&logo=gitbook&logoColor=white&color=334155" alt="Wiki" /></a>&nbsp;
  <a href="https://github.com/CyberGems/CyberWall/blob/master/CHANGELOG.md"><img src="https://img.shields.io/badge/Notas_de_la_versi%C3%B3n-475569?style=flat-square" alt="Notas de la versión" /></a>
</p>

---

<div align="center">

### Elige qué aplicaciones pueden conectarse, revisa las conexiones nuevas y conserva las reglas que te convengan.

</div>

<p align="center">
  <a href="https://cybergems.org/es/apps/cyberwall/">
    <img src="https://cybergems.org/featured/cyberwall-es.webp" alt="Vista destacada de CyberWall en escritorio" width="840" />
  </a>
</p>

---

## 📑 Table of Contents

- [👋 Introducción](#-introducción)
- [🖼️ Capturas](#️-capturas)
- [🛡️ ¿Por qué CyberWall?](#️-por-qué-cyberwall)
- [✨ Funciones principales](#-funciones-principales)
- [⬇️ Instalación](#️-instalación)
- [🧭 Cómo usar la app](#-cómo-usar-la-app)
- [🛠️ Stack tecnológico y arquitectura](#️-stack-tecnológico-y-arquitectura)
- [⌨️ Atajos de teclado](#️-atajos-de-teclado)
- [⭐ Dale una estrella a CyberWall](#-dale-una-estrella-a-cyberwall)
- [❤️ Donar](#️-donar)
- [📄 Licencia](#-licencia)
- [❓ Preguntas frecuentes](#-preguntas-frecuentes)
- [🔗 Ver también](#-ver-también)

<details>
<summary><strong>🔗 Related links (outside this README)</strong></summary>

- 🌐 [CyberWall en la web](https://cybergems.org/es/apps/cyberwall/) — resumen, descarga y guía de SmartScreen
- 📚 [Documentación y FAQ — Wiki](https://github.com/CyberGems/CyberWall/wiki/Home-es) — solución de problemas y guías detalladas
- 💾 [Releases](https://github.com/CyberGems/CyberWall/releases) — instaladores, versiones portátiles y changelog
- 🟣 [Suite CyberGems](https://github.com/CyberGems) — todas las apps de código abierto

</details>

---

## 👋 Introducción

Windows Firewall bloquea los intentos de conexión desconocidos bajo la política de denegación por defecto de CyberWall. CyberWall detecta el bloqueo, muestra un aviso y aplica la decisión como una regla de Windows Firewall. Las reglas básicas de DNS, DHCP, NTP y loopback siguen permitidas mientras la protección está activa. Usa Windows Filtering Platform y el Firewall avanzado integrado, sin controladores de terceros. La misma ventana muestra conexiones en vivo, estadísticas de tráfico, gestión de reglas e identidad clara de cada aplicación. Construido con **.NET 10** y **WPF**.

*Gratuito y de código abierto (GPL-3.0-only): sin anuncios, sin rastreo, sin SDK de analítica y sin datos enviados fuera de tu PC. Las gráficas de tráfico y los indicadores de actividad son métricas locales leídas de tu PC. Solo disfrútalo.*

- **Privacidad:** consulta [PRIVACY.es.md](PRIVACY.es.md). CyberWall no envía tus reglas ni tu historial de conexiones. Las conexiones que inicia están listadas ahí, incluidas las que inicia después de que pidas una acción, y ninguna contiene datos personales.

> 🌐 La interfaz admite varios idiomas. Consulta [Idiomas y localización](https://github.com/CyberGems/CyberWall/wiki/Languages-and-Localization-es) para ver la lista actual y cómo cambiarlos.

---

## 🖼️ Capturas

<p align="center">
  <img src="./docs/screenshots/main-es.png" alt="Ventana principal de CyberWall con gráfico de tráfico de red en vivo de 60s, grupos de reglas Permitidas y Bloqueadas, banderas por país y consumo activo" />
</p>
<p align="center"><em>Panel en tiempo real sobre Windows Filtering Platform con gráfica de subida y bajada en vivo, interruptores por regla, país de destino e indicadores de ancho de banda.</em></p>

<p align="center">
  <img src="./docs/screenshots/traffic-es.png" alt="Pestaña Tráfico de CyberWall con tarjetas de velocidad de subida y descarga, gráfico de tráfico en vivo de 60s y procesos con mayor consumo activo" />
</p>
<p align="center"><em>Pestaña Tráfico con velocidades en vivo de bajada y subida, totales transferidos de la sesión y las aplicaciones con mayor consumo de ancho de banda.</em></p>

Consulta la galería completa de capturas en [cybergems.org](https://cybergems.org/es/apps/cyberwall#capturas).

---

## 🛡️ ¿Por qué CyberWall?

La mayoría de los firewalls tradicionales dejan salir todo en silencio o te bombardean con complejas preguntas de IP/puerto. CyberWall adopta un enfoque más sencillo: **bloquea los intentos de conexión desconocidos hasta que autorizas ese programa concreto.** Las reglas básicas de DNS, DHCP, NTP y loopback siguen disponibles mientras la protección está activa.

Así es como CyberWall protege tu equipo frente a amenazas reales, en términos sencillos:

| Categoría de amenaza | Qué hace CyberWall |
| :--- | :--- |
| **Spyware y keyloggers** | Los intentos salientes de un ejecutable no autorizado se bloquean y muestran un aviso, así que el malware necesita tu decisión antes de llegar a un servidor remoto. |
| **Ransomware y balizas C2** | Los scripts y cargas no autorizados se bloquean bajo la denegación por defecto y quedan registrados para revisión. |
| **Ataques silenciosos por CLI y scripts** | Los bloqueos de herramientas de corta vida como `curl`, `powershell`, `ssh` y `git` se detectan mediante eventos de auditoría de Windows Filtering Platform. |
| **Sondas entrantes no solicitadas** | El perfil de denegación por defecto bloquea las conexiones entrantes no solicitadas. |
| **Shells inversos y acceso remoto** | Un intento saliente desconocido se bloquea y se presenta para que decidas, en lugar de pasar sin aviso. |

> [!TIP]
> CyberWall no instala ningún controlador de kernel. Usa los motores de filtrado y cortafuegos incluidos en Windows y cambia la directiva general y la subcategoría de auditoría solo mientras la protección está activa. El arranque aprovisiona las reglas de permiso antes de la denegación por defecto, y una tarea de recuperación restaura una directiva usable si el motor se detiene. Como con cualquier herramienta que cambia la configuración del cortafuegos, conviene conocer la recuperación e informar de un fallo de restauración.

---

## ✨ Funciones principales

- **Widget de tráfico de red flotante**: ventana compañera ligera para el escritorio con gráficos spline de velocidad en tiempo real, totales de sesión, vistas Completa, Compacta y Mini seleccionables desde el menú del widget y fijación siempre encima.
- **Panel ejecutivo de protección unificado**: diseño compacto en una sola fila que integra el interruptor maestro, selector de modo, onda de tráfico en vivo, escala dinámica y píldoras de velocidad con rangos de 1 min, 5 min y 10 min.
- **Filtro rápido por país**: banderas de país de destino en las reglas con filtrado en un clic, chips de filtro activo e insignias de múltiples países.
- **Búsqueda expandible animada**: resaltado de texto coincidente en tiempo real, contador de coincidencias e historial de búsquedas recientes en la cabecera de reglas.
- **Detección de descartes WFP en tiempo real**: detección de descartes en el kernel basada en eventos mediante la auditoría de Windows Filtering Platform (ID de evento `5157`). Intercepta con precisión los procesos CLI de vida corta (`git`, `curl`, `dotnet`, `ssh`) en milisegundos.
- **Aplicación nativa del cortafuegos**: las decisiones se aplican como reglas por aplicación en el Cortafuegos Avanzado de Windows (`HNetCfg.FwPolicy2`), con `netsh` y PowerShell como alternativas. Nunca se instala ningún filtro ni controlador propio.
- **Recuperación ante fallos**: mientras la protección está activa, una tarea programada revisa un archivo de latido cada dos minutos. Si el motor se detiene, la tarea restaura una directiva usable (bloquear entrante, permitir saliente), elimina las reglas Block y Killswitch que quedaron y desactiva la subcategoría de auditoría que activó CyberWall. Un cierre limpio restaura la acción entrante capturada al activar la protección y verifica el acceso saliente antes de desarmar la tarea.
- **Actualizaciones con verificación de integridad**: un aviso flotante muestra un adelanto de las notas, el progreso de descarga y la opción de elegir cuándo reiniciar. CyberWall verifica el paquete con la suma SHA-256 publicada antes de instalarlo.
- **Reglas inteligentes de toolchain y suite**: resuelve y autoriza automáticamente los ejecutables auxiliares de suites de desarrollo como Git (`git.exe`, `git-remote-https.exe`, `git-remote-http.exe`, `ssh.exe`, etc.).
- **Arquitectura denegar por defecto / lista blanca**: aplica una política estricta de bloqueo por defecto en entrada y salida, permitiendo solo las aplicaciones autorizadas por el usuario.
- **Avisos tipo GlassWire**: elegantes notificaciones de «Primera actividad de red» con insignias gráficas de dirección (`↑ Saliente` / `↓ Entrante`).
- **Visor de registro de conexiones dedicado**: registro de eventos en tiempo real con filtrado instantáneo (por programa, IP, puerto o PID), copia al portapapeles con un clic y acceso directo al archivo de registro.
- **Motor de tema visual (`ThemeCard`)**: las tarjetas de tema muestran una miniatura de la ventana pintada con las superficies de cada tema y el tinte de acento activo; tema y tinte comparten una tarjeta en Configuración y en la configuración rápida, con cambio instantáneo sin reiniciar. **CyberWall** conserva las superficies de obsidiana y azul marino profundos con su sello cian neón eléctrico, **Gris** usa carbón refinado y pizarra neutra, y **Claro** usa pizarra nítida y superficies claras.
- **Diez tintes de acento**: Cian (predeterminado), Azul, Violeta, Fucsia, Rosa, Rojo, Coral, Ámbar, Verde y Plata recolorean resaltados y acentos en los tres temas. Plata convierte el acento en gris monocromo.
- **Configuración rápida**: un asistente de tres pasos elige el idioma de la interfaz, el tema y el tinte de acento, el modo inicial del cortafuegos y las preferencias de bandeja o sonido de avisos, y luego resume el modo activo y el atajo global. Vuelve a abrirla cuando quieras desde **Configuración → General y apariencia → Mostrar configuración rápida**.
- **Búsqueda en Configuración**: un campo de búsqueda fijado filtra las seis secciones de Configuración mientras escribes, buscando en etiquetas, descripciones, títulos de sección, nombres de temas y tintes y etiquetas de opciones sin distinguir mayúsculas ni acentos. Todas las palabras deben aparecer en el mismo ajuste, y nunca se buscan valores actuales, rutas de archivo, secretos ni el contenido de los respaldos. `Ctrl+F` enfoca el campo y `Escape` limpia la consulta antes de salir de Configuración.
- **Selección de adaptador de red**: Monitorea el tráfico en modo **Automático** o fija un adaptador de red específico desde Configuración, el gráfico del encabezado, el Monitor de tráfico y el Widget flotante.
- **Chrome nativo de Windows 11**: esquinas redondeadas DWM puras con buffers de suavizado de subpíxeles, barra de título personalizada, iconos de navegación renovados y cuadrícula de posicionamiento multi-monitor.
- **Centro de notificaciones y diálogo Acerca de**: Centro de notificaciones integrado con ordenación por Fecha, Tipo o Aplicación, descarte individual de tarjetas al pasar el cursor y pausas temporizadas de avisos flotantes (1, 6, 12 o 24 horas, o hasta que los reactives), junto con un diálogo Acerca de compacto que busca actualizaciones, destaca el resultado y muestra la barra de la suite CyberGems. Pulsa el fondo para cerrarlo sin salir de la vista actual.
- **Seis idiomas de interfaz**: inglés, español, alemán, francés, italiano y portugués (Brasil), con un catálogo JSON por idioma, detección automática del idioma del sistema en el primer arranque y cambio instantáneo sin reiniciar. El guard de CI verifica las claves; alemán, francés, italiano y portugués de Brasil aún no tienen revisor nativo registrado.
- **Almacenamiento persistente de reglas y respaldos verificados**: las reglas se guardan de forma atómica en `%ProgramData%\CyberWall\rules.json`. Los respaldos automáticos y manuales en formato `.cwbackup` (con verificación de integridad SHA-256) guardan reglas y preferencias con frecuencia diaria, semanal o al detectar cambios, conservan entre 1 y 7 copias automáticas (3 por defecto) en una carpeta personalizable y crean copias de seguridad automáticas antes de limpiar reglas o restaurar.
- **Bandeja del sistema y demonio en segundo plano**: integración con la bandeja, minimizar a la bandeja y soporte opcional para ejecutarse como Servicio de Windows en segundo plano (SYSTEM). Solo un host es propietario del motor de cortafuegos a la vez: la ventana abierta tiene prioridad y el servicio retoma la protección cuando se cierra.

---

## ⬇️ Instalación

### Instalación (recomendada)

1. Descarga el instalador más reciente desde [Releases](https://github.com/CyberGems/CyberWall/releases/latest)
2. Ejecuta el instalador `.exe` y sigue el asistente de instalación
3. Inicia CyberWall. No necesitas el SDK de .NET para usarlo.

> **Nota**: El filtrado de red real a nivel de kernel y la aplicación de las reglas del cortafuegos requieren privilegios de Administrador.

### 🛡️ Windows SmartScreen y avisos de antivirus

Windows puede mostrar un aviso de SmartScreen la primera vez que ejecutas el instalador de CyberWall: es una app de código abierto sin firmar, así que Windows aún no ha construido reputación para el archivo. Es lo esperado; el código fuente es público para que puedas inspeccionar exactamente qué hace.

Algunos motores de antivirus también marcan el instalador de vez en cuando. Es un falso positivo conocido de las heurísticas que se aplican a instaladores sin firmar: el ejecutable de la aplicación y el archivo portable no están marcados, y el archivo que descargas debe coincidir con el SHA256 publicado en las notas del release. Puedes verificarlo tú mismo comparando el hash, revisando el informe de VirusTotal enlazado en el release o compilando desde el código fuente.

Para continuar:

<details>
<summary><strong>Cómo ejecutar el instalador (paso a paso)</strong></summary>

Windows muestra este aviso para cualquier instalador sin un certificado de firma de código de pago; no significa que el archivo sea inseguro. No hagas clic en "No ejecutar":

1. Ejecuta el instalador `CyberWall-Setup.exe`. Windows puede mostrar el diálogo azul "Windows protegió tu PC".

![Aviso de Windows SmartScreen](https://cybergems.org/branding/smartscreen-warning.svg)

2. Haz clic en el pequeño enlace **Más información**. El diálogo expandido muestra tu instalador: `CyberWall-Setup.exe`.

![Diálogo de SmartScreen tras Más información](https://cybergems.org/branding/smartscreen-runanyway.svg)

3. Haz clic en **Ejecutar de todos modos**. El instalador arranca con normalidad.

Puedes verificar el archivo de forma independiente: compara el SHA con el release de GitHub, escanéalo en VirusTotal o compila desde el código fuente. Más detalles: [guía de SmartScreen en el sitio web](https://cybergems.org/es/download#smartscreen).

</details>

#### Si el navegador o Defender bloquean la descarga

- **Microsoft Edge**: abre Descargas con `Ctrl+J`, haz clic en el menú `…` del archivo bloqueado, elige **Mantener** y luego **Mostrar más → Mantener de todos modos**.
- **Google Chrome**: abre Descargas con `Ctrl+J`, haz clic en la flecha junto al archivo bloqueado y elige **Mantener**.
- **Windows Defender**: si el archivo queda en cuarentena después de mantenerlo, abre **Seguridad de Windows → Protección antivirus y contra amenazas → Historial de protección**, selecciona la entrada de CyberWall y elige **Permitir en el dispositivo**.

Si el instalador sigue bloqueado, el archivo portable del mismo release contiene la misma aplicación y no está marcado. Los falsos positivos también se pueden reportar a Microsoft desde el [formulario de envío](https://www.microsoft.com/en-us/wdsi/filesubmission).

### 🔏 Política de firma de código (Code signing policy)

CyberWall aún no está firmado. Ninguna app de CyberGems cumple hoy los requisitos de la firma gratuita para código abierto y todavía no se ha obtenido ningún certificado de firma de código. Si el proyecto recibe donaciones, se destinarían a adquirir uno.

CyberWall lo mantiene [CyberGems](https://github.com/CyberGems), que también es el committer, revisor y aprobador de cada release. Las compilaciones se generan con GitHub Actions a partir de commits etiquetados. Todos los releases publicados hasta ahora están sin firmar y se identifican por el SHA256 de sus notas del release. La wiki explica el estado actual: [Code signing policy](https://github.com/CyberGems/CyberWall/wiki/Code-signing-policy-es).

---

## 🧭 Cómo usar la app

CyberWall vive en la bandeja y pregunta antes de que un programa desconocido salga a internet; el filtrado real requiere privilegios de Administrador.

1. Mantén el modo predeterminado, que pregunta antes de cada conexión, y acepta la elevación cuando se solicite.
2. Cuando aparezca un aviso de conexión, revisa el nombre de la app, su ruta y el destino.
3. Elige **Permitir siempre** para las apps de confianza, **Bloquear** para el resto o **Permitir una vez** para probar durante unos diez minutos.

Las decisiones se convierten en reglas del Cortafuegos de Windows guardadas en `%ProgramData%\CyberWall\rules.json`. Una tarea programada restaura la política original si CyberWall se detiene de forma inesperada, para que el equipo nunca quede bloqueado. También puedes configurar respaldos automáticos `.cwbackup` (de 1 a 7 copias, carpeta personalizable) o restaurar reglas y ajustes desde **Configuración → Respaldos**.

Consulta [¿Cómo se usa CyberWall?](https://github.com/CyberGems/CyberWall/wiki/How-Do-You-Use-es) para ver ejemplos cotidianos y las guías completas de la wiki.

---

## 🛠️ Stack tecnológico y arquitectura


### Requisitos del sistema

| Requisito | Mínimo |
|---|---|
| **Sistema operativo** | Windows 10 de 64 bits o posterior |
| **Arquitectura** | x64 |
| **Procesador** | Doble núcleo a 1 GHz o equivalente |
| **Memoria** | 2 GB |
| **Espacio en disco** | ~100 MB |
| **Entorno de ejecución** | Runtime de escritorio .NET 10 incluido |
| **Privilegios** | Administrador (necesario para el filtrado WFP) |

- **Plataforma**: Windows 10 / 11 (x64)
- **Framework**: .NET 10 + WPF (UI nativa)
- **Núcleo de filtrado**: `fwpuclnt.dll` (API de WFP en modo usuario), Cortafuegos Avanzado de Windows (`HNetCfg.FwPolicy2`) y registro de eventos de auditoría de seguridad (`EventLogWatcher`).

```
CyberWall.slnx
├── src/CyberWall.Common/   -> Modelos base (AppRule, ConnectionEvent), catálogos I18n, configuración
├── src/CyberWall.Service/  -> WfpEngine, WfpBlockWatcher, RealFirewall, ConnectionMonitor, RuleStore
├── src/CyberWall.UI/       -> UI WPF sin marco, controles ThemeCard, ConnectionPopup, TrayService, Diálogos
└── tests/CyberWall.Tests/  -> Pruebas unitarias de reglas, paquetes, configuración, traducciones y nombres de regla
```

#### Traducciones

La interfaz se distribuye en inglés, español, alemán, francés, italiano y portugués (Brasil). Cada idioma es un catálogo JSON en `src/CyberWall.Common/I18n/Locales/` con el mismo conjunto de claves, y la lista de idiomas vive solo en `src/CyberWall.Common/I18n/Languages.cs`; el runtime, el selector de Configuración, el asistente de primer arranque y el instalador la leen de ahí. Antes de confirmar un cambio de texto, ejecuta:

```powershell
pwsh -File scripts/check-i18n.ps1
```

Falla si falta una clave, si un valor está vacío, si un marcador `{0}` no coincide, si sobra una clave, si queda un literal en XAML o si un idioma del instalador no tiene sus mensajes. El inglés es el idioma de referencia y el de respaldo.

### Compilar desde el código fuente (desarrolladores)

Solo necesario si quieres modificar CyberWall o compilarlo tú mismo; los usuarios normales pueden omitir esta sección.

#### Requisitos previos
- Windows 10/11 (x64)
- .NET 10 SDK

#### Compilación y ejecución

```powershell
# Compilar la solución
dotnet build

# Ejecutar las pruebas
dotnet test

# Ejecutar la prueba E2E de escritorio (PowerShell elevado)
.\scripts\Test-DesktopE2E.ps1

# Ejecutar con privilegios de Administrador (filtrado WFP real)
.\dev-admin.ps1

# Sesión de desarrollo estándar (filtrado simulado si no está elevado)
.\dev.ps1
```

> **Nota**: El filtrado de red real a nivel de kernel y la aplicación de las reglas del cortafuegos requieren privilegios de Administrador.

> **Prueba E2E de escritorio**: `scripts/Test-DesktopE2E.ps1` arranca la app real con un perfil aislado, recorre el onboarding, comprueba que el tema persiste tras relanzar, elige el tinte de acento Rose y comprueba que se recarga en Ajustes, mueve y redimensiona la ventana principal, abre y cierra el widget flotante de tráfico, el diálogo Acerca de y el menú de la bandeja, arrastra el widget y comprueba que la posición y el tamaño de la ventana principal y la posición arrastrada del widget se restauran tras otro relanzamiento, comprueba las preferencias restauradas de gráfico y totales de sesión del widget y que sus entradas del menú quedan deshabilitadas en modo compacto, maximiza la ventana principal sobre el área de trabajo, desactiva el anclaje Siempre encima del widget, activa el modo compacto del widget, hace doble clic en el widget para activar y desactivar el modo compacto, y luego cambia la interfaz a español y comprueba que la interfaz traducida, el ajuste de idioma, la ventana maximizada sobre el área de trabajo y los límites normales restaurados al desmaximizar, las etiquetas del widget flotante, las del menú de la bandeja, el texto del diálogo Acerca de, el estado de Siempre encima, la preferencia de modo compacto y las entradas deshabilitadas de gráfico y sesión persisten tras otro relanzamiento. Necesita una sesión de PowerShell elevada porque `CyberWall.exe` requiere Administrador; el perfil aislado deja intacto el perfil real de ProgramData.

> **Configuración de firma**: las notas para mantenedores en [`.github/SIGNING.md`](.github/SIGNING.md) describen una posible configuración con SignPath. No está activa porque el proyecto no cumple todavía los requisitos.

### 🔍 Cómo funciona

1. **Aplicación de denegación por defecto**: mientras la protección está activa, la directiva general del firewall bloquea tráfico entrante y saliente. CyberWall conserva sus reglas básicas y las de permiso guardadas, así que las apps autorizadas y los servicios esenciales siguen funcionando.
2. **Detección del bloqueo**: Windows Firewall descarta el intento. `WfpBlockWatcher` lee el evento 5157 de Seguridad, resuelve la ruta del dispositivo NT (p. ej. `\device\harddiskvolume3\...`) a una ruta Win32 (`C:\...`) y elimina los desencadenantes duplicados con debounce. CyberWall aplica entonces una regla de bloqueo temporal mientras el aviso está abierto. La política de auditoría que habilita se restaura al detener CyberWall.
3. **Aviso interactivo**: aparece una ventana emergente sin marco e intrusiva en la esquina de pantalla de tu elección mostrando el icono de la aplicación, el nombre, el protocolo, el extremo de destino y la insignia gráfica de dirección (`↑ Saliente` / `↓ Entrante`).
4. **Aplicación de reglas**: CyberWall aplica la decisión seleccionada al proceso pendiente como una regla del Cortafuegos de Windows. **Permitir siempre** y **Bloquear** guardan una regla persistente en `rules.json` y actualizan el motor del cortafuegos, mientras que **Permitir una vez** mantiene la decisión solo para la sesión actual.
5. **Recuperación de la política**: mientras la protección está activa, una tarea programada vigila un archivo de latido. Si el motor se detiene, la tarea restaura una directiva usable (bloquear entrante, permitir saliente), elimina las reglas Block y Killswitch que quedaron y desactiva la subcategoría de auditoría que activó CyberWall.

### 🌍 Ayuda a traducir

¿Encontraste una redacción mejor o un error en una traducción? Abre un pull request contra el catálogo de un idioma en este repositorio. Cambia solo el valor traducido, usa un pull request por idioma y ejecuta la verificación de localización antes de enviarlo. Consulta la [guía de traducciones](https://cybergems.org/es/translations/) o la [ruta del catálogo y el comando](https://github.com/CyberGems/CyberWall/wiki/Languages-and-Localization-es).

---

## ⌨️ Atajos de teclado

CyberWall se maneja con avisos de conexión y el menú de la bandeja. Los atajos globales funcionan desde cualquier aplicación; el resto actúa sobre la barra de título de la ventana principal.

| Atajo | Acción |
|---|---|
| `Alt+Shift+W` | Muestra u oculta CyberWall desde cualquier aplicación (configurable) |
| `Alt+Shift+F2` | Muestra u oculta el widget flotante de tráfico desde cualquier aplicación (configurable) |
| `F1` | Muestra u oculta Acerca de |
| `Alt+M` / `Alt+N` | Abre el menú Más / las notificaciones |
| `Alt+U` / `Alt+W` | Busca o aplica una actualización / muestra u oculta el widget de tráfico |
| `Ctrl+1` ... `Ctrl+4` | Cambia a Cortafuegos, Tráfico, Conexiones o Estadísticas |
| `Ctrl+5` o `Ctrl+,` | Abre Configuración |
| `Ctrl+F` | Enfoca el campo de búsqueda de Configuración |
| `Ctrl+/` | Abre la hoja de atajos de teclado |
| `Win+Arriba` / `Win+Abajo` | Maximiza / restaura o minimiza (gestos de Windows) |
| `Alt+F4` | Cierra la app, incluso si la X está configurada para minimizar a la bandeja |

Referencia completa: [Settings](https://github.com/CyberGems/CyberWall/wiki/Settings-es) y [Atajos de teclado](https://github.com/CyberGems/CyberWall/wiki/Keyboard-Shortcuts-es).

---

## ⭐ Dale una estrella a CyberWall

¿Te sirve **CyberWall**? Deja una ⭐ en GitHub para apoyar el desarrollo y ayudar a más personas a encontrarla.

<p align="center">
  <a href="https://github.com/CyberGems/CyberWall">
    <img src="https://cybergems.org/media/star/cyberwall-star-es.gif" alt="Dale una estrella a CyberWall en GitHub" width="680" />
  </a>
</p>

---

## ❤️ Donar

**CyberWall** es 100% gratis y de código abierto. Si te resulta útil, por favor considera [donar](https://cybergems.org/es/donate) o [dar una estrella al repo en GitHub](https://github.com/CyberGems/CyberWall) para apoyar el desarrollo continuo. [Lee la historia completa](https://cybergems.org/es/about/) del proyecto. ¡Gracias! 🙏

<p align="center">
  <a href="https://github.com/sponsors/CyberGems"><img src="https://img.shields.io/badge/Sponsor-GitHub-EA4AAA?style=for-the-badge&logo=githubsponsors&logoColor=white" alt="Patrocinar CyberGems en GitHub" /></a>
</p>

<p align="center">
  <a href="https://www.paypal.com/donate/?hosted_button_id=M4PY3UPJA5Y6Q"><img src="https://img.shields.io/badge/Donar-PayPal-0070BA?style=for-the-badge&logo=paypal" alt="Donar con PayPal" /></a>
</p>

<p align="center">
  <a href="https://ko-fi.com/cybergems"><img src="https://img.shields.io/badge/Apóyame_en_Ko--fi-FF5E5B?style=for-the-badge&logo=ko-fi&logoColor=white" alt="Apóyame en Ko-fi" /></a>
</p>

<p align="center">
  <a href="https://buymeacoffee.com/cybergems"><img src="https://img.shields.io/badge/Invítame_a_un_café-FFDD00?style=for-the-badge&logo=buy-me-a-coffee&logoColor=black" alt="Invítame a un café" /></a>
</p>

<div align="center">

<details>
<summary><b>Donaciones cripto (BTC, ETH, USDT, LTC, DOGE): haz clic para ver las direcciones</b></summary>

| Activo | Dirección | QR |
|---|---|---|
| **<img src="src/CyberWall.UI/Assets/donate/btc.svg" width="18" height="18" alt="" />&nbsp;&nbsp;BTC** | <pre><code>bc1q5mxzz05nmvsheqzx7970euswta3fksxzcfzag4</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-btc.png" width="90" height="90" alt="QR de BTC" /> |
| **<img src="src/CyberWall.UI/Assets/donate/eth.svg" width="18" height="18" alt="" />&nbsp;&nbsp;ETH** | <pre><code>0x79b703Ec0f77493679Fcd280aF3b983E20c580B8</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-eth.png" width="90" height="90" alt="QR de ETH" /> |
| **<img src="src/CyberWall.UI/Assets/donate/usdt.svg" width="18" height="18" alt="" />&nbsp;&nbsp;USDT (ERC20 / BEP20)** | <pre><code>0x79b703Ec0f77493679Fcd280aF3b983E20c580B8</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-eth.png" width="90" height="90" alt="QR de USDT" /> |
| **<img src="src/CyberWall.UI/Assets/donate/usdt.svg" width="18" height="18" alt="" />&nbsp;&nbsp;USDT (TRC20)** | <pre><code>TSVbSk1HSyZ1NprCnAYiw56ECwXgH887mD</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-usdt-tron.png" width="90" height="90" alt="QR de USDT TRC20" /> |
| **<img src="src/CyberWall.UI/Assets/donate/ltc.svg" width="18" height="18" alt="" />&nbsp;&nbsp;LTC** | <pre><code>LWGnEHgcFCE2BRkzLnsdPDD8Y8ZeDK577X</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-ltc.png" width="90" height="90" alt="QR de LTC" /> |
| **<img src="src/CyberWall.UI/Assets/donate/doge.svg" width="18" height="18" alt="" />&nbsp;&nbsp;DOGE** | <pre><code>DRJ8XKP6PiSZ2amMWDeBawkfD2Sy2WTBsy</code></pre> | <img src="src/CyberWall.UI/Assets/donate/qr-doge.png" width="90" height="90" alt="QR de DOGE" /> |

> ⚠️ Envía solo el activo seleccionado en la red indicada. Usar la red incorrecta provocará la pérdida permanente de fondos.

</details>

</div>

---

## 📄 Licencia

CyberWall se distribuye bajo los términos de la Licencia Pública General GNU v3.0 (`GPL-3.0-only`). Consulta [LICENSE](LICENSE) para el texto completo de la licencia.

Este proyecto usa asistentes de programación con IA. Consulta la [declaración de uso de IA](AI-DISCLOSURE.es.md).

Copyright (C) 2026 CyberGems

---

## ❓ Preguntas frecuentes

Para preguntas frecuentes, guías de solución de problemas e instrucciones detalladas de configuración, visita las [Preguntas frecuentes](https://github.com/CyberGems/CyberWall/wiki/FAQ-es) o la [documentación en línea](https://cybergems.org/es/docs/cyberwall/FAQ).

---

<p align="center">
  <strong>¡Gracias por usar CyberWall! 🎉</strong><br><br>
  Creado por <a href="https://cybergems.org/es/">CyberGems</a>
</p>

<p align="center">
  <a href="https://www.reddit.com/submit?url=https%3A%2F%2Fcybergems.org%2Fes%2Fapps%2Fcyberwall%2F&title=CyberWall%3A%20herramienta%20de%20escritorio%20gratuita%20y%20de%20c%C3%B3digo%20abierto%20para%20Windows"><img src="https://img.shields.io/badge/Compartir_en_Reddit-FF4500?style=for-the-badge&logo=reddit&logoColor=white" alt="Compartir en Reddit" /></a>
  &nbsp;<a href="https://twitter.com/intent/tweet?text=CyberWall%3A%20herramienta%20de%20escritorio%20gratuita%20y%20de%20c%C3%B3digo%20abierto%20para%20Windows&url=https%3A%2F%2Fcybergems.org%2Fes%2Fapps%2Fcyberwall%2F"><img src="https://img.shields.io/badge/Compartir_en_X-1DA1F2?style=for-the-badge&logo=x&logoColor=white" alt="Compartir en X" /></a>
  &nbsp;<a href="https://www.facebook.com/sharer/sharer.php?u=https%3A%2F%2Fcybergems.org%2Fes%2Fapps%2Fcyberwall%2F"><img src="https://img.shields.io/badge/Compartir_en_Facebook-1877F2?style=for-the-badge&logo=facebook&logoColor=white" alt="Compartir en Facebook" /></a>
  &nbsp;<a href="mailto:?subject=CyberWall%3A%20herramienta%20de%20escritorio%20gratuita%20y%20de%20c%C3%B3digo%20abierto%20para%20Windows&body=CyberWall%3A%20herramienta%20de%20escritorio%20gratuita%20y%20de%20c%C3%B3digo%20abierto%20para%20Windows%20https%3A%2F%2Fcybergems.org%2Fes%2Fapps%2Fcyberwall%2F"><img src="https://img.shields.io/badge/Compartir_por_Email-EA4335?style=for-the-badge&logo=gmail&logoColor=white" alt="Compartir por correo" /></a>
  &nbsp;<a href="https://t.me/share/url?url=https%3A%2F%2Fcybergems.org%2Fes%2Fapps%2Fcyberwall%2F&text=CyberWall%3A%20herramienta%20de%20escritorio%20gratuita%20y%20de%20c%C3%B3digo%20abierto%20para%20Windows"><img src="https://img.shields.io/badge/Compartir_en_Telegram-26A5E4?style=for-the-badge&logo=telegram&logoColor=white" alt="Compartir en Telegram" /></a>
  &nbsp;<a href="https://www.linkedin.com/sharing/share-offsite/?url=https%3A%2F%2Fcybergems.org%2Fes%2Fapps%2Fcyberwall%2F"><img src="https://img.shields.io/badge/Compartir_en_LinkedIn-0A66C2?style=for-the-badge&logo=linkedin&logoColor=white" alt="Compartir en LinkedIn" /></a>
</p>

---

## 🔗 Ver también

Más aplicaciones gratuitas, de código abierto y con la privacidad primero de [**CyberGems**](https://github.com/CyberGems):

| App | Descripción |
|:---:|---|
| 🕐&nbsp;[**CyberClock**](https://github.com/CyberGems/CyberClock#readme) | Reloj de escritorio con analógico y digital, calendario, temporizador, cronómetro y módulo de relajación. |
| 📢&nbsp;[**CyberFeeds**](https://github.com/CyberGems/CyberFeeds#readme) | Lector RSS y Atom de alto rendimiento y local-first, creado para la velocidad, la privacidad y la lectura limpia. |
| 🚀&nbsp;[**CyberLauncher**](https://github.com/CyberGems/CyberLauncher#readme) | Lanzador de aplicaciones de Windows con esquinas calientes, programador, monitor de sistema y terminal integrada. |
| 💻&nbsp;[**CyberManager**](https://github.com/CyberGems/CyberManager#readme) | Gestor de tareas ligero y de alto rendimiento, virtualizado y nativo de NT, una potente alternativa al Administrador de Tareas. |
| 📝&nbsp;[**CyberNotes**](https://github.com/CyberGems/CyberNotes#readme) | App de notas centrada en la privacidad con texto enriquecido, carpetas, pestañas y almacenamiento local protegido con bcrypt. |
| ⚡&nbsp;[**CyberPaste**](https://github.com/CyberGems/CyberPaste#readme) | Gestor de portapapeles con la privacidad primero para texto, código, imágenes, HTML y archivos. |
| 📸&nbsp;[**CyberSnap**](https://github.com/CyberGems/CyberSnap#readme) | Suite de captura y anotación de pantalla con herramientas vectoriales, OCR de alta velocidad, grabación de pantalla y selector de color. |
| ⭐&nbsp;[**CyberTray**](https://github.com/CyberGems/CyberTray#readme) | Lanzador de bandeja de alto rendimiento con hotspots, monitoreo de sistema, gestor de procesos y una estantería con búsqueda de apps, archivos y enlaces. |
| 💫&nbsp;[**CyberViewer**](https://github.com/CyberGems/CyberViewer#readme) | Visor y editor de imágenes completo diseñado para usuarios casuales y avanzados. |

➡️ **[Todas las aplicaciones en cybergems.org](https://cybergems.org/es/)**
