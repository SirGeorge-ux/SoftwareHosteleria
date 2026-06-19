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
    public void ValidateSpecialContext_ConCodigoYComensalesCorrectos_DebeSerTrue()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1 };
        
        // Act
        mesa.Abrir(99, "1234", Guid.NewGuid());

        // Assert
        mesa.ValidateSpecialContext(99, "1234").Should().BeTrue();
    }

    [Fact]
    public void ValidateSpecialContext_ConComensalesIncorrectos_DebeSerFalse()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1 };

        // Act
        mesa.Abrir(5, "1234", Guid.NewGuid());

        // Assert
        mesa.ValidateSpecialContext(99, "1234").Should().BeFalse();
    }

    [Fact]
    public void SolicitarCobro_MesaOcupada_DebeCambiarEstadoAPendienteCobro()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1, Estado = EstadoMesa.Libre };
        mesa.Abrir(2, "normal", Guid.NewGuid());

        // Act
        mesa.SolicitarCobro();

        // Assert
        mesa.Estado.Should().Be(EstadoMesa.PendienteCobro);
    }

    [Fact]
    public void SolicitarCobro_MesaNoOcupada_DebeLanzarException()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1, Estado = EstadoMesa.Libre };
        // Act
        var act = () => mesa.SolicitarCobro();
        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage($"La mesa {mesa.Numero} no puede solicitar cobro en estado {mesa.Estado}.");
    }

    [Fact]
    public void Cerrar_MesaPendienteCobro_DebeCambiarEstadoACerrada()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1, Estado = EstadoMesa.Libre };

        mesa.Abrir(2, "normal", Guid.NewGuid());

        mesa.SolicitarCobro();

        // Act
        mesa.Cerrar();

        // Assert
        mesa.Estado.Should().Be(EstadoMesa.Cerrada);
        mesa.HoraCierre.Should().NotBeNull();

    }

    [Fact]
    public void Cerrar_MesaNoPendienteCobro_DebeLanzarException()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1, Estado = EstadoMesa.Libre };
        // Act
        var act = () => mesa.Cerrar();
        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage($"La mesa {mesa.Numero} no se puede cerrar en estado {mesa.Estado}.");
    }

    [Fact]
    public void Liberar_MesaNoOcupada_DebeLanzarException()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1, Estado = EstadoMesa.Libre };
        // Act
        var act = () => mesa.Liberar();
        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage($"La mesa {mesa.Numero} no se puede liberar desde el estado {mesa.Estado}.");
    }

    [Fact]
    public void Liberar_MesaOcupada_DebeCambiarEstadoALibre()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1, Estado = EstadoMesa.Libre };
        mesa.Abrir(2, "normal", Guid.NewGuid());
        // Act
        mesa.Liberar();
        // Assert
        mesa.Estado.Should().Be(EstadoMesa.Libre);
        mesa.Comensales.Should().Be(0);
        mesa.CodigoComando.Should().BeNull();
        mesa.HoraApertura.Should().BeNull();
    }

    [Fact]
    public void Liberar_MesaCerrada_DebeCambiarEstadoALibreYLimpiarCampos()
    {
        // Arrange
        var mesa = new Mesa { Numero = 1, Estado = EstadoMesa.Libre };
        mesa.Abrir(4, "1234", Guid.NewGuid());

        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            NombreProducto = "Agua",
            Cantidad = 2,
            PrecioUnitario = 1.50m
        });

        mesa.Cerrar();

        // Act
        mesa.Liberar();

        // Assert
        mesa.Estado.Should().Be(EstadoMesa.Libre);
        mesa.Comensales.Should().Be(0);
        mesa.CodigoComando.Should().BeNull();
        mesa.EmpleadoId.Should().BeNull();
        mesa.HoraApertura.Should().BeNull();
        mesa.HoraCierre.Should().BeNull();
        mesa.Items.Should().BeEmpty();
    }
}
