using ConexaoSolidaria.Api.Data;
using ConexaoSolidaria.Api.DTOs;
using ConexaoSolidaria.Api.Services;
using ConexaoSolidaria.Domain.Entities;
using ConexaoSolidaria.Domain.Enums;
using ConexaoSolidaria.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly JwtTokenService _jwtService;

    public AuthController(AppDbContext db, JwtTokenService jwtService)
    {
        _db = db;
        _jwtService = jwtService;
    }

    /// <summary>Autentica um usuário (GestorONG ou Doador) e retorna o token JWT.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var emailNormalizado = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email == emailNormalizado);

        if (usuario is null || !BCrypt.Net.BCrypt.Verify(request.Senha ?? string.Empty, usuario.SenhaHash))
            return Unauthorized(new { erro = "E-mail ou senha inválidos." });

        var (token, expiraEm) = _jwtService.GerarToken(usuario);
        return Ok(new AuthResponse(token, expiraEm, usuario.Id, usuario.NomeCompleto, usuario.Email, usuario.Role.ToString()));
    }

    /// <summary>Cadastro público de novo Doador (valida e-mail único, formato/dígitos de CPF e salva senha com BCrypt).</summary>
    [HttpPost("registrar-doador")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarDoador([FromBody] RegistrarDoadorRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Senha) || request.Senha.Length < 6)
            return BadRequest(new { erro = "A senha deve ter pelo menos 6 caracteres." });

        var emailNormalizado = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (await _db.Usuarios.AnyAsync(u => u.Email == emailNormalizado))
            return Conflict(new { erro = "Já existe um usuário cadastrado com este e-mail." });

        try
        {
            var senhaHash = BCrypt.Net.BCrypt.HashPassword(request.Senha);
            var doador = new Usuario(request.NomeCompleto, emailNormalizado, request.Cpf, senhaHash, UserRole.Doador);

            _db.Usuarios.Add(doador);
            await _db.SaveChangesAsync();

            var (token, expiraEm) = _jwtService.GerarToken(doador);
            return Created($"/api/auth/{doador.Id}",
                new AuthResponse(token, expiraEm, doador.Id, doador.NomeCompleto, doador.Email, doador.Role.ToString()));
        }
        catch (DomainException ex)
        {
            return BadRequest(new { erro = ex.Message });
        }
    }

    /// <summary>Permite a um GestorONG cadastrar outro GestorONG.</summary>
    [HttpPost("registrar-gestor")]
    [Authorize(Roles = "GestorONG")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarGestor([FromBody] RegistrarDoadorRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Senha) || request.Senha.Length < 6)
            return BadRequest(new { erro = "A senha deve ter pelo menos 6 caracteres." });

        var emailNormalizado = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (await _db.Usuarios.AnyAsync(u => u.Email == emailNormalizado))
            return Conflict(new { erro = "Já existe um usuário cadastrado com este e-mail." });

        try
        {
            var senhaHash = BCrypt.Net.BCrypt.HashPassword(request.Senha);
            var gestor = new Usuario(request.NomeCompleto, emailNormalizado, request.Cpf, senhaHash, UserRole.GestorONG);

            _db.Usuarios.Add(gestor);
            await _db.SaveChangesAsync();

            return Created($"/api/auth/{gestor.Id}", new
            {
                gestor.Id,
                gestor.NomeCompleto,
                gestor.Email,
                Role = gestor.Role.ToString()
            });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { erro = ex.Message });
        }
    }
}
