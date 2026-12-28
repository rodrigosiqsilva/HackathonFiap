using ConexaoSolidaria.Domain.Enums;
using ConexaoSolidaria.Domain.Exceptions;

namespace ConexaoSolidaria.Domain.Entities;

public class Campanha
{
    public Guid Id { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public string Descricao { get; private set; } = string.Empty;
    public DateTime DataInicio { get; private set; }
    public DateTime DataFim { get; private set; }
    public decimal MetaFinanceira { get; private set; }
    public decimal ValorTotalArrecadado { get; private set; }
    public StatusCampanha Status { get; private set; }
    public DateTime CriadoEm { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    protected Campanha() { }

    public Campanha(
        string titulo,
        string descricao,
        DateTime dataInicio,
        DateTime dataFim,
        decimal metaFinanceira,
        StatusCampanha status = StatusCampanha.Ativa,
        DateTime? agoraUtc = null)
    {
        var now = agoraUtc ?? DateTime.UtcNow;

        ValidarDados(titulo, descricao, dataInicio, dataFim, metaFinanceira);

        if (dataFim.ToUniversalTime() <= now)
            throw new DomainException("Uma campanha não pode ser criada com a data de término no passado.");

        Id = Guid.NewGuid();
        Titulo = titulo.Trim();
        Descricao = descricao.Trim();
        DataInicio = DateTime.SpecifyKind(dataInicio.ToUniversalTime(), DateTimeKind.Utc);
        DataFim = DateTime.SpecifyKind(dataFim.ToUniversalTime(), DateTimeKind.Utc);
        MetaFinanceira = metaFinanceira;
        ValorTotalArrecadado = 0m;
        Status = status;
        CriadoEm = now;
        AtualizadoEm = now;
    }

    public void Atualizar(
        string titulo,
        string descricao,
        DateTime dataInicio,
        DateTime dataFim,
        decimal metaFinanceira,
        StatusCampanha status)
    {
        ValidarDados(titulo, descricao, dataInicio, dataFim, metaFinanceira);

        Titulo = titulo.Trim();
        Descricao = descricao.Trim();
        DataInicio = DateTime.SpecifyKind(dataInicio.ToUniversalTime(), DateTimeKind.Utc);
        DataFim = DateTime.SpecifyKind(dataFim.ToUniversalTime(), DateTimeKind.Utc);
        MetaFinanceira = metaFinanceira;
        Status = status;
        AtualizadoEm = DateTime.UtcNow;
    }

    public bool PodeReceberDoacao() => Status == StatusCampanha.Ativa;

    public void ValidarDoacao(decimal valorDoacao)
    {
        if (valorDoacao <= 0)
            throw new DomainException("O valor da doação deve ser maior que zero.");

        if (!PodeReceberDoacao())
            throw new DomainException("Não é possível realizar doações para campanhas encerradas ou canceladas.");
    }

    public void AplicarDoacaoProcessada(decimal valorDoacao)
    {
        ValidarDoacao(valorDoacao);
        ValorTotalArrecadado += valorDoacao;
        AtualizadoEm = DateTime.UtcNow;
    }

    private static void ValidarDados(
        string titulo,
        string descricao,
        DateTime dataInicio,
        DateTime dataFim,
        decimal metaFinanceira)
    {
        if (string.IsNullOrWhiteSpace(titulo))
            throw new DomainException("O título da campanha é obrigatório.");

        if (string.IsNullOrWhiteSpace(descricao))
            throw new DomainException("A descrição da campanha é obrigatória.");

        if (metaFinanceira <= 0)
            throw new DomainException("A meta financeira deve ser maior que zero.");

        if (dataFim.ToUniversalTime() < dataInicio.ToUniversalTime())
            throw new DomainException("A data de término não pode ser anterior à data de início.");
    }
}
