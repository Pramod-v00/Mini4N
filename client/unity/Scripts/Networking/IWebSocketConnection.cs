using System;
using System.Threading;
using System.Threading.Tasks;

namespace MinigamePlatform.Networking
{
    public interface IWebSocketConnection
    {
        event Action OnConnected;
        event Action OnDisconnected;
        event Action<string> OnMessageReceived;
        event Action<Exception> OnErrorOccurred;

        bool IsConnected { get; }

        Task ConnectAsync(string uri, CancellationToken cancellationToken);
        Task SendAsync(string message, CancellationToken cancellationToken);
        Task CloseAsync(CancellationToken cancellationToken);
    }
}
