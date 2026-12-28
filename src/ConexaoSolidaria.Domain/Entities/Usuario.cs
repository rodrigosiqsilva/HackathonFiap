using ConexaoSolidaria.Domain.Enums;
using ConexaoSolidaria.Domain.Exceptions;
using ConexaoSolidaria.Domain.Validation;

namespace ConexaoSolidaria.Domain.Entities;

public class Usuario
{
    public Guid Id { get; private set; }
    public string NomeCompleto { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Cpf { get; private set; } = string.Empty;
    public string SenhaHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public DateTime CriadoEm { get; private set; }

    protected Usuario() { }

    public Usuario(string nomeCompleto, string email, string cpf, string senhaHash, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(nomeCompleto) || nomeCompleto.Trim().Length < 3)
            throw new DomainException("O nome completo deve ter pelo menos 3 caracteres.");

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || !email.Contains('.'))
            throw new DomainException("Informe um e-mail válido.");

        if (!CpfValidator.EhValido(cpf))
            throw new DomainException("CPF inválido.");

        if (string.IsNullOrWhiteSpace(senhaHash))
            throw new DomainException("O hash da senha é obrigatório.");

        Id = Guid.NewGuid();
        NomeCompleto = nomeCompleto.Trim();
        Email = email.Trim().ToLowerInvariant();
        Cpf = CpfValidator.Normalizar(cpf);
        SenhaHash = senhaHash;
        Role = role;
        CriadoEm = DateTime.UtcNow;
    }
}
