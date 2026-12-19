<p align="center">
  <img src="https://raw.githubusercontent.com/CyberGems/CyberWall/master/src/CyberWall.UI/Assets/CyberWall.png" width="120" alt="CyberWall">
</p>

## 🛡️ CyberWall {{VERSION}}: Release Notes

### 🚀 What's new in this release

<!-- IMPORTANT FOR AGENTS & MAINTAINERS: Always rewrite this entire section and highlights with the ACTUAL release notes for this specific new version before tagging. NEVER leave or copy previous version notes! Use 25-45 words for the summary, lead with user-facing changes, and do not repeat the app name or version. Keep the Spanish mirror inside the details block in sync: translate the summary and rewrite the highlights. -->
<!-- COVERAGE: list every commit since the previous tag before drafting. Give every user-facing change at least one highlight and group related commits into one. Skip internal refactors, CI, tests and dependency bumps with no visible effect; keep small visible fixes such as copy, tooltips, shortcuts, themes, icons, spacing, stability and perceptible performance. Review the draft if 15+ user-facing commits produce fewer than 6 highlights, or 40+ total commits fewer than 8. Patch releases may have 1-3 highlights or a plain maintenance-only note. -->
<!-- changelog-summary:start -->
Adds a taskbar protection badge, a Silver monochrome tint and Gray accent tints, a compact About dialog and real land outlines, plus accessible control names, aligned tray flyouts, contrast fixes, installer corrections and refreshed screenshots.
<!-- changelog-summary:end -->

> **New to CyberWall?** A real-time Windows firewall for viewing per-app traffic and allowing or blocking connections with one click.

---

### ✨ Key Features & Highlights

- 🛡️ Protection state now appears as a taskbar overlay badge that follows theme and accent changes, clears when healthy, and keeps the branded icon when protection is off.
- ⚠️ Limited protection reaches the tray and the floating traffic widget, with concise states and accessible details.
- 🎨 Gray gains accent tints, a Silver monochrome tint is available, and the About dialog keeps its cyan brand mark.
- ℹ️ About is now a compact modal dialog; update notices stay usable above it, and the old unreachable switch is gone.
- 🗺️ The unknown-country map is replaced with real land outlines, and notification badges match the selected accent color.
- 🖱️ Tray flyouts align with the row that opened them, and both READMEs gain refreshed main and floating widget screenshots.
- ♿ Every control without text is now named for screen readers, including controls built at runtime, alongside keyboard, icon and label fixes.
- 👁️ Switch and theme-card contrast is improved, and the maximize button updates when a maximized window is restored.
- 📦 Installer fixes correct the AppId brace and uninstall entry name and remove the stale Start Menu folder left by older builds.
- 🔔 The floating update notice shows every release highlight, and the release notes footer includes a donation link.

<details>
<summary><b>🇪🇸 Ver notas de la versión en Español</b></summary>

### 🚀 Novedades de esta versión

Añade un badge de protección en la barra de tareas, el tinte monocromo Silver y tintes de acento en Gris, un diálogo Acerca de compacto y mapas con contornos reales, además de nombres accesibles, flyouts alineados, correcciones de contraste, arreglos del instalador y capturas renovadas.

> **¿Nuevo en CyberWall?** Un firewall de Windows en tiempo real para ver el tráfico por aplicación y permitir o bloquear conexiones con un clic.

---

### ✨ Novedades destacadas

- 🛡️ El estado de protección aparece ahora como un badge superpuesto en la barra de tareas que sigue los cambios de tema y acento, desaparece cuando todo está sano y conserva el icono de marca con la protección desactivada.
- ⚠️ La protección limitada llega a la bandeja y al widget flotante de tráfico, con estados concisos y detalles accesibles.
- 🎨 Gris gana tintes de acento, se añade el tinte monocromo Silver y el diálogo Acerca de mantiene su marca cian.
- ℹ️ Acerca de es ahora un diálogo modal compacto; los avisos de actualización siguen siendo utilizables por encima y el interruptor inalcanzable ha desaparecido.
- 🗺️ El mapa de países desconocidos se sustituye por contornos terrestres reales y los badges de notificaciones usan el color de acento elegido.
- 🖱️ Los flyouts de la bandeja se alinean con la fila que los abre y ambos README incorporan capturas principales y del widget renovadas.
- ♿ Todos los controles sin texto propio tienen ahora nombre para lectores de pantalla, incluidos los creados en tiempo de ejecución, junto con correcciones de teclado, iconos y etiquetas.
- 👁️ Mejora el contraste de interruptores y tarjetas de tema, y el botón de maximizar se actualiza al restaurar una ventana maximizada.
- 📦 El instalador corrige la llave del AppId y el nombre de la entrada de desinstalación, y elimina la carpeta obsoleta del menú Inicio.
- 🔔 El aviso flotante de actualización muestra todos los puntos destacados del release y el pie de notas incluye un enlace de donación.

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
