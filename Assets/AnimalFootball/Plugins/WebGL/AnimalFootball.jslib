mergeInto(LibraryManager.library, {
  AF_Vibrate: function (milliseconds) {
    try { if (typeof navigator.vibrate === 'function') navigator.vibrate(milliseconds); } catch (_) { }
  },
  AF_Connect: function (url, receiver) {
    if (Module.afPingTimer) clearInterval(Module.afPingTimer);
    if (Module.afSocket) Module.afSocket.close();
    var name = UTF8ToString(receiver);
    var ws = new WebSocket(UTF8ToString(url));
    Module.afSocket = ws;
    var stats = Module.afNetwork = {rtt:0, lastRtt:0, peakRtt:0, lastState:0, gap:0, peakGap:0, tickGap:0, bytes:0, started:performance.now(), pending:0};
    // Browser clock measures transport separately from the Unity Update queue.
    // It still includes browser event-loop stalls; debug long-task data exposes those.
    ws.onmessage = function (event) {
      if (Module.afSocket !== ws) return;
      var now = performance.now(), message;
      try { message = JSON.parse(event.data); } catch (_) { return; }
      stats.bytes += event.data.length;
      if (message.type === 'pong' && message.at === stats.pending) {
        stats.lastRtt = now - message.at; stats.peakRtt = Math.max(stats.peakRtt, stats.lastRtt);
        stats.rtt = stats.rtt ? stats.rtt * .7 + stats.lastRtt * .3 : stats.lastRtt; return;
      }
      if (message.type === 'state' || message.type === 'start') {
        stats.gap = stats.lastState ? now - stats.lastState : 0;
        stats.peakGap = Math.max(stats.peakGap, stats.gap); stats.lastState = now;
        stats.tickGap = message.tickGapMs || 0;
      }
      SendMessage(name, 'OnSocketData', event.data);
    };
    Module.afPingTimer = setInterval(function () {
      if (Module.afSocket === ws && ws.readyState === WebSocket.OPEN) {
        stats.pending = performance.now(); ws.send(JSON.stringify({type:'ping',at:stats.pending}));
      }
    }, 1000);
    window.afNetworkDiagnostics = function () {
      return {rtt:Math.round(stats.rtt), lastRtt:Math.round(stats.lastRtt), peakRtt:Math.round(stats.peakRtt),
        stateAge:stats.lastState?Math.round(performance.now()-stats.lastState):0,
        stateGap:Math.round(stats.gap), peakStateGap:Math.round(stats.peakGap), serverTickGap:stats.tickGap,
        sendQueue:ws.bufferedAmount, kibPerSecond:Math.round(stats.bytes/Math.max(1,(performance.now()-stats.started)/1000)/1024*10)/10};
    };
    ws.onerror = function () { if (Module.afSocket === ws) SendMessage(name, 'OnSocketData', JSON.stringify({type:'error',message:'대전 서버에 연결할 수 없어요.'})); };
    ws.onclose = function () { if (Module.afSocket === ws) { clearInterval(Module.afPingTimer); SendMessage(name, 'OnSocketData', '{"type":"closed"}'); } };
  },
  AF_NetworkMetric: function (metric) {
    var s = Module.afNetwork;
    if (!s) return 0;
    return metric === 0 ? s.rtt : metric === 1 ? (s.lastState ? (performance.now()-s.lastState)/1000 : 0) : s.gap;
  },
  AF_Send: function (data) {
    if (Module.afSocket && Module.afSocket.readyState === WebSocket.OPEN) Module.afSocket.send(UTF8ToString(data));
  },
  AF_Close: function () {
    if (Module.afPingTimer) { clearInterval(Module.afPingTimer); Module.afPingTimer = null; }
    if (Module.afSocket) { var ws = Module.afSocket; Module.afSocket = null; ws.close(); }
  }
});
