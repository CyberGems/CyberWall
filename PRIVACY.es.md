# Privacidad — CyberWall

CyberWall funciona en tu PC y guarda tus datos en tu PC. **No tiene cuenta, SDK de analítica ni anuncios**, y no envía datos de uso fuera de tu PC. Sus gráficas de velocidad y sus indicadores de actividad son métricas locales leídas de tu PC y se quedan en pantalla. Nunca envía tu historial de conexiones, tus reglas ni tus ajustes a su autor ni a nadie más.

Todo lo que sabe se guarda en `%ProgramData%\CyberWall\`: ajustes, reglas, notificaciones, el registro de conexiones bloqueadas, la base de datos local de países y las copias de seguridad. El desinstalador restaura la política del firewall y elimina su tarea programada y sus reglas, pero no borra esa carpeta. Bórrala manualmente si quieres que desaparezca el historial.

## Cuándo CyberWall se conecta a internet

La tabla recoge las conexiones que la app inicia por su cuenta y las que inicia después de que tú pidas una acción. Ninguna envía tu historial de conexiones ni tus reglas. Como en cualquier petición de internet, el servidor ve tu dirección IP.

| Cuándo | Dónde | Para qué | Cómo desactivarlo |
|---|---|---|---|
| Unos 3 segundos después de iniciar | `api.github.com` | Consultar GitHub Releases para detectar una versión nueva | `AutoCheckForUpdates` en Configuración |
| Al iniciar y al abrir la vista de registros o estadísticas | `cdn.jsdelivr.net`, con `unpkg.com` como alternativa | Descargar la tabla pública de IP a país para etiquetar las conexiones. Las consultas se hacen en local; las IP de destino no se envían | Sin ajuste específico |
| Cada 15 segundos y al cambiar la red | `www.msftconnecttest.com`, `www.google.com`, `1.1.1.1` | Sondas de alcance para el indicador de conexión | Sin ajuste específico |
| Cuando pulsas Star en Acerca de, Más o la bandeja | `github.com` mediante la CLI de GitHub (`gh api --method PUT user/starred/CyberGems/CyberWall`); si la CLI no está disponible, se abre la página del repositorio | Marcar el repositorio con tu sesión de GitHub | No pulses Star |
| Cuando eliges Actualizar ahora | `github.com` | Descargar el instalador verificado del release que aceptaste | Elige Más tarde o desactiva los avisos de actualización |

Una búsqueda web o un enlace a la wiki o al sitio que pulsas tú es una acción tuya. Pulsar Star también es una acción tuya, pero después de pulsarla la app hace una petición autenticada con tu sesión de GitHub CLI.

## Qué lee CyberWall de tu PC

CyberWall lee la tabla de conexiones TCP, los procesos en ejecución, los adaptadores de red, las entradas de inicio y la política de Windows Firewall para mostrarte qué se conecta y aplicar las reglas que aprobaste. Esa información se queda en pantalla. Cualquier regla que cambia el sistema se crea solo tras tu confirmación.

## Dudas

Abre un issue: https://github.com/CyberGems/CyberWall/issues

Para una pregunta concreta sobre privacidad, usa la [página de contacto](https://cybergems.org/contact). La declaración general de la suite está en [cybergems.org/es/privacy](https://cybergems.org/es/privacy).
