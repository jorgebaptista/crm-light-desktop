using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System;
using System.IO;

namespace CRMLight.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            
            // Use the same database path as the main application
            string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CRMLight");
            Directory.CreateDirectory(appDataPath);
            string databasePath = Path.Combine(appDataPath, "CRMLight.db");
            
            optionsBuilder.UseSqlite($"Data Source={databasePath}");
            return new AppDbContext(optionsBuilder.Options);
        }
    }
}

