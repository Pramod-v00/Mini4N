using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace MinigamePlatform.Networking
{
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
                // SockJS / Spring STOMP can require subprotocols if configured, but default is fine.
                
                Debug.Log($"[UnityWebSocketConnection] Connecting to {uri}...");
                await socket.ConnectAsync(new Uri(uri), cancellationToken);
                
                Debug.Log("[UnityWebSocketConnection] Connected successfully.");
                OnConnected?.Invoke();

                receiveLoopCts = new CancellationTokenSource();
                _ = Task.Run(() => ReceiveLoop(receiveLoopCts.Token));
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
            ClientWebSocket currentSocket;
            lock (lockObj)
            {
                currentSocket = socket;
            }

            if (currentSocket == null || currentSocket.State != WebSocketState.Open)
            {
                throw new InvalidOperationException("WebSocket is not connected.");
            }

            byte[] bytes = Encoding.UTF8.GetBytes(message);
            await currentSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellationToken);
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

            if (cts != null)
            {
                cts.Cancel();
                cts.Dispose();
            }

            if (currentSocket != null)
            {
                try
                {
                    if (currentSocket.State == WebSocketState.Open || currentSocket.State == WebSocketState.CloseReceived)
                    {
                        await currentSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Close requested", cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[UnityWebSocketConnection] Error closing socket: {ex.Message}");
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
            byte[] buffer = new byte[4096];
            using (var ms = new MemoryStream())
            {
                try
                {
                    while (!cancellationToken.IsCancellationRequested)
                    {
                        WebSocketReceiveResult result;
                        do
                        {
                            result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                            
                            if (result.MessageType == WebSocketMessageType.Close)
                            {
                                Debug.Log("[UnityWebSocketConnection] Close frame received from server.");
                                await CloseAsync(CancellationToken.None);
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
                    // Clean cancellation
                }
                catch (Exception ex)
                {
                    if (!cancellationToken.IsCancellationRequested)
                    {
                        Debug.LogError($"[UnityWebSocketConnection] Error in receive loop: {ex.Message}");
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
        }
    }
}
