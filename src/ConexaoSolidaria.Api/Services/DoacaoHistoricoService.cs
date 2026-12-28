using ConexaoSolidaria.Domain.Entities;
using MongoDB.Driver;

namespace ConexaoSolidaria.Api.Services;

public class DoacaoHistoricoService
{
    private readonly IMongoCollection<DoacaoRegistro> _collection;

    public DoacaoHistoricoService(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("MongoDb") ?? "mongodb://localhost:27017";
        var databaseName = configuration["MongoDb:Database"] ?? "conexao_solidaria";
        var client = new MongoClient(connectionString);
        var database = client.GetDatabase(databaseName);
        _collection = database.GetCollection<DoacaoRegistro>("doacoes");
    }

    public async Task<List<DoacaoRegistro>> ListarPorDoadorAsync(Guid idDoador, CancellationToken ct = default)
    {
        return await _collection
            .Find(d => d.IdDoador == idDoador.ToString())
            .SortByDescending(d => d.ProcessadoEm)
            .Limit(50)
            .ToListAsync(ct);
    }

    public async Task<List<DoacaoRegistro>> ListarPorCampanhaAsync(Guid idCampanha, CancellationToken ct = default)
    {
        return await _collection
            .Find(d => d.IdCampanha == idCampanha.ToString() && d.StatusProcessamento == "Processada")
            .SortByDescending(d => d.ProcessadoEm)
            .Limit(20)
            .ToListAsync(ct);
    }
}
