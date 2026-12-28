using System.Text;
using System.Text.Json;
using ConexaoSolidaria.Domain.Events;
using Prometheus;
using RabbitMQ.Client;

namespace ConexaoSolidaria.Api.Services;

public interface IRabbitMqPublisher
{
    void PublicarDoacao(DoacaoRecebidaEvent evento);
}

public class RabbitMqPublisher : IRabbitMqPublisher, IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<RabbitMqPublisher> _logger;
    private readonly object _lock = new();
    private IConnection? _connection;
    private IModel? _channel;

    public const string ExchangeName = "conexao.solidaria.events";
    public const string QueueName = "doacoes.recebidas";
    public const string RoutingKey = "doacao.recebida";

    private static readonly Counter DoacoesPublicadasCounter = Metrics.CreateCounter(
        "conexao_solidaria_doacoes_publicadas_total",
        "Total de eventos DoacaoRecebidaEvent publicados na fila RabbitMQ.");

    public RabbitMqPublisher(IConfiguration configuration, ILogger<RabbitMqPublisher> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    private void EnsureConnected()
    {
        if (_connection is { IsOpen: true } && _channel is { IsOpen: true })
            return;

        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMq:Host"] ?? "localhost",
            Port = int.TryParse(_configuration["RabbitMq:Port"], out var port) ? port : 5672,
            UserName = _configuration["RabbitMq:Username"] ?? "guest",
            Password = _configuration["RabbitMq:Password"] ?? "guest",
            AutomaticRecoveryEnabled = true
        };

        _connection = factory.CreateConnection("ConexaoSolidaria.Api");
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
        _channel.QueueDeclare(QueueName, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(QueueName, ExchangeName, RoutingKey);
    }

    public void PublicarDoacao(DoacaoRecebidaEvent evento)
    {
        lock (_lock)
        {
            EnsureConnected();

            var json = JsonSerializer.Serialize(evento);
            var body = Encoding.UTF8.GetBytes(json);

            var props = _channel!.CreateBasicProperties();
            props.Persistent = true;
            props.ContentType = "application/json";
            props.MessageId = evento.IdDoacao.ToString();

            _channel.BasicPublish(
                exchange: ExchangeName,
                routingKey: RoutingKey,
                basicProperties: props,
                body: body);

            DoacoesPublicadasCounter.Inc();

            _logger.LogInformation(
                "Evento DoacaoRecebidaEvent publicado no RabbitMQ. IdDoacao={IdDoacao}, IdCampanha={IdCampanha}, Valor={Valor}",
                evento.IdDoacao, evento.IdCampanha, evento.ValorDoacao);
        }
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}
