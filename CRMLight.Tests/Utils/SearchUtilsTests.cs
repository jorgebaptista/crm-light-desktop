using CRMLight.Core.Models;
using CRMLight.Core.Utils;

namespace CRMLight.Tests.Utils;

/// <summary>
/// Tests for SearchUtils utility class
/// </summary>
public class SearchUtilsTests
{
    [Fact]
    public void SocioFields_WithAllFields_ReturnsAllSearchableFields()
    {
        // Arrange
        var socio = new Socio
        {
            NomeCompleto = "João Silva",
            Email = "joao@example.com",
            Telemovel = "912345678",
            NIF = "123456789",
            CartaoCidadao = "12345678 9 ZZ1"
        };

        // Act
        var fields = SearchUtils.SocioFields(socio).ToList();

        // Assert
        Assert.Equal(5, fields.Count);
        Assert.Contains("João Silva", fields);
        Assert.Contains("joao@example.com", fields);
        Assert.Contains("912345678", fields);
        Assert.Contains("123456789", fields);
        Assert.Contains("12345678 9 ZZ1", fields);
    }

    [Fact]
    public void SocioFields_WithNullFields_ReturnsEmptyStrings()
    {
        // Arrange
        var socio = new Socio();

        // Act
        var fields = SearchUtils.SocioFields(socio).ToList();

        // Assert
        Assert.Equal(5, fields.Count);
        Assert.All(fields, field => Assert.Equal(string.Empty, field));
    }

    [Fact]
    public void SocioFields_WithPartialFields_ReturnsAvailableFields()
    {
        // Arrange
        var socio = new Socio
        {
            NomeCompleto = "Maria Santos",
            Email = "maria@example.com"
            // Other fields null
        };

        // Act
        var fields = SearchUtils.SocioFields(socio).ToList();

        // Assert
        Assert.Equal(5, fields.Count);
        Assert.Contains("Maria Santos", fields);
        Assert.Contains("maria@example.com", fields);
        Assert.Equal(3, fields.Count(f => f == string.Empty));
    }

    [Fact]
    public void ClienteFields_WithAllFields_ReturnsAllSearchableFields()
    {
        // Arrange
        var cliente = new Cliente
        {
            NomeCompleto = "Ana Costa",
            Email = "ana@example.com",
            Telemovel = "965432109",
            NIF = "987654321",
            CartaoCidadao = "98765432 1 ZZ9"
        };

        // Act
        var fields = SearchUtils.ClienteFields(cliente).ToList();

        // Assert
        Assert.Equal(5, fields.Count);
        Assert.Contains("Ana Costa", fields);
        Assert.Contains("ana@example.com", fields);
        Assert.Contains("965432109", fields);
        Assert.Contains("987654321", fields);
        Assert.Contains("98765432 1 ZZ9", fields);
    }

    [Fact]
    public void ClienteFields_WithNullFields_ReturnsEmptyStrings()
    {
        // Arrange
        var cliente = new Cliente();

        // Act
        var fields = SearchUtils.ClienteFields(cliente).ToList();

        // Assert
        Assert.Equal(5, fields.Count);
        Assert.All(fields, field => Assert.Equal(string.Empty, field));
    }

    [Fact]
    public void ClienteFields_WithPartialFields_ReturnsAvailableFields()
    {
        // Arrange
        var cliente = new Cliente
        {
            NomeCompleto = "Pedro Alves",
            Telemovel = "923456789"
            // Other fields null
        };

        // Act
        var fields = SearchUtils.ClienteFields(cliente).ToList();

        // Assert
        Assert.Equal(5, fields.Count);
        Assert.Contains("Pedro Alves", fields);
        Assert.Contains("923456789", fields);
        Assert.Equal(3, fields.Count(f => f == string.Empty));
    }

    [Fact]
    public void EquipmentItemFields_WithAllFields_ReturnsAllSearchableFields()
    {
        // Arrange
        var item = new EquipmentItem
        {
            Name = "Running Shoes",
            Sku = "RS-001"
        };

        // Act
        var fields = SearchUtils.EquipmentItemFields(item).ToList();

        // Assert
        Assert.Equal(2, fields.Count);
        Assert.Contains("Running Shoes", fields);
        Assert.Contains("RS-001", fields);
    }

    [Fact]
    public void EquipmentItemFields_WithNullFields_ReturnsEmptyStrings()
    {
        // Arrange
        var item = new EquipmentItem();

        // Act
        var fields = SearchUtils.EquipmentItemFields(item).ToList();

        // Assert
        Assert.Equal(2, fields.Count);
        Assert.All(fields, field => Assert.Equal(string.Empty, field));
    }

    [Fact]
    public void EquipmentItemFields_WithPartialFields_ReturnsAvailableFields()
    {
        // Arrange
        var item = new EquipmentItem
        {
            Name = "Hydration Pack"
            // Sku is null
        };

        // Act
        var fields = SearchUtils.EquipmentItemFields(item).ToList();

        // Assert
        Assert.Equal(2, fields.Count);
        Assert.Contains("Hydration Pack", fields);
        Assert.Contains(string.Empty, fields);
    }
}
