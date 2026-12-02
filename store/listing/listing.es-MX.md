# Ficha de la Microsoft Store · es-MX

Todo lo que se escribe en Partner Center, en español de México. Los textos
que hay que copiar están marcados como **para copiar**.

Los textos de esta ficha fueron aprobados por el autor el 2 de diciembre de
2026.

## Identidad

| Campo | Valor |
| --- | --- |
| Nombre de la aplicación | `MediaPilot` |
| Nombre de la identidad del paquete | `MediaPilot` |
| Publicador (`Identity/@Publisher` del manifiesto) | **PENDIENTE**: el valor exacto que muestra Partner Center en la página de la identidad de la aplicación |
| Nombre del publicador | `Antonio Nuñez` |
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
> - No se actualiza solo.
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

> Primera versión en la Microsoft Store. Atajos globales de reproducción, salto
> de pista y volumen, con tema claro y oscuro y sin telemetría.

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
| Capturas | `store/listing/screenshots/` | 1280 × 720 |

## Lo que falta antes de enviar

1. El valor exacto del publicador que muestra Partner Center.
2. Las capturas al tamaño que pide la ficha.
3. Las dos fichas se envían por separado: la de `es-MX` con estos textos y la
   de `en-US` con los de `listing.en-US.md`.
