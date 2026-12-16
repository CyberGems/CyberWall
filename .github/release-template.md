<p align="center">
  <img src="https://raw.githubusercontent.com/CyberGems/CyberWall/master/src/CyberWall.UI/Assets/CyberWall.png" width="120" alt="CyberWall">
</p>

## 🛡️ CyberWall {{VERSION}}: Release Notes

### 🚀 What's new in this release

<!-- IMPORTANT FOR AGENTS & MAINTAINERS: Always rewrite this entire section and highlights with the ACTUAL release notes for this specific new version before tagging. NEVER leave or copy previous version notes! Use 25-45 words for the summary, lead with user-facing changes, and do not repeat the app name or version. Keep the Spanish mirror inside the details block in sync: translate the summary and rewrite the highlights. -->
<!-- COVERAGE: list every commit since the previous tag before drafting. Give every user-facing change at least one highlight and group related commits into one. Skip internal refactors, CI, tests and dependency bumps with no visible effect; keep small visible fixes such as copy, tooltips, shortcuts, themes, icons, spacing, stability and perceptible performance. Review the draft if 15+ user-facing commits produce fewer than 6 highlights, or 40+ total commits fewer than 8. Patch releases may have 1-3 highlights or a plain maintenance-only note. -->
<!-- changelog-summary:start -->
Adds six-language interface and installer, a first-run wizard with tray pinning guide, stacked permission alerts, live speeds in the compact widget, restore-defaults and grouped System settings, theme-aware colors and accents, screen-reader labels, bilingual documentation and published checksums.
<!-- changelog-summary:end -->

> **New to CyberWall?** A real-time Windows firewall for viewing per-app traffic and allowing or blocking connections with one click.

---

### ✨ Key Features & Highlights

- Interface and installer now ship in English, Spanish, German, French, Italian and Brazilian Portuguese, with live language switching and localized country names.
- First-run onboarding wizard and animated tray pinning guide, plus direct access to the Windows 10 tray icon list and suite-style pin tips.
- Permission prompts stack without overlapping, and the compact traffic widget shows live download and upload speeds only while protection is active.
- Settings adds a confirmed restore-defaults action, grouped System options, safer-looking rule deletion, hardened shortcut fields and labels for every toggle.
- Light theme repainted in cyan with accent tints, theme-aware semantic colors, palette-driven traffic graph and amber meter, plus a fixed cross-thread paint crash.
- Titlebar update notice is now a fixed icon button shared with CyberManager, with version badges on the floating update notice.
- GitHub Star action in the About and Help menus, with explicit status strings.
- Bilingual screenshots and translation guidance in both READMEs, a featured desktop preview and links to website galleries.
- SHA256SUMS.txt published with every release, clearer antivirus notes and winget manifests aligned with GPL-3.0-only.

<details>
<summary><b>🇪🇸 Ver notas de la versión en Español</b></summary>

### 🚀 Novedades de esta versión

Añade interfaz e instalador en seis idiomas, asistente de primer arranque con guía para fijar la bandeja, avisos de permisos apilados, velocidades en vivo en el widget compacto, restaurar valores y Sistema agrupado, colores y acentos por tema, etiquetas para lectores de pantalla, documentación bilingüe y checksums publicados.

> **¿Nuevo en CyberWall?** Un firewall de Windows en tiempo real para ver el tráfico por aplicación y permitir o bloquear conexiones con un clic.

---

### ✨ Novedades destacadas

- La interfaz y el instalador llegan en inglés, español, alemán, francés, italiano y portugués de Brasil, con cambio de idioma en vivo y nombres de país localizados.
- Asistente de primer arranque y guía animada para fijar el icono en la bandeja, con acceso directo a la lista de iconos de Windows 10 y avisos con el estilo de la suite.
- Los avisos de permisos se apilan sin solaparse y el widget compacto muestra velocidades de descarga y subida en vivo solo mientras la protección está activa.
- Configuración añade una acción confirmada para restaurar valores, agrupa Sistema, hace que eliminar reglas parezca destructivo, refuerza los atajos y etiqueta cada interruptor.
- Tema claro repintado en cian con tintes de acento, colores semánticos por tema, gráfica y medidor ámbar desde la paleta, y corregido un bloqueo entre hilos al pintar.
- El aviso de actualización de la barra pasa a ser un botón de icono fijo compartido con CyberManager, con insignias de versión en el aviso flotante.
- Acción de GitHub Star en los menús Acerca de y Ayuda, con cadenas de estado explícitas.
- Capturas bilingües y guías de traducción en ambos README, vista previa destacada y enlaces a las galerías del sitio web.
- SHA256SUMS.txt publicado con cada release, notas antivirus más claras y manifiestos winget alineados con GPL-3.0-only.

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
