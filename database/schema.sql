-- SQLite. La aplicación crea automáticamente esta estructura al iniciar.
CREATE TABLE IF NOT EXISTS Sismos (
 Id TEXT PRIMARY KEY,
 Lugar TEXT NOT NULL,
 Magnitud REAL NOT NULL,
 FechaUtc TEXT NOT NULL,
 Latitud REAL NOT NULL,
 Longitud REAL NOT NULL,
 ProfundidadKm REAL NOT NULL,
 Url TEXT NOT NULL,
 RegistradoUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS IX_Sismos_Fecha ON Sismos(FechaUtc);
CREATE INDEX IF NOT EXISTS IX_Sismos_Magnitud ON Sismos(Magnitud);
