# SismoAlert CR — Observatorio Sísmico

Proyecto académico original con ASP.NET Core 8, API REST, dashboard web, Leaflet y base de datos SQLite. Consulta el catálogo público USGS y conserva los eventos localmente sin duplicarlos.

## Requisitos en macOS

1. Instala el **.NET SDK 8** desde https://dotnet.microsoft.com/download/dotnet/8.0 (elige Arm64 para Apple Silicon o x64 para Intel).
2. Instala **Visual Studio Code** y la extensión **C# Dev Kit**.
3. Descomprime el ZIP y abre la carpeta `SismoAlertCR` en VS Code.
4. Abre Terminal > New Terminal y ejecuta:

```bash
dotnet restore
dotnet run --urls http://localhost:5080
```

5. Abre http://localhost:5080 en el navegador. Pulsa **Actualizar datos** para consultar USGS.
6. La documentación interactiva Swagger está en http://localhost:5080/swagger.

## Arquitectura

- `Program.cs`: configuración, creación de base de datos y endpoints de la API.
- `wwwroot/index.html`: interfaz del observatorio.
- `wwwroot/styles.css`: estilos originales.
- `wwwroot/app.js`: filtros, tabla, mapa y conexión a API.
- `database/schema.sql`: esquema SQLite documentado.
- `sismos.db`: archivo de base de datos creado automáticamente al ejecutar (no se incluye en el ZIP).

## Endpoints

| Método | Ruta | Descripción |
| --- | --- | --- |
| GET | `/api/sismos` | Filtra por `magnitudMinima`, `desde`, `hasta`, `lugar`, `limite` |
| GET | `/api/sismos/{id}` | Detalle por identificador USGS |
| GET | `/api/sismos/costa-rica` | Eventos dentro de una región aproximada de Costa Rica |
| GET | `/api/estadisticas` | Total, promedio, máximo y eventos fuertes |
| POST | `/api/sismos/sincronizar?dias=7&magnitudMinima=2.5` | Importa hasta 1000 eventos recientes de USGS |

## Ejemplos

```bash
curl -X POST 'http://localhost:5080/api/sismos/sincronizar?dias=7&magnitudMinima=2.5'
curl 'http://localhost:5080/api/sismos?magnitudMinima=4&limite=10'
curl 'http://localhost:5080/api/estadisticas'
```

## Consideraciones

- Se requiere Internet para la sincronización y para cargar los mapas de OpenStreetMap y la biblioteca Leaflet desde CDN.
- El área Costa Rica usa una **caja geográfica aproximada** (latitud 7–12, longitud -87 a -82), no una frontera política exacta.
- La búsqueda por `lugar` filtra el texto descriptivo proporcionado por USGS, no identifica países mediante geocodificación.
- USGS informa eventos ya detectados: **no es una herramienta de predicción ni un sistema oficial de alerta temprana**.
- El servicio de USGS puede tener retrasos, límites y cambios en los datos. La sincronización manual limita la consulta a 30 días y 1000 eventos por solicitud.
- Los datos se guardan en SQLite para simplificar su ejecución en Mac; si la rúbrica exige SQL Server y Entity Framework Core, se necesita una adaptación.

## Fuente

USGS Earthquake Catalog API: https://earthquake.usgs.gov/fdsnws/event/1/

## Verificación

Compila con `dotnet build`. Prueba el GET de estadísticas, sincroniza con el POST, revisa el GET de sismos, aplica filtros y comprueba los marcadores del mapa. No se incluyen eventos ficticios.
# caso-practico-1PAW
