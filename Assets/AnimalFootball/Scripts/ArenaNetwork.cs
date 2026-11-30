using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
#endif

namespace AnimalFootball
{
    [Serializable] public class AccountProfile { public string id, username, name; public int coins, played, wins; public string[] unlocked; }
    [Serializable] public class ApiResult { public AccountProfile user; public string error, code, receipt; public int amount, seconds; }
    [Serializable] public class NetworkEnvelope
    {
        public string type, id, code, message, reason;
        public int side, winner, coins;
        public int[] score;
        public string[] animals;
        public MatchState state;
    }
    [Serializable] class LoginBody { public string username, password, name; }
    [Serializable] class AnimalBody { public string animal; }
    [Serializable] class DemoBody { public string kind, receipt; }
    [Serializable] class EventBody { public string type, value; }
    [Serializable] class InputMessage { public string type = "input", action; public float x, y; public V2 aim; }

    /// <summary>Uses the existing authoritative backend. No client-side coin minting.</summary>
    public sealed class ArenaNetwork : MonoBehaviour
    {
        [Tooltip("Editor: start web/server/local.mjs. Web builds should be served on the same origin as /api and /ws.")]
        public string serverOrigin = "http://127.0.0.1:8787";
        public AccountProfile Profile { get; private set; }
        public event Action<NetworkEnvelope> Received;
        public event Action<string> Failed;
        string cookie;
        bool intentionalClose;
        readonly ConcurrentQueue<string> incoming = new ConcurrentQueue<string>();
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void AF_Connect(string url, string receiver);
        [DllImport("__Internal")] static extern void AF_Send(string data);
        [DllImport("__Internal")] static extern void AF_Close();
#else
        ClientWebSocket socket;
        CancellationTokenSource cancellation;
        readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
#endif
        void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out var uri)) serverOrigin = uri.GetLeftPart(UriPartial.Authority);
#endif
        }
        void Update()
        {
            while (incoming.TryDequeue(out string raw))
            {
                try
                {
                    var message = JsonUtility.FromJson<NetworkEnvelope>(raw);
                    if (message.type == "prepare") Send("{\"type\":\"ready\"}");
                    if (message.type == "error") Failed?.Invoke(message.message);
                    else if (message.type == "closed") { if (!intentionalClose) Failed?.Invoke("연결이 끊겼어요. 같은 코드로 다시 입장하면 12초 안에 복귀할 수 있어요."); }
                    else Received?.Invoke(message);
                }
                catch (Exception e) { Debug.LogWarning("Invalid game message: " + e.Message); }
            }
        }
        public void Login(string username, string password, bool register, Action<ApiResult> done)
        {
            StartCoroutine(Request(register ? "/auth/register" : "/auth/login", JsonUtility.ToJson(new LoginBody { username = username, password = password, name = username }), done));
        }
        public void Refresh(Action<ApiResult> done) { StartCoroutine(Request("/me", null, done)); }
        public void Logout(Action<ApiResult> done) { StartCoroutine(Request("/auth/logout", "{}", result => { if (result.error == null) { Profile = null; cookie = null; } done?.Invoke(result); })); }
        public void CreateRoom(Action<ApiResult> done) { StartCoroutine(Request("/room", "{}", done)); }
        public void Unlock(string animal, Action<ApiResult> done) { StartCoroutine(Request("/unlock", JsonUtility.ToJson(new AnimalBody { animal = animal }), done)); }
        public void StartDemo(string kind, Action<ApiResult> done) { StartCoroutine(Request("/demo/start", JsonUtility.ToJson(new DemoBody { kind = kind }), done)); }
        public void CompleteDemo(string receipt, Action<ApiResult> done) { StartCoroutine(Request("/demo/complete", JsonUtility.ToJson(new DemoBody { receipt = receipt }), done)); }
        public void Track(string type, string value) { if (Profile != null) StartCoroutine(Request("/events", JsonUtility.ToJson(new EventBody { type = type, value = value }), null)); }
        IEnumerator Request(string path, string body, Action<ApiResult> done)
        {
            using var request = new UnityWebRequest(serverOrigin.TrimEnd('/') + "/api" + path, body == null ? "GET" : "POST");
            request.downloadHandler = new DownloadHandlerBuffer(); request.timeout = 12;
            if (body != null) { request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)); request.SetRequestHeader("Content-Type", "application/json"); }
#if !UNITY_WEBGL || UNITY_EDITOR
            if (!string.IsNullOrEmpty(cookie)) request.SetRequestHeader("Cookie", cookie);
#endif
            UnityWebRequestAsyncOperation operation;
            try { operation = request.SendWebRequest(); }
            catch (Exception)
            {
                done?.Invoke(new ApiResult { error = "연결을 시작할 수 없어요. HTTPS 주소 또는 로컬 테스트 빌드를 사용해주세요." });
                yield break;
            }
            yield return operation;
            ApiResult result;
            try { result = JsonUtility.FromJson<ApiResult>(request.downloadHandler.text) ?? new ApiResult(); }
            catch { result = new ApiResult(); }
            if (request.result != UnityWebRequest.Result.Success && string.IsNullOrEmpty(result.error)) result.error = "서버에 연결할 수 없어요. web 서버 실행과 주소를 확인해주세요.";
            // JsonUtility may construct an empty nested user for responses such as {ok:true}.
            // Only a complete authenticated profile may replace the current account.
            if (result.user != null && !string.IsNullOrEmpty(result.user.id) && result.user.unlocked != null)
                Profile = result.user;
#if !UNITY_WEBGL || UNITY_EDITOR
            var header = request.GetResponseHeader("Set-Cookie"); if (!string.IsNullOrEmpty(header)) cookie = header.Split(';')[0];
#endif
            done?.Invoke(result);
        }
        public void Connect(string code, AnimalKind animal)
        {
            Disconnect(); intentionalClose = false;
            string url = serverOrigin.Replace("https://", "wss://").Replace("http://", "ws://").TrimEnd('/') + "/ws/" + code.Trim().ToUpperInvariant() + "?animal=" + AnimalInfo.Ids[(int)animal];
#if UNITY_WEBGL && !UNITY_EDITOR
            AF_Connect(url, gameObject.name);
#else
            cancellation = new CancellationTokenSource(); socket = new ClientWebSocket();
            if (!string.IsNullOrEmpty(cookie)) socket.Options.SetRequestHeader("Cookie", cookie);
            _ = ReceiveLoop(socket, url, cancellation.Token);
#endif
        }
#if !UNITY_WEBGL || UNITY_EDITOR
        async Task ReceiveLoop(ClientWebSocket connection, string url, CancellationToken token)
        {
            try
            {
                await connection.ConnectAsync(new Uri(url), token);
                var bytes = new byte[32768]; var text = new StringBuilder();
                while (connection.State == WebSocketState.Open && !token.IsCancellationRequested)
                {
                    var message = await connection.ReceiveAsync(new ArraySegment<byte>(bytes), token);
                    if (message.MessageType == WebSocketMessageType.Close) break;
                    text.Append(Encoding.UTF8.GetString(bytes, 0, message.Count));
                    if (message.EndOfMessage) { incoming.Enqueue(text.ToString()); text.Clear(); }
                }
                if (!token.IsCancellationRequested) incoming.Enqueue("{\"type\":\"closed\"}");
            }
            catch (Exception e) { if (!token.IsCancellationRequested) incoming.Enqueue(JsonUtility.ToJson(new NetworkEnvelope { type = "error", message = "대전 연결 실패: " + e.Message })); }
        }
        async Task SendAsync(string text)
        {
            if (socket == null || socket.State != WebSocketState.Open) return;
            await sendLock.WaitAsync();
            try { if (socket?.State == WebSocketState.Open) await socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(text)), WebSocketMessageType.Text, true, cancellation.Token); }
            catch (Exception) { }
            finally { sendLock.Release(); }
        }
#endif
        public void Input(Vector2 move, V2 aim, string action = null) { Send(JsonUtility.ToJson(new InputMessage { x = move.x, y = move.y, aim = aim, action = action })); }
        void Send(string text)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            AF_Send(text);
#else
            _ = SendAsync(text);
#endif
        }
        // These entrypoints are called by the browser WebSocket bridge.
        public void OnSocketData(string data) { incoming.Enqueue(data); }
        public void Disconnect()
        {
            intentionalClose = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            AF_Close();
#else
            cancellation?.Cancel(); socket?.Abort(); socket?.Dispose(); socket = null; cancellation?.Dispose(); cancellation = null;
#endif
            while (incoming.TryDequeue(out _)) { }
        }
        void OnDestroy() { Disconnect(); }
    }
}
