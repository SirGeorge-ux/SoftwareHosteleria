using FluentAssertions;
using SoftwareHosteleria.Application.DTOs;
using Xunit;

namespace SoftwareHosteleria.UnitTests.Domain;

public class DiagnosticSettingsValidationTests
{
    private readonly DiagnosticSettingsValidation _validator = new();

    [Fact]
    public void Validate_WithValidSettings_ReturnsSuccess()
    {
        var settings = new DiagnosticSettings
        {
            TriggerComensales = 99,
            TriggerCode = "1234"
        };

        var result = _validator.Validate(null, settings);

        result.Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithZeroComensales_ReturnsFail()
    {
        var settings = new DiagnosticSettings
        {
            TriggerComensales = 0,
            TriggerCode = "1234"
        };

        var result = _validator.Validate(null, settings);

        result.Succeeded.Should().BeFalse();
        result.FailureMessage.Should().Contain("TriggerComensales");
    }

    [Fact]
    public void Validate_WithEmptyTriggerCode_ReturnsFail()
    {
        var settings = new DiagnosticSettings
        {
            TriggerComensales = 99,
            TriggerCode = ""
        };

        var result = _validator.Validate(null, settings);

        result.Succeeded.Should().BeFalse();
        result.FailureMessage.Should().Contain("TriggerCode");
    }

    [Fact]
    public void Validate_WithWhitespaceTriggerCode_ReturnsFail()
    {
        var settings = new DiagnosticSettings
        {
            TriggerComensales = 99,
            TriggerCode = "   "
        };

        var result = _validator.Validate(null, settings);

        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public void Validate_WithNegativeComensales_ReturnsFail()
    {
        var settings = new DiagnosticSettings
        {
            TriggerComensales = -1,
            TriggerCode = "1234"
        };

        var result = _validator.Validate(null, settings);

        result.Succeeded.Should().BeFalse();
    }
}
