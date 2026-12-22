# HMI / SCADA Industrial — VB.NET (.NET 9) + RSLinx OPC Server + PLC + MySQL

Aplicación de escritorio **HMI / SCADA** desarrollada en **VB.NET (.NET 9.0 Windows Forms, x86)** que se comunica en tiempo real con un **PLC Allen-Bradley / Rockwell Automation** mediante **RSLinx OPC Server** (`RsiOPCAuto` COM Interop) y registra automáticamente los ciclos del temporizador industrial (`T4:0`) en una base de datos **MySQL** (`MySql.Data`).

> **Video demostrativo (Release v1.0.0):**
> [Descargar / ver demo `demo-hmi-scada-opc-mysql.webm`](https://github.com/jcdelagarzaing-ops/hmi-scada-opc-plc-mysql/releases/tag/v1.0.0)

---

## Arquitectura del Sistema

```mermaid
flowchart LR
    U["Operador\n(HMI VB.NET · .NET 9 WinForms)"] <-->|"SyncWrite / Read 500 ms\nRsiOPCAuto COM Interop"| O["RSLinx OPC Server\nGrupo: OPC_TIMER"]
    O <-->|"Tags PLC\nSTART · STOP · T4:0.PRE\nT4:0.ACC · T4:0.DN"| P["PLC Allen-Bradley\n(Lógica Timer T4:0)"]
    U -->|"INSERT / SELECT\nMySql.Data"| D["MySQL (scada)\nTabla: registro_timer\nAuto-guardado + Historial"]
```

### Funcionalidades implementadas
- **Control y supervisión en tiempo real (500 ms):** Lectura de `T4:0.ACC` (acumulado), `T4:0.PRE` (preset) y `T4:0.DN` (finalización), evitando congelamientos de la interfaz deshabilitando el `Timer` durante cada ciclo de lectura.
- **Escritura síncrona segura (`SyncWrite`):** Comandos momentáneos `START` / `STOP` (eventos `MouseDown` / `MouseUp` con botones gráficos) y actualización dinámica del `Preset` (0–32,767).
- **Registro automático y manual en MySQL:** Inserción automática en la tabla `registro_timer` al detectar el flanco de subida de `T4:0.DN` (fin de ciclo) o al presionar `STOP`, además de guardado manual.
- **Historial en vivo (`DataGridView`):** Consulta SQL `SELECT * FROM registro_timer ORDER BY id_registro DESC LIMIT 10` actualizada tras cada inserción.
- **Bitácora de eventos en consola integrada** con marca de tiempo (`HH:mm:ss`).

---

## Estructura del Repositorio

```text
hmi-scada-opc-plc-mysql/
├── ScadaApp/
│   ├── Form1.vb             # Lógica OPC (RSLinx), UI WinForms y persistencia MySQL
│   ├── Form1.Designer.vb
│   ├── Program.vb
│   ├── ScadaApp.vbproj      # .NET 9.0 Windows (x86) + MySql.Data + COM RsiOPCAuto
│   └── scadaapp.sln
├── database/
│   └── schema.sql           # Script de creación de la BD `scada` y tabla `registro_timer`
├── Boton_Verde.png          # Recurso gráfico botón START
└── Boton_Rojo.png           # Recurso gráfico botón STOP
```

---

## Configuración Rápida

1. **Base de datos MySQL:** Ejecuta `database/schema.sql` en tu servidor MySQL local.
2. **Cadena de conexión segura:** Define la variable de entorno `SCADA_MYSQL_CONN` (por ejemplo: `Server=localhost;Database=scada;Uid=root;Pwd=TU_PASSWORD;`). El código fuente no incluye contraseñas reales.
3. **Servidor OPC:** Configura en **RSLinx** el *topic* `[TIMER]` apuntando a tu PLC/emulador con los tags `START`, `STOP`, `T4:0.PRE`, `T4:0.ACC` y `T4:0.DN`.
4. **Compilación (Windows, arquitectura x86 por compatibilidad COM):**
   Abrir `ScadaApp/scadaapp.sln` en Visual Studio 2022+ (con SDK .NET 9) y compilar en plataforma **x86**.

---

## Autor
**José Carlos De La Garza Paz** · Ingeniería Mecatrónica (TecNM / ITM) · `jcdelagarza.ing@gmail.com`
