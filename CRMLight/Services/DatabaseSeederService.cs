using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Services.Env;
using Microsoft.Extensions.Logging;

namespace CRMLight.Services;

/// <summary>
/// Seeds the database with realistic test data for development and testing.
/// Creates persons (socios/clientes), events, equipment, receipts, and transactions.
/// </summary>
public class DatabaseSeederService
{
    private readonly AppDbContext _dbContext;
    private readonly PersonService _personService;
    private readonly EventoService _eventoService;
    private readonly EquipmentService _equipmentService;
    private readonly TransactionService _transactionService;
    private readonly ClubProfileSettingsStore _settingsStore;
    private readonly ILogger<DatabaseSeederService> _logger;
    private readonly Random _random = new();

    public DatabaseSeederService(
        AppDbContext dbContext,
        PersonService personService,
        EventoService eventoService,
        EquipmentService equipmentService,
        TransactionService transactionService,
        ClubProfileSettingsStore settingsStore,
        ILogger<DatabaseSeederService> logger)
    {
        _dbContext = dbContext;
        _personService = personService;
        _eventoService = eventoService;
        _equipmentService = equipmentService;
        _transactionService = transactionService;
        _settingsStore = settingsStore;
        _logger = logger;
    }

    /// <summary>
    /// Seeds the database with comprehensive test data.
    /// </summary>
    public async Task SeedDatabaseAsync()
    {
        _logger.LogInformation("Starting database seeding...");

        try
        {
            // Seed in order of dependencies
            var persons = await SeedPersonsAsync();
            _logger.LogInformation("Seeded {Count} persons", persons.Count);

            var events = await SeedEventsAsync(persons);
            _logger.LogInformation("Seeded {Count} events", events.Count);

            var equipment = await SeedEquipmentAsync(persons, events);
            _logger.LogInformation("Seeded {Count} equipment items", equipment.Count);

            _logger.LogInformation("Database seeding completed successfully!");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during database seeding");
            throw;
        }
    }

    /// <summary>
    /// Seeds 30+ persons (mix of Socios, Clientes, and Inactive) for pagination testing.
    /// </summary>
    private async Task<List<Person>> SeedPersonsAsync()
    {
        var persons = new List<Person>();
        var today = DateTime.Today;

        // Portuguese first names
        var firstNames = new[]
        {
            "João", "Maria", "António", "Ana", "Carlos", "Inês", "Pedro", "Sofia",
            "Miguel", "Beatriz", "Ricardo", "Catarina", "Rui", "Joana", "Bruno",
            "Rita", "Tiago", "Mariana", "Paulo", "Isabel", "Nuno", "Teresa",
            "Luís", "Helena", "Filipe", "Marta", "José", "Vera", "André", "Sara",
            "Manuel", "Patrícia", "Gonçalo", "Raquel", "Diogo", "Cristina"
        };

        // Portuguese last names
        var lastNames = new[]
        {
            "Silva", "Santos", "Ferreira", "Pereira", "Oliveira", "Costa",
            "Rodrigues", "Martins", "Jesus", "Sousa", "Fernandes", "Gonçalves",
            "Gomes", "Lopes", "Marques", "Alves", "Almeida", "Ribeiro", "Pinto",
            "Carvalho", "Teixeira", "Moreira", "Correia", "Monteiro", "Dias"
        };

        // 25 Active Socios (for pagination testing)
        for (int i = 0; i < 25; i++)
        {
            var firstName = firstNames[_random.Next(firstNames.Length)];
            var lastName = lastNames[_random.Next(lastNames.Length)];
            var tipoQuota = i % 3 == 0 ? TipoQuota.Semestral : TipoQuota.Anual;
            var monthsToAdd = tipoQuota == TipoQuota.Semestral ? 6 : 12;

            // Mix of due dates: some current, some expiring soon, some overdue
            DateTime? dueDate;
            if (i < 10)
            {
                dueDate = today.AddMonths(_random.Next(3, 12)); // Future
            }
            else if (i < 15)
            {
                dueDate = today.AddDays(_random.Next(1, 30)); // Expiring soon
            }
            else
            {
                dueDate = today.AddMonths(-_random.Next(1, 6)); // Overdue
            }

            var person = new Person
            {
                NomeCompleto = $"{firstName} {lastName}",
                Email = $"{firstName.ToLower()}.{lastName.ToLower()}{i}@email.pt",
                Telemovel = $"9{_random.Next(10000000, 99999999)}",
                NIF = $"{_random.Next(100000000, 999999999)}",
                Status = PersonStatus.Socio,
                TipoQuota = tipoQuota,
                DataAdesao = today.AddMonths(-_random.Next(6, 36)),
                DataNascimento = today.AddYears(-_random.Next(18, 65)).AddDays(_random.Next(0, 365)),
                DataVencimentoQuotas = dueDate,
                Morada = $"Rua {lastNames[_random.Next(lastNames.Length)]}, {_random.Next(1, 200)}"
            };

            await _personService.AddPersonAsync(person);
            persons.Add(person);
        }

        // 8 Clientes
        for (int i = 0; i < 8; i++)
        {
            var firstName = firstNames[_random.Next(firstNames.Length)];
            var lastName = lastNames[_random.Next(lastNames.Length)];

            var person = new Person
            {
                NomeCompleto = $"{firstName} {lastName}",
                Email = $"{firstName.ToLower()}.{lastName.ToLower()}.cliente{i}@email.pt",
                Telemovel = $"9{_random.Next(10000000, 99999999)}",
                Status = PersonStatus.Cliente,
                DataNascimento = today.AddYears(-_random.Next(18, 65)).AddDays(_random.Next(0, 365)),
                Morada = $"Avenida {lastNames[_random.Next(lastNames.Length)]}, {_random.Next(1, 100)}"
            };

            await _personService.AddPersonAsync(person);
            persons.Add(person);
        }

        // 3 Inactive (suspended) members
        for (int i = 0; i < 3; i++)
        {
            var firstName = firstNames[_random.Next(firstNames.Length)];
            var lastName = lastNames[_random.Next(lastNames.Length)];

            var person = new Person
            {
                NomeCompleto = $"{firstName} {lastName}",
                Email = $"{firstName.ToLower()}.{lastName.ToLower()}.inativo{i}@email.pt",
                Status = PersonStatus.Inactive,
                DataNascimento = today.AddYears(-_random.Next(25, 60)),
                DataSuspensao = today.AddMonths(-_random.Next(1, 12))
            };

            await _personService.AddPersonAsync(person);
            persons.Add(person);
        }

        // Add some persons with birthdays this month for testing birthday features
        var thisMonth = today.Month;
        for (int i = 0; i < 3; i++)
        {
            var firstName = firstNames[_random.Next(firstNames.Length)];
            var lastName = lastNames[_random.Next(lastNames.Length)];

            var person = new Person
            {
                NomeCompleto = $"{firstName} {lastName} (Aniversário)",
                Email = $"{firstName.ToLower()}.birthday{i}@email.pt",
                Telemovel = $"9{_random.Next(10000000, 99999999)}",
                Status = PersonStatus.Socio,
                TipoQuota = TipoQuota.Anual,
                DataAdesao = today.AddMonths(-12),
                DataNascimento = new DateTime(1985 + i, thisMonth, _random.Next(1, 28)),
                DataVencimentoQuotas = today.AddMonths(6)
            };

            await _personService.AddPersonAsync(person);
            persons.Add(person);
        }

        return persons;
    }

    /// <summary>
    /// Seeds diverse events with participants and financial movements.
    /// </summary>
    private async Task<List<Evento>> SeedEventsAsync(List<Person> persons)
    {
        var events = new List<Evento>();
        var today = DateTime.Today;
        var socios = persons.Where(p => p.Status == PersonStatus.Socio).ToList();
        var clientes = persons.Where(p => p.Status == PersonStatus.Cliente).ToList();

        // Event 1: Recent race with many participants (profit)
        var race1 = new Evento
        {
            NomeEvento = "Trail do Parque da Cidade",
            TipoEvento = "Corrida de Trail",
            DataEvento = today.AddDays(-15),
            PrecoSocio = 500, // €5
            PrecoCliente = 1000 // €10
        };
        await _eventoService.AddEventoAsync(race1);
        events.Add(race1);

        // Add 15 socios and 5 clientes to race1
        for (int i = 0; i < Math.Min(15, socios.Count); i++)
        {
            await _eventoService.AddPersonParticipantAsync(race1.ID, socios[i].ID);
        }
        for (int i = 0; i < Math.Min(5, clientes.Count); i++)
        {
            await _eventoService.AddPersonParticipantAsync(race1.ID, clientes[i].ID);
        }

        // Add expenses for race1
        await _eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = race1.ID,
            Nome = "Medalhas e troféus",
            Receita = 0,
            Despesa = 3500,
            DataLancamento = today.AddDays(-16)
        });
        await _eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = race1.ID,
            Nome = "Seguro desportivo",
            Receita = 0,
            Despesa = 1200,
            DataLancamento = today.AddDays(-16)
        });

        // Event 2: Upcoming training session (minimal cost)
        var training = new Evento
        {
            NomeEvento = "Treino Específico - Sprint",
            TipoEvento = "Treino Específico",
            DataEvento = today.AddDays(7),
            PrecoSocio = 0, // Free for members
            PrecoCliente = 300 // €3 for clients
        };
        await _eventoService.AddEventoAsync(training);
        events.Add(training);

        // Add 8 socios (free)
        for (int i = 0; i < Math.Min(8, socios.Count); i++)
        {
            await _eventoService.AddPersonParticipantAsync(training.ID, socios[i].ID);
        }

        // Event 3: Past event with loss (high expenses)
        var workshop = new Evento
        {
            NomeEvento = "Workshop Nutrição Desportiva",
            TipoEvento = "Workshop de Nutrição",
            DataEvento = today.AddDays(-30),
            PrecoSocio = 1000, // €10
            PrecoCliente = 1500 // €15
        };
        await _eventoService.AddEventoAsync(workshop);
        events.Add(workshop);

        // Add 6 socios and 2 clientes
        for (int i = 0; i < Math.Min(6, socios.Count); i++)
        {
            await _eventoService.AddPersonParticipantAsync(workshop.ID, socios[i].ID);
        }
        for (int i = 0; i < Math.Min(2, clientes.Count); i++)
        {
            await _eventoService.AddPersonParticipantAsync(workshop.ID, clientes[i].ID);
        }

        // High expenses for workshop
        await _eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = workshop.ID,
            Nome = "Nutricionista convidado",
            Receita = 0,
            Despesa = 15000,
            DataLancamento = today.AddDays(-31)
        });
        await _eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = workshop.ID,
            Nome = "Material educativo",
            Receita = 0,
            Despesa = 2500,
            DataLancamento = today.AddDays(-31)
        });
        await _eventoService.AddLancamentoAsync(new EventoLancamento
        {
            EventoId = workshop.ID,
            Nome = "Catering",
            Receita = 0,
            Despesa = 4000,
            DataLancamento = today.AddDays(-31)
        });

        // Event 4: Quota Anual event (no participants, just for structure)
        var quotaEvent = new Evento
        {
            NomeEvento = "Pagamento Quotas 2024",
            TipoEvento = "Quota Anual",
            DataEvento = today.AddDays(-60),
            PrecoSocio = 5000, // €50
            PrecoCliente = 0
        };
        await _eventoService.AddEventoAsync(quotaEvent);
        events.Add(quotaEvent);

        return events;
    }

    /// <summary>
    /// Seeds equipment items with stock and sales.
    /// </summary>
    private async Task<List<EquipmentItem>> SeedEquipmentAsync(List<Person> persons, List<Evento> events)
    {
        var equipment = new List<EquipmentItem>();
        var socios = persons.Where(p => p.Status == PersonStatus.Socio).ToList();
        var today = DateTime.Today;

        // Item 1: T-shirt (popular, good stock)
        var tshirt = new EquipmentItem
        {
            Name = "T-shirt Cool Runners",
            Comment = "100% algodão, várias cores disponíveis",
            DefaultPriceCents = 1500 // €15
        };
        await _equipmentService.AddItemAsync(tshirt);
        equipment.Add(tshirt);

        // Add stock entries with custom dates
        var stockEntry1 = new EquipmentStockEntry
        {
            ItemId = tshirt.ID,
            QuantityChange = 50,
            Notes = "Stock inicial",
            When = today.AddDays(-90)
        };
        _dbContext.Set<EquipmentStockEntry>().Add(stockEntry1);
        
        var stockEntry2 = new EquipmentStockEntry
        {
            ItemId = tshirt.ID,
            QuantityChange = 30,
            Notes = "Reposição",
            When = today.AddDays(-30)
        };
        _dbContext.Set<EquipmentStockEntry>().Add(stockEntry2);
        await _dbContext.SaveChangesAsync();

        // Add sales
        for (int i = 0; i < Math.Min(10, socios.Count); i++)
        {
            await _equipmentService.AddSaleAsync(new EquipmentSale
            {
                ItemId = tshirt.ID,
                PersonId = socios[i].ID,
                Quantity = _random.Next(1, 3),
                UnitPriceCents = 1500,
                When = today.AddDays(-_random.Next(1, 60))
            });
        }

        // Item 2: Cap (medium stock)
        var cap = new EquipmentItem
        {
            Name = "Boné Cool Runners",
            Comment = "Protege do sol",
            DefaultPriceCents = 1200 // €12
        };
        await _equipmentService.AddItemAsync(cap);
        equipment.Add(cap);

        var capStock = new EquipmentStockEntry
        {
            ItemId = cap.ID,
            QuantityChange = 30,
            Notes = "Stock inicial",
            When = today.AddDays(-60)
        };
        _dbContext.Set<EquipmentStockEntry>().Add(capStock);
        await _dbContext.SaveChangesAsync();

        // Add sales
        for (int i = 0; i < Math.Min(8, socios.Count); i++)
        {
            await _equipmentService.AddSaleAsync(new EquipmentSale
            {
                ItemId = cap.ID,
                PersonId = socios[i].ID,
                Quantity = 1,
                UnitPriceCents = 1200,
                When = today.AddDays(-_random.Next(1, 50))
            });
        }

        // Item 3: Hydration pack (expensive, low stock)
        var hydrationPack = new EquipmentItem
        {
            Name = "Mochila de Hidratação",
            Comment = "2L capacidade, ideal para trails longos",
            DefaultPriceCents = 4500 // €45
        };
        await _equipmentService.AddItemAsync(hydrationPack);
        equipment.Add(hydrationPack);

        var hydrationStock = new EquipmentStockEntry
        {
            ItemId = hydrationPack.ID,
            QuantityChange = 10,
            Notes = "Stock inicial",
            When = today.AddDays(-45)
        };
        _dbContext.Set<EquipmentStockEntry>().Add(hydrationStock);
        await _dbContext.SaveChangesAsync();

        // Add sales
        for (int i = 0; i < Math.Min(3, socios.Count); i++)
        {
            await _equipmentService.AddSaleAsync(new EquipmentSale
            {
                ItemId = hydrationPack.ID,
                PersonId = socios[i].ID,
                Quantity = 1,
                UnitPriceCents = 4500,
                When = today.AddDays(-_random.Next(1, 40))
            });
        }

        // Item 4: Energy gels (high turnover)
        var gels = new EquipmentItem
        {
            Name = "Pack 10x Géis Energéticos",
            Comment = "Sabor frutas variadas",
            DefaultPriceCents = 1800 // €18
        };
        await _equipmentService.AddItemAsync(gels);
        equipment.Add(gels);

        var gelsStock1 = new EquipmentStockEntry
        {
            ItemId = gels.ID,
            QuantityChange = 100,
            Notes = "Stock inicial",
            When = today.AddDays(-80)
        };
        _dbContext.Set<EquipmentStockEntry>().Add(gelsStock1);

        var gelsStock2 = new EquipmentStockEntry
        {
            ItemId = gels.ID,
            QuantityChange = 50,
            Notes = "Reposição 1",
            When = today.AddDays(-40)
        };
        _dbContext.Set<EquipmentStockEntry>().Add(gelsStock2);

        var gelsStock3 = new EquipmentStockEntry
        {
            ItemId = gels.ID,
            QuantityChange = 50,
            Notes = "Reposição 2",
            When = today.AddDays(-10)
        };
        _dbContext.Set<EquipmentStockEntry>().Add(gelsStock3);
        await _dbContext.SaveChangesAsync();

        // High sales volume
        for (int i = 0; i < Math.Min(25, socios.Count); i++)
        {
            await _equipmentService.AddSaleAsync(new EquipmentSale
            {
                ItemId = gels.ID,
                PersonId = socios[i].ID,
                Quantity = _random.Next(1, 4),
                UnitPriceCents = 1800,
                When = today.AddDays(-_random.Next(1, 70))
            });
        }

        // Item 5: Socks (low price, good margin)
        var socks = new EquipmentItem
        {
            Name = "Meias Técnicas Running",
            Comment = "Anti-bolhas, respiráveis",
            DefaultPriceCents = 800 // €8
        };
        await _equipmentService.AddItemAsync(socks);
        equipment.Add(socks);

        var socksStock = new EquipmentStockEntry
        {
            ItemId = socks.ID,
            QuantityChange = 60,
            Notes = "Stock inicial",
            When = today.AddDays(-70)
        };
        _dbContext.Set<EquipmentStockEntry>().Add(socksStock);
        await _dbContext.SaveChangesAsync();

        // Add sales
        for (int i = 0; i < Math.Min(15, socios.Count); i++)
        {
            await _equipmentService.AddSaleAsync(new EquipmentSale
            {
                ItemId = socks.ID,
                PersonId = socios[i].ID,
                Quantity = _random.Next(1, 3),
                UnitPriceCents = 800,
                When = today.AddDays(-_random.Next(1, 65))
            });
        }

        return equipment;
    }
}
