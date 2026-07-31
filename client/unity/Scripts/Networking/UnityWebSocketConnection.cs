using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace MinigamePlatform.Networking
{
    /// <summary>
    /// Concrete IWebSocketConnection implementation using .NET ClientWebSocket.
    /// Connects directly to the Spring /ws/websocket endpoint (bypassing SockJS framing).
    ///
    /// Thread Safety:
    ///   - ConnectAsync / CloseAsync are guarded by lockObj + isConnecting flag.
    ///   - SendAsync is serialized by sendSemaphore (ClientWebSocket requires single concurrent send).
    ///   - ReceiveLoop runs on a background Task; all events are raised from that thread.
    ///     Higher-level consumers must dispatch to the Unity main thread where needed.
    /// </summary>
    public class UnityWebSocketConnection : IWebSocketConnection, IDisposable
    {
        public event Action OnConnected;
        public event Action OnDisconnected;
        public event Action<string> OnMessageReceived;
        public event Action<Exception> OnErrorOccurred;

        private ClientWebSocket socket;
        private CancellationTokenSource receiveLoopCts;

        private readonly object lockObj = new object();
        private bool isConnecting = false;

        /// <summary>
        /// ClientWebSocket.SendAsync must NOT be called concurrently.
        /// This semaphore serializes all sends.
        /// </summary>
        private readonly SemaphoreSlim sendSemaphore = new SemaphoreSlim(1, 1);

        /// <summary>
        /// Receive buffer. Large payloads (e.g. RoomStateSync with many players)
        /// can easily exceed 4KB. 16KB handles typical game payloads without fragmentation.
        /// </summary>
        private const int ReceiveBufferSize = 16384;

        public bool IsConnected
        {
            get
            {
                lock (lockObj)
                {
                    return socket != null && socket.State == WebSocketState.Open;
                }
            }
        }

        public async Task ConnectAsync(string uri, CancellationToken cancellationToken)
        {
            lock (lockObj)
            {
                if (isConnecting || IsConnected) return;
                isConnecting = true;
            }

            try
            {
                DisposeSocket();

                socket = new ClientWebSocket();
                Debug.Log($"[UnityWebSocketConnection] Connecting to {uri}...");
                await socket.ConnectAsync(new Uri(uri), cancellationToken);
                Debug.Log("[UnityWebSocketConnection] TCP/WebSocket handshake complete.");

                receiveLoopCts = new CancellationTokenSource();
                _ = Task.Run(() => ReceiveLoop(receiveLoopCts.Token));

                // Invoke after starting receive loop so STOMP CONNECT can be sent
                OnConnected?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UnityWebSocketConnection] Connection failed: {ex.Message}");
                OnErrorOccurred?.Invoke(ex);
                throw;
            }
            finally
            {
                lock (lockObj)
                {
                    isConnecting = false;
                }
            }
        }

        public async Task SendAsync(string message, CancellationToken cancellationToken)
        {
            // Capture socket reference under lock; don't hold lock during I/O
            ClientWebSocket currentSocket;
            lock (lockObj)
            {
                currentSocket = socket;
            }

            if (currentSocket == null || currentSocket.State != WebSocketState.Open)
            {
                throw new InvalidOperationException("WebSocket is not in Open state.");
            }

            // Serialize sends — ClientWebSocket does not support concurrent SendAsync calls
            await sendSemaphore.WaitAsync(cancellationToken);
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(message);
                await currentSocket.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    endOfMessage: true,
                    cancellationToken: cancellationToken);
            }
            finally
            {
                sendSemaphore.Release();
            }
        }

        public async Task CloseAsync(CancellationToken cancellationToken)
        {
            CancellationTokenSource cts;
            ClientWebSocket currentSocket;

            lock (lockObj)
            {
                cts = receiveLoopCts;
                receiveLoopCts = null;
                currentSocket = socket;
                socket = null;
            }

            // Cancel receive loop first
            if (cts != null)
            {
                cts.Cancel();
                cts.Dispose();
            }

            if (currentSocket != null)
            {
                try
                {
                    if (currentSocket.State == WebSocketState.Open ||
                        currentSocket.State == WebSocketState.CloseReceived)
                    {
                        await currentSocket.CloseAsync(
                            WebSocketCloseStatus.NormalClosure,
                            "Close requested",
                            cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[UnityWebSocketConnection] Error during graceful close: {ex.Message}");
                }
                finally
                {
                    currentSocket.Dispose();
                }
            }

            OnDisconnected?.Invoke();
        }

        private async Task ReceiveLoop(CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[ReceiveBufferSize];

            using (var ms = new MemoryStream())
            {
                try
                {
                    while (!cancellationToken.IsCancellationRequested)
                    {
                        ClientWebSocket currentSocket;
                        lock (lockObj)
                        {
                            currentSocket = socket;
                        }

                        if (currentSocket == null || currentSocket.State != WebSocketState.Open)
                        {
                            break;
                        }

                        WebSocketReceiveResult result;
                        do
                        {
                            result = await currentSocket.ReceiveAsync(
                                new ArraySegment<byte>(buffer),
                                cancellationToken);

                            if (result.MessageType == WebSocketMessageType.Close)
                            {
                                Debug.Log("[UnityWebSocketConnection] Close frame received from server.");
                                _ = CloseAsync(CancellationToken.None);
                                return;
                            }

                            ms.Write(buffer, 0, result.Count);
                        }
                        while (!result.EndOfMessage);

                        string message = Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
                        ms.Position = 0;
                        ms.SetLength(0);

                        OnMessageReceived?.Invoke(message);
                    }
                }
                catch (OperationCanceledException)
                {
                    // Expected on CloseAsync / application shutdown — clean exit
                }
                catch (WebSocketException ex) when (cancellationToken.IsCancellationRequested)
                {
                    // Socket closed during a pending receive; ignore if cancellation requested
                    Debug.Log($"[UnityWebSocketConnection] Socket closed during receive: {ex.Message}");
                }
                catch (Exception ex)
                {
                    if (!cancellationToken.IsCancellationRequested)
                    {
                        Debug.LogError($"[UnityWebSocketConnection] Receive loop error: {ex.Message}");
                        OnErrorOccurred?.Invoke(ex);
                        _ = CloseAsync(CancellationToken.None);
                    }
                }
            }
        }

        private void DisposeSocket()
        {
            lock (lockObj)
            {
                if (receiveLoopCts != null)
                {
                    receiveLoopCts.Cancel();
                    receiveLoopCts.Dispose();
                    receiveLoopCts = null;
                }
                if (socket != null)
                {
                    socket.Dispose();
                    socket = null;
                }
            }
        }

        public void Dispose()
        {
            DisposeSocket();
            sendSemaphore?.Dispose();
        }
    }
}
