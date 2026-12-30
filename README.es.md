# GirAncora

[Deutsch](README.md) · [English](README.en.md) · [Italiano](README.it.md) · **Español** · [Português](README.pt.md) · [Türkçe](README.tr.md) · [Français](README.fr.md)

Lanzador circular de programas para Windows 10, 11 y Windows Server 2016 a 2025.

**Acceso rápido en lugar de un menú Inicio sobrecargado:** tus programas, carpetas y enlaces más importantes están en un círculo, a una tecla de distancia. Sin anuncios, sin sugerencias, sin cuenta.

**[Descargar la última versión](https://github.com/itmkoeln/GirAncora-Releases/releases/latest)**

El nombre une las palabras italianas *giro* (círculo) y *ancora* (ancla); «gira ancora» significa «sigue girando». La idea viene de Circle Dock, el código es completamente nuevo.

## Uso

| Acción | Efecto |
|---|---|
| Ctrl+Alt+Espacio | Abre o cierra el dock |
| Rueda en el centro, Ctrl+Av Pág/Re Pág | Cambiar de dock si hay varios |
| Rueda del ratón, flechas | Girar |
| Ctrl+rueda del ratón | Cambiar la transparencia |
| Clic | Iniciar un elemento, abrir un grupo o carpeta |
| Clic en un programa abierto | Cambiar a su ventana; si hay varias, aparecen en anillo |
| Clic central | Grupo: iniciar todo. Programa: ventana nueva |
| Clic en el centro de un grupo, Esc | Volver; Esc cierra el dock en el nivel superior |
| Ctrl+Mayús+F o clic en el centro, luego escribir | Buscar e iniciar cualquier aplicación instalada; la flecha derecha completa |
| Mantener pulsado un programa | Archivos recientes en anillo |
| Arrastrar un archivo a un programa | Abrirlo con él; en una carpeta, el dock pregunta si copiar o mover |
| Ctrl+Mayús+Intro | Iniciar como administrador |
| Tab | Elegir un icono con el teclado |
| Arrastrar archivos, carpetas o enlaces | Añadir |
| Arrastrar un icono | Reordenar, soltar en un grupo, en el centro = un nivel arriba |
| Arrastrar el centro o una zona libre | Mover el dock |
| Clic derecho | Menú con todas las funciones |
| Ctrl+Mayús+E, Ctrl+Mayús+Supr | Editar, quitar |

Todas las teclas se pueden cambiar en **Configuración > Control > Atajos**. El dock se inicia con Windows, aparece en su última posición y permanece, a elección, en primer plano o al fondo, detrás de las ventanas y delante del escritorio. Se cambia con un clic derecho o en **Control**.

**Mini dock:** En **Configuración** > **Control** activas un pequeño círculo en el borde de la pantalla. Muestra hasta cinco iconos y siempre está visible. Un clic en su centro abre al lado el dock grande. Arrástralo para moverlo, también a otro borde o monitor. Con el botón derecho eliges los iconos.

**Arrastrar fuera y quitar:** Arrastra un archivo, una carpeta o un programa fuera del círculo para soltarlo en otro sitio, por ejemplo en un correo o una carpeta. Los programas se sueltan como acceso directo y lo demás como copia; el original se queda donde está. Dentro del círculo reordenas. Mientras arrastras, el centro se convierte en papelera: lo que sueltes allí se quita del dock tras una pregunta.

**Abanico:** Con **Mostrar ventanas, archivos y tareas al pasar por un programa** en los ajustes, se abre una lista junto a un programa cuando el puntero se detiene sobre él: ventanas abiertas, archivos recientes y tareas como «Nueva ventana privada».

## Buscar, calcular, convertir

La búsqueda encuentra aplicaciones y páginas de la configuración de Windows. Calcula (`12*7`, `200+10%`) y convierte (`5 km in mi`, `20 usd in eur`).

En **Configuración > Control** puedes activar más; de fábrica está desactivado:

- **Órdenes:** «temporizador 10 pasta», «alarma 14:30», «tarea leche mañana», «no molestar 1h» o «nota …». Así también aparecen las páginas de la configuración.
- **Búsqueda web:** «g Colonia» busca en Google, «d» en DuckDuckGo, «k» en el mapa de OpenStreetMap. Añade tus abreviaturas en **Avanzado**. El texto solo va al navegador cuando lo abres.
- **Emojis:** «:reír» muestra los signos, un clic copia.
- **Contactos:** desde un archivo vCard de tu PC. Un clic abre el correo o el teléfono.

**Buscar en archivos:** Si la entrada empieza por `?`, por ejemplo `?contrato`, detrás de aplicaciones y órdenes aparecen también archivos que contienen la palabra. GirAncora consulta el índice que Windows ya mantiene para su propia búsqueda; no lee ningún archivo ni envía nada a internet. Solo se encuentra lo que Windows indexa.

## Docks, secuencias y acciones del sistema

Clic derecho en el centro: en **Docks** puedes crear más, por ejemplo para trabajo y casa. Cada uno puede tener su propio atajo o aparecer solo: según hora y día, programa activo, red, número de monitores, Escritorio remoto, batería o un archivo existente, también combinados. En **Añadir** están además **Secuencia** (varios programas en orden, con pausas) y **Acciones del sistema** como bloquear, volumen o captura.

Un icono no tiene que estar siempre: **clic derecho > Mostrar solo cuando…** lo vincula a hora, red, programa, monitores y más. Los ocultos se encuentran con un clic derecho en el centro. Una secuencia puede iniciarse sola al conectar una unidad USB concreta (clic derecho en la unidad).

**Grabar:** **Añadir** > **Grabar secuencia** recuerda qué programas inicias uno tras otro y dónde están sus ventanas. Al final decides si las pausas forman parte de la secuencia. No se graban teclas, archivos ni sitios web.

**Combinar condiciones:** En docks, iconos y reglas elige «**combinar a mano (y/o)**» y decide para cada condición si se une con «y» o con «o». «Y» va primero: red Oficina y de lunes a viernes, o tres monitores.

**Reglas:** En **Docks** > **Reglas**, una regla activa «No molestar» mientras se cumple, o propone una secuencia o un diseño de ventanas. Nada empieza hasta que haces clic en el aviso.

**Perfiles:** En **Docks > Administrar perfiles** creas más perfiles, para el trabajo y la vida privada o para varias personas. Cada uno tiene sus propios docks, ajustes, calendarios, tareas, notas, diseños y secuencias. Uno nuevo empieza vacío o lo copia todo. Con condiciones, GirAncora cambia solo, por ejemplo en la wifi de la empresa o después del trabajo; un clic en el aviso te devuelve al anterior. Al cambiar, GirAncora se reinicia un momento y los temporizadores en marcha se trasladan.

**Contraseña:** Cada perfil adicional puede tener una contraseña. Sus datos se cifran en cuanto cambias de perfil, cierras GirAncora, bloqueas Windows o pasan 15 minutos sin actividad; después GirAncora pide la contraseña o Windows Hello. Mientras el perfil está abierto, sus archivos están sin cifrar en el PC. Una contraseña olvidada no se puede restablecer y los datos se pierden. El primer perfil no lleva contraseña.

**Tiempo de bloqueo y copia de un perfil protegido:** En **Administrar perfiles** eliges tras cuántos minutos sin actividad se cierra el perfil. **Copia de seguridad** lo guarda cifrado en un archivo; **Automáticamente en una carpeta** lo hace cada vez que se cierra. En otro PC la abres con **Abrir copia**; siempre se crea un perfil más y no se sobrescribe nada. Una copia solo se abre con la contraseña vigente al crearla. Los accesos a calendarios y servidores dependen de la cuenta de Windows y hay que introducirlos de nuevo en el otro PC.

**Mini dock:** Puedes soltar archivos directamente sobre un icono del mini dock. Sobre el centro, el dock grande se abre al cabo de un momento. Los mensajes sin leer también aparecen aquí como número en el icono.

## Varios monitores

En **Configuración > Disposición > Monitores** eliges entre un dock de movimiento libre, uno en cada monitor o solo en los monitores elegidos. Para cada monitor eliges el dock: el mismo en todos o distintos. Crea más docks con un clic derecho en el centro, en **Docks**.

- Si desconectas un monitor, su dock pasa al monitor principal y vuelve al conectarlo.
- **Combinación:** escríbela o elígela de izquierda a derecha, por ejemplo `1/2` para dos, `1/2/1` para tres o `1/2/3/4` para cuatro monitores. `0` significa sin dock, `a` automático según condiciones. GirAncora crea los docks que falten.
- **Perfiles:** la distribución vale exactamente para los monitores conectados. Configúrala una vez en la oficina y otra en casa, y GirAncora cambia solo. Varios perfiles para los mismos monitores se cambian en el menú del dock.
- Si quieres, los programas se abren en el monitor del dock y los puntos solo muestran las ventanas de ese monitor.
- **Mover ventanas:** clic derecho en el icono o, en cualquier lugar, `Ctrl+Alt+Mayús+M` para el siguiente monitor.

Tres mini herramientas están pensadas para varios monitores: **Intercambiar ventanas entre monitores**, **Atenuar otros monitores** (a mano, a pantalla completa o durante Pomodoro) y **Brillo de los monitores**. El brillo de los monitores externos usa DDC/CI, que en algunos hay que activar antes en el menú del monitor.

## Unidades

Tres formas, cada una se activa por separado en **Configuración > Unidades**; de fábrica no hay ninguna activa:

- **Icono “Unidades”:** abre un anillo con todas las unidades.
- **USB al conectar:** la unidad aparece sola en el dock elegido y desaparece al retirarla.
- **Fijar:** una sola unidad en el dock con clic derecho.

Un arco alrededor del icono muestra el espacio ocupado y se vuelve rojo cuando queda poco. Con clic derecho expulsas las unidades USB de forma segura; si un programa lo impide, GirAncora lo nombra, en la medida en que Windows lo revele. Ahí también vuelves a conectar las unidades de red desconectadas. Los recursos compartidos sin letra, como `\\nas\datos`, los introduces tú. Los discos internos, los lectores de tarjetas y DVD vacíos, los disquetes y las unidades de red desconectadas están ocultos al principio; puedes cambiarlo en cada unidad. GirAncora solo comprueba mientras un dock muestra unidades.

## Anillos que se llenan solos

Añades estos iconos con **Añadir > Mini herramientas**.

- **Más usados** muestra lo que más inicias con GirAncora. Solo cuenta mientras el icono está en el dock y solo en este PC. Los inicios antiguos cuentan cada vez menos; con el botón derecho borras entradas sueltas o todo.
- **Proyectos** muestra las subcarpetas de tus carpetas de proyectos, primero las editadas hace menos. Abres un proyecto en el Explorador, en el terminal, en VS Code y editores similares, como solución o en la página de su repositorio.
- **Marcadores** muestra los marcadores de Edge, Chrome, Vivaldi, Brave y Firefox. Se abren en el navegador predeterminado. GirAncora solo los lee; con el botón derecho eliges qué navegadores y perfiles aparecen. Los marcadores recién creados en Firefox a veces aparecen un poco más tarde.

**Adecuado ahora** propone lo que toca en este momento. El anillo aprende de lo que tú mismo inicias: hora y día de la semana, el programa anterior, red y monitores, la próxima cita. El orden de tu dock no cambia. Solo aprende mientras el icono está en el dock y solo en este PC; red, programa y cita se guardan únicamente como suma de comprobación. Con clic derecho lo borras todo.

## Diseños de ventanas

Coloca tus ventanas y haz clic derecho en el centro: **Diseños de ventanas > Guardar la disposición actual**. Abre un diseño desde el mismo menú, como icono en el dock, con su propio atajo o desde la búsqueda. GirAncora inicia los programas que faltan y no toca las demás ventanas.

Con **Aplicar automáticamente**, el diseño se usa en cuanto se conectan exactamente estos monitores o se activa un perfil de monitores; entonces solo se ordenan las ventanas abiertas, salvo que actives el inicio. Los diseños valen para este PC y no se guardan los títulos de las ventanas.

**Contenido:** en **Administrar diseños** puedes asignar a cada ventana una carpeta, páginas web, un archivo o un perfil de terminal. Las carpetas del Explorador se capturan solas al guardar. En la vista previa mueves las ventanas con el ratón. Además de los monitores, también un dock o un horario puede activar un diseño.


## Servidores y acceso remoto

Clic derecho en el centro: en **Añadir > Servidores** introduces conexiones de Escritorio remoto e interfaces web o importas archivos .rdp; también puedes arrastrarlos. Una marca o una cruz en el icono muestra si el servidor responde. Para ello, GirAncora abre brevemente una conexión al puerto cada 30 segundos mientras el dock está visible y alguien usa el PC. Se puede desactivar por elemento en su menú contextual. Una sesión ya abierta pasa al frente. GirAncora no guarda contraseñas.

La **vista de servidores** (clic derecho en el centro > Añadir > Mini herramientas) muestra todos los servidores en una ventana: tiempo de respuesta, última caída con su duración e historial de las últimas 24 horas, ordenados por sede o cliente y con nota. Los periodos sin comprobar quedan como huecos; con **Comprobar continuamente** no los hay mientras el PC esté encendido. Un grupo se puede conectar de una vez y el historial se guarda como CSV. Las notas se guardan sin cifrar en la configuración: no escribas contraseñas.

## Compartir docks y actualizar

**Compartir:** clic derecho en el centro, **Docks > Compartir este dock**. El archivo `.girdock` contiene entradas e iconos, pero no teclas, condiciones ni nombres de usuario en las rutas de las entradas; los accesos directos incluidos no se modifican. Para añadirlo: **Añadir dock desde archivo** o arrastra el archivo al dock. Antes GirAncora muestra qué inicia cada entrada.

**Actualización con un clic:** si hay una versión nueva, el menú del dock la muestra arriba. Tras tu clic, GirAncora la descarga de GitHub, compara la suma SHA-256 con la de la versión y se reinicia.


## Posición de las ventanas

Cada programa puede abrirse en una posición fija: mitad, cuarto, tercio o medidas propias en el monitor que elijas. Se ajusta en las propiedades del elemento (clic derecho), o coloca la ventana y elige **Recordar la posición actual de la ventana**. Una **secuencia** restaura así todo tu espacio de trabajo con un clic.

**Apartar:** `Ctrl+Alt+Mayús+B` quita la ventana activa de la pantalla y de la barra de tareas. En el anillo **Apartadas** (en **Mini herramientas**) la recuperas con un clic, igual que con un clic en el programa del dock. Al cerrar GirAncora, todas las ventanas vuelven solas.

**Imagen en imagen:** `Ctrl+Alt+Mayús+P` muestra la ventana activa como una pequeña imagen en vivo que queda delante; también varias a la vez. Un clic trae la ventana real. Arrastrar la mueve, la esquina inferior derecha o la rueda cambian el tamaño, `Ctrl` y la rueda la opacidad. Con clic derecho eliges un recorte; el botón central la cierra. Una ventana minimizada no da imagen nueva, pero puede estar tapada.

## Mini herramientas

En **Añadir > Mini herramientas** hay temporizador y alarma, notas adhesivas, un cuentagotas (clic copia `#RRGGBB`, con Mayús `rgb()`) y una regla de pantalla (Espacio la gira). Los temporizadores se quedan en este PC. Mientras suena música o un vídeo, el centro muestra el título y botones.

Para trabajar hay además:

- **Carga del sistema**: procesador, memoria, red y gráficos en cuatro arcos; un clic muestra los cinco mayores consumidores.
- **Niveles de batería** de dispositivos Bluetooth, mandos Xbox y el PC, si Windows los conoce.
- **Reloj mundial** con día y noche.
- **No molestar**: los avisos de GirAncora esperan y llegan juntos después; si quieres, según horario, durante citas o junto con Windows.
- **Pomodoro** y un aviso de pausa.

Los tiempos y reglas se ajustan en **Configuración > Calma y pausas**.

Para archivos están la **Bandeja** (arrastra archivos y carpetas a ella y luego a otro sitio; se quedan donde están), **Descargas** (lo más reciente primero) e **Impresora** (arrastra archivos para imprimirlos). Clic derecho en una unidad o carpeta > **¿Qué ocupa el espacio?** muestra las carpetas y archivos más grandes sin borrar nada.

**Sonido, texto y ventanas:** **Volumen por programa** tiene un control para cada programa y cambia el dispositivo de salida. **Leer texto de la pantalla** reconoce el texto de un rectángulo y lo copia; lo hace Windows en tu PC. **Hacer ventanas transparentes** ajusta cualquier ventana abierta y la restablece al salir. **Escritorios virtuales** muestra tus escritorios como anillo; con la condición **Escritorio virtual** cada uno tiene su dock.

**Técnica:** Anillos para lo que normalmente necesita una ventana. **GitHub** muestra compilación, última versión e incidencias de tus proyectos; para los privados guardas un token propio de solo lectura. **Servicios de Windows** inicia y detiene los servicios que elijas. **Info de red** copia dirección, router o DNS con un clic, **Puertos ocupados** muestra qué programa espera. Además: **WSL**, **Docker** y el **Estado de Git** de tus carpetas de proyectos.

**Herramientas:** **Generador de contraseñas** (copia y vacía el portapapeles a los 30 segundos), **Código QR** para enlaces y Wi-Fi de invitados, **Cronómetro** con vueltas, **Té y cocina** con tiempos listos, **Apagar tras un tiempo**, **Terminal rápido** junto al dock, **Lupa** (`+` y `-` cambian el nivel, `Esc` termina), **Paleta de colores** con contraste y CSS, **Conversor** de unidades, fechas y prefijos, **Contar palabras y caracteres**, **Calculadora de red** y **Chuleta** con tus atajos por programa. Todo funciona sin Internet.

**Día a día:** El **resumen del día** muestra tiempo, citas y tareas, si quieres al iniciar sesión por primera vez. **Anillo del día** y **resumen de la semana** muestran lo que fue y lo que viene. **Hábitos** cuenta días seguidos; **fin de jornada** y **beber agua** te avisan. **Plazos y recibos** guarda contratos y garantías con su recibo, **paquetes** abre el seguimiento. Además: **tarjetas**, **presupuesto**, **tiempo de estudio**, **lista de la compra**, **calendario de Adviento** y **cuidado de la batería**. Los datos quedan en tu PC; solo la lista de la compra viaja con tus tareas.

**Presentar y manejar:** El **modo presentación** oculta citas, tareas, notas y avisos. Combina con **Mostrar teclas** (solo combinaciones, nunca texto escrito), **Dibujar en la pantalla**, **Foco**, **Resaltar el puntero** y **Cuenta atrás grande**. El anillo **Interruptores** cambia el modo oscuro, mantener despierto y más; **Caracteres especiales** copia con un clic y el **Botón de emergencia** lo quita todo y bloquea el PC.

**Modo invitado y grupos bloqueados:** Clic derecho en un icono, **Mostrar en modo invitado**; en ese modo solo se ven esos. Un grupo con **Bloquear grupo** se abre solo tras Windows Hello o tu contraseña de Windows. Ambos evitan clics curiosos, pero no cifran nada.

**Manejo más cómodo:** En **Configuración > Control**, **Avanzado**, inicias iconos arrastrando con el botón derecho desde el centro o dejando quieto el puntero, y bloqueas el dock contra movimientos accidentales.

**Más anillos:** **Programas abiertos**, **Navegadores y perfiles**, **Cerrados hace poco**, **Archivos de Office recientes**, **Plantillas de archivo**, **Borrador de correo** y **Enviar atajos**. Todos leen solo en tu PC.

**Más por icono:** Clic derecho, **Más propiedades**: un segundo destino para Ctrl+clic y clic central, un pequeño signo, navegador y perfil para enlaces, otro usuario para programas, un color para grupos. **Abrir como lista** muestra grupos y carpetas como menú. **Separador** divide el dock en secciones.

**Docks y formas listos:** En **Añadir**, **Nuevo dock desde plantilla** crea un dock para oficina, administración, desarrollo, escuela o presentaciones. Además de círculo y óvalo hay **Panal**, **Cuadrado**, **Cuarto de círculo** y **Barra**. El centro puede mostrar tu imagen o la próxima tarea, y tú decides qué hacen allí el clic y la rueda.

**Más indicadores:** **Velocidad de Internet** mide tu conexión, **Tiempo de pantalla** cuenta con qué trabajas una vez activado, **Sol y luna** muestra la fase lunar y la duración del día. **Polen (Alemania)** y **Radar de lluvia (Alemania)** vienen del servicio meteorológico alemán, **Tipos de cambio** del Banco Central Europeo, **Tiempo en otros lugares** de MET Norway. Cada uno se conecta solo al abrirlo.

**Medios:** **Juegos** muestra los juegos instalados de Steam, Epic y GOG. **Radio por Internet** reproduce emisoras cuya dirección indiques, **Temporizador de sueño** detiene la música tras un rato, **Nota de voz** graba con un clic. **OBS Studio** cambia de escena e inicia grabación y directo. Como fondo animado hay **Al ritmo de la música** y **Portada**.

**Más con las notas:** La marca de la cabecera convierte la nota en **Lista de verificación**; un clic en una casilla la marca. En el menú **⋯** insertas una imagen (también con `Ctrl+V`) o vinculas la nota a un programa. La búsqueda del dock también encuentra notas.

**Seguridad y resumen:** **Cámara y micrófono** muestra quién escucha o mira ahora y silencia el micrófono. **Comprobación de seguridad** resume lo que Windows informa sobre antivirus, cortafuegos, actualizaciones y cifrado. **Conexiones propias** enumera cada servidor web que GirAncora ha contactado. **Uso** muestra tus inicios más frecuentes; **Copiar el dock como imagen** y **Imprimir el dock** comparten el dock.

**Iconos propios y movimiento:** Clic derecho, **Diseñar icono** convierte signo, emoji, colores y forma en un icono. En la página de animaciones haces que el dock se balancee al moverlo o que los iconos giren en reposo. Tus sonidos van como WAV en una carpeta. Si GirAncora falla dos veces, ofrece restablecer solo el aspecto; a mano, con el parámetro `--safe`.

**Casa, trabajo, de viaje:** **FRITZ!Box** muestra conexión, dirección y velocidad de tu línea. **Autoayuda** copia una ficha del PC, reconecta unidades de red, actualiza directivas y dice cuándo caduca tu contraseña de dominio. **Avisos** lee un archivo de texto de TI y avisa de novedades. **Redes Wi-Fi conocidas** cambia de Wi-Fi, **Rutas con tráfico** abre tu ruta con tráfico, **Resolución y frecuencia** cambia el modo y vuelve atrás a los 15 segundos sin confirmación.

En el anillo **Interruptores** están **Modo viaje (ahorra energía)**, **Ahorrar por debajo del 20 %**, **Vista de salón (grande)** y **Avisar sin conexión**. En los servidores, el clic derecho ofrece una pausa de mantenimiento y la **Pantalla de la conexión**.

**Avisos, reuniones, ventanas:** **Historial de avisos** reúne lo que GirAncora ha avisado; si quieres, los avisos aparecen al estilo del dock. **Reunión** muestra la próxima cita, crea una nota, ordena tus ventanas cinco minutos antes y oculta lo privado en reuniones en línea. **Ordenar ventanas** lleva ventanas a mitades y tercios, las ordena todas y recupera la disposición anterior.

**Arrastra archivos al icono:** **Copiar ruta**, **Suma de comprobación** (SHA-256 con comparación), **Enviar por correo** y **Unir y dividir PDF**. Los PDF se quedan en tu PC.

**Comandos y enlaces:** `GirAncora.exe --show`, `--hide`, `--timer 5 Text`, `--search Text`, `--settings`, `--open Name`, `--layout Name` controlan el dock en marcha. Con **Aceptar enlaces girancora://** en Configuración > Control (Avanzado) también funciona como enlace, por ejemplo `girancora://timer?minutes=5&text=Tee`, `girancora://open?name=Editor`; antes de que un enlace inicie algo, se te pregunta.

**Las tareas** tienen pasos, nota y prioridad (también por CalDAV); las listas, un color.

**Extensiones**: otros programas dejan pequeños archivos JSON en la carpeta `Extensions` de tu carpeta de datos y el anillo los muestra: `{"entries":[{"name":"Solar","value":"12,4 kWh","sign":"☀","open":"https://…"}]}`. No se ejecuta código ajeno; programas y archivos solo se abren tras confirmar.

**Autodiagnóstico** (Ayuda) comprueba carpeta de datos, copias, destinos y atajos y, si quieres, escribe un registro durante 24 horas. **Importar programas** (Añadir) copia accesos directos de la barra de tareas, el menú Inicio, el escritorio o una carpeta.

**Bandeja en todos los PC:** Si activas **Bandeja en todos los PC** en los ajustes, en **Funciones**, los archivos que dejes en la bandeja se copian en una carpeta que sincroniza Nextcloud, OneDrive o una unidad de red. Elige la misma carpeta en cada PC; con carpeta de datos propia, GirAncora usa su subcarpeta `Ablage`. Las copias desaparecen tras los días indicados, siete de fábrica. Cada vez pueden sumar hasta 500 MB. Al borrar se elimina la copia en todos los PC, nunca el original.

**Grabación de pantalla** (elemento **Multimedia**): graba una zona marcada, un monitor o una ventana, como vídeo (MP4) o como GIF de hasta 60 segundos. **Grabar el sonido del PC** añade lo que suena por los altavoces; el micrófono nunca se graba. Si mueves la ventana, la grabación la sigue. Un clic en **Listo** o de nuevo en el icono la termina. Desde Windows 10 versión 2004, la barra y el marco no se ven en el vídeo. Todo se procesa en este PC con las herramientas de Windows; en Windows Server y las ediciones N hace falta **Media Foundation**, el GIF funciona sin ella.

**¿Qué puede hacer GirAncora?** está en el menú, en **Ayuda**, y en la búsqueda: todas las funciones por temas, cada una con imagen, **Probar** y **Al dock**.

**Menús contextuales propios**: en **Configuración** > **Control**, o con un clic derecho en una entrada del menú, decides qué queda arriba y qué pasa a **Más**.

**Captura de pantalla** (Ctrl+Alt+Mayús+S) captura un área, una ventana, un monitor o, con **Ventana larga con desplazamiento**, también contenidos largos, con retardo si quieres. La imagen queda enseguida en el portapapeles. La pequeña vista previa lleva a la edición: **Flecha**, **Marco**, **Marcador**, **Texto**, **Número**, **Pixelar**, **Tachar** y **Recortar**. **Fijar** mantiene la imagen delante en una ventana pequeña. Todo se queda en tu PC.

**Código QR de la pantalla**: arrastra un área y aparece el contenido. Los enlaces solo se abren tras tu clic.

**Registro de horas**: un clic en el icono muestra tus proyectos en el anillo, un clic en un proyecto inicia el tiempo y otro lo para. El tiempo en marcha aparece en el centro, sin el nombre del cliente. Tras una pausa, GirAncora pregunta si cuenta. En **Resumen** añades horas, ves día, semana y mes y haces un parte de horas en PDF, si quieres con logotipo, importes y campos para firmas. Nada se registra nunca solo. Todo queda en este PC; para varios PC eliges una carpeta común.

**Escanear** trae páginas del escáner, también varias del alimentador, las endereza, recorta bordes oscuros y guarda en tu carpeta un PDF con texto que se puede buscar. **Rellenar PDF** pone texto, marcas, cruces y tu firma en un PDF y lo guarda como archivo nuevo; no es una firma digital. **Trabajos de impresión** muestra las colas de todas las impresoras y cancela trabajos atascados. **Imprimir el dock** convierte tus docks en un póster con iconos y atajos. Todo se queda en tu PC.

**Estado de los discos** muestra con un semáforo cómo están tus discos: temperatura, horas de uso, desgaste, puntos defectuosos e historial, además de autopruebas. Los discos solo responden a administradores, por eso Windows pregunta. Si quieres, una tarea de Windows los comprueba cada día y GirAncora avisa si un disco empeora. Los valores los lee el smartctl incluido (smartmontools, GPLv2). **DNS y ping** consulta entradas DNS en el servidor que elijas y muestra lo rápido que responde un equipo.

**Noticias** cuenta en el icono las novedades de tus canales RSS; un clic muestra la lista. **Nivel del agua** muestra en el icono la estación que elijas en las vías navegables alemanas, por ejemplo Colonia en el Rin. **Avisos oficiales (Alemania)** avisa de peligros en tu lugar de Alemania, los mismos avisos que en la app NINA; tu PC calcula cuáles te afectan y tu lugar nunca sale de él. Las páginas web pueden abrirse en ventana propia: clic derecho en el enlace, más propiedades.

**Reloj para presentaciones** muestra en pequeño el tiempo restante al presentar y se pone amarillo y rojo; al compartir pantalla solo lo ves tú. **Reloj grande** llena un monitor con hora, fecha y próxima cita. **Probar altavoces y cámara** suena a izquierda y derecha y muestra la imagen de la cámara. **Cuidar la vista** ofrece una luz nocturna regulable y, si quieres, recuerda una pausa visual cada 20 minutos. **Limpiar teclado y ratón** pone la pantalla en negro y bloquea la entrada de 30 segundos a dos minutos.

Para la pausa: **Serpiente en círculo**, **Buscaminas**, **Buscar parejas** con los iconos de tu dock y **Solitario**. **Dados** lanza hasta seis dados de 4 a 100 caras, **Ruleta** decide entre tus propuestas, todas con la misma probabilidad. Los récords se quedan en tu PC. Las empresas pueden desactivar el área por directiva.

## Tiempo y calendario

Añade ambos en **Añadir > Mini herramientas** y configúralos en **Configuración > Tiempo, calendario**. El tiempo viene de [MET Norway](https://api.met.no) para todo el mundo. GirAncora lee citas de enlaces iCal (Google, Outlook.com, Nextcloud y otros) y del Outlook clásico mientras está abierto. Si quieres, te avisa antes y ofrece unirte en Teams, Zoom, Meet y Webex. Los títulos solo aparecen bajo el ratón.

En **Configuración > Tiempo, calendario > Recordatorios** puedes añadir: **avisos oficiales de tiempo severo** del servicio meteorológico alemán (solo Alemania, nivel ajustable), **festivos** de los 16 estados alemanes, **vacaciones escolares** y **cumpleaños**, también desde un archivo .vcf. Una **cuenta atrás** de las mini herramientas cuenta los días hasta una fecha. GirAncora también avisa cuando Windows quiere reiniciarse por actualizaciones o la unidad de copia lleva mucho sin conectarse (clic derecho en la unidad).

**Calendario mensual** muestra el mes entero con números de semana, festivos, citas y vacaciones; la flecha lo reduce a una semana. **Vacaciones** cuenta los días que quedan con arrastre y medios días, sugiere puentes, imprime un resumen anual y escribe tu texto de ausencia en catorce idiomas para copiarlo. **Hora común** muestra en varias zonas horarias cuándo les va bien a todos. Con un clic derecho en una secuencia, **Sugerir a una hora** la sugiere a una hora fija; solo empieza cuando haces clic.

## Notas adhesivas

El botón de arriba a la derecha de la nota decide dónde se guarda:

- **Solo en este PC**
- **En todos los PC:** en la carpeta de datos. La nota aparece en cada PC que use la misma carpeta de datos.
- **En Nextcloud:** en la app Notas, categoría «GirAncora». Las notas de esta categoría aparecen en el PC y en el móvil; las demás no se tocan. Usa una contraseña de aplicación: se guarda cifrada en el PC.

Puedes seguir escribiendo sin red. Si una nota se cambió a la vez en otro lugar, tu versión se conserva como nota aparte.


## Tareas

Añade el icono **Tareas** en **Añadir > Mini herramientas**. Muestra cuántas vencen hoy y abre las pendientes como anillo: un clic las marca como hechas.

- **Añadir:** en la búsqueda del dock con `+ Dentista mañana 14:00`, en la ventana de tareas o en cualquier lugar con `Ctrl+Alt+Mayús+T`.
- **Vencimientos:** con o sin hora, también periódicos. GirAncora avisa a esa hora o, si no hay, a las 9.
- **Listas:** cada una está solo en este PC, en la carpeta de datos para todos tus PC o en un servidor CalDAV como Nextcloud o Synology.

**Conectar CalDAV:** los calendarios en **Configuración > Tiempo, calendario**; las listas, en la ventana de tareas, en **Listas**. Usa una contraseña de aplicación: se guarda cifrada en el PC. Las citas solo se leen. Con iCloud funcionan los calendarios; Apple no ofrece los Recordatorios por esta vía.


## Dedo y lápiz

- **Tirador en el borde:** En **Configuración > Control** puedes mostrar un tirador estrecho en el borde de la pantalla. Al tocarlo o arrastrarlo hacia dentro, el dock se abre ahí; a lo largo del borde lo mueves. Solo vale para este PC y desaparece con programas a pantalla completa.
- **Más grande para el dedo:** Si quieres, el dock crece en cuanto lo usas con el dedo y vuelve a la normalidad con el ratón. Los menús tienen entonces filas más altas.
- **Dibujar:** El lápiz en la parte superior de una nota abre una zona de dibujo. El lápiz de una tableta dibuja con presión y su goma borra trazos. Los dibujos se quedan en este PC, aunque el texto se sincronice.
- **Botón del lápiz:** Windows puede abrir un programa con el botón del extremo del lápiz (**Configuración de Windows > Bluetooth y dispositivos > Lápiz y Windows Ink**). Elige allí GirAncora y abrirá el dock.
- **Deslizar desde el borde y los gestos con tres dedos** se los reserva Windows. En un panel táctil puedes asignar el atajo del dock a un gesto de tres dedos en la configuración de Windows.

## Extras

Los puntos muestran qué programas están abiertos. En **Configuración > Funciones > Extras** puedes activar hora, fecha, batería, red, volumen, vistas previas de ventanas y mando, y en **Control** el gesto con el botón central pulsado. Los números en el icono muestran las ventanas abiertas y los mensajes no leídos, si el programa los indica en el título de la ventana. El tacto, el lápiz y los lectores de pantalla funcionan sin configurar nada.

**Desactivar funciones:** en **Configuración > Funciones** apagas áreas enteras, por ejemplo el tiempo o los diseños de ventanas. Desaparecen del dock, los menús y la configuración; no se borra nada.

**Formas:** En **Configuración > Disposición** eliges círculo, óvalo, espiral, semicírculo o Cover Flow. El lado recto del semicírculo encaja en el borde de la pantalla. En Cover Flow te mueves con la rueda del ratón, las flechas o arrastrando, y un clic inicia al momento; con Mayús pulsada mueves un icono.

**Paquetes de iconos y fondo animado:** En **Configuración > Apariencia** todos los programas pueden tener iconos uniformes: líneas, de colores y planos, cristal o píxeles. Los iconos que has elegido tú se quedan como están. El fondo puede moverse como degradado, estrellas, olas o cuadrícula de neón. Se detiene con batería, con programas a pantalla completa, cuando el dock está tapado y tras un minuto sin actividad.

**Iconos al estilo del sistema:** La papelera, las notas y los demás iconos dibujados siguen el diseño, desde Windows 1.0 y Mac OS hasta BeOS y neón. Si quieres lo mismo para tus programas, elige **A juego con el diseño** en los iconos. Navegadores, correo, hojas de cálculo, carpetas y archivos muestran entonces un signo de su tipo; lo demás, su inicial. En **Avanzado** puedes fijar un estilo y guardar los iconos como PNG e ICO. Están dibujados desde cero y no contienen imágenes de los fabricantes.

**Manual:** Clic derecho en el centro, **Ayuda > Manual…**, o `F1` con el dock abierto. Funciona sin internet y se puede buscar en él. En la configuración, `F1` abre el capítulo correspondiente.

## Colores y legibilidad

En **Configuración > Apariencia** eliges uno de los 135 diseños, entre ellos cristal Windows 11, Windows 7 Aero, Windows XP Luna y Royale, Longhorn, clásicos de Windows 3.1 a Amiga y uno como macOS. El modo claro/oscuro, el color de énfasis y los temas de contraste vienen de Windows. Al abrirse, el dock comprueba los colores del fondo (solo en memoria, no se guarda nada) y pone una base detrás de los textos e iconos difíciles de ver. La transparencia se ajusta de 0 a 100 %.

También hay estilos de Linux y Unix (GNOME, KDE, COSMIC, CDE, IRIX), más clásicos y materiales como madera, cuero, papel, latón, vinilo o monitor de tubo. **Las ventanas y los menús acompañan:** barra de título, botones, casillas y campos se ven como en la época del diseño. Para dejarlos como siempre, activa **Mantener modernas las ventanas y menús**. Todo está dibujado desde cero, sin imágenes ni logotipos de los fabricantes.

Otros diseños muestran lugares (Colonia, Hamburgo, Berlín, Múnich, Fráncfort, Londres, París, Nueva York, Tokio y Sídney de noche, el Mar del Norte, los Alpes, la aurora boreal), objetos (disco de marcar, objetivo, velocímetro, diana, pizza), arte (mosaico, cómic, art déco, plano técnico) y fiestas, del Orgullo a Nochevieja.

**Viaje en el tiempo**, en la galería, te lleva de 1981 a hoy con un control deslizante; el dock muestra cada diseño al momento. En **Configuración > Animaciones** puedes añadir una imagen de inicio, un fundido al cambiar de diseño e iconos que se menean, saltan o giran bajo el puntero. La melodía de inicio está en **Configuración > Apariencia > Ambiente**. De fábrica todo está desactivado.

En la **Configuración**, la página **Resumen** está arriba del todo: tus favoritos, los ajustes que cambiaste por última vez y todo lo que se aparta del valor de fábrica. Con el clic derecho guardas un ajuste como favorito o restableces solo ese. Con **Ver en el dock** comparas antes y después, antes de pulsar Aceptar.

En la galería, con **Nuevo diseño** creas el tuyo: toma uno existente como plantilla y cambia colores, borde, brillo y la forma de los iconos (círculo, redondeado, cuadrado). El dock muestra cada cambio al instante. Los diseños propios se comparten como archivo `.girdesign`, que solo contiene nombre, números y colores. Con **Enviar** propones tu diseño para [girancora.itm.ovh](https://girancora.itm.ovh/en/designs); aparece allí tras aprobarse y otros pueden descargarlo.

En **Configuración > Apariencia > Ambiente**, el dock cambia de diseño por la noche (tras la puesta de sol, a horas fijas o junto con Windows) y, si quieres, también el fondo de cada monitor. Allí activas además sonidos suaves y adornos para estaciones y ocasiones como carnaval, Pascua, Halloween o Navidad. De fábrica todo está desactivado.

En la página **Animaciones** eliges cómo se abre el dock (**Espiral**, **Abanico de cartas**, **Diafragma** o **Según el diseño**), cómo se cierra, qué pasa al hacer clic y cómo se cambia de un dock a otro. Si las animaciones están desactivadas en Windows, todo queda quieto.

En Nochevieja el centro cuenta atrás durante la última hora y a medianoche hay unos breves fuegos artificiales, nunca sobre una película o un juego a pantalla completa. Para desactivarlo: **Ambiente** > **Estaciones y ocasiones**.

## Idiomas

Alemán, inglés, italiano, español, portugués, turco, francés, neerlandés, polaco, ucraniano, danés, sueco, noruego y kölsch. Los siete últimos son nuevos y aún no los han revisado hablantes nativos; allí el manual aparece en inglés, y en alemán para el kölsch. GirAncora usa el idioma de Windows; puedes cambiarlo en **Configuración > Apariencia**. En los demás idiomas aparece en inglés.

## Datos

Los elementos y la configuración están en `%APPDATA%\GirAncora`. Si junto al EXE hay una carpeta `Data`, todo se guarda allí (portátil). En **Datos y copia de seguridad** puedes mover la carpeta de datos, por ejemplo a OneDrive para compartir el dock entre varios PC, exportar todo a un archivo y restaurar una de las 5 últimas copias automáticas.

**Historial** en el menú contextual del centro muestra los últimos 20 cambios con imagen y descripción. Un clic recupera un estado anterior con sus iconos. Varios cambios seguidos cuentan como uno. El historial se queda en este PC.

## Internet

Solo con tu permiso, GirAncora pregunta a GitHub una vez al día si hay una versión nueva. No instala nada por su cuenta ni envía datos de uso. También solo con tu permiso, descarga una vez al día los tipos de cambio del Banco Central Europeo. Para el tiempo, solo si lo activas, tu ubicación redondeada a 1 km aprox. se envía a MET Norway. Los calendarios se consultan solo en las direcciones que introduces.

Los servidores CalDAV y Nextcloud solo reciben tareas, citas y notas si los configuras. GirAncora contacta brevemente con los servidores del dock y los recursos compartidos para mostrar si están accesibles; se desactiva por elemento y en **Configuración > Funciones**.

Si los activas, los avisos de tiempo severo envían tu ubicación redondeada a 1 km aprox. al servicio meteorológico alemán, y las vacaciones escolares envían el estado a openholidaysapi.org.

El anillo **GitHub** solo consulta los proyectos que indiques, y solo al abrirlo.

Al abrirse, **Velocidad de Internet** consulta GitHub, **Polen (Alemania)** y **Radar de lluvia (Alemania)** el servicio meteorológico alemán, **Tipos de cambio** el Banco Central Europeo y **Tiempo en otros lugares** MET Norway.

La **radio por Internet** carga la emisora elegida directamente de su servidor; **FRITZ!Box**, **OBS Studio** y los **comunicados** solo se consultan en la dirección indicada allí. Paquetes, rutas y búsquedas web solo abren una página en el navegador. Las conexiones propias muestran cada dirección que GirAncora ha contactado desde el inicio.

**Enviar** un diseño propio manda, tras tu clic, a girancora.itm.ovh: nombre, colores y formas del diseño, una pequeña imagen y, si lo escribes, tu nombre. Por lo demás, GirAncora nunca se conecta a esa web.

## Para empresas

Los administradores pueden definir docks, configuración y bloqueos mediante directivas de grupo o un archivo: [guía para administradores, en inglés](https://github.com/itmkoeln/GirAncora/blob/master/ADMIN.en.md).

## Informar de un problema

Clic derecho en el centro del dock, **Ayuda > Informar de un problema…**. Primero ves el informe y lo pegas tú en el [formulario](https://github.com/itmkoeln/GirAncora/issues/new?template=fehler.yml).

## Compilar

Abre `GirAncora.slnx` en Visual Studio 2026 (carga de trabajo **Desarrollo de escritorio de .NET**) y pulsa F5. Se compila para .NET 10 y, desde Visual Studio 18.12, también para .NET 11.

## Publicar una versión nueva

Anota los cambios en `CHANGELOG.md` y envía una etiqueta. GitHub compila los archivos EXE, los prueba en Windows en todos los idiomas y los publica en [GirAncora-Releases](https://github.com/itmkoeln/GirAncora-Releases/releases). Hace falta un secreto `RELEASES_TOKEN` válido.

```
git tag v1.24.0
git push origin v1.24.0
```

## Traducir

Los textos están en `GirAncora/Texte/Strings*.resx`. La compilación en GitHub falla si falta un texto en algún idioma.

## Licencia

MIT, véase [LICENSE.txt](LICENSE.txt). Los avisos sobre los componentes incluidos se generan a partir de los paquetes .NET realmente usados; están en el programa, en **Acerca de y licencias**, y en cada versión como `THIRD-PARTY-NOTICES.txt`.

© 2026 Thomas Müller (itm)
