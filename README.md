# ROB RUN — Wallhack (ESP + Aimbot)

ESP a través de muros (cajas, health bar, distancia, línea de dirección) y aimbot
por mouse (solo `SetCursorPos`, no escribe memoria del juego) para **ROB RUN**
(Steam 4262460, Unity IL2CPP, EAC).

Reutiliza el esqueleto de `rust-wallhack`, pero los offsets NO se compilan:
todo se carga desde `config/settings.json`.

## Build y ejecución

```powershell
dotnet build RobRunWallHack.csproj -c Release
# bin\Release\net8.0-windows\RobRunWallHack.exe
```

1. Lanza el juego (o la instancia de prueba).
2. Ejecuta `RobRunWallHack.exe` (opcional: `RobRunWallHack.exe "ROB RUN"` para forzar el nombre del proceso).
3. `F6` = ESP on/off · `F8` = panel de ajustes · `ESC` = salir.
4. Aimbot: mantener la tecla de `aimbotKey` (por defecto `RCTRL`) mueve el cursor a la cabeza del objetivo.

## Descubrir los offsets (Unity IL2CPP)

El juego es **IL2CPP**: no hay `managed/*.dll`, todo vive en `GameAssembly.dll`
(±144 MB). Los offsets de clase/campo NO son direcciones fijas de proceso: son
desplazamientos dentro del objeto, y la base de cada cadena de punteros es la
base de `GameAssembly.dll` (el `ROB RUN.exe` es un stub de ~660 KB).

### 1. Dump con Il2CppDumper

1. [Il2CppDumper](https://github.com/NoneNone/Il2CppDumper/releases) + tu juego.
2. `Il2CppDumper.exe GameAssembly.dll ROBLib Player` (il2cpp_version según Unity 2023.x; ajusta si falla).
   Salida: `dump.cs`, `script.json`, `datadump.info`.
3. En `dump.cs` busca las clases:
   - **Cámara**: busca `class Camera`, `class MainCamera`, `class PlayerCamera`, campos
     `Transform` / `m_LocalPosition`. El objeto "camara activa" suele vivir en un
     singleton (busca `static ... Camera m_...` o `GetActiveCamera()`).
   - **Jugadores**: busca `class Player`, `class PlayerController`, `class Character`,
     `class Health`, campos tipo `float[]`, `Vector3`, `List<...>`, `Transform`.
     El array de jugadores suele estar en un `GameManager`/`WorldManager`/`NetworkManager`
     con algo tipo `List<Player> m_Players` o `Player[]`.

### 2. Localizar en memoria con ReClass

Con el juego abierto (modo debug local, sin online):

1. `GameAssembly.dll` base = módulo cargado (ReClass la muestra; el helper
   `ResolveModuleBase()` del programa la encuentra solo).
2. Para un **singleton/manager** (base de la cadena): sigue punteros desde
   `GameAssembly.dll` buscando punteros que apunten a zonas `.text`/`.data`
   del mismo módulo (no a punteras de proceso). En IL2CPP, campos `static`
   suelen estar en secciones del módulo; el dump indica el nombre de la clase.
3. **Cadena `[a, b, c]`** = `addr = *( *(base + a) + b ) + c`. Cada número es
   un offset sobre el objeto anterior; todos los saltos dereferencian salvo el
   último. Si el array es `List<T>`, `playerArrayChain` apunta al campo
   `m_Array` (los punteros del array están en `m_Items`/`m_Array`, el count en
   `m_Size`/`m_Count` — en `dump.cs` se ven los offsets exactos de
   `List<T>`).
4. Verifica con ReClass siguiendo la cadena: el valor final debe ser la posición
   (3 floats coherentes con el mundo) o el count (0–32 razonable).

### 3. Rellenar `config/settings.json`

| Campo | Qué es |
|---|---|
| `cameraChain` | cadena hasta el objeto Transform/Camera activo |
| `cameraPosOffset` | offset del vec3 posición dentro de ese objeto (Unity: los floats x,y,z están juntos) |
| `cameraRotOffset` | offset del cuaternión (16 bytes x,y,z,w) |
| `playerArrayChain` | cadena hasta el puntero del array de jugadores |
| `playerCountChain` | cadena hasta el count |
| `playerStride` | 8 si son punteros (IL2CPP típico) |
| `playerIndirect` | `true` si cada slot es un puntero al objeto jugador |
| `playerPosOffset` | offset del vec3 posición dentro del objeto jugador |
| `playerHealthOffset` + `playerHealthIsInt` | salud (float o int) |
| `playerAliveOffset` | 0 = deriva "vivo" de health > 0 |
| `playerIdOffset` | 0 = usar índice del array |
| `headHeightY` | altura de la cabeza sobre la posición (1.6 por defecto) |

### 4. Calibración

- `cameraDebug: true` imprime cámara leída cada ~2 s en la consola:
  posición coherente + yaw/pitch que cambian al girar la cabeza = cadena OK.
- `fov`: el vertical de la cámara del juego. Sube/baja hasta que las cajas
  "enganchen" con los modelos en varias distancias.
- `projectionFlipX/Y`: si el ESP queda espejado (horizontal/vertical), activa
  el flip correspondiente.
- Si todo anda, `cameraDebug: false`.

## EAC — postura honesta

- **No existe toggle user-mode para "desactivar EAC en runtime".** La beta no
  debilita el driver de kernel: `EasyAntiCheat_EOS` carga un driver
  (`EAC`/`EasyAntiCheat`) que inspecta el proceso; nada de lo que hagas desde
  un proceso de usuario lo desactiva.
- **Pregunta verificable** (si quieres confirmar que está cargado en tu build):

  ```powershell
  Get-CimInstance Win32_SystemDriver | Where-Object { $_.Name -match 'EAC|EasyAntiCheat' }
  ```

  (con el juego abierto; si aparece el driver, está activo).
- `start_protected_game.exe` + `EasyAntiCheat\EasyAntiCheat_EOS_Setup.exe` +
  `fix_eac.bat` (herramienta de *reparación*) en el install = EAC real, no
  teatro.
- Evasión real = driver propio + evasión EAC = fuera de alcance v1, y es lo
  que te lleva al ban permanente (online-only: cuenta ligada a hwid).
- Riesgos menores del código actual: `Process.Modules` (enumerar módulos es
  visible por EAC aunque sea lectura), y que `ROB RUN.exe` lea memoria de sí
  mismo es comportamiento normal de un proceso. El aimbot por `SetCursorPos`
  es lo menos ruidoso del conjunto.

**Resumen**: funciona en local/offline sin tocar nada de EAC; contra EAC real
online es terreno de kernel, no de offsets.
