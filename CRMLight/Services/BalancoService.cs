using CRMLight.Data;
using CRMLight.Models;
using CRMLight.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Services
{
    public class BalancoService
    {
        private readonly AppDbContext _dbContext;

        public BalancoService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        // Get financial balance for all events
        public async Task<List<BalancoEvento>> GetBalancoEventosAsync()
        {
            return await _dbContext.BalancoEventos
                .Include(b => b.Evento)
                .ToListAsync();
        }

        // Get financial balance for a specific year
        public async Task<BalancoAnual?> GetBalancoAnualAsync(int ano)
        {
            return await _dbContext.BalancoAnuais
                .FirstOrDefaultAsync(b => b.Ano == ano);
        }

        // Calculate and update annual balance
        public async Task UpdateBalancoAnualAsync()
        {
            var groupedByYear = await _dbContext.BalancoEventos
                .Include(b => b.Evento)
                .GroupBy(b => b.Evento.DataEvento.Year)
                .Select(g => new BalancoAnual
                {
                    Ano = g.Key,
                    TotalEntradas = g.Sum(e => e.Entradas),
                    TotalDespesas = g.Sum(e => e.Despesas),
                })
                .ToListAsync();

            foreach (var yearlyBalance in groupedByYear)
            {
                var existingBalance = await _dbContext.BalancoAnuais
                    .FindAsync(yearlyBalance.Ano);

                if (existingBalance != null)
                {
                    existingBalance.TotalEntradas = yearlyBalance.TotalEntradas;
                    existingBalance.TotalDespesas = yearlyBalance.TotalDespesas;
                }
                else
                {
                    _dbContext.BalancoAnuais.Add(yearlyBalance);
                }
            }

            await _dbContext.SaveChangesAsync();
        }
    }
}
