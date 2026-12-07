using System.Threading.Channels;
using Carburo.Shared.Contracts;

namespace Carburo.Shared.Logging;

/// <summary>
/// Cola en memoria entre los loggers (productores, síncronos y baratos) y
/// <see cref="RemoteLogShipper"/> (consumidor en segundo plano). Así una petición
/// nunca espera ni falla porque el servicio de logs esté caído o lento.
/// </summary>
public sealed class RemoteLogQueue
{
    private readonly Channel<LogEntryDto> _channel;

    public RemoteLogQueue(int capacity)
    {
        _channel = Channel.CreateBounded<LogEntryDto>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public bool TryEnqueue(LogEntryDto entry) => _channel.Writer.TryWrite(entry);

    internal ChannelReader<LogEntryDto> Reader => _channel.Reader;
}
