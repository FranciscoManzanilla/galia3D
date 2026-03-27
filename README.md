# Galia 3D Visualizer

**A professional desktop application for 3D model visualization and manipulation built with WinUI 3 and .NET 8**

---

## English

### Overview

Galia is a high-performance 3D model visualizer for Windows 10/11 designed to provide smooth, responsive interaction with 3D geometries. Built with modern .NET technologies, it delivers desktop-class performance for professional-grade visualization tasks.

### Current Features (v1.0)

**Supported Formats**
- OBJ (Wavefront) - Full support
- FBX - Support via AssimpNet (binary format)

**Core Functionality**
- Real-time 3D model loading and visualization
- Drag-to-rotate camera control with smooth interpolation
- Mouse wheel zoom with configurable distance bounds
- Wireframe and shading visualization modes
- Model transformation (scale, rotation, position)
- Undo/Redo operation history (up to 20 states)
- Frustum culling for performance optimization
- Professional WinUI 3 interface with dark theme

**Performance**
- Background rendering thread (60 FPS target)
- Thread-safe canvas synchronization via DispatcherQueue
- Optimized triangle projection and culling
- Handles models with 100k+ triangles smoothly

### System Requirements

- **OS:** Windows 10 (build 19041+) or Windows 11
- **.NET:** 8.0 or later
- **Framework:** Windows App SDK 1.8.260317003
- **RAM:** 4GB minimum (8GB recommended for large models)
- **GPU:** Any DirectX 11 capable GPU

### Installation & Build

```powershell
git clone https://github.com/yourusername/galia.git
cd galia
dotnet build
dotnet run
```

### Quick Start

1. **Open a Model File**
   - Click the "Open" button (folder icon) in the toolbar
   - Select an OBJ or FBX file
   - Model loads and displays automatically

2. **Interact with the Model**
   - **Rotate:** Click and drag the mouse left/right (pan) or up/down (pitch)
   - **Zoom:** Scroll the mouse wheel to zoom in/out
   - **Reset View:** Click "Reset View" to center and fit the model

3. **Visualization Modes**
   - **Shading Mode:** Solid triangles with outlines (default)
   - **Wireframe Mode:** Display structure only (better performance)

4. **Transform the Model**
   - **Scale:** Use the scale slider (0.1x to 5.0x)
   - **Reset Transform:** All changes can be undone

5. **File Operations**
   - **Save:** Export current model as OBJ format
   - **Undo/Redo:** Revert or restore transformations

### Architecture

**Layered Architecture**

```
┌─────────────────────────────────────────┐
│  Presentation Layer (MainWindow UI)     │
│  - XAML interface, event handlers       │
└────────────┬────────────────────────────┘
             │
┌────────────v────────────────────────────┐
│  Rendering Layer (Renderer3D)           │
│  - 3D projection, camera control        │
│  - Background thread rendering loop     │
└────────────┬────────────────────────────┘
             │
┌────────────v────────────────────────────┐
│  Model Layer (Model3D, Vertex, etc)     │
│  - Geometry data structures             │
│  - Transformation state management      │
└────────────┬────────────────────────────┘
             │
┌────────────v────────────────────────────┐
│  Loading Layer (ModelLoader)            │
│  - OBJ parser, FBX via AssimpNet        │
└─────────────────────────────────────────┘
```

**Key Components**

- **Renderer3D.cs** - Core rendering engine with threading, camera math, frustum culling
- **ModelLoader.cs** - Multi-format file parser (OBJ, FBX)
- **Model3D.cs** - Geometry and transformation data container
- **MainWindow.xaml.cs** - UI event handlers and application logic

### Known Limitations

**Rendering**
- Software rendering (no GPU acceleration)
- Limited performance with models >500k triangles in complex scenes
- No real-time lighting or shadow system
- No material or texture support

**Format Support**
- OBJ: Full geometry support, no material (MTL) files
- FBX: Geometry only, no animations or skeletal data
- No GLTF, DAE, STL, or 3DS support

**Interaction**
- Single model per session
- No multi-object support
- No editing tools (extrude, delete, etc.)

### Project Structure

```
galia/
├── Models/
│   ├── Model3D.cs          # Main geometry container
│   ├── Vertex.cs           # 3D point structure
│   ├── Triangle.cs         # Triangle definition
│   ├── Vector3.cs          # 3D vector math
│   ├── Transform.cs        # Position/rotation/scale
│   └── ModelLoader.cs      # File I/O and parsing
├── Rendering/
│   └── Renderer3D.cs       # 3D rendering engine
├── Utilities/
│   └── ModelUtilities.cs   # Helper functions
├── MainWindow.xaml         # UI layout
├── MainWindow.xaml.cs      # UI logic
├── App.xaml                # Application configuration
└── galia.csproj            # Project file
```

### Roadmap

**v1.1 (Planned)**
- Performance optimization for large models
- Keyboard shortcuts (Ctrl+O, Ctrl+S, Ctrl+Z)
- Improved error messaging and validation
- Bug fixes and stability improvements

**v1.2+ (Future)**
- DirectX 11 GPU rendering
- Real-time lighting and shadows
- GLTF format support
- Multi-model scene support
- Model editing tools
- Material and texture support

### Performance Tips

- Use **Wireframe Mode** for models >200k triangles
- Models with excessive detail can be decimated in Blender before import
- Keep camera distance reasonable to optimize rendering

### Troubleshooting

| Issue | Solution |
|-------|----------|
| Model doesn't appear | Click "Reset View" to center and fit |
| Slow performance | Switch to Wireframe mode for complex models |
| FBX file won't load | Ensure FBX is in binary format (not ASCII) |
| Application freezes during drag | This is a known issue in development; try smaller models |

### Development

**Prerequisites for Building**
- Visual Studio 2022+ or Visual Studio Code
- .NET 8 SDK
- Windows App SDK workload

**Running Tests**
```powershell
dotnet test
```

**Building Release Version**
```powershell
dotnet build -c Release
dotnet publish
```

### License

[Specify your license here - MIT, Apache 2.0, etc.]

### Contributing

Contributions are welcome. Please:
1. Fork the repository
2. Create a feature branch
3. Commit your changes
4. Push to the branch
5. Open a Pull Request

### Support

For issues, feature requests, or questions, please open an issue on the project repository.

---

## Español

### Descripción General

Galia es un visualizador profesional de modelos 3D para Windows 10/11 diseñado para proporcionar interacción suave y responsiva con geometrías 3D. Construido con tecnologías .NET modernas, ofrece rendimiento de clase escritorio para tareas de visualización de grado profesional.

### Características Actuales (v1.0)

**Formatos Soportados**
- OBJ (Wavefront) - Soporte completo
- FBX - Soporte vía AssimpNet (formato binario)

**Funcionalidad Principal**
- Carga y visualización de modelos 3D en tiempo real
- Control de cámara arrastrando con interpolación suave
- Zoom con rueda del ratón con límites configurables
- Modos de visualización wireframe y sombreado
- Transformación de modelos (escala, rotación, posición)
- Historial Deshacer/Rehacer (hasta 20 estados)
- Culling de frustum para optimización de rendimiento
- Interfaz profesional WinUI 3 con tema oscuro

**Rendimiento**
- Thread de renderizado en background (objetivo 60 FPS)
- Sincronización segura del canvas vía DispatcherQueue
- Proyección y culling de triángulos optimizados
- Maneja modelos con 100k+ triángulos sin problemas

### Requisitos del Sistema

- **SO:** Windows 10 (compilación 19041+) o Windows 11
- **.NET:** 8.0 o posterior
- **Framework:** Windows App SDK 1.8.260317003
- **RAM:** 4GB mínimo (8GB recomendado para modelos grandes)
- **GPU:** Cualquier GPU compatible con DirectX 11

### Instalación y Construcción

```powershell
git clone https://github.com/yourusername/galia.git
cd galia
dotnet build
dotnet run
```

### Inicio Rápido

1. **Abrir un Archivo de Modelo**
   - Haz clic en el botón "Abrir" (icono de carpeta) en la barra de herramientas
   - Selecciona un archivo OBJ o FBX
   - El modelo se carga y muestra automáticamente

2. **Interactuar con el Modelo**
   - **Rotar:** Arrastra el ratón hacia izquierda/derecha (giro horizontal) o arriba/abajo (giro vertical)
   - **Zoom:** Desplaza la rueda del ratón para acercar/alejar
   - **Reset Vista:** Haz clic en "Reset Vista" para centrar y ajustar el modelo

3. **Modos de Visualización**
   - **Modo Sombreado:** Triángulos sólidos con contornos (predeterminado)
   - **Modo Wireframe:** Mostrar solo la estructura (mejor rendimiento)

4. **Transformar el Modelo**
   - **Escala:** Usa el deslizador de escala (0.1x a 5.0x)
   - **Reset Transformación:** Todos los cambios se pueden deshacer

5. **Operaciones de Archivo**
   - **Guardar:** Exporta el modelo actual en formato OBJ
   - **Deshacer/Rehacer:** Revierte o restaura transformaciones

### Arquitectura

**Arquitectura por Capas**

```
┌─────────────────────────────────────────┐
│  Capa de Presentación (UI MainWindow)   │
│  - Interfaz XAML, manejadores eventos   │
└────────────┬────────────────────────────┘
             │
┌────────────v────────────────────────────┐
│  Capa de Renderizado (Renderer3D)       │
│  - Proyección 3D, control de cámara     │
│  - Thread background de renderizado     │
└────────────┬────────────────────────────┘
             │
┌────────────v────────────────────────────┐
│  Capa de Modelo (Model3D, Vertex, etc)  │
│  - Estructuras de datos de geometría    │
│  - Gestión de estado de transformación  │
└────────────┬────────────────────────────┘
             │
┌────────────v────────────────────────────┐
│  Capa de Carga (ModelLoader)            │
│  - Parser OBJ, FBX vía AssimpNet        │
└─────────────────────────────────────────┘
```

**Componentes Clave**

- **Renderer3D.cs** - Motor de renderizado principal con threading, matemáticas de cámara, culling de frustum
- **ModelLoader.cs** - Analizador multi-formato (OBJ, FBX)
- **Model3D.cs** - Contenedor de datos de geometría y transformación
- **MainWindow.xaml.cs** - Manejadores de eventos UI y lógica de aplicación

### Limitaciones Conocidas

**Renderizado**
- Renderizado por software (sin aceleración GPU)
- Rendimiento limitado con modelos >500k triángulos en escenas complejas
- Sin sistema de iluminación en tiempo real o sombras
- Sin soporte de materiales o texturas

**Soporte de Formatos**
- OBJ: Soporte completo de geometría, sin archivos de material (MTL)
- FBX: Solo geometría, sin animaciones o datos esqueléticos
- Sin soporte para GLTF, DAE, STL o 3DS

**Interacción**
- Un modelo por sesión
- Sin soporte multi-objeto
- Sin herramientas de edición (extruir, eliminar, etc.)

### Estructura del Proyecto

```
galia/
├── Models/
│   ├── Model3D.cs          # Contenedor principal de geometría
│   ├── Vertex.cs           # Estructura de punto 3D
│   ├── Triangle.cs         # Definición de triángulo
│   ├── Vector3.cs          # Matemáticas de vector 3D
│   ├── Transform.cs        # Posición/rotación/escala
│   └── ModelLoader.cs      # I/O y análisis de archivos
├── Rendering/
│   └── Renderer3D.cs       # Motor de renderizado 3D
├── Utilities/
│   └── ModelUtilities.cs   # Funciones auxiliares
├── MainWindow.xaml         # Diseño UI
├── MainWindow.xaml.cs      # Lógica UI
├── App.xaml                # Configuración de aplicación
└── galia.csproj            # Archivo del proyecto
```

### Mapa de Ruta

**v1.1 (Planeado)**
- Optimización de rendimiento para modelos grandes
- Atajos de teclado (Ctrl+O, Ctrl+S, Ctrl+Z)
- Mensajería de error mejorada y validación
- Correcciones de errores y mejoras de estabilidad

**v1.2+ (Futuro)**
- Renderizado GPU con DirectX 11
- Iluminación en tiempo real y sombras
- Soporte de formato GLTF
- Soporte de escenas con múltiples modelos
- Herramientas de edición de modelos
- Soporte de materiales y texturas

### Consejos de Rendimiento

- Usa el **Modo Wireframe** para modelos >200k triángulos
- Modelos con excesivo detalle pueden decimarse en Blender antes de importar
- Mantén la distancia de cámara razonable para optimizar el renderizado

### Solución de Problemas

| Problema | Solución |
|----------|----------|
| El modelo no aparece | Haz clic en "Reset Vista" para centrar y ajustar |
| Rendimiento lento | Cambia a modo Wireframe para modelos complejos |
| Archivo FBX no carga | Asegúrate que FBX esté en formato binario (no ASCII) |
| Aplicación se congela al arrastrar | Este es un problema conocido en desarrollo; prueba modelos más pequeños |

### Desarrollo

**Requisitos Previos para Construir**
- Visual Studio 2022+ o Visual Studio Code
- .NET 8 SDK
- Carga de trabajo Windows App SDK

**Ejecutar Pruebas**
```powershell
dotnet test
```

**Construir Versión de Lanzamiento**
```powershell
dotnet build -c Release
dotnet publish
```

### Licencia

[Especifica tu licencia aquí - MIT, Apache 2.0, etc.]

### Contribuir

Las contribuciones son bienvenidas. Por favor:
1. Fork el repositorio
2. Crea una rama de características
3. Confirma tus cambios
4. Envía a la rama
5. Abre un Pull Request

### Soporte

Para problemas, solicitudes de características o preguntas, abre un problema en el repositorio del proyecto.
