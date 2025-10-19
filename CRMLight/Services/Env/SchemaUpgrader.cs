using CRMLight.Core.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Services.Env;

public static class SchemaUpgrader
{
    public static void Run(AppDbContext db)
    {
        try
        {
            EnsureColumn(db, "Receipts", "Md5", "TEXT");
            EnsureColumn(db, "Receipts", "IsVoided", "INTEGER NOT NULL DEFAULT 0");
            EnsureReceiptAuditsTable(db);
            
            // Equipment sale voiding and linking support
            EnsureColumn(db, "EquipmentSales", "IsVoided", "INTEGER NOT NULL DEFAULT 0");
            EnsureColumn(db, "EquipmentSales", "VoidedReason", "TEXT");
            EnsureColumn(db, "EquipmentSales", "VoidedAt", "TEXT");
            EnsureColumn(db, "EquipmentSales", "TransactionId", "INTEGER");
            EnsureColumn(db, "EquipmentSales", "ReceiptId", "INTEGER");
        }
        catch { }
    }

    private static void EnsureColumn(AppDbContext db, string table, string column, string sqlType)
    {
        var exists = false;
        try
        {
            using var cmd = db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = $"PRAGMA table_info('{table}')";
            db.Database.OpenConnection();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var name = reader.GetString(1);
                if (string.Equals(name, column, StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }
        }
        catch { }
        finally { try { db.Database.CloseConnection(); } catch { } }

        if (!exists)
        {
            try { db.Database.ExecuteSql($"ALTER TABLE {table} ADD COLUMN {column} {sqlType};"); } catch { }
        }
    }

    private static void EnsureReceiptAuditsTable(AppDbContext db)
    {
        // Check if table exists
        var exists = false;
        try
        {
            using var cmd = db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='ReceiptAudits'";
            db.Database.OpenConnection();
            var result = cmd.ExecuteScalar();
            exists = result is not null && result != DBNull.Value;
        }
        catch { }
        finally { try { db.Database.CloseConnection(); } catch { } }

        if (!exists)
        {
            try
            {
                db.Database.ExecuteSqlRaw(@"CREATE TABLE ReceiptAudits (
    ID INTEGER NOT NULL CONSTRAINT PK_ReceiptAudits PRIMARY KEY AUTOINCREMENT,
    ReceiptId INTEGER NOT NULL,
    Action TEXT NOT NULL,
    Details TEXT NULL,
    CreatedUtc TEXT NOT NULL,
    CONSTRAINT FK_ReceiptAudits_Receipts FOREIGN KEY(ReceiptId) REFERENCES Receipts(ID) ON DELETE CASCADE
);");
                db.Database.ExecuteSqlRaw("CREATE INDEX IX_ReceiptAudits_ReceiptId ON ReceiptAudits(ReceiptId);");
            }
            catch { }
        }
    }
}
