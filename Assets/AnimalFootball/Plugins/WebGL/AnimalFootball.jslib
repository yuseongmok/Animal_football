mergeInto(LibraryManager.library, {
  AF_Vibrate: function (milliseconds) {
    try { if (typeof navigator.vibrate === 'function') navigator.vibrate(milliseconds); } catch (_) { }
  },
  AF_Connect: function (url, receiver) {
    if (Module.afSocket) Module.afSocket.close();
    var name = UTF8ToString(receiver);
    var ws = new WebSocket(UTF8ToString(url));
    Module.afSocket = ws;
    ws.onmessage = function (event) { SendMessage(name, 'OnSocketData', event.data); };
    ws.onerror = function () { SendMessage(name, 'OnSocketData', JSON.stringify({type:'error',message:'대전 서버에 연결할 수 없어요.'})); };
    ws.onclose = function () { if (Module.afSocket === ws) SendMessage(name, 'OnSocketData', '{"type":"closed"}'); };
  },
  AF_Send: function (data) {
    if (Module.afSocket && Module.afSocket.readyState === WebSocket.OPEN) Module.afSocket.send(UTF8ToString(data));
  },
  AF_Close: function () {
    if (Module.afSocket) { var ws = Module.afSocket; Module.afSocket = null; ws.close(); }
  }
});
