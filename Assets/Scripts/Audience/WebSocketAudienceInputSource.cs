using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace LiveStage.Audience
{
    /// WebSocketサーバーから、観客の入力を受け取る。
    /// IAudienceInputSource を実装しているので、擬似観客（Mock）と差し替えるだけで使える。
    public sealed class WebSocketAudienceInputSource : MonoBehaviour, IAudienceInputSource
    {
        [SerializeField] private string serverUrl = "ws://localhost:8080/?role=stage";
        // 1フレームで処理する入力の上限。大量に溜まっても、1フレームが長引かないようにする
        [SerializeField, Min(1)] private int maxEventsPerFrame = 2000;
        [SerializeField, Min(0.5f)] private float reconnectDelaySeconds = 2f;
        [SerializeField] private bool showDebugLabel = true;

        public event Action<AudienceEvent> OnEventReceived;

        // ★重要: 通信は、Unityのメインスレッドとは別のスレッドで動く。
        //   別スレッドからは、Unityの機能（GameObjectなど）を安全に触れない。
        //   そこで、受信した入力をこのキューに積み、Update（メインスレッド）で取り出して使う。
        //   ConcurrentQueue は、複数のスレッドから安全に出し入れできるキュー。
        private readonly ConcurrentQueue<AudienceEvent> _queue = new ConcurrentQueue<AudienceEvent>();

        private CancellationTokenSource _cts;
        private volatile bool _connected; // volatile: 別スレッドで書き換えられても、正しく読める

        private void Awake()
        {
            // ブラウザなど、ほかのウィンドウを触っている間も、Unityを動かし続ける
            Application.runInBackground = true;
        }

        private void OnEnable() => Connect();
        private void OnDisable() => Disconnect();

        public void Connect()
        {
            if (_cts != null) return; // すでに接続処理中

            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            // ★重要: Task.Run で、別スレッドで通信を始める。
            //   Unityのメインスレッドの設定を引き継がず、通信がゲームの描画を止めない。
            //   URLなどは、あらかじめコピーして渡す（別スレッドでInspectorの値を直接読まないため）。
            string url = serverUrl;
            float retryDelay = reconnectDelaySeconds;
            Task.Run(() => RunAsync(url, retryDelay, token));
        }

        public void Disconnect()
        {
            if (_cts == null) return;

            _cts.Cancel(); // 通信の処理に「やめて」と伝える
            _cts = null;
            _connected = false;

            // 溜まっていた入力は捨てる
            while (_queue.TryDequeue(out _)) { }
        }

        private void Update()
        {
            // メインスレッドで、キューから取り出して、演出側へ渡す
            int processed = 0;
            while (processed < maxEventsPerFrame && _queue.TryDequeue(out AudienceEvent e))
            {
                OnEventReceived?.Invoke(e);
                processed++;
            }
        }

        /// 接続して、受信し続ける。切れたら、少し待って再接続する。（別スレッドで動く）
        private async Task RunAsync(string url, float retryDelay, CancellationToken token)
        {
            byte[] buffer = new byte[256]; // 受信用の入れ物。使い回す
            bool loggedFailure = false;

            while (!token.IsCancellationRequested)
            {
                using (ClientWebSocket socket = new ClientWebSocket())
                {
                    try
                    {
                        await socket.ConnectAsync(new Uri(url), token);
                        _connected = true;
                        loggedFailure = false;

                        while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
                        {
                            WebSocketReceiveResult result =
                                await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);

                            if (result.MessageType == WebSocketMessageType.Close) break;

                            // 1件のメッセージが、バッファに収まった場合だけ処理する
                            if (result.MessageType == WebSocketMessageType.Text
                                && result.EndOfMessage
                                && TryParse(buffer, result.Count, out AudienceEvent e))
                            {
                                _queue.Enqueue(e);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // 終了のための中断なら、正常なので何も出さない。
                        // 接続できないときのメッセージは、1回だけ出す（Consoleが埋まらないように）。
                        if (!token.IsCancellationRequested && !loggedFailure)
                        {
                            Debug.LogWarning($"WebSocket: 接続できません。サーバーは起動していますか？ ({ex.Message})");
                            loggedFailure = true;
                        }
                    }
                    finally
                    {
                        _connected = false;
                    }
                }

                if (token.IsCancellationRequested) break;

                // 切れたら、少し待ってから再接続する
                try { await Task.Delay(TimeSpan.FromSeconds(retryDelay), token); }
                catch (OperationCanceledException) { }
            }
        }

        /// "1 350 0" のような文字列（バイト列）を、AudienceEvent に変換する。
        /// ★重要: string に変換せず、バイト列を直接読む。受信のたびに文字列が作られて、
        ///   GC Alloc が増えるのを避けるため。
        private static bool TryParse(byte[] buffer, int count, out AudienceEvent e)
        {
            e = default;
            int index = 0;

            if (!ReadInt(buffer, count, ref index, out int type)) return false;
            if (!ReadInt(buffer, count, ref index, out int id)) return false;
            if (!ReadInt(buffer, count, ref index, out int value)) return false;

            // 想定外の種類は捨てる
            if (type < 0 || type > (int)AudienceEventType.Clap) return false;

            e = new AudienceEvent((AudienceEventType)type, id, value);
            return true;
        }

        /// 空白で区切られた数字を、1つ読む。index を、読んだ分だけ進める。
        private static bool ReadInt(byte[] buffer, int count, ref int index, out int result)
        {
            result = 0;

            // 区切りの空白を読み飛ばす
            while (index < count && buffer[index] == (byte)' ') index++;

            int start = index;
            while (index < count && buffer[index] >= (byte)'0' && buffer[index] <= (byte)'9')
            {
                result = result * 10 + (buffer[index] - (byte)'0');
                index++;
                if (result > 100_000_000) return false; // 大きすぎる数は、不正な入力として捨てる
            }

            return index > start; // 数字が1文字以上あれば成功
        }

        // 通信状態を、画面の左上に出す。確認用。
        private void OnGUI()
        {
            if (!showDebugLabel) return;

            GUI.color = _connected ? Color.green : Color.yellow;
            GUI.Label(new Rect(20f, 70f, 300f, 20f),
                      _connected ? "Network: Connected" : "Network: Connecting...");
            GUI.color = Color.white;
        }
    }
}