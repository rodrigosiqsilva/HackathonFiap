using ConexaoSolidaria.Domain.Entities;
using ConexaoSolidaria.Domain.Enums;
using ConexaoSolidaria.Domain.Exceptions;
using ConexaoSolidaria.Domain.Validation;
using Xunit;

namespace ConexaoSolidaria.Tests;

public class DomainRulesTests
{
    [Theory]
    [InlineData("52998224725", true)]
    [InlineData("529.982.247-25", true)]
    [InlineData("11144477735", true)]
    [InlineData("111.111.111-11", false)]
    [InlineData("12345678900", false)]
    [InlineData("123", false)]
    [InlineData("", false)]
    public void CpfValidator_DeveValidarCorretamente(string cpf, bool esperado)
    {
        Assert.Equal(esperado, CpfValidator.EhValido(cpf));
    }

    [Fact]
    public void Campanha_NaoPodeSerCriadaComDataFimNoPassado()
    {
        var agora = new DateTime(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);

        var ex = Assert.Throws<DomainException>(() => new Campanha(
            "Campanha Passada",
            "Descrição válida",
            agora.AddDays(-10),
            agora.AddDays(-1),
            1000m,
            StatusCampanha.Ativa,
            agora));

        Assert.Contains("passado", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-150)]
    public void Campanha_NaoPodeSerCriadaComMetaMenorOuIgualAZero(decimal metaInvalida)
    {
        var agora = DateTime.UtcNow;

        var ex = Assert.Throws<DomainException>(() => new Campanha(
            "Campanha Inválida",
            "Descrição válida",
            agora,
            agora.AddDays(30),
            metaInvalida,
            StatusCampanha.Ativa,
            agora));

        Assert.Contains("maior que zero", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(StatusCampanha.Concluida)]
    [InlineData(StatusCampanha.Cancelada)]
    public void Campanha_NaoDeveAceitarDoacaoQuandoEncerradaOuCancelada(StatusCampanha status)
    {
        var agora = DateTime.UtcNow;
        var campanha = new Campanha(
            "Campanha Fechada",
            "Descrição válida",
            agora,
            agora.AddDays(10),
            5000m,
            status,
            agora);

        Assert.False(campanha.PodeReceberDoacao());
        Assert.Throws<DomainException>(() => campanha.ValidarDoacao(100m));
        Assert.Throws<DomainException>(() => campanha.AplicarDoacaoProcessada(100m));
    }

    [Fact]
    public void Campanha_Ativa_DeveSomarValorArrecadadoAoProcessarDoacoes()
    {
        var agora = DateTime.UtcNow;
        var campanha = new Campanha(
            "Campanha Ativa",
            "Descrição válida",
            agora,
            agora.AddDays(30),
            1000m,
            StatusCampanha.Ativa,
            agora);

        campanha.AplicarDoacaoProcessada(150.50m);
        campanha.AplicarDoacaoProcessada(49.50m);

        Assert.Equal(200.00m, campanha.ValorTotalArrecadado);
    }

    [Fact]
    public void Usuario_NaoDeveSerCriadoComCpfInvalido()
    {
        Assert.Throws<DomainException>(() => new Usuario(
            "João Teste",
            "joao@teste.com",
            "000.000.000-00",
            "hash_bcrypt",
            UserRole.Doador));
    }
}
