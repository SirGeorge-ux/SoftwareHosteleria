using FluentAssertions;
using NSubstitute;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Application.Services;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Exceptions;
using SoftwareHosteleria.Domain.Interfaces;
using Xunit;

namespace SoftwareHosteleria.UnitTests.Application;

public class BillingServiceTests
{
    private readonly ITicketRepository _ticketRepoMock = Substitute.For<ITicketRepository>();
    private readonly IBusinessProfileRepository _businessProfileRepoMock = Substitute.For<IBusinessProfileRepository>();
    private readonly ILegalService _legalServiceMock = Substitute.For<ILegalService>();
    private readonly ITenantContext _tenantContextMock = Substitute.For<ITenantContext>();

    private readonly Guid _tenantId = Guid.NewGuid();

    public BillingServiceTests()
    {
        _tenantContextMock.TenantId.Returns(_tenantId);
    }

    private BillingService CreateSut() => new(
        _ticketRepoMock,
        _businessProfileRepoMock,
        _legalServiceMock,
        _tenantContextMock);

    private static BusinessProfile CreateValidProfile() => new()
    {
        RazonSocial = "Bar Test S.L.",
        CifNif = "B12345678",
        DireccionFiscal = "Calle Mayor 1",
        CodigoPostal = "28001",
        Ciudad = "Madrid",
        Provincia = "Madrid",
        Pais = "España",
        SerieFactura = "F2026-",
        IvaPorDefecto = 10m
    };

    private static Mesa CreateMesaWithItems(params decimal[] precios)
    {
        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = 1,
            Estado = EstadoMesa.Ocupada,
            Comensales = 2
        };
        foreach (var precio in precios)
        {
            mesa.Items.Add(new PedidoItem
            {
                Id = Guid.NewGuid(),
                NombreProducto = $"Producto {precio}€",
                Cantidad = 1,
                PrecioUnitario = precio,
                MesaId = mesa.Id
            });
        }
        return mesa;
    }

    [Fact]
    public async Task GenerateInvoice_WithoutBusinessProfile_ThrowsDomainException()
    {
        // Arrange
        _businessProfileRepoMock.GetByTenantAsync().Returns((BusinessProfile?)null);
        var mesa = CreateMesaWithItems(10.00m);
        var sut = CreateSut();

        // Act
        var act = async () => await sut.GenerateInvoiceAsync(mesa, MetodoPago.Tarjeta, null);

        // Assert
        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*perfil fiscal*");
        await _ticketRepoMock.DidNotReceive().AddAsync(Arg.Any<Ticket>());
    }

    [Fact]
    public async Task GenerateInvoice_GeneratesCorrectCorrelativeNumber()
    {
        // Arrange
        var profile = CreateValidProfile();
        _businessProfileRepoMock.GetByTenantAsync().Returns(profile);
        _ticketRepoMock.GetSiguienteNumeroCorrelativoAsync().Returns(42);
        _legalServiceMock.GetLastTicketHashAsync(_tenantId.ToString()).Returns("PREV_HASH");
        _legalServiceMock.GenerateTicketHashAsync(
                profile.CifNif, profile.SerieFactura, 42, 25.00m, "PREV_HASH", Arg.Any<DateTime>())
            .Returns("CURRENT_HASH");

        var mesa = CreateMesaWithItems(10.00m, 15.00m);
        var sut = CreateSut();

        // Act
        var ticket = await sut.GenerateInvoiceAsync(mesa, MetodoPago.Tarjeta, null);

        // Assert
        ticket.NumeroCorrelativo.Should().Be(42);
        ticket.NumeroFacturaCompleto.Should().Be("F2026-00042");
    }

    [Fact]
    public async Task GenerateInvoice_GeneratesCorrectHashChain()
    {
        // Arrange
        var profile = CreateValidProfile();
        _businessProfileRepoMock.GetByTenantAsync().Returns(profile);
        _ticketRepoMock.GetSiguienteNumeroCorrelativoAsync().Returns(42);
        _legalServiceMock.GetLastTicketHashAsync(_tenantId.ToString()).Returns("PREV_HASH");
        _legalServiceMock.GenerateTicketHashAsync(
                profile.CifNif, profile.SerieFactura, 42, 25.00m, "PREV_HASH", Arg.Any<DateTime>())
            .Returns("CURRENT_HASH");

        var mesa = CreateMesaWithItems(10.00m, 15.00m);
        var sut = CreateSut();

        // Act
        var ticket = await sut.GenerateInvoiceAsync(mesa, MetodoPago.Tarjeta, null);

        // Assert
        ticket.HashAnterior.Should().Be("PREV_HASH");
        ticket.HashActual.Should().Be("CURRENT_HASH");

        await _legalServiceMock.Received(1).GenerateTicketHashAsync(
            profile.CifNif,
            profile.SerieFactura,
            42,
            25.00m,
            "PREV_HASH",
            Arg.Any<DateTime>());
    }

    [Fact]
    public async Task GenerateInvoice_GeneratesCorrectQR()
    {
        // Arrange
        var profile = CreateValidProfile();
        _businessProfileRepoMock.GetByTenantAsync().Returns(profile);
        _ticketRepoMock.GetSiguienteNumeroCorrelativoAsync().Returns(42);
        _legalServiceMock.GetLastTicketHashAsync(_tenantId.ToString()).Returns("PREV_HASH");
        _legalServiceMock.GenerateTicketHashAsync(
                profile.CifNif, profile.SerieFactura, 42, 25.00m, "PREV_HASH", Arg.Any<DateTime>())
            .Returns("CURRENT_HASH");

        var mesa = CreateMesaWithItems(10.00m, 15.00m);
        var sut = CreateSut();

        // Act
        var ticket = await sut.GenerateInvoiceAsync(mesa, MetodoPago.Tarjeta, null);

        // Assert
        ticket.CodigoQR.Should().Contain("prext.aeat.es/wlpl/TIKE-CALC/ValidarQR");
        ticket.CodigoQR.Should().Contain("nif=B12345678");
        ticket.CodigoQR.Should().Contain("numserie=F2026-");
        ticket.CodigoQR.Should().Contain("importe=25.00");
        ticket.CodigoQR.Should().MatchRegex(@"fecha=\d{2}-\d{2}-\d{4}");
    }

    [Fact]
    public async Task GenerateInvoice_CalculatesIVA_Correctly()
    {
        // Arrange
        var profile = CreateValidProfile();
        _businessProfileRepoMock.GetByTenantAsync().Returns(profile);
        _ticketRepoMock.GetSiguienteNumeroCorrelativoAsync().Returns(42);
        _legalServiceMock.GetLastTicketHashAsync(_tenantId.ToString()).Returns("PREV_HASH");
        _legalServiceMock.GenerateTicketHashAsync(
                Arg.Any<string?>(), Arg.Any<string>(), Arg.Any<long>(),
                Arg.Any<decimal>(), Arg.Any<string?>(), Arg.Any<DateTime>())
            .Returns("CURRENT_HASH");

        var mesa = CreateMesaWithItems(10.00m, 15.00m);
        var sut = CreateSut();

        // Act
        var ticket = await sut.GenerateInvoiceAsync(mesa, MetodoPago.Tarjeta, null);

        // Assert
        ticket.BaseImponible.Should().Be(22.73m);
        ticket.TotalIVA.Should().Be(2.27m);
    }

    [Fact]
    public async Task GenerateInvoice_StampsBusinessProfileSnapshot()
    {
        // Arrange
        var profile = CreateValidProfile();
        _businessProfileRepoMock.GetByTenantAsync().Returns(profile);
        _ticketRepoMock.GetSiguienteNumeroCorrelativoAsync().Returns(42);
        _legalServiceMock.GetLastTicketHashAsync(_tenantId.ToString()).Returns("PREV_HASH");
        _legalServiceMock.GenerateTicketHashAsync(
                profile.CifNif, profile.SerieFactura, 42, 25.00m, "PREV_HASH", Arg.Any<DateTime>())
            .Returns("CURRENT_HASH");

        var mesa = CreateMesaWithItems(10.00m, 15.00m);
        var sut = CreateSut();

        // Act
        var ticket = await sut.GenerateInvoiceAsync(mesa, MetodoPago.Tarjeta, null);

        // Assert
        ticket.RazonSocialEmisor.Should().Be("Bar Test S.L.");
        ticket.CifNifEmisor.Should().Be("B12345678");
        ticket.SerieFactura.Should().Be("F2026-");
        ticket.NumeroFacturaCompleto.Should().Be("F2026-00042");

        await _ticketRepoMock.Received(1).AddAsync(Arg.Any<Ticket>());
        await _ticketRepoMock.Received(1).SaveChangesAsync();
    }
}
