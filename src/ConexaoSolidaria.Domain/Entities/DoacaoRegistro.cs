namespace ConexaoSolidaria.Domain.Entities;

public class DoacaoRegistro
{
    public string Id { get; set; } = string.Empty;
    public string IdCampanha { get; set; } = string.Empty;
    public string TituloCampanha { get; set; } = string.Empty;
    public string IdDoador { get; set; } = string.Empty;
    public string NomeDoador { get; set; } = string.Empty;
    public decimal ValorDoacao { get; set; }
    public string StatusProcessamento { get; set; } = "Processada";
    public string? MotivoRejeicao { get; set; }
    public DateTime OcorridoEm { get; set; }
    public DateTime ProcessadoEm { get; set; }
}
