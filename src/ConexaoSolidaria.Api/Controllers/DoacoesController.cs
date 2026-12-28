using System.Security.Claims;
using ConexaoSolidaria.Api.Data;
using ConexaoSolidaria.Api.DTOs;
using ConexaoSolidaria.Api.Services;
using ConexaoSolidaria.Domain.Events;
using ConexaoSolidaria.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DoacoesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IRabbitMqPublisher _publisher;
    private readonly DoacaoHistoricoService _historicoService;

    public DoacoesController(
        AppDbContext db,
        IRabbitMqPublisher publisher,
        DoacaoHistoricoService historicoService)
    {
        _db = db;
        _publisher = publisher;
        _historicoService = historicoService;
    }

    /// <summary>
    /// Envia intenção de doação (Acesso: Doador logado).
    /// IMPORTANTE: A API NÃO atualiza o saldo da campanha diretamente; ela publica DoacaoRecebidaEvent no RabbitMQ.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Doador")]
    [ProducesResponseType(typeof(DoacaoAceitaResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Doar([FromBody] CriarDoacaoRequest request)
    {
        var campanha = await _db.Campanhas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.IdCampanha);
        if (campanha is null)
            return NotFound(new { erro = "Campanha não encontrada." });

        try
        {
            campanha.ValidarDoacao(request.ValorDoacao);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { erro = ex.Message });
        }

        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userName = User.FindFirstValue(ClaimTypes.Name) ?? "Doador";
        if (!Guid.TryParse(userIdClaim, out var idDoador))
            return Unauthorized(new { erro = "Token de usuário inválido." });

        var evento = new DoacaoRecebidaEvent(
            IdDoacao: Guid.NewGuid(),
            IdCampanha: campanha.Id,
            IdDoador: idDoador,
            NomeDoador: userName,
            ValorDoacao: request.ValorDoacao,
            OcorridoEm: DateTime.UtcNow);

        _publisher.PublicarDoacao(evento);

        return Accepted(new DoacaoAceitaResponse(
            evento.IdDoacao,
            evento.IdCampanha,
            evento.ValorDoacao,
            "EmProcessamento",
            "Intenção de doação recebida e enviada para processamento assíncrono via RabbitMQ.",
            evento.OcorridoEm));
    }

    /// <summary>Lista as doações já processadas pelo Worker (lidas do MongoDB) para o doador autenticado.</summary>
    [HttpGet("minhas")]
    [Authorize(Roles = "Doador")]
    public async Task<IActionResult> MinhasDoacoes(CancellationToken ct)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdClaim, out var idDoador))
            return Unauthorized();

        var doacoes = await _historicoService.ListarPorDoadorAsync(idDoador, ct);
        return Ok(doacoes);
    }

    /// <summary>Lista as últimas doações processadas para uma campanha (lidas do MongoDB).</summary>
    [HttpGet("campanha/{idCampanha:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> DoacoesDaCampanha(Guid idCampanha, CancellationToken ct)
    {
        var doacoes = await _historicoService.ListarPorCampanhaAsync(idCampanha, ct);
        return Ok(doacoes);
    }
}
