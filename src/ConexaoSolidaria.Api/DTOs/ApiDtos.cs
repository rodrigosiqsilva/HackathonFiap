using ConexaoSolidaria.Domain.Enums;

namespace ConexaoSolidaria.Api.DTOs;

public record LoginRequest(string Email, string Senha);

public record AuthResponse(
    string Token,
    DateTime ExpiraEm,
    Guid IdUsuario,
    string NomeCompleto,
    string Email,
    string Role
);

public record RegistrarDoadorRequest(
    string NomeCompleto,
    string Email,
    string Cpf,
    string Senha
);

public record CriarCampanhaRequest(
    string Titulo,
    string Descricao,
    DateTime DataInicio,
    DateTime DataFim,
    decimal MetaFinanceira,
    StatusCampanha Status = StatusCampanha.Ativa
);

public record AtualizarCampanhaRequest(
    string Titulo,
    string Descricao,
    DateTime DataInicio,
    DateTime DataFim,
    decimal MetaFinanceira,
    StatusCampanha Status
);

public record CampanhaTransparenciaResponse(
    Guid Id,
    string Titulo,
    string Descricao,
    decimal MetaFinanceira,
    decimal ValorTotalArrecadado,
    double PercentualAtingido,
    DateTime DataInicio,
    DateTime DataFim,
    string Status
);

public record CriarDoacaoRequest(
    Guid IdCampanha,
    decimal ValorDoacao
);

public record DoacaoAceitaResponse(
    Guid IdDoacao,
    Guid IdCampanha,
    decimal ValorDoacao,
    string Status,
    string Mensagem,
    DateTime OcorridoEm
);
