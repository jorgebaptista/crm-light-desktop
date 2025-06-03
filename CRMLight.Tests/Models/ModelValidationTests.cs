using CRMLight.Models;
using System.ComponentModel.DataAnnotations;

namespace CRMLight.Tests.Models;

public class ModelValidationTests
{
    [Fact]
    public void Socio_RequiredFields_ValidationWorks()
    {
        var socio = new Socio(); // Missing NomeCompleto
        var context = new ValidationContext(socio);
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(socio, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains("NomeCompleto"));
    }

    [Fact]
    public void Cliente_RequiredFields_ValidationWorks()
    {
        var cliente = new Cliente(); // Missing NomeCompleto
        var context = new ValidationContext(cliente);
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(cliente, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains("NomeCompleto"));
    }

    [Fact]
    public void Evento_RequiredFields_ValidationWorks()
    {
        var evento = new Evento(); // Missing required fields
        var context = new ValidationContext(evento);
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(evento, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains("TipoEvento"));
    }

    [Fact]
    public void Socio_ValidEmail_PassesValidation()
    {
        var socio = new Socio 
        { 
            NomeCompleto = "Test",
            Email = "test@example.com"
        };
        var context = new ValidationContext(socio);
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(socio, context, results, true);

        Assert.True(isValid);
    }

    [Fact]
    public void Socio_InvalidEmail_FailsValidation()
    {
        var socio = new Socio 
        { 
            NomeCompleto = "Test",
            Email = "not-an-email"
        };
        var context = new ValidationContext(socio);
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(socio, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains("Email"));
    }
}