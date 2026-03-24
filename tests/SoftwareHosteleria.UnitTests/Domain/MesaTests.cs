using FluentAssertions;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using Xunit;

namespace SoftwareHosteleria.UnitTests.Domain;

public class MesaTests
{
    [Fact]
    public void Abrir_MesaLibre_DebeCambiarEstadoAOcupada()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1, Estado = EstadoMesa.Libre };
        var comensales = 2;
        var codigo = "normal";
        var empleadoId = Guid.NewGuid();

        // Act
        mesa.Abrir(comensales, codigo, empleadoId);

        // Assert
        mesa.Estado.Should().Be(EstadoMesa.Ocupada);
        mesa.Comensales.Should().Be(comensales);
        mesa.CodigoComando.Should().Be(codigo);
        mesa.EmpleadoId.Should().Be(empleadoId);
        mesa.HoraApertura.Should().NotBeNull();
    }

    [Fact]
    public void Abrir_MesaNoLibre_DebeLanzarException()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1, Estado = EstadoMesa.Ocupada };

        // Act
        var act = () => mesa.Abrir(2, "1234", Guid.NewGuid());

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*no se puede abrir*");
    }

    [Fact]
    public void IsGhostMode_ConCodigoYComensalesCorrectos_DebeSerTrue()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1 };
        
        // Act
        mesa.Abrir(99, "1234", Guid.NewGuid());

        // Assert
        mesa.IsGhostMode.Should().BeTrue();
    }

    [Fact]
    public void IsGhostMode_ConComensalesIncorrectos_DebeSerFalse()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1 };

        // Act
        mesa.Abrir(5, "1234", Guid.NewGuid());

        // Assert
        mesa.IsGhostMode.Should().BeFalse();
    }
}
