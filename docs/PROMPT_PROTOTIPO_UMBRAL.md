# Prompt: completar el prototipo jugable de UMBRAL (ES2)

Este archivo contiene un prompt listo para pegar en un agente de programación
(Claude Code, Codex o Gemini) que trabaje sobre este repositorio con Unity. Sirve para
llevar el prototipo actual a lo que pide la **ES2: Prototipo jugable para un estudio
indie** (Desarrollo de Videojuegos, TILV22) y a la idea de juego de la ficha de diseño.

Copia desde la línea `---` hasta el final.

---

## Rol y contexto

Eres un desarrollador de videojuegos con experiencia en Unity y C#. Trabajas sobre el
proyecto Unity de este repositorio (Unity **6000.6.10f1**, 3D, URP, nuevo Input System)
para terminar un **prototipo jugable corto** que se entrega como prueba técnica a un
estudio indie. No se pide un juego terminado: se pide demostrar que el equipo sabe
elegir plataforma y motor, configurar una escena, programar reglas claras, usar la
física y darle sonido al juego.

### La idea del juego (ficha de diseño)

- **Nombre y concepto:** *UMBRAL*, un juego de terror psicológico en primera persona.
  El protagonista recorre un instituto abandonado sin saber que es un fantasma; lo va
  descubriendo a medida que recupera recuerdos.
- **Objetivo del jugador:** recolectar notas. Cada nota le hace recordar algo y, según
  lo que recuerde, le **da o le quita cordura**.
- **Reglas:** al recordar cosas y ganar o perder cordura se **desbloquean habilidades**.
  Con ellas el jugador se defiende de unas **sombras que lo persiguen** y las ataca. Si
  una sombra lo toca, muere y pierde. Cada habilidad, al adquirirse, le impone una
  **misión**: si no la completa, muere.
- **Regla propia (la mecánica principal): la cordura.** Subirla o bajarla habilita
  habilidades distintas, y el jugador puede **sacrificar cordura para recordar** cosas.
  Si la cordura llega a 0 %, pierde.
- **Controles:** WASD moverse, Shift correr, Espacio saltar, E interactuar, mouse para
  mirar.
- **Plataforma de destino:** Steam, con ejecutable para **Windows (64 bits)**, teclado y
  mouse.
- **Motor y representación:** Unity en 3D, para dar profundidad y usar luces y sombras
  como recurso de terror.
- **Física:** gravedad para que el jugador no salga volando; colisiones con objetos y
  paredes que definen por dónde se puede mover; un comportamiento físico adicional (el
  suelo que se derrumba).
- **Sonido:** música ambiental, más efectos y gritos que refuercen el ambiente.

### Lo que ya existe (no lo rehagas; extiéndelo)

Lee primero estos archivos en `Assets/Scripts/` y la escena `Assets/Scenes/SampleScene.unity`:

| Script | Qué hace hoy |
|---|---|
| `JugadorPrimeraPersona.cs` | `CharacterController`, caminar 3 m/s, correr 5 m/s, salto de 1,3 m bloqueado al inicio (`puedeSaltar`), muerte bajo `alturaMuerte` (−6 m), interacción con E por rayo a 2,5 m. |
| `SistemaCordura.cs` | Cordura 0–100, recuerdos obtenidos/totales (hoy `recuerdosTotales = 1`), textos de HUD. Con cordura 0 recarga la escena. |
| `ObjetoInteractuable.cs` | Objeto que se usa con E una vez: cambia cordura, agrega recuerdo, muestra texto de lectura, reproduce un `AudioClip` (hoy sin asignar) y dispara el evento `AlUsar`. |
| `SecuenciaTerror.cs` | Tras leer la nota: la luz falla, la sombra ataca y el jugador debe pulsar E en la zona correcta de una barra; si acierta se desbloquea el salto y el suelo se derrumba; si falla, muere. |
| `SombraAcechante.cs` | Figura que flota y tiembla; su movimiento hoy lo controla `SecuenciaTerror`. |
| `SueloColapsable.cs` | Losas que tiemblan 0,6 s y caen con gravedad, una cada 0,5 s; los objetos encima caen con ellas. |
| `HUDJuego.cs` | Interfaz creada por código: cordura, recuerdos, avisos, lectura de notas, panel de reacción rápida, pantalla «HAS MUERTO» y reinicio de escena. |
| `LuzParpadeante.cs`, `NotaTexto.cs` | Luz con parpadeo y apagones; texto 3D de la nota. |

Audio: solo existe `Assets/Audio/Musica/AmbienteTerror.ogg` (CC0, acreditada en
`CREDITOS.md`). No hay pantalla de victoria ni efectos de sonido.

## Tarea

Completa el prototipo para que cumpla los **6 requerimientos de la ES2** con la idea de
UMBRAL, en este orden de prioridad. Al terminar cada punto, prueba en modo Play y deja
un commit propio con un mensaje en español en imperativo (por ejemplo, «Agregar
pantalla de victoria»).

### 1. Estados del juego e información en pantalla (indicador 4)
- Estados claros: **jugando, victoria, derrota y reinicio**.
- Agrega una **condición de victoria**: recuperar todos los recuerdos del nivel y llegar
  a una zona de salida (trigger) al final del instituto. Al ganar, muestra una pantalla
  de victoria con un texto que revele que el protagonista es un fantasma.
- En victoria y derrota: botón o tecla **R** para reiniciar la escena, sin errores en la
  Console.
- El HUD muestra siempre: cordura (%), recuerdos (n / total), la habilidad activa y la
  misión en curso con su tiempo restante.

### 2. Regla propia: la cordura (indicador 5)
Debe **cambiar la forma de jugar** y no ser una copia del mini-juego de clases.
- Agrega **3 o 4 notas** repartidas por el nivel (sube `recuerdosTotales`). Unas suman
  cordura (recuerdos buenos) y otras la restan (recuerdos traumáticos).
- **Habilidades según la cordura** (crea un `SistemaHabilidades` que escuche los cambios
  de `SistemaCordura` mediante un evento, por ejemplo `AlCambiarCordura`):
  - **Salto** (ya existe): se desbloquea al superar el ataque de la sombra.
  - **Destello** (cordura ≥ 50 %): con clic izquierdo o F, la linterna emite un destello
    que hace retroceder o disipa a la sombra cercana. Tiene un tiempo de recarga.
  - **Visión espectral** (cordura < 50 %): con Q, el jugador ve por unos segundos el
    camino o la nota más cercana resaltados, pero las sombras se mueven más rápido.
- **Sacrificar cordura para recordar:** con la tecla **T** (la R queda para reiniciar), el
  jugador gasta 15 puntos de cordura para revelar la ubicación de la siguiente
  nota. Muestra el costo en pantalla antes de confirmarlo.
- **Misiones de habilidad:** al desbloquear una habilidad aparece una misión corta con
  tiempo límite (por ejemplo, «Encuentra la nota del salón 3 en 60 s» o «Usa el destello
  contra la sombra»). Si el tiempo se acaba, el jugador muere con el motivo en pantalla.
- Mantén los valores ajustables desde el Inspector (`[SerializeField]` con `[Tooltip]`).

### 3. Física (indicadores 6 y 7)
- Revisa que todas las paredes, el suelo, la mesa y los objetos tengan colliders
  sólidos, y que no se pueda atravesar ni salir del nivel.
- Las notas, la zona de salida y las zonas de peligro usan **triggers** bien ubicados.
- Las **sombras persiguen** al jugador (movimiento hacia él, que respeta las paredes, por
  ejemplo con NavMesh o con raycasts sencillos) y lo **matan al tocarlo** (trigger).
- Conserva el **derrumbe del suelo** como comportamiento físico adicional y documenta
  sus parámetros en el Inspector.

### 4. Sonido (indicador 8)
- **Efectos en 3 o más eventos**, como mínimo: recoger o leer una nota, ataque o grito de
  la sombra, derrumbe del suelo, muerte y victoria.
- Mantén la música ambiental y **equilibra los volúmenes** (la música más baja que los
  efectos; idealmente con un `AudioMixer` con grupos Música y Efectos).
- Usa solo audio con licencia libre (CC0 o CC-BY de OpenGameArt o Freesound). Agrega
  cada archivo a `CREDITOS.md` con autor, URL y licencia. Si no puedes descargarlos, deja
  los `AudioSource` y los campos listos y anota en `CREDITOS.md` qué archivo falta.

### 5. Escena, cámara e iluminación (indicador 3)
- Cada elemento se distingue por color o material: notas, sombras, zona de salida y
  peligros.
- La cámara en primera persona debe ser cómoda (sin mareo ni clipping con paredes).
- Iluminación oscura pero **legible**: el jugador siempre debe ver por dónde avanzar.
  Usa la luz para guiar hacia las notas y la salida.

### 6. Configuración de ejecución (indicador 9)
- Configura *Build Profiles* para **Windows, x86_64**, con `SampleScene` (o la escena
  jugable renombrada) como primera escena, para que el ejecutable parta en la escena
  jugable.
- Crea `Assets/Editor/ConstruirBuild.cs` con un método estático que genere la build en
  `Builds/Windows/UMBRAL.exe`, para poder construirla desde la Unity CLI:
  ```
  Unity.exe -batchmode -quit -projectPath . -executeMethod ConstruirBuild.Windows -logFile -
  ```
- Agrega `Builds/` al `.gitignore`.
- Prueba el ejecutable fuera de Unity: debe abrir, jugarse, ganar, perder y reiniciar
  sin errores.

## Restricciones

- Alcance de **prototipo corto**: un solo nivel (pasillo y salas del instituto), de 3 a
  5 minutos de juego. No agregues menús complejos, guardado de partida ni varios niveles.
- No borres ni reescribas la secuencia de la sombra y el derrumbe: intégralos al nuevo
  flujo.
- Nombres de clases, variables y comentarios en **español**, siguiendo el estilo de los
  scripts actuales. Código ordenado y comentado.
- Usa el **nuevo Input System** (`InputSystem_Actions.inputactions`); agrega las acciones
  nuevas ahí en vez de leer teclas directamente.
- No subas la carpeta `Library` ni archivos generados.
- Si una decisión de diseño no está clara, elige la opción más simple que funcione y
  anótala en el resumen final.

## Entregables y verificación final

Al terminar, entrega un resumen con:
1. Los cambios por requerimiento (1 a 6) y los commits correspondientes.
2. La lista de controles final (para la ficha de diseño).
3. Los parámetros de física y de cordura que ajustaste y para qué.
4. Los eventos con sonido y el origen y la licencia de cada archivo.
5. El resultado de esta lista de control:
   - [ ] El juego gana, pierde y reinicia sin errores en la Console.
   - [ ] La regla propia (cordura con habilidades y misiones) funciona y cambia la forma
         de jugar.
   - [ ] Hay un comportamiento físico distinto al movimiento básico.
   - [ ] Tres o más eventos con sonido y música de fondo, con volúmenes equilibrados.
   - [ ] Ejecutable para Windows generado y probado fuera de Unity.
   - [ ] El proyecto se puede comprimir sin `Library` como `G<n°>_ES2_TILV22.zip`.
