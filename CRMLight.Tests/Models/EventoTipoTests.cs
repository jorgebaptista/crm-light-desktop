using CRMLight.Core.Models;

namespace CRMLight.Tests.Models;

public class EventoTipoTests
{
    [Fact]
    public void EventoTipo_DefaultValues_AreSetCorrectly()
    {
        // Arrange & Act
        var eventoTipo = new EventoTipo();

        // Assert
        Assert.Equal(0, eventoTipo.ID);
        Assert.Equal(string.Empty, eventoTipo.Nome);
    }

    [Fact]
    public void EventoTipo_SetProperties_WorksCorrectly()
    {
        // Arrange & Act
        var eventoTipo = new EventoTipo
        {
            ID = 1,
            Nome = "Treino"
        };

        // Assert
        Assert.Equal(1, eventoTipo.ID);
        Assert.Equal("Treino", eventoTipo.Nome);
    }

    [Fact]
    public void EventoTipo_EmptyName_IsAllowed()
    {
        // Arrange & Act
        var eventoTipo = new EventoTipo
        {
            Nome = ""
        };

        // Assert
        Assert.Equal("", eventoTipo.Nome);
    }

    [Fact]
    public void EventoTipo_LongName_IsAllowed()
    {
        // Arrange
        var longName = new string('A', 500);
        
        // Act
        var eventoTipo = new EventoTipo
        {
            Nome = longName
        };

        // Assert
        Assert.Equal(longName, eventoTipo.Nome);
        Assert.Equal(500, eventoTipo.Nome.Length);
    }

    [Fact]
    public void EventoTipo_SpecialCharacters_AreAllowed()
    {
        // Arrange & Act
        var eventoTipo = new EventoTipo
        {
            Nome = "Corrida 5K - São João (2025)"
        };

        // Assert
        Assert.Contains("5K", eventoTipo.Nome);
        Assert.Contains("(2025)", eventoTipo.Nome);
        Assert.Contains("João", eventoTipo.Nome);
    }
}
