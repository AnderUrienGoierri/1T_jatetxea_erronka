using System.Collections.Concurrent;
using System.Threading.Channels;

namespace Jatetxea.Api.Services;

/// <summary>
/// Server-Sent Events (SSE) hub sinplea bezeroei (Barra BDS, Sukaldea KDS...)
/// eskaera/mahai aldaketak denbora errealean jakinarazteko, 10s polling saihestuz.
/// </summary>
public sealed class SseEventHub
{
    private readonly ConcurrentDictionary<Guid, Channel<string>> _clients = new();

    public (Guid Id, ChannelReader<string> Reader) Subscribe()
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateBounded<string>(new BoundedChannelOptions(32)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });
        _clients[id] = channel;
        return (id, channel.Reader);
    }

    public void Unsubscribe(Guid id)
    {
        if (_clients.TryRemove(id, out var ch))
        {
            ch.Writer.TryComplete();
        }
    }

    public void Broadcast(string eventName)
    {
        foreach (var ch in _clients.Values)
        {
            ch.Writer.TryWrite(eventName);
        }
    }
}
