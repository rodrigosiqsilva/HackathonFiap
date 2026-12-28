namespace ConexaoSolidaria.Domain.Events;

public record DoacaoRecebidaEvent(
    Guid IdDoacao,
    Guid IdCampanha,
    Guid IdDoador,
    string NomeDoador,
    decimal ValorDoacao,
    DateTime OcorridoEm
);
