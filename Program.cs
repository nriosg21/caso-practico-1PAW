using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("usgs", c => { c.BaseAddress = new Uri("https://earthquake.usgs.gov/"); c.Timeout = TimeSpan.FromSeconds(35); c.DefaultRequestHeaders.UserAgent.ParseAdd("SismoAlertCR/1.0 (academic project)"); });
builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen();
var app = builder.Build();
var dbPath = Path.Combine(app.Environment.ContentRootPath, "sismos.db");
string Conn() => new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
using (var db = new SqliteConnection(Conn())) { db.Open(); using var cmd = db.CreateCommand(); cmd.CommandText = "CREATE TABLE IF NOT EXISTS Sismos (Id TEXT PRIMARY KEY, Lugar TEXT NOT NULL, Magnitud REAL NOT NULL, FechaUtc TEXT NOT NULL, Latitud REAL NOT NULL, Longitud REAL NOT NULL, ProfundidadKm REAL NOT NULL, Url TEXT NOT NULL, RegistradoUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP); CREATE INDEX IF NOT EXISTS IX_Sismos_Fecha ON Sismos(FechaUtc); CREATE INDEX IF NOT EXISTS IX_Sismos_Magnitud ON Sismos(Magnitud);"; cmd.ExecuteNonQuery(); }
app.UseDefaultFiles(); app.UseStaticFiles(); app.UseSwagger(); app.UseSwaggerUI();
app.MapGet("/api/sismos", (double? magnitudMinima, string? desde, string? hasta, string? lugar, int? limite) => {
    var n = Math.Clamp(limite ?? 100, 1, 500);
    using var db = new SqliteConnection(Conn()); db.Open(); using var cmd = db.CreateCommand();
    cmd.CommandText = "SELECT Id,Lugar,Magnitud,FechaUtc,Latitud,Longitud,ProfundidadKm,Url FROM Sismos WHERE Magnitud >= $min AND ($desde='' OR FechaUtc >= $desde) AND ($hasta='' OR FechaUtc <= $hasta) AND ($lugar='' OR Lugar LIKE $lugar) ORDER BY FechaUtc DESC LIMIT $limite";
    cmd.Parameters.AddWithValue("$min", magnitudMinima ?? 0); cmd.Parameters.AddWithValue("$desde", desde ?? ""); cmd.Parameters.AddWithValue("$hasta", hasta is null ? "" : hasta + "T23:59:59"); cmd.Parameters.AddWithValue("$lugar", string.IsNullOrWhiteSpace(lugar) ? "" : "%" + lugar.Trim() + "%"); cmd.Parameters.AddWithValue("$limite", n);
    using var r = cmd.ExecuteReader(); var rows = new List<object>(); while(r.Read()) rows.Add(new { id=r.GetString(0), lugar=r.GetString(1), magnitud=r.GetDouble(2), fechaUtc=r.GetString(3), latitud=r.GetDouble(4), longitud=r.GetDouble(5), profundidadKm=r.GetDouble(6), url=r.GetString(7) }); return Results.Ok(rows);
});
app.MapGet("/api/sismos/{id}", (string id) => { using var db=new SqliteConnection(Conn());db.Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT Id,Lugar,Magnitud,FechaUtc,Latitud,Longitud,ProfundidadKm,Url FROM Sismos WHERE Id=$id";cmd.Parameters.AddWithValue("$id",id);using var r=cmd.ExecuteReader();return r.Read()?Results.Ok(new {id=r.GetString(0),lugar=r.GetString(1),magnitud=r.GetDouble(2),fechaUtc=r.GetString(3),latitud=r.GetDouble(4),longitud=r.GetDouble(5),profundidadKm=r.GetDouble(6),url=r.GetString(7)}):Results.NotFound(new {mensaje="Sismo no encontrado"}); });
app.MapGet("/api/estadisticas", () => { using var db=new SqliteConnection(Conn());db.Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT COUNT(*), COALESCE(MAX(Magnitud),0), COALESCE(AVG(Magnitud),0), COUNT(CASE WHEN Magnitud>=5 THEN 1 END) FROM Sismos";using var r=cmd.ExecuteReader();r.Read();return Results.Ok(new {total=r.GetInt64(0),magnitudMaxima=r.GetDouble(1),magnitudPromedio=Math.Round(r.GetDouble(2),2),eventosFuertes=r.GetInt64(3)}); });
app.MapPost("/api/sismos/sincronizar", async (IHttpClientFactory factory, int? dias, double? magnitudMinima, CancellationToken ct) => {
    var d=Math.Clamp(dias??7,1,30);var m=Math.Clamp(magnitudMinima??2.5,0,9);var start=DateTime.UtcNow.AddDays(-d).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
    var url=$"fdsnws/event/1/query?format=geojson&starttime={start}&minmagnitude={m.ToString(CultureInfo.InvariantCulture)}&orderby=time&limit=1000";
    try { using var response=await factory.CreateClient("usgs").GetAsync(url,ct);response.EnsureSuccessStatusCode();using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));var inserted=0;
        using var db=new SqliteConnection(Conn());await db.OpenAsync(ct);using var transaction=db.BeginTransaction();
        foreach(var feature in json.RootElement.GetProperty("features").EnumerateArray()) { var p=feature.GetProperty("properties");var g=feature.GetProperty("geometry").GetProperty("coordinates");if(p.GetProperty("mag").ValueKind!=JsonValueKind.Number || g.GetArrayLength()<3)continue;
            using var cmd=db.CreateCommand();cmd.Transaction=transaction;cmd.CommandText="INSERT OR IGNORE INTO Sismos(Id,Lugar,Magnitud,FechaUtc,Latitud,Longitud,ProfundidadKm,Url) VALUES($id,$lugar,$mag,$fecha,$lat,$lon,$depth,$url)";
            cmd.Parameters.AddWithValue("$id",feature.GetProperty("id").GetString()??"");cmd.Parameters.AddWithValue("$lugar",p.GetProperty("place").GetString()??"Ubicación no disponible");cmd.Parameters.AddWithValue("$mag",p.GetProperty("mag").GetDouble());cmd.Parameters.AddWithValue("$fecha",DateTimeOffset.FromUnixTimeMilliseconds(p.GetProperty("time").GetInt64()).UtcDateTime.ToString("O"));cmd.Parameters.AddWithValue("$lon",g[0].GetDouble());cmd.Parameters.AddWithValue("$lat",g[1].GetDouble());cmd.Parameters.AddWithValue("$depth",g[2].GetDouble());cmd.Parameters.AddWithValue("$url",p.GetProperty("url").GetString()??"");inserted+=await cmd.ExecuteNonQueryAsync(ct);
        }transaction.Commit();return Results.Ok(new {mensaje="Sincronización completada",nuevos=inserted,periodoDias=d,fuente="USGS"});
    } catch(HttpRequestException) {return Results.Problem("No se pudo conectar con USGS. Comprueba tu conexión a Internet.",statusCode:503);} catch(TaskCanceledException) when(!ct.IsCancellationRequested){return Results.Problem("USGS tardó demasiado en responder.",statusCode:504);}
});
app.MapGet("/api/sismos/costa-rica", (double? magnitudMinima) => {using var db=new SqliteConnection(Conn());db.Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT Id,Lugar,Magnitud,FechaUtc,Latitud,Longitud,ProfundidadKm,Url FROM Sismos WHERE Latitud BETWEEN 7 AND 12 AND Longitud BETWEEN -87 AND -82 AND Magnitud >= $min ORDER BY FechaUtc DESC LIMIT 200";cmd.Parameters.AddWithValue("$min",magnitudMinima??0);using var r=cmd.ExecuteReader();var rows=new List<object>();while(r.Read())rows.Add(new {id=r.GetString(0),lugar=r.GetString(1),magnitud=r.GetDouble(2),fechaUtc=r.GetString(3),latitud=r.GetDouble(4),longitud=r.GetDouble(5),profundidadKm=r.GetDouble(6),url=r.GetString(7)});return Results.Ok(rows);});
app.Run();
