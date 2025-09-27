using CRMLight.Core.Models;

namespace CRMLight.Tests.Models;

/// <summary>
/// Tests for EventoLancamento model which tracks financial movements for events
/// Properties: Nome, Detalhes, Receita (revenue cents), Despesa (expense cents), DataLancamento
/// </summary>
public class EventoLancamentoTests
{
    [Fact]
    public void EventoLancamento_DefaultValues_AreSetCorrectly()
    {
        // Arrange & Act
        var lancamento = new EventoLancamento();

        // Assert
        Assert.Equal(0, lancamento.ID);
        Assert.Equal(0, lancamento.EventoId);
        Assert.Equal(string.Empty, lancamento.Nome);
        Assert.Equal(0, lancamento.Receita);
        Assert.Equal(0, lancamento.Despesa);
        Assert.Equal(DateTime.Today, lancamento.DataLancamento);
        Assert.Null(lancamento.Detalhes);
    }

    [Fact]
    public void EventoLancamento_SetAllProperties_WorksCorrectly()
    {
        // Arrange
        var data = new DateTime(2025, 10, 15);
        var evento = new Evento { ID = 10 };

        var lancamento = new EventoLancamento
        {
            ID = 1,
            EventoId = evento.ID,
            Nome = "Patrocínio XYZ",
            Receita = 15000,
            Despesa = 0,
            DataLancamento = data,
            Detalhes = "Additional details",
            Evento = evento
        };

        // Assert
        Assert.Equal(1, lancamento.ID);
        Assert.Equal(10, lancamento.EventoId);
        Assert.Equal("Patrocínio XYZ", lancamento.Nome);
        Assert.Equal(15000, lancamento.Receita);
        Assert.Equal(0, lancamento.Despesa);
        Assert.Equal(data, lancamento.DataLancamento);
        Assert.Equal("Additional details", lancamento.Detalhes);
        Assert.Same(evento, lancamento.Evento);
    }

    [Fact]
    public void EventoLancamento_ReceitaOnly_HasPositiveValue()
    {
        // Arrange & Act
        var lancamento = new EventoLancamento
        {
            Nome = "Entrada de Sócios",
            Receita = 5000,
            Despesa = 0
        };

        // Assert
        Assert.Equal(5000, lancamento.Receita);
        Assert.Equal(0, lancamento.Despesa);
        Assert.True(lancamento.Receita > 0);
    }

    [Fact]
    public void EventoLancamento_DespesaOnly_HasPositiveValue()
    {
        // Arrange & Act
        var lancamento = new EventoLancamento
        {
            Nome = "Aluguer de Autocarro",
            Receita = 0,
            Despesa = 30000
        };

        // Assert
        Assert.Equal(0, lancamento.Receita);
        Assert.Equal(30000, lancamento.Despesa);
        Assert.True(lancamento.Despesa > 0);
    }

    [Fact]
    public void EventoLancamento_BothReceitaAndDespesa_CanHaveValues()
    {
        // Arrange & Act (unusual but allowed)
        var lancamento = new EventoLancamento
        {
            Nome = "Ajustamento",
            Receita = 1000,
            Despesa = 500
        };

        // Assert
        Assert.Equal(1000, lancamento.Receita);
        Assert.Equal(500, lancamento.Despesa);
        Assert.Equal(500, lancamento.Receita - lancamento.Despesa);
    }

    [Fact]
    public void EventoLancamento_ZeroValues_AreAllowed()
    {
        // Arrange & Act
        var lancamento = new EventoLancamento
        {
            Nome = "Entrada gratuita",
            Receita = 0,
            Despesa = 0
        };

        // Assert
        Assert.Equal(0, lancamento.Receita);
        Assert.Equal(0, lancamento.Despesa);
    }

    [Fact]
    public void EventoLancamento_LongNome_IsAllowed()
    {
        // Arrange
        var longNome = new string('A', 500);

        // Act
        var lancamento = new EventoLancamento
        {
            Nome = longNome,
            Receita = 1000
        };

        // Assert
        Assert.Equal(longNome, lancamento.Nome);
        Assert.Equal(500, lancamento.Nome.Length);
    }

    [Fact]
    public void EventoLancamento_SpecialCharacters_InNome()
    {
        // Arrange & Act
        var lancamento = new EventoLancamento
        {
            Nome = "Almoço @ Restaurante São Pedro (€50 p/ pessoa)",
            Receita = 0,
            Despesa = 10000
        };

        // Assert
        Assert.Contains("@", lancamento.Nome);
        Assert.Contains("€", lancamento.Nome);
        Assert.Contains("São Pedro", lancamento.Nome);
    }

    [Fact]
    public void EventoLancamento_EventoRelationship_WorksCorrectly()
    {
        // Arrange
        var evento = new Evento
        {
            ID = 5,
            DataEvento = new DateTime(2025, 6, 24)
        };

        var lancamento1 = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Inscrições",
            Receita = 50000,
            Despesa = 0,
            Evento = evento
        };

        var lancamento2 = new EventoLancamento
        {
            EventoId = evento.ID,
            Nome = "Medalhas",
            Receita = 0,
            Despesa = 30000,
            Evento = evento
        };

        // Act
        var totalReceitas = lancamento1.Receita + lancamento2.Receita;
        var totalDespesas = lancamento1.Despesa + lancamento2.Despesa;
        var saldo = totalReceitas - totalDespesas;

        // Assert
        Assert.Equal(5, lancamento1.EventoId);
        Assert.Equal(5, lancamento2.EventoId);
        Assert.Same(evento, lancamento1.Evento);
        Assert.Same(evento, lancamento2.Evento);
        Assert.Equal(50000, totalReceitas);
        Assert.Equal(30000, totalDespesas);
        Assert.Equal(20000, saldo);
    }

    [Fact]
    public void EventoLancamento_DateInFuture_IsAllowed()
    {
        // Arrange & Act
        var futureDate = DateTime.Today.AddYears(1);
        var lancamento = new EventoLancamento
        {
            Nome = "Pagamento antecipado",
            Receita = 0,
            Despesa = 5000,
            DataLancamento = futureDate
        };

        // Assert
        Assert.True(lancamento.DataLancamento > DateTime.Today);
    }

    [Fact]
    public void EventoLancamento_DateInPast_IsAllowed()
    {
        // Arrange & Act
        var pastDate = new DateTime(2020, 1, 1);
        var lancamento = new EventoLancamento
        {
            Nome = "Despesa histórica",
            Receita = 0,
            Despesa = 1000,
            DataLancamento = pastDate
        };

        // Assert
        Assert.True(lancamento.DataLancamento < DateTime.Today);
    }

    [Fact]
    public void EventoLancamento_Detalhes_CanBeNullOrSet()
    {
        // Arrange & Act
        var lancamento1 = new EventoLancamento
        {
            Nome = "Without details",
            Receita = 1000
        };

        var lancamento2 = new EventoLancamento
        {
            Nome = "With details",
            Receita = 2000,
            Detalhes = "Detailed information here"
        };

        // Assert
        Assert.Null(lancamento1.Detalhes);
        Assert.Equal("Detailed information here", lancamento2.Detalhes);
    }

    [Fact]
    public void EventoLancamento_NegativeValues_NotCommonButAllowed()
    {
        // Arrange & Act (refunds/adjustments might use negative values)
        var lancamento = new EventoLancamento
        {
            Nome = "Refund/Adjustment",
            Receita = -1000,
            Despesa = 0
        };

        // Assert
        Assert.Equal(-1000, lancamento.Receita);
        Assert.True(lancamento.Receita < 0);
    }
}
