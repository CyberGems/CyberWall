<p align="center">
  <img src="https://raw.githubusercontent.com/CyberGems/CyberWall/master/src/CyberWall.UI/Assets/CyberWall.png" width="120" alt="CyberWall">
</p>

## 🛡️ CyberWall {{VERSION}}: Release Notes

### 🚀 What's new in this release

<!-- IMPORTANT FOR AGENTS & MAINTAINERS: Always rewrite this entire section and highlights with the ACTUAL release notes for this specific new version before tagging. NEVER leave or copy previous version notes! Use 25-45 words for the summary, lead with user-facing changes, and do not repeat the app name or version. Keep the Spanish mirror inside the details block in sync: translate the summary and rewrite the highlights. -->
<!-- COVERAGE: list every commit since the previous tag before drafting. Give every user-facing change at least one highlight and group related commits into one. Skip internal refactors, CI, tests and dependency bumps with no visible effect; keep small visible fixes such as copy, tooltips, shortcuts, themes, icons, spacing, stability and perceptible performance. Review the draft if 15+ user-facing commits produce fewer than 6 highlights, or 40+ total commits fewer than 8. Patch releases may have 1-3 highlights or a plain maintenance-only note. -->
<!-- LENGTH: GitHub cuts release bodies around 10,000 characters on the releases list page and can split a link or table there, so keep this rendered body under 9,700 characters. `node .github/scripts/validate-release-summary.mjs` enforces it. -->
<!-- changelog-summary:start -->
Adds searchable Settings, a unified pill switch style and dimmed dialog veils with keycap hints, a keyboard shortcuts sheet, a Mini widget view, a unified theme and tint picker, refreshed branding and a clearer protection status LED.
<!-- changelog-summary:end -->

> **New to CyberWall?** A real-time Windows firewall for viewing per-app traffic and allowing or blocking connections with one click.

---

### ✨ Key Features & Highlights

**New features**

- 🔎 Settings has a pinned search field that filters all six sections as you type and matches labels, descriptions, section titles, theme and tint names while ignoring case and accents; `Ctrl+F` focuses it and `Escape` clears the query.
- ⌨️ A searchable keyboard shortcuts sheet opens with `Ctrl+/` or from the widget menu; the shortcut recorder refuses chords the window resolves first, and copy executable name moves to `Alt+C`.
- 🎛️ The floating traffic widget gains a Mini view with a large speed readout and blinking activity LEDs, each view has its own width and an animated switch, and the More menu groups the views in a Widget view submenu.
- 🧭 The first-run welcome guide follows the suite standard, with a dimmed veil over the window and matching button and checkbox styling.

**Improvements**

- ☑️ Every switch uses one pill toggle style in four sizes across Settings, the tray and the rules, with the check centred at each size, and the plain check boxes share one style.
- 🪟 Dialogs dim the window behind them, pulse when you click outside, and show Enter and Esc keycap hints on their buttons, including the welcome guide and the About update check.
- 🎨 Theme and accent tint share one unified picker, the near-duplicate teal tint is replaced with a distinct coral, and controls repaint live when the theme or tint changes.
- ⚙️ Settings rows gain section descriptions, a consolidated text scale and icons on every main row, and the protection LED sits beside the title, opens the protection details and zooms slightly on hover.
- 💠 Suite adaptive branding tokens and a vector brand icon update the logo across the app, and the tray pin tip anchors to the tray display.

**Documentation**

- 📚 Both READMEs document the widget views, themes, accent tints, welcome guide and settings search, and correct outdated claims in their tables and signing notes.

<details>
<summary><b>🇪🇸 Ver notas de la versión en Español</b></summary>

### 🚀 Novedades de esta versión

Añade Configuración con búsqueda, un estilo único de interruptor de píldora y velos oscuros en los diálogos con indicaciones de teclas, una hoja de atajos de teclado, una vista Mini del widget, un selector único de tema y tinte, marca renovada y un LED de estado de protección más claro.

> **¿Nuevo en CyberWall?** Un firewall de Windows en tiempo real para ver el tráfico por aplicación y permitir o bloquear conexiones con un clic.

---

### ✨ Novedades destacadas

**Funciones nuevas**

- 🔎 Configuración tiene un campo de búsqueda fijo que filtra las seis secciones mientras escribes y busca en etiquetas, descripciones, títulos de sección, nombres de tema y tinte sin distinguir mayúsculas ni acentos; `Ctrl+F` lo enfoca y `Escape` borra la consulta.
- ⌨️ Una hoja de atajos de teclado con búsqueda se abre con `Ctrl+/` o desde el menú del widget; el grabador de atajos rechaza las combinaciones que la ventana resuelve antes y copiar el nombre del ejecutable pasa a `Alt+C`.
- 🎛️ El widget flotante de tráfico gana una vista Mini con una lectura grande de velocidad y LEDs de actividad intermitentes, cada vista tiene su propio ancho y un cambio animado, y el menú Más agrupa las vistas en un submenú de vista del widget.
- 🧭 La guía de bienvenida de primer arranque sigue el estándar de la suite, con un velo oscuro sobre la ventana y el mismo estilo de botones y casillas.

**Mejoras**

- ☑️ Todos los interruptores usan un solo estilo de píldora en cuatro tamaños en Configuración, la bandeja y las reglas, con la marca centrada en cada tamaño, y las casillas simples comparten un estilo.
- 🪟 Los diálogos oscurecen la ventana tras ellos, pulsan al hacer clic fuera y muestran indicadores de tecla Enter y Esc en sus botones, incluido el asistente de bienvenida y la comprobación de actualizaciones de Acerca de.
- 🎨 Tema y tinte de acento comparten un selector único, el tinte turquesa casi duplicado se sustituye por un coral distinto y los controles se repintan en vivo al cambiar de tema o tinte.
- ⚙️ Las filas de Configuración ganan descripciones de sección, una escala de texto consolidada e iconos en cada fila principal, y el LED de protección queda junto al título, abre los detalles de protección y se amplía ligeramente al pasar el cursor.
- 💠 Los tokens de marca adaptativos y un icono de marca vectorial de la suite actualizan el logo en toda la aplicación, y el aviso para fijar el icono en la bandeja se ancla a la pantalla de la bandeja.

**Documentación**

- 📚 Ambos README documentan las vistas del widget, los temas, los tintes de acento, la guía de bienvenida y la búsqueda de Configuración, y corrigen afirmaciones obsoletas en sus tablas y notas de firma.

### ℹ️ Antes de instalar

- **Windows:** esta versión aún no está firmada digitalmente. SmartScreen puede avisar antes de ejecutarla: **Más información › Ejecutar de todas formas**. Cuando Smart App Control está activado, Windows rechaza programas sin firmar; consulta la [política de firma de código](https://github.com/CyberGems/.github/blob/main/CODE_SIGNING.md). Verifica la descarga con los checksums SHA256 que aparecen más abajo.

</details>

---

### ℹ️ Before you install

- **Windows:** this release is not code-signed yet. SmartScreen may ask before it runs: **More info › Run anyway**. Where Smart App Control is on, Windows refuses unsigned programs; see the [code signing policy](https://github.com/CyberGems/.github/blob/main/CODE_SIGNING.md). Verify the download with the SHA256 checksums below.

---

### 📦 Downloads & Packages

> ⬇️ **Direct download:** click a file name to download it now. Same files as in **Assets** at the bottom of this page.

| File | Description | Platform |
| :--- | :--- | :--- |
| **[`CyberWall-Setup-{{VERSION}}.exe`](https://github.com/CyberGems/CyberWall/releases/download/{{VERSION}}/CyberWall-Setup-{{VERSION}}.exe)** | 🚀 **Recommended Installer** (Inno Setup with Start Menu, Desktop & Auto-Startup options) | Windows 10 / 11 (x64) |
| **[`CyberWall-{{VERSION}}-Portable-win-x64.zip`](https://github.com/CyberGems/CyberWall/releases/download/{{VERSION}}/CyberWall-{{VERSION}}-Portable-win-x64.zip)** | 💼 **Portable Archive** (Extract and run with Administrator privileges) | Windows 10 / 11 (x64) |

---

### 🔐 VirusTotal and SHA256

> 🇺🇸 🛡️ The report opens on VirusTotal and does not download anything. Sometimes one or two antivirus providers flag a safe file while the rest clear it; that is usually a false alarm. Our software is threat-free and the [source code is public](https://github.com/CyberGems/CyberWall), so anyone can check it. Compare the SHA-256 below with your download and use only the links on this page.
> 🇪🇸 🛡️ El informe se abre en VirusTotal y no descarga nada. A veces uno o dos proveedores de antivirus marcan un archivo seguro como amenaza, mientras los demás lo dan por limpio; suele ser una falsa alarma. Nuestro software está libre de amenazas y el [código es público](https://github.com/CyberGems/CyberWall), cualquiera puede comprobarlo. Compara el SHA-256 de abajo con tu descarga y usa solo los enlaces de esta página.

**Installer**: [View VirusTotal report](https://www.virustotal.com/gui/file/{{INSTALLER_HASH}})

```text
{{INSTALLER_HASH}}
```

**Portable**: [View VirusTotal report](https://www.virustotal.com/gui/file/{{PORTABLE_HASH}})

```text
{{PORTABLE_HASH}}
```

The checksums are also available as a downloadable [SHA256SUMS.txt](https://github.com/CyberGems/CyberWall/releases/download/{{VERSION}}/SHA256SUMS.txt).

---

📜 **Full changelog:** browse every version in [CHANGELOG.md](https://github.com/CyberGems/CyberWall/blob/master/CHANGELOG.md).

*Crafted with precision by [CyberGems](https://cybergems.org) · 🇺🇸 Support the project: [Donate](https://cybergems.org/donate) · 🇪🇸 Apoya el proyecto: [Donar](https://cybergems.org/donate)*
