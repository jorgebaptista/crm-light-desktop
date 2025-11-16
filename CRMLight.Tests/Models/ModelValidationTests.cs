using CRMLight.Core.Models;
using System.ComponentModel.DataAnnotations;

namespace CRMLight.Tests.Models;

public class ModelValidationTests
{
    [Fact]
    public void Person_RequiredFields_ValidationWorks()
    {
        var person = new Person(); // Missing NomeCompleto
        var context = new ValidationContext(person);
        List<ValidationResult> results = [];

        var isValid = Validator.TryValidateObject(person, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains("NomeCompleto"));
    }

    [Fact]
    public void Evento_RequiredFields_ValidationWorks()
    {
        var evento = new Evento(); // Missing required fields
        var context = new ValidationContext(evento);
        List<ValidationResult> results = [];

        var isValid = Validator.TryValidateObject(evento, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains("TipoEvento"));
    }

    [Fact]
    public void Person_ValidEmail_PassesValidation()
    {
        var person = new Person
        {
            NomeCompleto = "Test",
            Email = "test@example.com",
            Status = PersonStatus.Socio
        };
        var context = new ValidationContext(person);
        List<ValidationResult> results = [];

        var isValid = Validator.TryValidateObject(person, context, results, true);

        Assert.True(isValid);
    }

    [Fact]
    public void Person_InvalidEmail_FailsValidation()
    {
        var person = new Person
        {
            NomeCompleto = "Test",
            Email = "not-an-email",
            Status = PersonStatus.Socio
        };
        var context = new ValidationContext(person);
        List<ValidationResult> results = [];

        var isValid = Validator.TryValidateObject(person, context, results, true);

        Assert.False(isValid);
        Assert.Contains(results, r => r.MemberNames.Contains("Email"));
    }
}