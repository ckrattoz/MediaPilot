# Ficha de la Microsoft Store · es-MX

Todo lo que se escribe en Partner Center, en español de México. Los textos
que hay que copiar están marcados como **para copiar**.

Los textos de esta ficha fueron revisados y aprobados por el autor el 4 de
diciembre de 2026, para la versión 0.7.0.

## Identidad

| Campo | Valor |
| --- | --- |
| Nombre de la aplicación | `MediaPilot` |
| Nombre de la identidad del paquete | `CKRATTOZ.MediaPilot` |
| Publicador (`Identity/@Publisher` del manifiesto) | `CN=97D58431-B88A-4655-B671-3B17D62D59B1` |
| Nombre del publicador | `CKRATTOZ` |
| Categoría | Utilidades |
| Clasificación por edad | 3+ |
| Precio | Gratis |
| Correo de soporte | `ckrattoz@hotmai.com` |
| Sitio web | `https://ckrattoz.github.io/MediaPilot/` |
| Política de privacidad | `https://ckrattoz.github.io/MediaPilot/privacidad.html` |

## Texto de la ficha

### Descripción breve

> Control multimedia global para Windows 11. Reproduce, salta de pista y ajusta el volumen desde cualquier aplicación con una sola tecla. Sin telemetría y sin permisos de administrador.

### Descripción completa

> MediaPilot pone el control multimedia de Windows al alcance de una sola tecla,
> desde cualquier aplicación.
>
> **Siete atajos, siempre en el mismo sitio**
>
> Pista anterior. Reproducir o pausar. Pista siguiente. Volumen hacia abajo.
> Silenciar. Volumen hacia arriba. Información.
>
> Cada atajo se reasigna en un segundo: pulsa el campo y pulsa la combinación
> nueva, y MediaPilot la guarda al instante.
>
> **Lo que hace**
>
> - Reproduce, pausa y salta de pista con la tecla multimedia de tu teclado o
>   con los atajos que elijas.
> - Sube y baja el volumen, y silencia, sin tocar el mezclador del sistema.
> - Muestra el título de la pista que está sonando en la notificación de
>   volumen.
> - Se queda en el área de notificación, fuera de la vista, hasta que lo
>   cierres.
>
> **Lo que no hace**
>
> - No pide permisos de administrador: se instala para tu usuario y funciona
>   con tus permisos.
> - No manda telemetría, ni analítica, ni publicidad. El código del programa
>   no contiene ninguna llamada a Internet, y está todo en el repositorio para
>   que lo compruebes.
> - No instala nada más ni cambia nada del sistema que no sea el atajo que tú
>   configuras.
> - No se actualiza solo. El programa no busca actualizaciones ni descarga
>   nada: no abre ninguna conexión de red. Si lo instalas desde la Microsoft
>   Store, la Store puede entregar por su cuenta una versión nueva del
>   paquete, como hace con cualquier aplicación de la Store.
>
> **Nativo de verdad**
>
> MediaPilot está escrito en C# sobre WPF, con las APIs de Windows para el
> registro de atajos globales, la sesión multimedia del sistema y el control
> del volumen de salida. No hay scripts que mantener ni un motor de por medio.
>
> **Transparente**
>
> El código completo está en GitHub bajo licencia MIT, con el historial de
> cada cambio y las pruebas que la integración continua ejecuta en cada
> publicación. Puedes leerlo, compilarlo y hacer con él lo que quieras.

### Novedades de esta versión

> Arranque automático corregido. Esta versión le pregunta la identidad al propio
> paquete, así que el arranque automático usa la tarea de inicio del paquete, que
> puedes ver y apagar en el Administrador de tareas de Windows, en lugar de una
> entrada del registro que Windows nunca ejecuta dentro de un paquete. Los ajustes
> y los registros se guardan ahora en la carpeta privada del paquete, que Windows
> borra cuando lo desinstalas. Y si apagas la tarea de inicio desde el sistema, el
> interruptor de la ventana de ajustes vuelve a mostrar el estado real.

## Contenido de la aplicación

| Declaración | Respuesta |
| --- | --- |
| Recoge datos del usuario | No |
| Comparte datos del usuario con terceros | No |
| Permite que los datos se recojan a petición del usuario | No |
| Datos del usuario que se recogen | Ninguno |

Justificación de la capacidad restringida `runFullTrust`:

> MediaPilot es una aplicación de escritorio que registra atajos globales del
> sistema (`RegisterHotKey`), lee la sesión multimedia del sistema (SMTC) y
> controla el volumen del dispositivo de salida. Estas tres cosas necesitan la
> confianza plena: la aplicación no es una aplicación aislada de la Store, y
> no puede hacer su trabajo dentro de un contenedor.

## Recursos gráficos

| Recurso | Archivo | Tamaño |
| --- | --- | --- |
| Icono de la ficha | `store/listing/icon-512.png` | 512 × 512 |
| Icono de la aplicación (sin texto) | `store/listing/icon-300.png` | 300 × 300 |
| Icono de la aplicación, pequeño | `store/listing/icon-150.png` | 150 × 150 |
| Icono de la aplicación, diminuto | `store/listing/icon-71.png` | 71 × 71 |
| Arte de póster 9:16 | `store/listing/poster-1440x2160.png` | 1440 × 2160 |
| Arte de póster 9:16, pequeño | `store/listing/poster-720x1080.png` | 720 × 1080 |
| Arte de caja 1:1 | `store/listing/box-2160x2160.png` | 2160 × 2160 |
| Arte de caja 1:1, pequeño | `store/listing/box-1080x1080.png` | 1080 × 1080 |
| Capturas | `store/listing/screenshot-0*.png` | 1280 × 720 |

El póster y la caja guardan su contenido en los dos tercios superiores: la
Store escribe su propio texto sobre el tercio inferior. El icono de la
aplicación no lleva ningún texto.

## Lo que falta antes de enviar

1. Subir el paquete `artifacts/packages/MediaPilot-0.7.0-win-x64.msix`, **sin
   firmar**. Es una actualización de la Store: la versión del paquete (`0.7.0.0`)
   es mayor que la publicada (`0.6.3.0`).
2. Subir los recursos gráficos de la tabla de arriba. Las dos capturas de la
   ventana "Acerca de" son las únicas que cambian, porque muestran la versión
   0.7.0. El póster, la caja y los iconos no llevan versión y no cambian.
3. Declarar el motivo de `runFullTrust` (está arriba, en el texto de la ficha).
4. Las dos fichas se envían por separado: la de `es-MX` con estos textos y la
   de `en-US` con los de `listing.en-US.md`.
