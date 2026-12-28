using System.Text;
using System.Text.Json;
using ConexaoSolidaria.Domain.Entities;
using ConexaoSolidaria.Domain.Events;
using ConexaoSolidaria.Domain.Exceptions;
using ConexaoSolidaria.Worker.Data;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Prometheus;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ConexaoSolidaria.Worker.Workers;

public class DoacaoConsumerWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DoacaoConsumerWorker> _logger;
    private readonly IMongoCollection<DoacaoRegistro> _mongoCollection;

    private IConnection? _connection;
    private IModel? _channel;

    private const string ExchangeName = "conexao.solidaria.events";
    private const string QueueName = "doacoes.recebidas";
    private const string RoutingKey = "doacao.recebida";

    private static readonly Counter DoacoesProcessadasCounter = Metrics.CreateCounter(
        "conexao_solidaria_doacoes_processadas_total",
        "Total de doações processadas pelo Worker.",
        new CounterConfiguration { LabelNames = new[] { "status" } });

    private static readonly Counter ValorArrecadadoCounter = Metrics.CreateCounter(
        "conexao_solidaria_valor_arrecadado_reais_total",
        "Valor total em reais processado pelo Worker.");

    public DoacaoConsumerWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<DoacaoConsumerWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;

        var mongoConn = configuration.GetConnectionString("MongoDb") ?? "mongodb://localhost:27017";
        var mongoDbName = configuration["MongoDb:Database"] ?? "conexao_solidaria";
        var mongoClient = new MongoClient(mongoConn);
        _mongoCollection = mongoClient.GetDatabase(mongoDbName).GetCollection<DoacaoRegistro>("doacoes");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                ConectarRabbitMq();
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ ainda indisponível. Tentando reconectar em 5 segundos...");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        if (_channel is null || stoppingToken.IsCancellationRequested)
            return;

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, ea) =>
        {
            try
            {
                var payload = Encoding.UTF8.GetString(ea.Body.ToArray());
                var evento = JsonSerializer.Deserialize<DoacaoRecebidaEvent>(payload);

                if (evento is null)
                {
                    _logger.LogWarning("Mensagem inválida recebida na fila {Queue}.", QueueName);
                    _channel.BasicAck(ea.DeliveryTag, false);
                    return;
                }

                await ProcessarEventoAsync(evento, stoppingToken);
                _channel.BasicAck(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro inesperado ao processar mensagem da fila {Queue}. Reenfileirando...", QueueName);
                _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);
        _channel.BasicConsume(queue: QueueName, autoAck: false, consumer: consumer);

        _logger.LogInformation("Worker conectado ao RabbitMQ e escutando a fila '{Queue}'.", QueueName);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private void ConectarRabbitMq()
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMq:Host"] ?? "localhost",
            Port = int.TryParse(_configuration["RabbitMq:Port"], out var port) ? port : 5672,
            UserName = _configuration["RabbitMq:Username"] ?? "guest",
            Password = _configuration["RabbitMq:Password"] ?? "guest",
            DispatchConsumersAsync = true,
            AutomaticRecoveryEnabled = true
        };

        _connection = factory.CreateConnection("ConexaoSolidaria.Worker");
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
        _channel.QueueDeclare(QueueName, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(QueueName, ExchangeName, RoutingKey);
    }

    private async Task ProcessarEventoAsync(DoacaoRecebidaEvent evento, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkerDbContext>();

        var campanha = await db.Campanhas.FirstOrDefaultAsync(c => c.Id == evento.IdCampanha, ct);

        var registro = new DoacaoRegistro
        {
            Id = evento.IdDoacao.ToString(),
            IdCampanha = evento.IdCampanha.ToString(),
            TituloCampanha = campanha?.Titulo ?? "Desconhecida",
            IdDoador = evento.IdDoador.ToString(),
            NomeDoador = evento.NomeDoador,
            ValorDoacao = evento.ValorDoacao,
            OcorridoEm = evento.OcorridoEm,
            ProcessadoEm = DateTime.UtcNow
        };

        if (campanha is null)
        {
            registro.StatusProcessamento = "Rejeitada";
            registro.MotivoRejeicao = "Campanha não encontrada.";
            await _mongoCollection.InsertOneAsync(registro, cancellationToken: ct);
            DoacoesProcessadasCounter.WithLabels("rejeitada").Inc();
            _logger.LogWarning("Doação {IdDoacao} rejeitada: campanha {IdCampanha} não encontrada.", evento.IdDoacao, evento.IdCampanha);
            return;
        }

        try
        {
            campanha.AplicarDoacaoProcessada(evento.ValorDoacao);
            await db.SaveChangesAsync(ct);

            registro.StatusProcessamento = "Processada";
            await _mongoCollection.InsertOneAsync(registro, cancellationToken: ct);

            DoacoesProcessadasCounter.WithLabels("processada").Inc();
            ValorArrecadadoCounter.Inc((double)evento.ValorDoacao);

            _logger.LogInformation(
                "Doação {IdDoacao} processada com sucesso! Campanha '{Titulo}' atualizada para R$ {Total:N2}.",
                evento.IdDoacao, campanha.Titulo, campanha.ValorTotalArrecadado);
        }
        catch (DomainException ex)
        {
            registro.StatusProcessamento = "Rejeitada";
            registro.MotivoRejeicao = ex.Message;
            await _mongoCollection.InsertOneAsync(registro, cancellationToken: ct);
            DoacoesProcessadasCounter.WithLabels("rejeitada").Inc();
            _logger.LogWarning("Doação {IdDoacao} rejeitada por regra de negócio: {Motivo}", evento.IdDoacao, ex.Message);
        }
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
