using ConexaoSolidaria.Api.Data;
using ConexaoSolidaria.Api.DTOs;
using ConexaoSolidaria.Domain.Entities;
using ConexaoSolidaria.Domain.Enums;
using ConexaoSolidaria.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CampanhasController : ControllerBase
{
    private readonly AppDbContext _db;

    public CampanhasController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Painel de Transparência (Público): retorna apenas campanhas com status Ativa.</summary>
    [HttpGet("transparencia")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IEnumerable<CampanhaTransparenciaResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> PainelTransparencia()
    {
        var campanhas = await _db.Campanhas
            .AsNoTracking()
            .Where(c => c.Status == StatusCampanha.Ativa)
            .OrderByDescending(c => c.CriadoEm)
            .ToListAsync();

        var resultado = campanhas.Select(Mapear);
        return Ok(resultado);
    }

    /// <summary>Lista todas as campanhas para gestão (Acesso exclusivo: GestorONG).</summary>
    [HttpGet]
    [Authorize(Roles = "GestorONG")]
    [ProducesResponseType(typeof(IEnumerable<CampanhaTransparenciaResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarTodas()
    {
        var campanhas = await _db.Campanhas
            .AsNoTracking()
            .OrderByDescending(c => c.CriadoEm)
            .ToListAsync();

        return Ok(campanhas.Select(Mapear));
    }

    /// <summary>Obtém detalhes de uma campanha pelo ID.</summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(CampanhaTransparenciaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        var campanha = await _db.Campanhas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (campanha is null)
            return NotFound(new { erro = "Campanha não encontrada." });

        return Ok(Mapear(campanha));
    }

    /// <summary>Cria uma nova campanha de arrecadação (Acesso exclusivo: GestorONG).</summary>
    [HttpPost]
    [Authorize(Roles = "GestorONG")]
    [ProducesResponseType(typeof(CampanhaTransparenciaResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Criar([FromBody] CriarCampanhaRequest request)
    {
        try
        {
            var campanha = new Campanha(
                request.Titulo,
                request.Descricao,
                request.DataInicio,
                request.DataFim,
                request.MetaFinanceira,
                request.Status);

            _db.Campanhas.Add(campanha);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(ObterPorId), new { id = campanha.Id }, Mapear(campanha));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { erro = ex.Message });
        }
    }

    /// <summary>Edita uma campanha existente (Acesso exclusivo: GestorONG).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "GestorONG")]
    [ProducesResponseType(typeof(CampanhaTransparenciaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Editar(Guid id, [FromBody] AtualizarCampanhaRequest request)
    {
        var campanha = await _db.Campanhas.FirstOrDefaultAsync(c => c.Id == id);
        if (campanha is null)
            return NotFound(new { erro = "Campanha não encontrada." });

        try
        {
            campanha.Atualizar(
                request.Titulo,
                request.Descricao,
                request.DataInicio,
                request.DataFim,
                request.MetaFinanceira,
                request.Status);

            await _db.SaveChangesAsync();
            return Ok(Mapear(campanha));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { erro = ex.Message });
        }
    }

    private static CampanhaTransparenciaResponse Mapear(Campanha c)
    {
        var percentual = c.MetaFinanceira > 0
            ? Math.Round((double)(c.ValorTotalArrecadado / c.MetaFinanceira * 100m), 2)
            : 0d;

        return new CampanhaTransparenciaResponse(
            c.Id,
            c.Titulo,
            c.Descricao,
            c.MetaFinanceira,
            c.ValorTotalArrecadado,
            percentual,
            c.DataInicio,
            c.DataFim,
            c.Status.ToString());
    }
}
