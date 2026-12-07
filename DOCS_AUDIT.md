# Auditoría documental de CyberWall

**Fecha:** 2026-12-07
**Commit auditado:** `f2a6c28` (rama `master`, árbol limpio salvo `.perch/`, alineada con `origin/master`)
**Última versión publicada según GitHub:** `v2.5.5`, publicada el 2026-11-24. Hay 60 commits entre esa etiqueta y `f2a6c28`.
**Alcance en el repo:** `README.md`, `README.es.md`, `CHANGELOG.md`, `PRIVACY.md`, `PRIVACY.es.md`, `AI-DISCLOSURE.md`, `AI-DISCLOSURE.es.md`, `.github/release-template.md`, manifiestos `winget-*.yaml`, workflows y scripts de guard cuando sustentan una afirmación documental, `CyberWall.iss`, `Directory.Build.props`, catálogos i18n y `LICENSE`. `docs/PORTABLE.md` no existe.
**Alcance en la wiki:** las 15 parejas EN/ES de `C:/CyberGems/CyberWall.wiki`, más `_Sidebar.md` y `_Footer.md`.
**Alcance en `_Website` (segunda pasada, solo lectura):** `src/data/apps/cyberwall.json`, `public/suite.json`, la entrada `cyberwall` de `src/data/translation-status.json`, la fila CyberWall de `src/data/suite-i18n.md`, `docs/screenshots.md`, `docs/screenshots-log.md` y `public/screenshots/cyberwall/*`.
**Naturaleza de la auditoría original:** solo lectura. No se modificó código, no se abrió la app y no se aplicaron las correcciones propuestas. Se hizo `git fetch --all --prune` en CyberWall y en `_Website` antes de empezar. En `_Website` no se editó ni stageó nada. `AGENTS.md` se leyó y es archivo protegido: no se ha editado ni stageado.

**Actualización posterior a la autorización (2026-12-07):** Carlos autorizó aplicar las propuestas. Se aplicaron en el repo, la wiki y `_Website` todos los hallazgos salvo P-11 y todo lo relacionado con WinGet, que queda excluido hasta nueva orden. A petición del mantenedor, se eliminó la palabra "telemetry" del texto visible: ahora se habla de métricas locales o de gráficas de tráfico en vivo. Las citas exactas de este informe se conservan como evidencia histórica de la auditoría. No se modificó código, no se abrió la app y no se tocaron assets ni `public/suite.json`.

## Método y límites

Cada afirmación se contrastó con código, manifiestos, catálogos de los seis idiomas, workflows y artefactos reales. La verificación es estática: lectura de fuentes, búsquedas exactas, `git log`, guard de localización y consultas a la API de GitHub. Se ejecutó `scripts/check-i18n.ps1` en Windows PowerShell 5.1: `6 languages, 6 catalogs, 670 keys, 6 installer languages, 42 installer messages; no problems found`. El árbol quedó igual que antes de la comprobación.

Se consultaron `releases/latest`, tags, assets, check-runs y estado de commits de `CyberGems/CyberWall`, y el estado de `CyberGems/winget-pkgs`. Las capturas web se inspeccionaron visualmente en su tamaño publicado; no se han regenerado ni sustituido, porque hacerlo exigiría abrir la app. No se abrieron enlaces externos de marketing, banners, shields ni VirusTotal: quedan fuera de esta pasada.

Los hallazgos se separan en «Confirmados» y «Necesita decisión de Carlos». Los de `_Website` se agrupan en «Ficha en _Website», dentro del mismo informe, con propuesta exacta aunque no se aplique ahora. Las propuestas usan marcadores `{version}` cuando el texto debe permanecer vigente; los números aparecen solo en contexto histórico o en `CHANGELOG.md`.

## Resumen

| Prioridad | Nº |
|---|---|
| Alta | 3 |
| Media | 11 |
| Baja | 6 |
| **Total** | **20** |

---

## Hallazgos confirmados en el repo

### P-01 · Alta · `README.md:64,92,98-102,259`, `README.es.md:64,92,98-102,259`: el bloqueo por defecto y la retención en kernel se describen de forma absoluta

**Estado:** confirmado.

**Cita exacta:**

> `nothing gets out unless you allow that specific executable`

> `**nothing accesses the internet unless you explicitly allow that specific program.**`

> `**Total Exfiltration Lock**: Even if malware ends up on your disk, it cannot upload your passwords, keystrokes, or documents to an attacker's server without an explicit prompt.`

> `Windows Filtering Platform safely holds the connection at the kernel level.`

**Evidencia:** `RealFirewall.cs:101-137` aprovisiona `CyberWall-Allow-Core-*` y las reglas guardadas antes de cambiar la política a `blockinbound,blockoutbound`, por lo que DNS, DHCP, NTP, loopback y las apps autorizadas no se detienen. `RealFirewall.cs:604-617` implementa `HoldApp` como una regla de bloqueo por aplicación, no como un filtro WFP propio, y su comentario indica que las apps de la Store pueden seguir filtrando en sockets ya establecidos. `WfpBlockWatcher.cs:14-16,50-54` detecta el evento de auditoría 5157 después de que Windows Firewall bloquea la conexión. `WfpEngine.cs:31-51` abre una sesión WFP y hace transaction begin/commit, sin instalar un filtro. La guía `Firewall-Engine.md:16-19` ya describe con precisión esos dos niveles.

**Propuesta EN (intro):**

```text
Unknown connection attempts are blocked by Windows Firewall under CyberWall's default-deny policy. CyberWall detects the block, shows a prompt and applies the decision as a Windows Firewall rule. Core service rules for DNS, DHCP, NTP and loopback stay allowed while protection is on.
```

**Propuesta ES:**

```text
Los intentos de conexión desconocidos son bloqueados por Windows Firewall bajo la política de denegación por defecto de CyberWall. CyberWall detecta el bloqueo, muestra un aviso y aplica la decisión como una regla de Windows Firewall. Las reglas básicas de DNS, DHCP, NTP y loopback siguen permitidas mientras la protección está activa.
```

**Propuesta EN (`How It Works`, pasos 1-2):**

```text
1. Default-deny enforcement: while protection is on, the machine-wide firewall policy blocks inbound and outbound traffic. CyberWall keeps its core-service and saved allow rules in place, so allowed apps and essential services keep working.
2. Block detection: Windows Firewall drops the attempt. WfpBlockWatcher reads Security event 5157 and resolves the executable path. CyberWall then applies a temporary block rule while the prompt is open.
```

**Propuesta ES:**

```text
1. Aplicación de denegación por defecto: mientras la protección está activa, la directiva general del firewall bloquea tráfico entrante y saliente. CyberWall conserva sus reglas básicas y las de permiso guardadas, así que las apps autorizadas y los servicios esenciales siguen funcionando.
2. Detección del bloqueo: Windows Firewall descarta el intento. WfpBlockWatcher lee el evento 5157 de Seguridad y resuelve la ruta del ejecutable. CyberWall aplica entonces una regla de bloqueo temporal mientras el aviso está abierto.
```

**Riesgo:** el usuario puede creer que toda salida, incluida la de servicios esenciales, se detiene antes de responder, o que CyberWall instala un filtro en kernel. La descripción correcta sigue siendo sólida sin afirmaciones absolutas.

### P-02 · Alta · `README.md:101-105`, `README.es.md:101-105`: «Zero Stability Risk» no es verificable

**Estado:** confirmado.

**Cita exacta:**

> `**Zero Stability Risk**: Unlike other firewalls that install invasive third-party kernel drivers ... CyberWall does not install any driver at all ... so there is nothing to break after an update.`

> `**Cero riesgo de estabilidad**: ... CyberWall no instala ningún controlador ... así que no hay nada que pueda romperse tras una actualización.`

**Evidencia:** no instalar un driver no implica riesgo cero. `RealFirewall.cs:119-137` cambia la directiva de todos los perfiles; `WfpBlockWatcher.cs:86-107` activa una subcategoría de auditoría del sistema y marca el cambio para recuperación; `PolicyRecovery.cs:8-18,116-135` existe precisamente porque un bloqueo inesperado puede dejar el equipo sin conectividad. El propio `en.json:16` admite que Windows puede no restaurar la directiva.

**Propuesta EN (sustituir el TIP):**

```text
CyberWall installs no kernel driver. It uses the filtering and firewall engines built into Windows and changes the machine-wide policy and audit subcategory only while protection is on. Start-up provisions the allow rules before default-deny, and a recovery task restores a usable policy if the engine dies. As with any tool that changes firewall configuration, keep the recovery path in mind and report a failed restore.
```

**Propuesta ES:**

```text
CyberWall no instala ningún controlador de kernel. Usa los motores de filtrado y cortafuegos incluidos en Windows y cambia la directiva general y la subcategoría de auditoría solo mientras la protección está activa. El arranque aprovisiona las reglas de permiso antes de la denegación por defecto, y una tarea de recuperación restaura una directiva usable si el motor se detiene. Como con cualquier herramienta que cambia la configuración del cortafuegos, conviene conocer la recuperación e informar de un fallo de restauración.
```

**Riesgo:** una promesa absoluta en la sección principal del README puede interpretarse como garantía y ocultar una condición de fallo documentada en el propio código y en la app.

### P-03 · Alta · `README.md:66,68`, `README.es.md:66,68`, `PRIVACY.md:3`, `PRIVACY.es.md:3`, `.github/release-template.md:21,38`, `Code-signing-policy.md:44`, `Code-signing-policy-es.md:44`: «telemetry» significa dos cosas distintas

**Estado:** confirmado.

**Cita exacta:**

> `no ads, no tracking, no telemetry and no analytics SDK`

> `no network telemetry and no analytics SDK` / `sin telemetría de red y sin SDK de analítica`

> `Live Firewall telemetry restored`

> `CyberWall has no telemetry, no accounts, no analytics and no crash reporting.`

**Evidencia:** no hay SDK de analítica, endpoint de telemetría ni servicio de cuentas. Las cifras de tráfico se calculan localmente desde el equipo. En cambio, release notes, capturas y ficha web usan «telemetry» como sinónimo de métricas locales. El lector ve «telemetría en vivo» y «sin telemetría» en documentos distintos sin una salvedad que los reconcilie.

**Propuesta EN (README):**

```text
Free and open source (GPL-3.0-only): no ads, no tracking, no network telemetry and no analytics SDK. The traffic graphs and activity indicators are local metrics read from your PC. Just enjoy it.
```

**Propuesta ES:**

```text
Gratuito y de código abierto (GPL-3.0-only): sin anuncios, sin rastreo, sin telemetría de red y sin SDK de analítica. Las gráficas de tráfico y los indicadores de actividad son métricas locales leídas de tu PC. Solo disfrútalo.
```

**Propuesta EN (PRIVACY y Code-signing policy):**

```text
CyberWall has no account, no network telemetry, no analytics SDK and no ads. Its speed graphs and activity indicators are local metrics read from your PC and stay on your screen.
```

**Propuesta ES:**

```text
CyberWall no tiene cuenta, telemetría de red, SDK de analítica ni anuncios. Sus gráficas de velocidad y sus indicadores de actividad son métricas locales leídas de tu PC y se quedan en pantalla.
```

**Propuesta EN (release notes):**

```text
- **Live traffic graph restored**: Background speed and activity callbacks now check thread-safe visibility and active-tab flags before marshaling to the UI dispatcher, keeping the Firewall graph, speed gauges and activity dots updating continuously.
```

**Propuesta ES:**

```text
- **Gráfica de tráfico en vivo restaurada**: Los callbacks de velocidad y actividad ahora comprueban indicadores seguros de visibilidad y pestaña activa antes de despachar al hilo de interfaz, manteniendo en movimiento la gráfica principal, los velocímetros y los puntos de actividad.
```

**Riesgo:** una contradicción aparente en privacidad y marketing. La aclaración conserva el nombre de producto y elimina la ambigüedad.

### P-04 · Media · `README.md:117,199,263`, `README.es.md:117,199,263`: la tarea de recuperación no restaura la política original

**Estado:** confirmado.

**Cita exacta:**

> `The default-deny profile policy is restored by a scheduled task if CyberWall stops unexpectedly, and the restore is verified by reading the policy back`

> `If CyberWall dies, the task restores the original firewall policy and removes the rules it left behind`

**Evidencia:** hay dos rutas distintas. La desactivación limpia (`RealFirewall.cs:184-236`) sí captura la acción entrante original, aplica `blockinbound,allowoutbound` y verifica el resultado. La tarea de emergencia (`PolicyRecovery.cs:116-135`) ejecuta una cadena fija: `netsh advfirewall set allprofiles firewallpolicy blockinbound,allowoutbound`, elimina `CyberWall-Block-*` y `CyberWall-Killswitch-*` y desactiva la auditoría si CyberWall la activó. No lee la acción entrante previa ni verifica la política. El código usa `try/catch` y `SilentlyContinue`, así que la recuperación es best-effort.

**Propuesta EN (sustituir las tres referencias):**

```text
While protection is on, an armed scheduled task checks a heartbeat file every two minutes. If the engine stops, the task restores a usable policy (block inbound, allow outbound), removes CyberWall's leftover Block and Killswitch rules and turns off the audit subcategory CyberWall enabled. A clean shutdown restores the inbound action captured at activation and verifies outbound access before disarming the task.
```

**Propuesta ES:**

```text
Mientras la protección está activa, una tarea programada revisa un archivo de latido cada dos minutos. Si el motor se detiene, la tarea restaura una directiva usable (bloquear entrante, permitir saliente), elimina las reglas Block y Killswitch que quedaron y desactiva la subcategoría de auditoría que activó CyberWall. Un cierre limpio restaura la acción entrante capturada al activar la protección y verifica el acceso saliente antes de desarmar la tarea.
```

**Riesgo:** el usuario espera que un fallback de emergencia recupere exactamente su configuración previa y con verificación. Conviene describir los dos caminos por separado.

### P-05 · Media · `Firewall-Engine.md:84-91`, `Firewall-Engine-es.md:84-91`: el orden de restauración cita un comando que el código no ejecuta

**Estado:** confirmado.

**Cita exacta:**

> `netsh advfirewall reset runs first, because it is the only step that resets every profile at once`

> `netsh advfirewall reset se ejecuta primero, porque es el único paso que reinicia todos los perfiles a la vez`

**Evidencia:** `grep -rn "advfirewall reset"` no encuentra ninguna coincidencia en el repositorio. `RealFirewall.cs:196-207` pasa como delegado de reset la llamada `RunNetsh("advfirewall set allprofiles firewallpolicy blockinbound,allowoutbound")`. `RestoreProfilePolicy` (`RealFirewall.cs:255-272`) mantiene el orden y la verificación descritos, pero el primer paso ya no es `reset`. El comentario interno de `RealFirewall.cs:244` también está desactualizado; se documenta aquí sin tocar código.

**Propuesta EN (sustituir la fila 1 de la tabla):**

```text
| 1 | `netsh advfirewall set allprofiles firewallpolicy blockinbound,allowoutbound` runs first, because it restores outbound access on every profile at once |
```

**Propuesta ES:**

```text
| 1 | `netsh advfirewall set allprofiles firewallpolicy blockinbound,allowoutbound` se ejecuta primero, porque devuelve el acceso saliente a todos los perfiles a la vez |
```

**Riesgo:** un lector que siga la guía para diagnosticar una restauración ejecutará un comando destructivo que la app no usa.

### P-06 · Media · `PRIVACY.md:9-17`, `PRIVACY.es.md:9-17`, `Code-signing-policy.md:42-50`, `Code-signing-policy-es.md:42-50`: la tabla de conexiones no recoge Star ni la descarga de actualizaciones

**Estado:** confirmado.

**Cita exacta:**

> `These are all the connections CyberWall makes by itself.`

> `Estas son todas las conexiones que CyberWall hace por su cuenta.`

> `Update packages are downloaded from GitHub Releases only when the user accepts an update.`

**Evidencia:** `GitHubStarService.cs:50-85` ejecuta `gh api --hostname github.com --method PUT user/starred/CyberGems/CyberWall` con la sesión del usuario. Se invoca desde Acerca de (`AboutView.xaml.cs:281`), Más (`MainWindow.xaml.cs:2583`) y la bandeja (`TrayContextMenuWindow.xaml.cs:899`); si la CLI falla, se abre el repositorio en el navegador. `UpdateService.cs:222-242` descarga el paquete desde `github.com` cuando el usuario elige actualizar. La tabla actual solo incluye comprobación de versiones, tabla de países y sondas de conectividad. La búsqueda web (`MainWindow.xaml.cs:2260-2262`) sí queda cubierta por el párrafo de acciones del usuario.

**Propuesta EN (añadir filas a la tabla):**

```text
| When you press Star in About, More or the tray menu | `github.com` through the GitHub CLI (`gh api --method PUT user/starred/CyberGems/CyberWall`); if the CLI is unavailable, the repository page opens in your browser | Star the repository with your own GitHub session | Do not press Star |
| When you choose Update now | `github.com` | Download the verified installer from the release you accepted | Choose Later or disable update notices |
```

**Propuesta ES:**

```text
| Cuando pulsas Star en Acerca de, Más o la bandeja | `github.com` mediante la CLI de GitHub (`gh api --method PUT user/starred/CyberGems/CyberWall`); si la CLI no está disponible, se abre la página del repositorio | Marcar el repositorio con tu sesión de GitHub | No pulses Star |
| Cuando eliges Actualizar ahora | `github.com` | Descargar el instalador verificado del release que aceptaste | Elige Más tarde o desactiva los avisos de actualización |
```

**Propuesta EN (párrafo anterior a la tabla):**

```text
The table lists the connections the app starts on its own and the connections it starts after you ask for an action. None of them sends your connection history or rules. Like any request on the internet, the server sees your IP address.
```

**Propuesta ES:**

```text
La tabla recoge las conexiones que la app inicia por su cuenta y las que inicia después de que tú pidas una acción. Ninguna envía tu historial de conexiones ni tus reglas. Como en cualquier petición de internet, el servidor ve tu dirección IP.
```

**Riesgo:** una lista presentada como exhaustiva omite una petición autenticada y una descarga. «Sin telemetría de red» sigue siendo cierto: no hay analítica ni recolección.

### P-09 · Media · `README.md:129`, `README.es.md:129`, `Notifications.md:34-39`, `Notifications-es.md:34-39`: las pausas de avisos describen opciones que ya no existen

**Estado:** confirmado.

**Cita exacta:**

> `timed alert pauses (15m, 1h, or until restart)`

> `pausas temporizadas de alertas (15 min, 1 hora o hasta reiniciar)`

> `- **15 minutes**` / `- **Until restart**`

**Evidencia:** `en.json:122-127` y los otros cinco catálogos definen `For 1 hour`, `For 6 hours`, `For 12 hours`, `For 24 hours`, `Suggested` y `Until I turn them back on`. `TrayContextMenuWindow.xaml.cs:331-334` enlaza esas cuatro opciones temporizadas, y `TrayContextMenuWindow.xaml:637-665` las muestra. La captura publicada `tray-menu-en.webp` coincide con el código. La wiki `System-Tray.md:32` y `System-Tray-es.md:32` sí están actualizadas.

**Propuesta EN (README):**

```text
- **Embedded Notifications & About Tabs**: Integrated Notification Center with Date/Type/App sorting, hover card dismiss, and timed floating-alert pauses (1, 6, 12 or 24 hours, or until you turn them back on), alongside an About tab that checks for updates, reports availability, and displays the CyberGems suite bar.
```

**Propuesta ES:**

```text
- **Pestañas integradas de Notificaciones y Acerca de**: Centro de notificaciones integrado con ordenación por Fecha, Tipo o Aplicación, descarte individual de tarjetas al pasar el cursor y pausas temporizadas de avisos flotantes (1, 6, 12 o 24 horas, o hasta que los reactives), junto con una pestaña Acerca de que busca actualizaciones, indica si hay una disponible y muestra la barra de la suite CyberGems.
```

**Propuesta EN (wiki, sustituir la lista):**

```text
- For 1 hour
- For 6 hours
- For 12 hours
- For 24 hours (marked Suggested)
- Until I turn them back on
- Resume immediately from the tray menu or the status banner inside Settings → Notifications
```

**Propuesta ES:**

```text
- Por 1 hora
- Por 6 horas
- Por 12 horas
- Por 24 horas (marcado como Sugerido)
- Hasta que los reactive
- Reanudar al instante desde el menú de la bandeja o desde la bandera de estado en Configuración → Notificaciones
```

**Riesgo:** el usuario busca una pausa de 15 minutos o «hasta reiniciar» que no aparece, y duda de la documentación.

### P-10 · Media · `README.md:130`, `README.es.md:130`, `Languages-and-Localization.md:7`, `Languages-and-Localization-es.md:7`: seis idiomas no implican seis revisiones nativas

**Estado:** confirmado.

**Cita exacta:**

> `**Six UI Languages**: English, Spanish, German, French, Italian and Portuguese (Brazil), with one JSON catalog per language`

> `**Seis idiomas de interfaz**: inglés, español, alemán, francés, italiano y portugués (Brasil), con un catálogo JSON por idioma`

**Evidencia:** los seis catálogos existen y el guard pasa con 670 claves iguales. `translation-status.json` marca `nativeReview: "pending"` para CyberWall con incidencias abiertas para `de`, `fr`, `it` y `pt-BR`. `suite-i18n.md:25` ya recoge la salvedad. `AGENTS.md` exige tratar esas cuatro variantes como no revisadas por hablantes nativos. Los README y la página de idiomas de la wiki afirman la cobertura sin la salvedad.

**Propuesta EN (README):**

```text
- **Six UI Languages**: English, Spanish, German, French, Italian and Portuguese (Brazil), with one JSON catalog per language, automatic system-language detection on first run, and instant switching without restarting. The catalog key set is checked in CI; German, French, Italian and Brazilian Portuguese have no native reviewer on record yet.
```

**Propuesta ES:**

```text
- **Seis idiomas de interfaz**: inglés, español, alemán, francés, italiano y portugués (Brasil), con un catálogo JSON por idioma, detección automática del idioma del sistema en el primer arranque y cambio instantáneo sin reiniciar. El guard de CI verifica las claves; alemán, francés, italiano y portugués de Brasil aún no tienen revisor nativo registrado.
```

**Propuesta EN (wiki):**

```text
The suite target is English, Spanish, German, French, Italian and Portuguese (Brazil). English is the reference locale and the fallback. Every app with a language catalog ships all six. German, French, Italian and Brazilian Portuguese have no native reviewer on record yet, so their wording is unverified by a speaker.
```

**Propuesta ES:**

```text
La meta de la suite es inglés, español, alemán, francés, italiano y portugués (Brasil). El inglés es la referencia y la reserva. Todas las apps con catálogo de idiomas incluyen los seis. Alemán, francés, italiano y portugués de Brasil aún no tienen revisor nativo registrado, así que su redacción no está verificada por un hablante.
```

**Riesgo:** la cifra «seis» puede leerse como seis traducciones revisadas. La salvedad ya existe en los datos del sitio y debe aparecer también en la documentación de usuario.

### P-12 · Baja · `Languages-and-Localization.md:15,27`, `Languages-and-Localization-es.md:15,27`: la guía de idiomas contiene texto de otra app

**Estado:** confirmado.

**Cita exacta:**

> `Apply the change. If the app asks for a restart, accept it.`

> `User content is not translated. Article titles, notes, file names and clipboard items keep the language they were created in.`

> `Aplica el cambio. Si la app pide reiniciarse, acéptalo.`

> `El contenido del usuario no se traduce. Los títulos de artículos, notas, nombres de archivo y elementos del portapapeles conservan el idioma en que se crearon.`

**Evidencia:** `Loc.Refresh()` actualiza los enlaces XAML sin reinicio, y el propio `README.md:130` lo describe. CyberWall no tiene artículos, notas ni portapapeles como contenido del usuario: sus datos son reglas, ajustes, notificaciones y el registro de conexiones. La frase parece heredada de otra plantilla de la suite.

**Propuesta EN:**

```text
3. Apply the change. Open windows, dialogs and toasts refresh without restarting.

User content is not translated. Rule names you created, file paths, endpoints and log entries keep the language and format they were recorded in.
```

**Propuesta ES:**

```text
3. Aplica el cambio. Las ventanas, diálogos y avisos abiertos se actualizan sin reiniciar.

El contenido del usuario no se traduce. Los nombres de regla que creas, las rutas de archivo, los destinos y las entradas del registro conservan el idioma y el formato con que se guardaron.
```

**Riesgo:** el usuario espera un reinicio innecesario y busca conceptos ajenos a la app.

### P-13 · Baja · `README.md:66,347`, `README.es.md:66`, `FAQ.md:15`, `FAQ-es.md:15`, `_Footer.md:1`: «GPLv3» no usa el identificador SPDX de los manifiestos

**Estado:** confirmado.

**Cita exacta:**

> `Free and open source (GPLv3)`

> `GNU General Public License v3.0`

> `licencia GPLv3`

**Evidencia:** `LICENSE` es el texto canónico: 35.149 bytes, 674 líneas, SHA-256 `3972dc9744f6499f0f9b2dbf76696f2ae7ad8af9b23dde66d6af86c9dfb36986`. La API de GitHub devuelve `spdx_id: GPL-3.0`. Los manifiestos y `winget-locale.yaml:8` usan `GPL-3.0-only`, el identificador SPDX que exigen las convenciones de la suite. «GPLv3» no es falso, pero no coincide con el identificador legal usado en metadatos.

**Propuesta EN:**

```text
Free and open source (GPL-3.0-only): no ads, no tracking, no network telemetry and no analytics SDK.
```

**Propuesta ES:**

```text
Gratuito y de código abierto (GPL-3.0-only): sin anuncios, sin rastreo, sin telemetría de red y sin SDK de analítica.
```

**Riesgo:** divergencia de terminología entre la licencia real, el README, la wiki y los metadatos. No afecta a la validez de `LICENSE`.

### P-14 · Baja · `README.md:21`, `README.es.md:21`: el badge de Changelog apunta a una rama inexistente

**Estado:** confirmado.

**Cita exacta:**

> `https://github.com/CyberGems/CyberWall/blob/main/CHANGELOG.md`

**Evidencia:** la rama por defecto es `master`. `gh api repos/CyberGems/CyberWall/contents/CHANGELOG.md?ref=main` devuelve 404 con `No commit found for the ref main`; con `ref=master` devuelve el archivo. `release-template.md:88` ya usa `master`.

**Propuesta EN/ES (idéntica en ambos README):**

```text
<a href="https://github.com/CyberGems/CyberWall/blob/master/CHANGELOG.md"><img src="https://img.shields.io/badge/Changelog-475569?style=flat-square" alt="Changelog" /></a>
```

**Riesgo:** el badge de documentación lleva a un error 404.

### P-15 · Baja · `AI-DISCLOSURE.md:9-11`, `AI-DISCLOSURE.es.md:10-12`: «on every push» no coincide con los triggers

**Estado:** confirmado.

**Cita exacta:**

> `Automated checks (builds, tests and repository conventions) run in CI on every push`

> `Las comprobaciones automatizadas (compilaciones, pruebas y convenciones del repositorio) se ejecutan en CI en cada push`

**Evidencia:** `ci.yml:3-7` ejecuta build y tests solo en `push` a `master` y en pull requests. `smoke.yml`, `shortcut-check.yml` y `tray-tooltip-check.yml` se disparan en cualquier push, pero no compilan ni prueban. `ai-signature-check.yml` solo se dispara en pull requests. La afirmación agrupa todos los checks bajo un trigger que no todos tienen.

**Propuesta EN:**

```text
Automated checks run in CI for pull requests and pushes to the main branch; some repository-specific guards have narrower triggers. They complement, not replace, human review.
```

**Propuesta ES:**

```text
Las comprobaciones automatizadas se ejecutan en CI para los pull requests y los pushes a la rama principal; algunas guardias específicas del repositorio tienen disparadores más limitados. Complementan, no sustituyen, la revisión humana.
```

**Riesgo:** una declaración de transparencia inexacta sobre cuándo se ejecutan las comprobaciones.

---

## Necesita decisión de Carlos

### P-07 · Media · `CHANGELOG.md:5-21`, `Directory.Build.props:3-5`, `README.md:12`: la versión corriente está por delante de la última publicación

**Estado:** confirmado, la resolución necesita decisión.

**Cita exacta:**

> `## [2.6.0] - 2026-12-03`

> `<Version>2.6.0</Version>`

> `prefix=%20Download%20v` alimentado por `Directory.Build.props`

**Evidencia:** GitHub `releases/latest` devuelve `v2.5.5` (2026-11-24) con seis assets, y no existe tag `v2.6.0`. Hay 60 commits después de `v2.5.5`, incluidos los cambios de i18n documentados en `CHANGELOG.md:5-21`. `release.yml:31-41` exige que el CHANGELOG contenga la versión etiquetada antes de publicar, así que la entrada parece preparada para el siguiente tag. El badge del README lee la versión de `Directory.Build.props` pero enlaza a `releases/latest`: hoy mostraría 2.6.0 y llevaría a 2.5.5. Carlos ha confirmado antes que el CHANGELOG se escribe al publicar, por lo que conviene decidir si se etiqueta pronto o se evita texto que parezca ya publicado.

**Propuesta EN (badge del README, sin fijar versión):**

```html
<a href="https://github.com/CyberGems/CyberWall/releases/latest"><img src="https://img.shields.io/badge/Download-latest-0891B2?style=for-the-badge" alt="Download latest release" /></a>
```

**Propuesta ES:**

```html
<a href="https://github.com/CyberGems/CyberWall/releases/latest"><img src="https://img.shields.io/badge/Descargar-última-0891B2?style=for-the-badge" alt="Descargar la última versión" /></a>
```

**Propuesta EN/ES (texto de referencia, no sustituye al CHANGELOG histórico):**

```text
Documentation describes shipped features without pinning them to the current build number. Release notes and the CHANGELOG identify a version when it is published.
```

```text
La documentación describe funciones disponibles sin fijarlas al número de compilación corriente. Las notas del release y el CHANGELOG identifican la versión cuando se publica.
```

**Riesgo:** el usuario descarga una versión distinta de la que anuncia el badge, o interpreta que 2.6.0 ya está publicada. No conviene cambiar números en texto de usuario; basta con usar `releases/latest` y marcadores.

### P-08 · Media · `.github/release-template.md:11-13,21-23,30,38`: la plantilla de notas sigue publicando el resumen de 2.5.5

**Estado:** confirmado, el contenido de reemplazo necesita decisión.

**Cita exacta:**

> `Fixes a cross-thread UI guard regression that froze the main Firewall traffic graph, speed gauges, and activity dots...`

> `- 📈 **Live Firewall telemetry restored**: ...`

> `Corrige una regresión de acceso entre hilos que congelaba la gráfica principal...`

**Evidencia:** el cuerpo de `releases/latest` reproduce exactamente esas frases. `release.yml:142-145` sustituye solo `{{VERSION}}`, `{{INSTALLER_HASH}}` y `{{PORTABLE_HASH}}`, y publica la plantilla tal cual. `validate-release-summary.mjs:29-48` exige 20-55 palabras, sin nombre de app, sin versión y sin `TODO`/`TBD`/`REPLACE`, pero no detecta que el texto pertenezca a un release anterior.

**Propuesta EN (resumen neutral entre tanto):**

```text
Describe the user-visible changes in this release here, including fixes, interface adjustments and stability work. Keep the Spanish summary aligned and list the same changes in both highlight blocks before tagging.
```

**Propuesta ES:**

```text
Describe aquí los cambios visibles para el usuario en esta versión, incluidas correcciones, ajustes de interfaz y trabajo de estabilidad. Mantén alineado el resumen en español y lista los mismos cambios en ambos bloques de novedades antes de etiquetar.
```

**Propuesta EN (novedades):**

```text
- Replace this highlight with the main user-visible change in this release.
- Replace this highlight with a second user-visible change, or remove it for a maintenance-only release.
- Replace this highlight with a third user-visible change, or remove it if it does not apply.
```

**Propuesta ES:**

```text
- Sustituye este punto por el cambio principal visible para el usuario en esta versión.
- Sustituye este punto por un segundo cambio visible, o elimínalo si es un release solo de mantenimiento.
- Sustituye este punto por un tercer cambio visible, o elimínalo si no aplica.
```

**Riesgo:** si se etiqueta sin editar la plantilla, se publicarán notas de 2.5.5 bajo otra versión. El texto neutral cumple el guard, pero debe sustituirse por cambios reales antes de cualquier tag.

### P-11 · Media · `CHANGELOG.md:84,90`, `.github/workflows/submit-winget.yml:60-67`, `winget-installer.yaml:5`: el envío automatizado a WinGet existe pero está inactivo

**Estado:** confirmado, no se propone ninguna aplicación de WinGet.

**Cita exacta:**

> `Ship winget manifests with every release and automate Windows Package Manager submissions.`

> `Publica manifiestos winget con cada release y automatiza los envíos al Windows Package Manager.`

> `WINGET_PAT is not configured; skipping winget submission until the secret is added.`

**Evidencia:** los manifiestos sí se publican como assets del release, y el workflow se dispara en cada publicación. El log de la ejecución `45396027954` del 2026-11-24 contiene literalmente `WINGET_PAT is not configured; skipping winget submission until the secret is added.` La API de `microsoft/winget-pkgs` devuelve 404 para `manifests/c/CyberGems/CyberWall` y la búsqueda de PRs de `CyberGems.CyberWall` devuelve 0. Además, `winget-installer.yaml:5` declara `Scope: user` mientras `CyberWall.iss:32` declara `PrivilegesRequired=admin`. Estos dos últimos datos quedan documentados sin proponer cambio de manifiesto ni de workflow.

**Propuesta EN (solo si se decide documentar el estado, sin tocar WinGet):**

```text
Release assets include WinGet manifests. Automated submission stays idle until the WINGET_PAT secret is configured; the package is not yet listed in winget-pkgs.
```

**Propuesta ES:**

```text
Los assets del release incluyen manifiestos WinGet. El envío automatizado permanece inactivo hasta configurar el secreto WINGET_PAT; el paquete aún no figura en winget-pkgs.
```

**Riesgo:** la frase del CHANGELOG describe una automatización preparada, no un envío efectivo. Queda excluida de cualquier corrección futura hasta nueva orden, según la instrucción recibida.

---

## Ficha en _Website (solo lectura)

### P-16 · Media · `src/data/apps/cyberwall.json:10`: «GPLv3» frente al identificador SPDX usado en el repo

**Estado:** confirmado.

**Cita exacta:**

> `"license": "GPLv3"`

**Evidencia:** `winget-locale.yaml:8` y los manifiestos usan `GPL-3.0-only`; `LICENSE` es el texto canónico verificado más arriba. Otros JSON de la ficha ya usan `GPL-3.0-only` (`cyberpaste.json:10`, `cybertray.json:10`), así que el esquema admite el valor.

**Propuesta EN/ES (valor del campo, sin texto traducible):**

```json
"license": "GPL-3.0-only"
```

**Riesgo:** la ficha pública usa una etiqueta menos precisa que la licencia real y que los metadatos del proyecto.

### P-17 · Media · `src/data/apps/cyberwall.json:24,55,61-63`: la ficha usa las mismas afirmaciones absolutas y la recuperación la describe como original

**Estado:** confirmado; el texto final depende de aceptar P-01, P-03 y P-04.

**Cita exacta:**

> `nothing gets out until you allow that specific executable`

> `It uses the built-in Windows Advanced Firewall and checks that the Windows Filtering Platform is available, with no third-party kernel driver.`

> `Restores the original firewall policy if it stops unexpectedly, so the machine never stays locked down`

**Evidencia:** `WfpEngine.cs:31-51` abre una sesión WFP y ejecuta una transacción, no solo comprueba disponibilidad. `RealFirewall.cs:101-137` conserva reglas esenciales y permitidas. `PolicyRecovery.cs:116-135` restaura una política fija de salida permitida y no verifica la lectura. La propuesta mantiene el tono de ficha comercial sin prometer infalibilidad.

**Propuesta EN (description):**

```text
Every program on your PC can reach the internet the moment it runs, and port-and-protocol rules are awkward to reason about. CyberWall is a default-deny firewall for Windows: unknown connection attempts are blocked by Windows Firewall until you allow that specific executable. Core service rules for DNS, DHCP, NTP and loopback stay allowed while protection is on.

Unknown connections raise a simple prompt: allow once, always allow, or block with a persistent rule. The same window shows live connections, traffic statistics, rule management and a clear identity for each app.

It uses the built-in Windows Filtering Platform and Windows Advanced Firewall. CyberWall opens a WFP session, reads WFP drop events and applies decisions as Windows Firewall rules, with no third-party kernel driver.
```

**Propuesta ES:**

```text
Cualquier programa de tu PC puede salir a internet en cuanto se ejecuta, y las reglas por puerto y protocolo son difíciles de razonar. CyberWall es un firewall de denegación por defecto para Windows: Windows Firewall bloquea los intentos desconocidos hasta que autorizas ese ejecutable concreto. Las reglas básicas de DNS, DHCP, NTP y loopback siguen permitidas mientras la protección está activa.

Las conexiones desconocidas muestran un aviso simple: permitir una vez, permitir siempre o bloquear con una regla persistente. La misma ventana reúne conexiones en vivo, estadísticas de tráfico, gestión de reglas e identidad clara de cada app.

Usa Windows Filtering Platform y el Firewall avanzado integrados en Windows. CyberWall abre una sesión WFP, lee los eventos de descarte y aplica las decisiones como reglas de Windows Firewall, sin controladores de kernel de terceros.
```

**Propuesta EN (feature de recuperación):**

```text
Restores a usable firewall policy if it stops unexpectedly; a clean shutdown restores and verifies the captured inbound policy
```

**Propuesta ES:**

```text
Restaura una directiva de firewall usable si se detiene de forma inesperada; un cierre limpio restaura y verifica la directiva entrante capturada
```

**Riesgo:** la ficha pública es la primera superficie de marketing. Una afirmación imposible de cumplir («never stays locked down») es más costosa allí que en el README.

### P-18 · Media · `src/data/apps/cyberwall.json:55,137`, `README.md:82`, `README.es.md:82`: «telemetry» se usa para métricas locales en alt y features

**Estado:** confirmado.

**Cita exacta:**

> `Switch between Automatic telemetry and a specific network adapter across graphs and the widget`

> `60s telemetry spline graph and top bandwidth-consuming apps`

**Evidencia:** la interfaz etiqueta la gráfica como `Live Network Traffic (60s)` y el adaptador como `Automatic`, según las capturas `traffic-en.webp` y `main-en.webp` inspeccionadas. No hay analítica ni envío de métricas. La palabra «telemetry» solo aparece en texto de marketing y en el alt de la captura, no en la UI.

**Propuesta EN (feature):**

```text
Switch between Automatic adapter selection and a specific network adapter across graphs and the widget
```

**Propuesta ES:**

```text
Alterna entre la selección automática de adaptador y un adaptador de red específico en los gráficos y el widget
```

**Propuesta EN (alt del JSON y del README):**

```text
CyberWall Traffic Monitor tab showing live download and upload speed cards, a 60s live traffic graph and top bandwidth-consuming apps
```

**Propuesta ES:**

```text
Pestaña Tráfico de CyberWall con tarjetas de velocidad de subida y descarga, gráfico de tráfico en vivo de 60s y procesos con mayor consumo activo
```

**Riesgo:** refuerza la contradicción de P-03 en el primer resultado público del producto y en texto alternativo leído por lectores de pantalla.

### P-19 · Baja · `src/data/suite-i18n.md:25`: el recuento de claves quedó en 648

**Estado:** confirmado.

**Cita exacta:**

> `648 keys in \`src/CyberWall.Common/I18n/Locales/*.json\` (including \`pt-BR.json\`), all referenced by the sources.`

**Evidencia:** el guard ejecutado hoy informa de 670 claves en cada uno de los seis catálogos. `CHANGELOG.md:9,17` documenta 648 en el contexto histórico de 2.6.0, donde ese número era correcto. La fila de `suite-i18n.md` se actualizó el 2026-12-03 y no refleja las 22 claves añadidas después. La salvedad de revisores nativos de esa misma fila sí es correcta.

**Propuesta EN/ES (sustituir solo el fragmento del recuento):**

```text
670 keys in `src/CyberWall.Common/I18n/Locales/*.json` (including `pt-BR.json`), all referenced by the sources.
```

**Riesgo:** el documento de estado de la suite da un número inferior al real y puede hacer dudar del guard.

### P-20 · Baja · `docs/screenshots.md:46,53`, `docs/screenshots-log.md:52-55,82-83`: la vista de detalle prometida para CyberWall no es la publicada

**Estado:** confirmado; la corrección necesita decisión editorial.

**Cita exacta:**

> `Aviso de conexión de una app de prueba con las opciones de decisión visibles.`

> `Las 6 vistas de detalle de la segunda entrega son, por ahora, las de CyberSnap, CyberPaste, CyberNotes, CyberManager, CyberWall y CyberClock.`

**Evidencia:** `public/screenshots/cyberwall/` contiene ocho archivos: `main`, `traffic`, `connections` y `tray-menu`, en EN y ES. No existe `connection-prompt-en.webp` ni `connection-prompt-es.webp`. El registro de producción documenta como detalle publicado el Monitor de tráfico, el registro de conexiones y el menú de bandeja. No se ha abierto la app ni se han generado capturas nuevas.

**Propuesta ES (plan):**

```text
| CyberWall | Panel de actividad con conexiones y decisiones de permiso o bloqueo reconocibles en un entorno de demo. | Detalle publicado: Monitor de tráfico, registro de conexiones y menú de bandeja. | **Publicada — capturas publicadas** |
```

**Propuesta EN (equivalente para el registro interno):**

```text
| CyberWall | Activity panel with connections and recognizable allow or block decisions in a demo environment. | Published detail views: Traffic Monitor, Connections Log and tray menu. | **Published — screenshots published** |
```

**Riesgo:** el plan afirma que existe una captura del aviso de conexión que no está publicada. La alternativa de producirla queda fuera de esta pasada porque exigiría abrir la app.

---

## Lo verificado como correcto

- `LICENSE` es el texto canónico de GPL-3.0: 35.149 bytes, 674 líneas y SHA-256 `3972dc9744f6499f...`. La API de GitHub devuelve `spdx_id: GPL-3.0`. No hay preámbulo ni línea de copyright editada dentro del archivo.
- `scripts/check-i18n.ps1` pasa en Windows PowerShell 5.1: seis idiomas, seis catálogos, 670 claves por catálogo, seis idiomas de instalador y 42 mensajes. No hay claves sobrantes, huérculas, vacías ni marcadores desplazados.
- `Languages.cs` es la única lista de idiomas. `CyberWall.iss:38-46` ofrece los seis idiomas y el guard verifica los mensajes del instalador.
- Los atajos `Ctrl+1` a `Ctrl+4`, `Ctrl+5` / `Ctrl+,`, `F1`, `Alt+M`, `Alt+N`, `Alt+U`, `Alt+W`, `Win+Up`, `Win+Down` y `Alt+F4` documentados en `README.md:277-285` y en `Keyboard-Shortcuts.md` coinciden con `KeyboardShortcuts.cs:29-66`. El workflow Shortcut check pasó en `f2a6c28`.
- `translation-status.json` marca correctamente `nativeReview: "pending"` para CyberWall y registra incidencias para `de`, `fr`, `it` y `pt-BR`. `suite-i18n.md:25` incluye la misma salvedad. El sitio es bilingüe EN/ES y el comentario de `src/data/apps.ts:6-9` distingue correctamente ese hecho de los seis idiomas de la interfaz.
- No se instala ningún driver ni archivo `.sys`. `WfpInterop.cs:12` usa `fwpuclnt.dll`, una API de modo usuario, y `RealFirewall.cs` aplica reglas mediante `HNetCfg.FwPolicy2` con `netsh` como alternativa. La afirmación «no driver» de `Firewall-Engine.md:5,19` es correcta.
- Existe la tarea programada `CyberWall Recovery`, con intervalo de dos minutos, latido de tres minutos de validez y desarme en apagado limpio (`PolicyRecovery.cs:21-27,97-102`, `FirewallService.cs:212-235`). La descripción de la wiki sobre el intervalo es correcta; lo incorrecto es llamar «original» a la directiva que aplica la tarea.
- `releases/latest` contiene seis assets: instalador, ZIP portable, tres manifiestos WinGet y `SHA256SUMS.txt`. Las notas publican los hashes SHA-256 del instalador y del portable.
- En `f2a6c28` los cuatro check-runs de GitHub están completos y en verde: Build & Test, Smoke, Shortcut check y Tray tooltip check. `status` combinado aparece `pending` con lista vacía porque el repo no usa commit statuses; los check-runs son la fuente válida.
- El stack de la ficha web (`C# · WPF · .NET 10`) coincide con `README.md:208` y con los proyectos del repositorio.
- Las cuatro capturas EN inspeccionadas tienen alt y caption coherentes con lo visible, salvo el uso de la palabra «telemetry» ya recogido en P-18. No se ha regenerado ninguna imagen.
- `docs/PORTABLE.md` no existe en el repositorio, así que no hay afirmación que auditar en ese archivo.
- `AGENTS.md` se leyó completo y no se ha modificado ni stageado.

---

## Decisiones pendientes

1. **P-07:** etiquetar `v2.6.0` o dejar la entrada del CHANGELOG preparada sin que el badge sugiera que ya está publicada. La recomendación de esta auditoría es usar `releases/latest` en el badge y no fijar versiones corrientes en texto de usuario.
2. **P-08:** sustituir el resumen de 2.5.5 en la plantilla por texto neutral ahora o esperar a redactar las notas reales del siguiente release. La plantilla neutral propuesta cumple el guard, pero debe reemplazarse antes de etiquetar.
3. **P-11:** activar o no el envío a WinGet. Queda excluido de cualquier corrección hasta nueva orden, incluidos manifiestos, workflow y secretos.
4. **P-17:** aceptar el texto propuesto para la ficha web, que depende de aceptar también las precisiones de P-01, P-03 y P-04.
5. **P-20:** corregir el plan de capturas para reflejar las vistas publicadas o producir en el futuro una captura del aviso de conexión. Esta última opción exigiría abrir la app.

## Propuestas

1. **Aplicar en un único lote los hallazgos confirmados de repo, wiki y ficha web**, excepto todo lo relacionado con WinGet. Ese lote incluiría P-01 a P-06, P-09, P-10 y P-12 a P-19, con un commit por repositorio y el guard de i18n ejecutado antes de cerrar la tarea.
2. **Aplicar solo el bloque de privacidad y terminología** (P-03, P-06 y P-18), dejando las afirmaciones de WFP y de versión para una decisión separada. Es la opción más pequeña si se quiere resolver primero la contradicción «no telemetry» frente a «Live Firewall telemetry».

## Lo que necesito de ti

Autoriza expresamente cuál de las dos propuestas quieres que aplique, o indica los IDs concretos. No aplicaré ninguna corrección sin esa autorización. Si autorizas correcciones, excluiré todo lo relacionado con WinGet hasta nueva orden. Tampoco tocaré `AGENTS.md`, ni editaré ni haré commit en `_Website` sin una instrucción explícita y separada.
