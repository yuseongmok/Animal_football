var __defProp = Object.defineProperty;
var __name = (target, value) => __defProp(target, "name", { value, configurable: true });

// server/worker.mjs
import { DurableObject } from "cloudflare:workers";

// server/payments.mjs
var PRODUCTS = [
  { id: "coin_300", title: "\uCF54\uC778 300\uAC1C", price: "1,200\uC6D0", coins: 300, consumable: true, description: "\uB3D9\uBB3C \uBF51\uAE30 1\uD68C\uC5D0 \uC0AC\uC6A9\uD560 \uC218 \uC788\uC5B4\uC694" },
  { id: "club_supporter", title: "\uAD6C\uB2E8 \uC11C\uD3EC\uD130 \uD329", price: "3,300\uC6D0", coins: 0, consumable: false, description: "\uAE08\uC0C9 \uB85C\uBE44 \uC774\uB984\uD45C \xB7 \uAD6C\uB2E8 \uC11C\uD3EC\uD130 \uBC30\uC9C0" }
];
var Payments = class {
  static {
    __name(this, "Payments");
  }
  constructor(store, firebase) {
    this.store = store;
    this.firebase = firebase;
  }
  async save(u) {
    await this.store.put("user:" + u.id, u);
  }
  async enqueue(uid) {
    const ids = await this.store.get("payment-queue") || [];
    if (!ids.includes(uid)) {
      ids.push(uid);
      await this.store.put("payment-queue", ids);
    }
  }
  async settle(u) {
    let budget = 2;
    for (const o of u.payments || []) {
      if (o.state !== "Pending" || o.readyAt > Date.now()) continue;
      if (budget-- <= 0) return;
      try {
        await this.firebase.record(u.id, o);
      } catch {
        return;
      }
      o.state = "Success";
      o.completedAt = Date.now();
      o.synced = false;
      u.coins += o.coins;
      if (o.productId === "club_supporter") u.supporter = true;
      await this.save(u);
    }
    for (const o of u.payments || []) {
      if (o.synced || o.state === "Pending") continue;
      if (budget-- <= 0) return;
      try {
        await this.firebase.record(u.id, o);
        o.synced = true;
        await this.save(u);
      } catch {
        return;
      }
    }
  }
  async retry() {
    const ids = await this.store.get("payment-queue") || [], keep = [];
    for (const [index, uid] of ids.entries()) {
      if (index >= 5) {
        keep.push(uid);
        continue;
      }
      const u = await this.store.get("user:" + uid);
      if (!u) continue;
      await this.settle(u);
      if ((u.payments || []).some((o) => !o.synced)) keep.push(uid);
    }
    await this.store.put("payment-queue", keep);
    return keep.length;
  }
  async route(u, path, body) {
    if (path === "/api/payments/catalog") {
      await this.settle(u);
      return { products: PRODUCTS, paymentReady: !!this.firebase?.configured, orders: u.payments || [] };
    }
    if (path === "/api/payments/status") {
      await this.settle(u);
      return { orders: u.payments || [], paymentReady: !!this.firebase?.configured };
    }
    if (path !== "/api/payments/buy") throw Error("\uC9C0\uC6D0\uD558\uC9C0 \uC54A\uB294 \uACB0\uC81C \uC694\uCCAD\uC774\uC5D0\uC694.");
    if (!/^[a-zA-Z0-9_-]{16,80}$/.test(body.requestId || "")) throw Error("\uAC70\uB798 \uBC88\uD638\uB97C \uD655\uC778\uD574\uC8FC\uC138\uC694.");
    const product = PRODUCTS.find((p) => p.id === body.productId);
    if (!product) throw Error("\uC5C6\uB294 \uC0C1\uD488\uC774\uC5D0\uC694.");
    u.payments ??= [];
    const previous = u.payments.find((o2) => o2.id === body.requestId);
    if (previous) {
      if (previous.productId !== product.id) throw Error("\uAC70\uB798 \uC0C1\uD488\uC774 \uB2EC\uB77C\uC694.");
      await this.settle(u);
      return { order: previous };
    }
    if (!product.consumable && u.supporter) return { order: { productId: product.id, state: "AlreadyOwned" } };
    if (u.payments.some((o2) => o2.state === "Pending")) throw Error("\uB300\uAE30 \uC911\uC778 \uACB0\uC81C\uB97C \uBA3C\uC800 \uD655\uC778\uD574\uC8FC\uC138\uC694.");
    if (!["Normal", "Cancelled", "Failed", "Pending"].includes(body.testMode)) throw Error("\uACB0\uC81C \uD14C\uC2A4\uD2B8 \uC0C1\uD0DC\uB97C \uD655\uC778\uD574\uC8FC\uC138\uC694.");
    if (u.payments.length >= 500) throw Error("\uBAA8\uC758 \uACB0\uC81C \uCCB4\uD5D8 \uD55C\uB3C4\uC5D0 \uB3C4\uB2EC\uD588\uC5B4\uC694.");
    const o = { id: body.requestId, productId: product.id, coins: product.coins, createdAt: Date.now(), readyAt: Date.now() + (body.testMode === "Pending" ? 5e3 : 0), state: body.testMode === "Cancelled" ? "Cancelled" : body.testMode === "Failed" ? "Failed" : "Pending", synced: false };
    await this.enqueue(u.id);
    u.payments.push(o);
    await this.save(u);
    await this.settle(u);
    return { order: o };
  }
};

// server/firebase-purchases.mjs
var encode = /* @__PURE__ */ __name((s) => btoa(typeof s === "string" ? s : String.fromCharCode(...new Uint8Array(s))).replace(/=/g, "").replace(/\+/g, "-").replace(/\//g, "_"), "encode");
var FirebasePurchases = class {
  static {
    __name(this, "FirebasePurchases");
  }
  constructor(env = {}, transport = fetch) {
    this.env = env;
    this.fetch = transport;
    this.cached = null;
  }
  get configured() {
    return !!(this.env.FIREBASE_DATABASE_URL && this.env.FIREBASE_SERVICE_ACCOUNT);
  }
  async accessToken() {
    if (this.cached?.until > Date.now() + 6e4) return this.cached.token;
    const account = JSON.parse(this.env.FIREBASE_SERVICE_ACCOUNT), now = Math.floor(Date.now() / 1e3);
    const header = encode(JSON.stringify({ alg: "RS256", typ: "JWT" }));
    const payload = encode(JSON.stringify({ iss: account.client_email, scope: "https://www.googleapis.com/auth/firebase.database https://www.googleapis.com/auth/userinfo.email", aud: "https://oauth2.googleapis.com/token", iat: now, exp: now + 3600 }));
    const pem = account.private_key.replace(/-----[^-]+-----|\s/g, "");
    const key = await crypto.subtle.importKey("pkcs8", Uint8Array.from(atob(pem), (c) => c.charCodeAt(0)), { name: "RSASSA-PKCS1-v1_5", hash: "SHA-256" }, false, ["sign"]);
    const input2 = header + "." + payload, signature = await crypto.subtle.sign("RSASSA-PKCS1-v1_5", key, new TextEncoder().encode(input2));
    const r = await this.fetch("https://oauth2.googleapis.com/token", { method: "POST", body: new URLSearchParams({ grant_type: "urn:ietf:params:oauth:grant-type:jwt-bearer", assertion: input2 + "." + encode(signature) }), signal: AbortSignal.timeout(3e3) });
    if (!r.ok) throw Error("Firebase authentication failed");
    const data = await r.json();
    if (!data.access_token) throw Error("Firebase token missing");
    this.cached = { token: data.access_token, until: Date.now() + data.expires_in * 1e3 };
    return this.cached.token;
  }
  async record(uid, order) {
    if (!this.configured) throw Error("Firebase is not configured");
    const url = new URL(this.env.FIREBASE_DATABASE_URL);
    if (url.protocol !== "https:" || !/(\.firebaseio\.com|\.firebasedatabase\.app)$/.test(url.hostname)) throw Error("Invalid Firebase database URL");
    url.pathname = "/purchases/" + encodeURIComponent(uid) + "/" + encodeURIComponent(order.id) + ".json";
    const token = await this.accessToken();
    const r = await this.fetch(url, { method: "PUT", headers: { Authorization: "Bearer " + token, "content-type": "application/json" }, body: JSON.stringify({ product: order.productId, transactionId: order.id, time: order.createdAt, mode: "simulation", state: order.state, coins: order.coins, entitlement: order.productId === "club_supporter" ? "club_supporter" : null }), signal: AbortSignal.timeout(3e3) });
    if (!r.ok) {
      if (r.status === 401) this.cached = null;
      throw Error("Firebase purchase write failed");
    }
  }
};

// shared/rudolph.mjs
var clamp = /* @__PURE__ */ __name((v, a, b) => Math.max(a, Math.min(b, v)), "clamp");
var enemy = /* @__PURE__ */ __name((g, p, q) => q.id !== p.id && !q.forfeited && !(g.mode === "teams" && p.side % 2 === q.side % 2), "enemy");
var free = /* @__PURE__ */ __name((q) => !q.ultGuard && !q.knockGuard && !q.grabbedBy && !q.carriedBy && !q.pulledBy && !q.rideBy, "free");
function castTree(g, p) {
  p.mode = "tree_cast";
  p.modeTime = 0.35;
  p.vx = p.vy = 0;
  g.trees.push({ id: ++g.eventId, owner: p.id, side: p.side, x: clamp(p.x + p.fx * 190, 145, 1255), y: clamp(p.y + p.fy * 190, 120, 640), fall: 0.5, life: 3.5 });
}
__name(castTree, "castTree");
function startSleigh(g, p) {
  p.mode = "sleigh";
  p.modeTime = 4;
  p.ultGuard = 4.1;
  p.sleighAngle = Math.atan2(p.fy, p.fx);
  p.hits = {};
  if (g.mode === "teams") {
    for (const q of g.players) if (q.id !== p.id && !q.forfeited && q.side % 2 === p.side % 2) {
      q.rideBy = p.id;
      q.mode = "sleigh_passenger";
      q.stun = q.tumble = q.lift = q.thrownTime = 0;
      q.grabbedBy = q.carriedBy = q.pulledBy = null;
      q.vx = q.vy = 0;
      q.ultGuard = 4.1;
      if (g.ball.held === q.id) {
        g.ball.held = null;
        g.ball.z = 0;
      }
    }
  }
}
__name(startSleigh, "startSleigh");
function releaseRiders(g) {
  for (const q of g.players) if (q.rideBy) {
    q.rideBy = null;
    q.mode = "";
    q.vx = q.vy = q.lift = 0;
    q.ultGuard = 0;
    q.knockGuard = 0.3;
  }
  for (const p of g.players) if (p.mode === "sleigh") {
    p.mode = "";
    p.modeTime = 0;
    p.ultGuard = 0;
  }
}
__name(releaseRiders, "releaseRiders");
function strike(g, p, x, y, r, stun2, key, effect2) {
  for (const q of [...g.players, g.ball]) {
    const ball = q === g.ball;
    if (ball ? q.held || q.flight || q.z > 0 : !enemy(g, p, q) || !free(q)) continue;
    let dx = q.x - x, dy = q.y - y, d = Math.hypot(dx, dy);
    if (d > r + (ball ? 28 : 24) || key && (p.hits[q.id || "ball"] || 0) > g.clock) continue;
    const nx = d > 0.01 ? dx / d : p.fx, ny = d > 0.01 ? dy / d : p.fy;
    q.vx = nx * (ball ? 1100 : 850);
    q.vy = ny * (ball ? 1100 : 850);
    if (!key) {
      q.x = clamp(x + nx * (ball ? 81 : 77), ball ? 108 : 104, ball ? 1292 : 1296);
      q.y = clamp(y + ny * (ball ? 81 : 77), ball ? 83 : 79, ball ? 677 : 681);
    }
    if (key) p.hits[q.id || "ball"] = g.clock + 0.65;
    if (ball) q.lastTouch = p.side;
    else {
      q.stun = Math.max(q.stun, stun2);
      q.tumble = 0.45;
      q.knockGuard = 0.65;
      q.runSpeed = 0;
      q.impactId = ++g.eventId;
      if (q.mode !== "charge") q.mode = "";
    }
    effect2(g, "sleigh_hit", q.x, q.y, { side: p.side, life: 0.3 });
  }
}
__name(strike, "strike");
function updateRudolph(g, dt, effect2) {
  for (const p of g.players) {
    if (p.forfeited) continue;
    if (p.mode === "tree_cast") {
      p.modeTime -= dt;
      if (p.modeTime <= 0 || p.stun > 0) p.mode = "";
    }
    if (p.mode !== "sleigh") continue;
    p.stun = p.tumble = p.vx = p.vy = 0;
    p.ultGuard = p.modeTime + 0.1;
    if (p.input.x || p.input.y) {
      let d = Math.atan2(p.input.y, p.input.x) - p.sleighAngle;
      d = Math.atan2(Math.sin(d), Math.cos(d));
      p.sleighAngle += clamp(d, -1.8 * dt, 1.8 * dt);
    }
    p.fx = Math.cos(p.sleighAngle);
    p.fy = Math.sin(p.sleighAngle);
    const n = Math.ceil(850 * dt / 18);
    for (let k = 0; k < n; k++) {
      p.x += p.fx * 850 * dt / n;
      p.y += p.fy * 850 * dt / n;
      let wall = false;
      if (p.x < 115 || p.x > 1285) {
        p.fx = -p.fx;
        wall = true;
      }
      if (p.y < 90 || p.y > 670) {
        p.fy = -p.fy;
        wall = true;
      }
      p.x = clamp(p.x, 115, 1285);
      p.y = clamp(p.y, 90, 670);
      if (wall) {
        p.sleighAngle = Math.atan2(p.fy, p.fx);
        effect2(g, "sleigh_wall", p.x, p.y, { side: p.side, life: 0.25 });
      }
      strike(g, p, p.x, p.y, 55, 0.8, true, effect2);
    }
    p.modeTime -= dt;
    if (p.modeTime <= 0) {
      p.mode = "";
      p.ultGuard = 0;
    }
  }
  for (const q of g.players) if (q.rideBy) {
    const p = g.players.find((p2) => p2.id === q.rideBy && !p2.forfeited && p2.mode === "sleigh");
    if (!p || q.forfeited) {
      q.rideBy = null;
      q.mode = "";
      q.ultGuard = 0;
      q.knockGuard = 0.3;
      q.vx = q.vy = 0;
    } else {
      q.x = clamp(p.x + p.fx * 145, 104, 1296);
      q.y = clamp(p.y + p.fy * 145, 79, 681);
      q.fx = p.fx;
      q.fy = p.fy;
      q.mode = "sleigh_passenger";
      q.runSpeed = 340;
      q.ultGuard = p.modeTime + 0.1;
      q.stun = q.tumble = q.vx = q.vy = 0;
    }
  }
  for (const t of g.trees) {
    t.life -= dt;
    const p = g.players.find((p2) => p2.id === t.owner && !p2.forfeited);
    if (!p) {
      t.life = 0;
      continue;
    }
    if (t.fall > 0) {
      t.fall -= dt;
      if (t.fall <= 0) {
        strike(g, p, t.x, t.y, 65, 0.7, false, effect2);
        effect2(g, "tree_land", t.x, t.y, { side: p.side, life: 0.4 });
      }
    }
  }
  g.trees = g.trees.filter((t) => t.life > 0);
}
__name(updateRudolph, "updateRudolph");
function treeObstacles(g, before) {
  for (const t of g.trees) {
    if (t.fall > 0 || t.life <= 0) continue;
    const p = g.players.find((p2) => p2.id === t.owner && !p2.forfeited);
    if (!p) continue;
    for (const q of [...g.players, g.ball]) {
      const ball = q === g.ball;
      if (ball ? q.held || q.flight || q.z > 0 : !enemy(g, p, q) || q.rideBy || q.grabbedBy || q.carriedBy || q.pulledBy || q.lift > 0) continue;
      const r = 52 + (ball ? 28 : 24), a = before.get(q) || { x: q.x, y: q.y }, vx = q.x - a.x, vy = q.y - a.y, dx = a.x - t.x, dy = a.y - t.y, A = vx * vx + vy * vy, B = 2 * (dx * vx + dy * vy), C = dx * dx + dy * dy - r * r;
      let u = 1, collision = Math.hypot(q.x - t.x, q.y - t.y) < r;
      if (A > 1e-3 && C >= 0) {
        const disc = B * B - 4 * A * C;
        if (disc >= 0) {
          const root = (-B - Math.sqrt(disc)) / (2 * A);
          if (root >= 0 && root <= 1) {
            u = root;
            collision = true;
          }
        }
      }
      if (!collision) continue;
      let nx = a.x + vx * u - t.x, ny = a.y + vy * u - t.y, d = Math.hypot(nx, ny);
      if (d < 0.01) {
        nx = -p.fx;
        ny = -p.fy;
        d = 1;
      }
      nx /= d;
      ny /= d;
      q.x = clamp(t.x + nx * (r + 0.5), ball ? 108 : 104, ball ? 1292 : 1296);
      q.y = clamp(t.y + ny * (r + 0.5), ball ? 83 : 79, ball ? 677 : 681);
      const dot = q.vx * nx + q.vy * ny;
      if (dot < 0) {
        q.vx -= dot * nx * (ball ? 1.85 : 1);
        q.vy -= dot * ny * (ball ? 1.85 : 1);
      }
      if (q.mode === "sleigh") {
        q.fx = nx;
        q.fy = ny;
        q.sleighAngle = Math.atan2(ny, nx);
      }
    }
  }
}
__name(treeObstacles, "treeObstacles");

// shared/beach.mjs
var free2 = /* @__PURE__ */ __name((p) => !p.forfeited && !p.carriedBy && !p.pulledBy && !p.grabbedBy && !p.rideBy && p.lift <= 0 && !["eleaim", "eledive"].includes(p.mode), "free");
function resetBeach(g) {
  g.surfWaves = [];
  g.crabs = [];
  g.nextSurf = g.clock + 7;
  g.nextCrab = g.clock + 4;
  for (const p of g.players) p.surfTime = 0;
}
__name(resetBeach, "resetBeach");
function inSurf(g, x, y, pad = 0) {
  return g.mapId === "beach" && g.surfWaves.some((w) => w.age >= 1.1 && Math.abs(x - w.x) < w.width / 2 + pad && y > w.y - 185 - pad && y < w.y + 25 + pad);
}
__name(inSurf, "inSurf");
function updateBeach(g, dt) {
  if (g.mapId !== "beach") return;
  for (const w of g.surfWaves) {
    w.age += dt;
    w.y = -110 + 360 * Math.max(0, w.age - 1.1);
  }
  g.surfWaves = g.surfWaves.filter((w) => w.age < 4);
  if (g.clock >= g.nextSurf) {
    g.nextSurf = g.clock + 10 + Math.random() * 4;
    g.surfWaves.push({ id: ++g.eventId, x: 300 + Math.random() * 800, width: 290, y: -110, age: 0 });
  }
  for (const p of g.players) {
    if (!free2(p)) {
      p.surfTime = 0;
      continue;
    }
    p.surfTime = Math.max(0, p.surfTime - dt);
    if (inSurf(g, p.x, p.y, 24)) p.surfTime = 0.3;
    if (p.surfTime > 0) p.y += 430 * dt;
  }
  const b = g.ball;
  if (!b.held && !b.flight && b.z <= 0 && inSurf(g, b.x, b.y, 28)) {
    b.vy = Math.min(700, Math.max(260, b.vy) + 1300 * dt);
    b.vx *= Math.exp(-1.8 * dt);
  }
  for (const c of g.crabs) {
    c.prevX = c.x;
    c.prevY = c.y;
    c.age += dt;
    if (c.age < 1.2) continue;
    c.turn -= dt;
    if (c.turn <= 0) {
      c.tx = 180 + Math.random() * 1040;
      c.ty = 145 + Math.random() * 470;
      c.turn = 1.7 + Math.random() * 2;
    }
    const dx = c.tx - c.x, dy = c.ty - c.y, d = Math.hypot(dx, dy) || 1, a = Math.min(1, dt * 5);
    c.vx += (dx / d * 135 - c.vx) * a;
    c.vy += (dy / d * 135 - c.vy) * a;
    c.x = Math.max(180, Math.min(1220, c.x + c.vx * dt));
    c.y = Math.max(145, Math.min(615, c.y + c.vy * dt));
  }
  g.crabs = g.crabs.filter((c) => c.age < 20);
  if (g.clock >= g.nextCrab) {
    g.nextCrab = g.clock + 6 + Math.random() * 3;
    if (g.crabs.length < 3) for (let k = 0; k < 40; k++) {
      const x = 220 + Math.random() * 960, y = 170 + Math.random() * 420;
      if (g.players.some((p) => Math.hypot(x - p.x, y - p.y) < 110) || Math.hypot(x - b.x, y - b.y) < 110 || g.crabs.some((c) => Math.hypot(x - c.x, y - c.y) < 160)) continue;
      g.crabs.push({ id: ++g.eventId, x, y, prevX: x, prevY: y, vx: 0, vy: 0, tx: x, ty: y, turn: 0, age: 0, hits: {} });
      break;
    }
  }
}
__name(updateBeach, "updateBeach");
function swept(c, a, b) {
  const ax = a.x - c.prevX, ay = a.y - c.prevY, dx = b.x - c.x - ax, dy = b.y - c.y - ay, t = Math.max(0, Math.min(1, -(ax * dx + ay * dy) / (dx * dx + dy * dy || 1)));
  return Math.hypot(ax + dx * t, ay + dy * t);
}
__name(swept, "swept");
function beachContacts(g, before, effect2) {
  if (g.mapId !== "beach" || g.goalDelay > 0) return;
  for (const c of g.crabs) {
    if (c.age < 1.2 || c.age >= 19.5) continue;
    for (const q of [...g.players, g.ball]) {
      const ball = q === g.ball, key = ball ? "ball" : q.id;
      if ((c.hits[key] || 0) > g.clock || (ball ? q.held || q.flight || q.z > 0 : !free2(q) || q.ultGuard > 0 || q.knockGuard > 0)) continue;
      if (swept(c, before.get(q) || q, q) > 29 + (ball ? 28 : 24)) continue;
      let dx = q.x - c.x, dy = q.y - c.y, d = Math.hypot(dx, dy);
      if (d < 0.1) {
        dx = c.vx || 1;
        dy = c.vy;
        d = Math.hypot(dx, dy);
      }
      q.vx = dx / d * (ball ? 850 : 780);
      q.vy = dy / d * (ball ? 850 : 780);
      c.hits[key] = g.clock + 1.1;
      if (!ball) {
        q.stun = Math.max(q.stun, 0.65);
        q.tumble = Math.max(q.tumble, 0.55);
        q.knockGuard = 0.8;
        q.runSpeed = 0;
        q.impactId = ++g.eventId;
        if (q.mode !== "charge") {
          q.mode = "";
          q.modeTime = 0;
        }
      }
      effect2(g, "crab_hit", q.x, q.y, { side: ball ? -1 : q.side, targetId: key, life: 0.45 });
    }
  }
}
__name(beachContacts, "beachContacts");

// shared/mushroom.mjs
var free3 = /* @__PURE__ */ __name((p) => !p.forfeited && !p.carriedBy && !p.pulledBy && !p.grabbedBy && !p.rideBy, "free");
var unit = /* @__PURE__ */ __name((x, y) => {
  const d = Math.hypot(x, y) || 1;
  return { x: x / d, y: y / d };
}, "unit");
function resetMushroom(g) {
  g.mushrooms = [];
  g.nextMushroom = g.clock + 4;
  for (const p of g.players) p.springTime = p.springDuration = p.springVX = p.springVY = 0;
}
__name(resetMushroom, "resetMushroom");
function updateMushroom(g, dt) {
  if (g.mapId !== "mushroom") return;
  for (const p of g.players) {
    if (!free3(p)) {
      p.springTime = 0;
      continue;
    }
    if (p.springTime > 0) {
      p.x += p.springVX * dt;
      p.y += p.springVY * dt;
      p.springVX *= Math.exp(-0.9 * dt);
      p.springVY *= Math.exp(-0.9 * dt);
      p.springTime = Math.max(0, p.springTime - dt);
    }
  }
  for (const m of g.mushrooms) m.age += dt;
  g.mushrooms = g.mushrooms.filter((m) => m.age < 11 && (m.usedAt < 0 || m.age - m.usedAt < 0.45));
  if (g.clock >= g.nextMushroom) {
    g.nextMushroom = g.clock + 6 + Math.random() * 3;
    for (let attempt = 0, count = 0; attempt < 60 && count < 2 && g.mushrooms.length < 4; attempt++) {
      const x = 240 + Math.random() * 920, y = 170 + Math.random() * 420;
      if (Math.hypot(x - 700, y - 380) < 100 || g.mushrooms.some((m) => Math.hypot(x - m.x, y - m.y) < 180) || g.players.some((p) => Math.hypot(x - p.x, y - p.y) < 85) || Math.hypot(x - g.ball.x, y - g.ball.y) < 85) continue;
      g.mushrooms.push({ id: ++g.eventId, x, y, age: 0, usedAt: -1, r: 40 });
      count++;
    }
  }
}
__name(updateMushroom, "updateMushroom");
function spring(g, p, n, wall, effect2) {
  const strength = wall ? 780 : 1080;
  p.springVX = n.x * strength;
  p.springVY = n.y * strength;
  p.springTime = p.springDuration = wall ? 0.42 : 0.85;
  p.vx = p.vy = 0;
  p.impactId = ++g.eventId;
  if (wall) {
    const dot = p.fx * n.x + p.fy * n.y;
    if (dot < 0) {
      p.fx -= 2 * dot * n.x;
      p.fy -= 2 * dot * n.y;
    }
    if (p.mode === "sleigh") p.sleighAngle = Math.atan2(p.fy, p.fx);
  }
  effect2(g, wall ? "mushroom_wall" : "mushroom_launch", p.x, p.y, { side: p.side, targetId: p.id, life: 0.5 });
}
__name(spring, "spring");
function segmentDistance(m, a, b) {
  const dx = b.x - a.x, dy = b.y - a.y, t = Math.max(0, Math.min(1, ((m.x - a.x) * dx + (m.y - a.y) * dy) / (dx * dx + dy * dy || 1)));
  return Math.hypot(m.x - a.x - dx * t, m.y - a.y - dy * t);
}
__name(segmentDistance, "segmentDistance");
function mushroomContacts(g, before, effect2) {
  if (g.mapId !== "mushroom" || g.goalDelay > 0) return;
  for (const p of g.players) {
    if (!free3(p)) continue;
    const nx = p.x <= 104.1 ? 1 : p.x >= 1295.9 ? -1 : 0, ny = p.y <= 79.1 ? 1 : p.y >= 680.9 ? -1 : 0;
    if (nx || ny) {
      const n = unit(nx, ny);
      p.x = Math.max(108, Math.min(1292, p.x));
      p.y = Math.max(83, Math.min(677, p.y));
      spring(g, p, n, true, effect2);
    }
  }
  const b = g.ball, grounded = !b.held && !b.flight && b.z <= 0;
  if (grounded) {
    const mouthY = b.y > 308 && b.y < 452, mouthX = g.mode === "royale" && b.x > 628 && b.x < 772;
    const nx = !mouthY ? b.x <= 108.1 ? 1 : b.x >= 1291.9 ? -1 : 0 : 0, ny = !mouthX ? b.y <= 83.1 ? 1 : b.y >= 676.9 ? -1 : 0 : 0;
    if (nx || ny) {
      if (nx) {
        b.vx = nx * Math.max(750, Math.abs(b.vx));
        b.x += nx * 2;
      }
      if (ny) {
        b.vy = ny * Math.max(750, Math.abs(b.vy));
        b.y += ny * 2;
      }
      effect2(g, "mushroom_wall", b.x, b.y, { side: -1, targetId: "ball", life: 0.5 });
    }
  }
  for (const m of g.mushrooms) {
    if (m.age < 1.2 || m.usedAt >= 0) continue;
    for (const q of [...g.players, b]) {
      const ball = q === b;
      if (ball ? !grounded : !free3(q) || q.springTime > 0 || q.lift > 0 || ["eleaim", "eledive"].includes(q.mode)) continue;
      const start = before.get(q) || q;
      if (segmentDistance(m, start, q) > m.r + (ball ? 28 : 24)) continue;
      let dx = q.x - start.x, dy = q.y - start.y;
      if (Math.hypot(dx, dy) < 0.1) {
        dx = q.vx + (ball ? 0 : q.input.x * q.runSpeed);
        dy = q.vy + (ball ? 0 : q.input.y * q.runSpeed);
      }
      if (Math.hypot(dx, dy) < 0.1) {
        dx = ball ? q.x - m.x : q.fx;
        dy = ball ? q.y - m.y : q.fy;
      }
      if (Math.hypot(dx, dy) < 0.1) dx = 1;
      const n = unit(dx, dy);
      if (ball) {
        b.vx = n.x * 1150;
        b.vy = n.y * 1150;
        effect2(g, "mushroom_launch", b.x, b.y, { side: -1, targetId: "ball", life: 0.5 });
      } else spring(g, q, n, false, effect2);
      m.usedAt = m.age;
      break;
    }
  }
}
__name(mushroomContacts, "mushroomContacts");

// shared/glacier.mjs
function iceRadius(theta, phase) {
  return 1 + 0.09 * Math.sin(theta * 3 + phase) + 0.045 * Math.sin(theta * 5 - phase);
}
__name(iceRadius, "iceRadius");
function makeGlacierIce(random2 = Math.random) {
  const patches = [];
  const add = /* @__PURE__ */ __name((p) => {
    const r = Math.max(p.rx, p.ry) * 1.135;
    if (Math.hypot(p.x - 700, p.y - 380) < r + 105 || patches.some((q) => Math.hypot(p.x - q.x, p.y - q.y) < r + Math.max(q.rx, q.ry) * 1.135 + 20)) return;
    patches.push(p);
  }, "add");
  for (let attempt = 0; attempt < 8; attempt++) {
    patches.length = 0;
    for (let n = 0; n < 240 && patches.length < 4; n++) add({ x: 280 + random2() * 840, y: 200 + random2() * 360, rx: 105 + random2() * 35, ry: 65 + random2() * 25, angle: (random2() - 0.5) * 1.1, seed: random2() * 6.283185 });
    if (patches.length === 4) return patches;
  }
  patches.length = 0;
  for (const x of [330, 1070]) for (const y of [210, 550]) patches.push({ x: x + (random2() - 0.5) * 80, y: y + (random2() - 0.5) * 14, rx: 105 + random2() * 25, ry: 65 + random2() * 20, angle: (random2() - 0.5) * 1.1, seed: random2() * 6.283185 });
  return patches;
}
__name(makeGlacierIce, "makeGlacierIce");
function onGlacier(g, x, y, pad = 0) {
  return g?.mapId === "glacier" && (g.glacierIce || []).some((p) => {
    const dx = x - p.x, dy = y - p.y, c = Math.cos(p.angle), s = Math.sin(p.angle), nx = (dx * c + dy * s) / (p.rx + pad), ny = (-dx * s + dy * c) / (p.ry + pad);
    return Math.hypot(nx, ny) < iceRadius(Math.atan2(ny, nx), p.seed);
  });
}
__name(onGlacier, "onGlacier");
function resetGlacier(g) {
  if (g.mapId === "glacier" && !g.glacierIce?.length) g.glacierIce = makeGlacierIce();
  else if (g.mapId !== "glacier") g.glacierIce = [];
  g.icicles = [];
  g.nextIcicle = g.clock + 7;
  for (const p of g.players) p.glacierSliding = false;
}
__name(resetGlacier, "resetGlacier");
function glacierMove(g, p, mx, my, speed, dt) {
  const active = onGlacier(g, p.x, p.y) && (!p.mode || p.mode === "charge");
  if (active) {
    if (!p.glacierSliding && !p.stun) {
      p.vx += mx * speed;
      p.vy += my * speed;
    }
    if (!p.stun && (mx || my)) {
      const dx = mx * speed - p.vx, dy = my * speed - p.vy, d = Math.hypot(dx, dy), step = Math.min(d, 360 * dt);
      if (d > 0) {
        p.vx += dx / d * step;
        p.vy += dy / d * step;
      }
    }
    p.glacierSliding = true;
    return 0;
  }
  p.glacierSliding = false;
  return speed;
}
__name(glacierMove, "glacierMove");
function updateGlacier(g, dt, effect2) {
  if (g.mapId !== "glacier") return;
  for (const i of g.icicles) {
    const age = i.age;
    i.age += dt;
    if (age < 1.4 && i.age >= 1.4) {
      effect2(g, "icicle_hit", i.x, i.y, { life: 0.6 });
      for (const p of g.players) {
        if (p.forfeited || p.ultGuard > 0 || p.grabbedBy || p.carriedBy || p.pulledBy || p.rideBy || Math.hypot(p.x - i.x, p.y - i.y) > 64) continue;
        p.stun = Math.max(p.stun, 0.85);
        p.vx = p.vy = p.runSpeed = 0;
        p.impactId = ++g.eventId;
        if (p.mode !== "charge") {
          p.mode = "";
          p.modeTime = 0;
        }
        effect2(g, "icicle_stun", p.x, p.y, { side: p.side, targetId: p.id, life: 0.4 });
      }
    }
  }
  g.icicles = g.icicles.filter((i) => i.age < 2.1);
  if (g.clock >= g.nextIcicle) {
    g.nextIcicle = g.clock + 7 + Math.random() * 3;
    for (let attempt = 0, count = 0; attempt < 32 && count < 3; attempt++) {
      const x = 260 + Math.random() * 880, y = 180 + Math.random() * 400;
      if (g.icicles.some((i) => Math.hypot(i.x - x, i.y - y) < 170)) continue;
      g.icicles.push({ id: ++g.eventId, x, y, age: 0 });
      count++;
    }
  }
}
__name(updateGlacier, "updateGlacier");

// shared/maps.mjs
var MAPS = ["stadium", "jungle", "glacier", "mushroom", "beach"];
var WEB_RADIUS = 84;
var WEB_ACTIVE = 2;
var WEB_LIFE = 10;
var PEEL_ACTIVE = 1.4;
var PEEL_LIFE = 9.4;
function chooseMap(random2 = Math.random) {
  return MAPS[Math.min(MAPS.length - 1, Math.max(0, Math.floor(random2() * MAPS.length)))];
}
__name(chooseMap, "chooseMap");
function resetJungle(g) {
  g.jungleWebs = [];
  g.junglePeels = [];
  g.nextJungleWeb = g.clock + 6;
  g.nextJungleBanana = g.clock + 3;
}
__name(resetJungle, "resetJungle");
function webMultiplier(g, x, y) {
  return g.mapId === "jungle" && g.jungleWebs?.some((w) => w.age >= WEB_ACTIVE && w.age < WEB_LIFE && Math.hypot(x - w.x, y - w.y) < w.r) ? 0.5 : 1;
}
__name(webMultiplier, "webMultiplier");
function updateJungle(g, dt) {
  if (g.mapId !== "jungle") return;
  for (const w of g.jungleWebs) w.age += dt;
  for (const b of g.junglePeels) b.age += dt;
  g.jungleWebs = g.jungleWebs.filter((w) => w.age < WEB_LIFE);
  g.junglePeels = g.junglePeels.filter((b) => b.age < PEEL_LIFE);
  if (g.clock >= g.nextJungleWeb) {
    g.nextJungleWeb = g.clock + 14;
    g.jungleWebs = [];
    for (let attempt = 0; attempt < 64 && g.jungleWebs.length < 3; attempt++) {
      const x = 260 + Math.random() * 880, y = 180 + Math.random() * 400;
      if (Math.hypot(x - 700, y - 380) < 125 || g.jungleWebs.some((w) => Math.hypot(x - w.x, y - w.y) < 210)) continue;
      g.jungleWebs.push({ id: ++g.eventId, x, y, r: WEB_RADIUS, age: 0 });
    }
  }
  if (g.clock >= g.nextJungleBanana) {
    g.nextJungleBanana = g.clock + 5 + Math.random() * 2;
    const x = 290 + Math.random() * 240, y = 180 + Math.random() * 400;
    for (const [px, py] of [[x, y], [1400 - x, 760 - y]]) g.junglePeels.push({ id: ++g.eventId, x: px, y: py, age: 0 });
    g.junglePeels = g.junglePeels.slice(-6);
  }
}
__name(updateJungle, "updateJungle");
function distanceToSegment(x, y, a, b) {
  const dx = b.x - a.x, dy = b.y - a.y, t = Math.max(0, Math.min(1, ((x - a.x) * dx + (y - a.y) * dy) / (dx * dx + dy * dy || 1)));
  return Math.hypot(x - a.x - dx * t, y - a.y - dy * t);
}
__name(distanceToSegment, "distanceToSegment");
function jungleContacts(g, before, effect2) {
  if (g.mapId !== "jungle") return;
  for (const b of g.junglePeels) {
    if (b.age < PEEL_ACTIVE || b.age >= PEEL_LIFE) continue;
    for (const q of [...g.players, g.ball]) {
      const ball = q === g.ball;
      if (ball ? q.z > 0 || q.held || q.flight : q.forfeited || q.ultGuard > 0 || q.knockGuard > 0 || q.grabbedBy || q.carriedBy || q.pulledBy || q.rideBy) continue;
      if (distanceToSegment(b.x, b.y, before.get(q) || q, q) > 20 + (ball ? 28 : 24)) continue;
      let dx = q.vx + (ball ? 0 : q.input.x * q.runSpeed), dy = q.vy + (ball ? 0 : q.input.y * q.runSpeed), d = Math.hypot(dx, dy);
      if (d < 1) {
        dx = ball ? 1 : q.fx;
        dy = ball ? 0 : q.fy;
        d = Math.hypot(dx, dy) || 1;
      }
      q.vx = dx / d * (ball ? 650 : 520);
      q.vy = dy / d * (ball ? 650 : 520);
      if (!ball) {
        q.stun = Math.max(q.stun, 0.4);
        q.tumble = Math.max(q.tumble, 0.4);
        q.knockGuard = 0.65;
        q.runSpeed = 0;
        q.impactId = ++g.eventId;
        if (q.mode !== "charge") {
          q.mode = "";
          q.modeTime = 0;
        }
      }
      effect2(g, "jungle_slip", q.x, q.y, { side: ball ? -1 : q.side, targetId: ball ? "ball" : q.id, life: 0.4 });
      b.age = PEEL_LIFE;
      break;
    }
  }
  g.junglePeels = g.junglePeels.filter((b) => b.age < PEEL_LIFE);
}
__name(jungleContacts, "jungleContacts");

// shared/unicorn.mjs
var clamp2 = /* @__PURE__ */ __name((v, a, b) => Math.max(a, Math.min(b, v)), "clamp");
var hostile = /* @__PURE__ */ __name((g, p, q) => p.id !== q.id && !q.forfeited && !(g.mode === "teams" && p.side % 2 === q.side % 2), "hostile");
function rainbowLength(p) {
  const tx = Math.abs(p.fx) > 1e-3 ? ((p.fx > 0 ? 1320 : 80) - p.x) / p.fx : Infinity, ty = Math.abs(p.fy) > 1e-3 ? ((p.fy > 0 ? 705 : 55) - p.y) / p.fy : Infinity;
  return Math.max(0, Math.min(tx, ty));
}
__name(rainbowLength, "rainbowLength");
function onRainbow(g, p) {
  return !p.forfeited && (g.rainbows || []).some((r) => r.life > 0 && g.players.some((o) => o.id === r.owner && !o.forfeited) && (r.owner === p.id || g.mode === "teams" && r.side % 2 === p.side % 2) && p.x >= 80 && p.x <= 1320 && p.y >= 55 && p.y <= 705 && Math.abs(p.y - r.y) <= 225);
}
__name(onRainbow, "onRainbow");
function castVortex(g, p) {
  p.mode = "star_cast";
  p.modeTime = 0.36;
  p.vx = p.vy = 0;
  p.starFired = false;
}
__name(castVortex, "castVortex");
function startRainbow(g, p) {
  p.mode = "rainbow_cast";
  p.modeTime = 0.6;
  p.vx = p.vy = 0;
  p.starFired = false;
}
__name(startRainbow, "startRainbow");
function updateUnicorns(g, dt, effect2) {
  g.vortices ??= [];
  g.rainbows ??= [];
  g.starMeteors ??= [];
  for (const p of g.players) {
    if (p.animal !== "unicorn" || p.forfeited) continue;
    if (p.mode === "star_cast" || p.mode === "rainbow_cast") {
      const rainbow = p.mode === "rainbow_cast";
      p.modeTime -= dt;
      p.vx = p.vy = 0;
      if (p.stun > 0 && !rainbow) {
        p.mode = "";
        continue;
      }
      if (!p.starFired && p.modeTime <= (rainbow ? 0.28 : 0.18)) {
        p.starFired = true;
        if (rainbow) g.rainbows.push({ id: ++g.eventId, owner: p.id, side: p.side, x: p.x, y: p.y, fx: 1, fy: 0, length: 1320 - p.x, backLength: p.x - 80, meteorTimer: 0.2, life: 6 });
        else g.vortices.push({ id: ++g.eventId, owner: p.id, side: p.side, x: clamp2(p.x + p.fx * 55, 155, 1245), y: clamp2(p.y + p.fy * 55, 130, 630), fx: p.fx, fy: p.fy, life: 1.2, holding: false });
        effect2(g, rainbow ? "rainbow_open" : "star_launch", p.x, p.y, { side: p.side, life: 0.4 });
      }
      if (p.modeTime <= 0) p.mode = "";
    }
  }
  for (const s of g.vortices) {
    const owner = g.players.find((p) => p.id === s.owner && !p.forfeited), key = "vortex:" + s.id;
    s.life -= dt;
    if (owner && !s.holding && s.life > 0) {
      const steps = Math.max(1, Math.ceil(380 * dt / 15));
      for (let k = 0; k < steps && !s.holding; k++) {
        s.x = clamp2(s.x + s.fx * 380 * dt / steps, 155, 1245);
        s.y = clamp2(s.y + s.fy * 380 * dt / steps, 130, 630);
        for (const q of g.players) {
          if (!hostile(g, owner, q) || q.ultGuard || q.knockGuard || q.grabbedBy || q.carriedBy || q.pulledBy || Math.hypot(q.x - s.x, q.y - s.y) > 98.4) continue;
          q.grabbedBy = key;
          q.vx = q.vy = q.runSpeed = q.tumble = q.thrownTime = 0;
          if (q.mode !== "charge") {
            q.mode = "";
            q.modeTime = 0;
          }
          s.holding = true;
        }
        const b = g.ball;
        if (!b.held && !b.flight && !b.z && Math.hypot(b.x - s.x, b.y - s.y) <= 103.2) {
          b.held = key;
          b.vx = b.vy = 0;
          b.lastTouch = owner.side;
          s.holding = true;
        }
        if (s.holding) {
          s.life = 0.7;
          effect2(g, "star_catch", s.x, s.y, { side: s.side, life: 0.35 });
        }
      }
    }
    let slot = 0;
    for (const q of [...g.players, g.ball]) {
      const ball = q === g.ball;
      if ((ball ? q.held : q.grabbedBy) !== key) continue;
      if (!owner || s.life <= 0 || q.forfeited) {
        if (ball) {
          q.held = null;
          q.z = 0;
        } else {
          q.grabbedBy = null;
          q.lift = 0;
          q.stun = owner ? 0.4 : 0;
        }
        if (owner && !q.forfeited) {
          const a = Math.random() * Math.PI * 2;
          q.vx = Math.cos(a) * (ball ? 950 : 700);
          q.vy = Math.sin(a) * (ball ? 950 : 700);
          if (!ball) {
            q.tumble = 0.45;
            q.knockGuard = 0.65;
            q.impactId = ++g.eventId;
          }
          effect2(g, "star_release", q.x, q.y, { side: s.side, life: 0.35 });
        } else q.vx = q.vy = 0;
      } else {
        const a = g.clock * 13 + slot++ * 2.1;
        q.x = s.x + Math.cos(a) * 32;
        q.y = s.y + Math.sin(a) * 22;
        q.vx = q.vy = 0;
        if (!ball) {
          q.lift = 20;
          q.stun = 0.1;
        }
      }
    }
    if (!owner) s.life = 0;
  }
  g.vortices = g.vortices.filter((s) => s.life > 0);
  for (const r of g.rainbows) {
    r.life -= dt;
    r.meteorTimer = (r.meteorTimer ?? 0.2) - dt;
    if (r.life > 0.35 && r.meteorTimer <= 0 && g.players.some((p) => p.id === r.owner && !p.forfeited)) {
      r.meteorTimer += 0.3;
      const back = r.backLength ?? rainbowLength({ ...r, fx: -r.fx, fy: -r.fy });
      for (let attempt = 0; attempt < 16; attempt++) {
        const x = 108 + Math.random() * 1184, y = Math.max(83, r.y - 200) + Math.random() * (Math.min(677, r.y + 200) - Math.max(83, r.y - 200));
        if (x < 108 || x > 1292 || y < 83 || y > 677) continue;
        g.starMeteors.push({ id: ++g.eventId, road: r.id, owner: r.owner, side: r.side, x, y, life: 0.32 });
        break;
      }
    }
  }
  for (const s of g.starMeteors) {
    const p = g.players.find((p2) => p2.id === s.owner && !p2.forfeited);
    if (!p || !g.rainbows.some((r) => r.id === s.road && r.life > 0)) {
      s.life = 0;
      continue;
    }
    s.life -= dt;
    if (s.life > 0) continue;
    let hit3 = false;
    for (const q of [...g.players, g.ball]) {
      const ball = q === g.ball;
      if (ball ? q.held || q.flight || q.z > 0 : !hostile(g, p, q) || q.ultGuard || q.knockGuard || q.grabbedBy || q.carriedBy || q.pulledBy) continue;
      const dx = q.x - s.x, dy = q.y - s.y, d = Math.hypot(dx, dy);
      if (d > 65 + (ball ? 28 : 24)) continue;
      hit3 = true;
      const fx = d > 0.01 ? dx / d : p.fx, fy = d > 0.01 ? dy / d : p.fy;
      q.vx = fx * (ball ? 900 : 700);
      q.vy = fy * (ball ? 900 : 700);
      if (ball) q.lastTouch = p.side;
      else {
        q.runSpeed = 0;
        q.stun = Math.max(q.stun, 0.8);
        q.knockGuard = 0.25;
        q.impactId = ++g.eventId;
        if (q.mode !== "charge") {
          q.mode = "";
          q.modeTime = 0;
        }
      }
    }
    effect2(g, "star_meteor", s.x, s.y, { side: s.side, life: 0.4, quality: hit3 ? "hit" : "ground" });
  }
  g.starMeteors = g.starMeteors.filter((s) => s.life > 0);
  g.rainbows = g.rainbows.filter((r) => r.life > 0 && g.players.some((p) => p.id === r.owner && !p.forfeited));
}
__name(updateUnicorns, "updateUnicorns");

// shared/cat.mjs
var HUNT_RANGE = 260;
var clamp3 = /* @__PURE__ */ __name((v, a, b) => Math.max(a, Math.min(b, v)), "clamp");
var hostile2 = /* @__PURE__ */ __name((g, p, q) => q.id !== p.id && !q.forfeited && !(g.mode === "teams" && p.side % 2 === q.side % 2), "hostile");
var free4 = /* @__PURE__ */ __name((q) => !q.grabbedBy && !q.carriedBy && !q.pulledBy, "free");
var vulnerable = /* @__PURE__ */ __name((q) => free4(q) && !q.ultGuard && !q.knockGuard, "vulnerable");
function startCatHunt(g, p) {
  let target = null, best = HUNT_RANGE + 1e-3;
  for (const q of g.players) {
    if (!hostile2(g, p, q) || !free4(q)) continue;
    const d2 = Math.hypot(q.x - p.x, q.y - p.y);
    if (d2 < best) {
      target = q;
      best = d2;
    }
  }
  if (!target) return false;
  p.huntTarget = target.id;
  p.mode = "cat_hunt";
  p.modeTime = 0.36;
  p.vx = p.vy = 0;
  const d = Math.hypot(target.x - p.x, target.y - p.y) || 1;
  p.fx = (target.x - p.x) / d;
  p.fy = (target.y - p.y) / d;
  return true;
}
__name(startCatHunt, "startCatHunt");
function emitCatPaw(g, p, big = false) {
  const lane = big ? 0 : [0, -48, 24, 48, -24][(p.catShots || 0) % 5];
  g.catPaws ??= [];
  g.catPaws.push({ id: ++g.eventId, owner: p.id, side: p.side, x: p.x + p.fx * 30 - p.fy * lane, y: p.y + p.fy * 30 + p.fx * lane, fx: p.fx, fy: p.fy, life: big ? 0.45 : 0.42, big, hits: {} });
}
__name(emitCatPaw, "emitCatPaw");
function stun(q, duration) {
  q.vx = q.vy = q.runSpeed = q.tumble = 0;
  q.stun = Math.max(q.stun, duration);
  if (q.mode !== "charge") {
    q.mode = "";
    q.modeTime = 0;
  }
}
__name(stun, "stun");
function updateCats(g, dt, effect2) {
  g.catPaws ??= [];
  for (const p of g.players) {
    if (p.animal !== "cat" || p.forfeited) continue;
    if (p.mode === "cat_hunt") {
      const q = g.players.find((q2) => q2.id === p.huntTarget);
      if (p.stun > 0 || !q || !hostile2(g, p, q) || !free4(q)) {
        p.mode = "";
        p.huntTarget = null;
        continue;
      }
      p.vx = p.vy = 0;
      p.modeTime -= dt;
      if (p.modeTime <= 0.28) {
        const dx = q.x - p.x, dy = q.y - p.y, d = Math.hypot(dx, dy) || 1;
        p.fx = dx / d;
        p.fy = dy / d;
        const move = Math.min(Math.max(0, d - 48), 1100 * dt);
        p.x = clamp3(p.x + p.fx * move, 104, 1296);
        p.y = clamp3(p.y + p.fy * move, 79, 681);
        if (Math.hypot(q.x - p.x, q.y - p.y) <= 53) {
          if (vulnerable(q)) {
            stun(q, 0.6);
            q.impactId = ++g.eventId;
            effect2(g, "cat_hunt", q.x, q.y, { side: p.side, life: 0.35 });
          }
          p.mode = "cat_recover";
          p.modeTime = 0.12;
          p.huntTarget = null;
        }
      }
      if (p.modeTime <= 0) {
        p.mode = "";
        p.huntTarget = null;
      }
    } else if (p.mode === "cat_punch") {
      p.vx = p.vy = 0;
      p.modeTime -= dt;
      const age = 1.85 - p.modeTime;
      while (p.catShots < 30 && age >= 0.1 + p.catShots * 0.05) {
        emitCatPaw(g, p);
        p.catShots++;
      }
      if (!p.catFinal && age >= 1.65) {
        emitCatPaw(g, p, true);
        p.catFinal = true;
      }
      if (p.modeTime <= 0) p.mode = "";
    } else if (p.mode === "cat_recover") {
      p.vx = p.vy = 0;
      p.modeTime -= dt;
      if (p.modeTime <= 0) p.mode = "";
    }
  }
  for (const s of g.catPaws) {
    const p = g.players.find((p2) => p2.id === s.owner && !p2.forfeited);
    if (!p) {
      s.life = 0;
      continue;
    }
    const moveTime = Math.min(dt, s.life);
    s.life -= dt;
    const speed = s.big ? 1200 : 1050, steps = Math.max(1, Math.ceil(speed * moveTime / 12));
    for (let i = 0; i < steps; i++) {
      s.x += s.fx * speed * moveTime / steps;
      s.y += s.fy * speed * moveTime / steps;
      for (const q of [...g.players, g.ball]) {
        const ball = q === g.ball, key = ball ? "ball" : q.id;
        if (s.hits[key] || (ball ? q.held || q.flight || q.z > 0 : !hostile2(g, p, q) || !vulnerable(q))) continue;
        if (Math.hypot(q.x - s.x, q.y - s.y) > (s.big ? 58 : 28) + (ball ? 28 : 24)) continue;
        s.hits[key] = true;
        if (ball) {
          q.vx = s.fx * (s.big ? 1300 : 650);
          q.vy = s.fy * (s.big ? 1300 : 650);
          q.lastTouch = p.side;
        } else if (s.big) {
          stun(q, 0.85);
          q.vx = s.fx * 1250;
          q.vy = s.fy * 1250;
          q.tumble = 0.85;
          q.knockGuard = 0.95;
          q.impactId = ++g.eventId;
        } else stun(q, 0.18);
        effect2(g, s.big ? "cat_finish" : "cat_tap", q.x, q.y, { side: p.side, targetId: ball ? null : q.id, angle: Math.atan2(s.fy, s.fx), life: s.big ? 0.45 : 0.16 });
      }
      if (s.x < 80 || s.x > 1320 || s.y < 55 || s.y > 705) {
        s.life = 0;
        break;
      }
    }
  }
  g.catPaws = g.catPaws.filter((s) => s.life > 0);
}
__name(updateCats, "updateCats");

// shared/fox.mjs
var clamp4 = /* @__PURE__ */ __name((v, a, b) => Math.max(a, Math.min(b, v)), "clamp");
var hostile3 = /* @__PURE__ */ __name((g, p, q) => q.id !== p.id && !q.forfeited && !(g.mode === "teams" && p.side % 2 === q.side % 2), "hostile");
var vulnerable2 = /* @__PURE__ */ __name((q) => !q.ultGuard && !q.knockGuard && !q.grabbedBy && !q.carriedBy && !q.pulledBy, "vulnerable");
function castAfterimage(g, p) {
  p.stealth = 1.2;
  g.foxClones ??= [];
  g.foxClones.push({ id: ++g.eventId, owner: p.id, side: p.side, x: p.x, y: p.y, fx: p.fx, fy: p.fy, life: 0.6, hits: {} });
}
__name(castAfterimage, "castAfterimage");
function clearFoxTrick(g) {
  if (g.ball.held === "foxmix") g.ball.held = null;
  g.foxTrick = null;
}
__name(clearFoxTrick, "clearFoxTrick");
function startFoxTrick(g, p) {
  clearFoxTrick(g);
  const b = g.ball;
  p.mode = "fox_magic";
  p.modeTime = 0.8;
  const angle = Math.random() * Math.PI * 2, slot = Math.floor(Math.random() * 3);
  g.foxTrick = { id: ++g.eventId, owner: p.id, side: p.side, life: 6, mix: 0.75, angle, slot, cx: clamp4(b.x, 220, 1180), cy: clamp4(b.y, 195, 565), fakes: [0, 1].map((i) => ({ id: i, x: b.x, y: b.y, vx: 0, vy: 0, active: true })) };
  b.held = "foxmix";
  b.vx = b.vy = b.z = 0;
  b.flight = null;
}
__name(startFoxTrick, "startFoxTrick");
function hit(g, p, q, dx, dy, power, effect2) {
  const d = Math.hypot(dx, dy) || 1;
  q.vx = dx / d * power;
  q.vy = dy / d * power;
  if (q === g.ball) q.lastTouch = p.side;
  else {
    q.stun = 0.65;
    q.tumble = 0.65;
    q.knockGuard = 0.75;
    q.runSpeed = 0;
    q.impactId = ++g.eventId;
    if (q.mode !== "charge") {
      q.mode = "";
      q.modeTime = 0;
    }
  }
  effect2(g, "fox_pop", q.x, q.y, { side: p.side, life: 0.4 });
}
__name(hit, "hit");
function updateFoxes(g, dt, effect2) {
  g.foxClones ??= [];
  for (const p2 of g.players) p2.stealth = p2.forfeited ? 0 : Math.max(0, (p2.stealth || 0) - dt);
  for (const c of g.foxClones) {
    const p2 = g.players.find((p3) => p3.id === c.owner && !p3.forfeited);
    if (!p2) {
      c.life = 0;
      continue;
    }
    c.life -= dt;
    const steps = Math.max(1, Math.ceil(850 * dt / 12));
    for (let i = 0; i < steps; i++) {
      c.x += c.fx * 850 * dt / steps;
      c.y += c.fy * 850 * dt / steps;
      for (const q of [...g.players, g.ball]) {
        const ball = q === g.ball, key = ball ? "ball" : q.id;
        if (c.hits[key] || (ball ? q.z > 0 || q.held || q.flight : !hostile3(g, p2, q) || !vulnerable2(q))) continue;
        if (Math.hypot(q.x - c.x, q.y - c.y) < (ball ? 58 : 54)) {
          c.hits[key] = true;
          hit(g, p2, q, c.fx, c.fy, ball ? 1e3 : 780, effect2);
        }
      }
      if (c.x < 104 || c.x > 1296 || c.y < 79 || c.y > 681) {
        c.life = 0;
        break;
      }
    }
  }
  g.foxClones = g.foxClones.filter((c) => c.life > 0);
  const s = g.foxTrick;
  if (!s) return;
  const p = g.players.find((p2) => p2.id === s.owner && !p2.forfeited);
  s.life -= dt;
  if (!p || s.life <= 0) {
    clearFoxTrick(g);
    return;
  }
  if (s.mix > 0) {
    s.mix = Math.max(0, s.mix - dt);
    const age = 0.75 - s.mix, r = 85 * Math.min(1, age / 0.18);
    let j = 0;
    for (let i = 0; i < 3; i++) {
      const a = s.angle + i * Math.PI * 2 / 3 + age * 16, q = i === s.slot ? g.ball : s.fakes[j++];
      q.x = s.cx + Math.cos(a) * r;
      q.y = s.cy + Math.sin(a) * r;
      q.vx = Math.cos(a) * 300;
      q.vy = Math.sin(a) * 300;
    }
    if (s.mix === 0) g.ball.held = null;
    return;
  }
  for (const f of s.fakes) {
    if (!f.active) continue;
    f.x += f.vx * dt;
    f.y += f.vy * dt;
    f.vx *= Math.exp(-0.65 * dt);
    f.vy *= Math.exp(-0.65 * dt);
    if (f.x < 108 || f.x > 1292) {
      f.x = clamp4(f.x, 108, 1292);
      f.vx = f.x <= 108 ? Math.abs(f.vx) * 0.9 : -Math.abs(f.vx) * 0.9;
    }
    if (f.y < 83 || f.y > 677) {
      f.y = clamp4(f.y, 83, 677);
      f.vy = f.y <= 83 ? Math.abs(f.vy) * 0.9 : -Math.abs(f.vy) * 0.9;
    }
    if (g.players.some((q) => hostile3(g, p, q) && Math.hypot(q.x - f.x, q.y - f.y) < 52)) {
      f.active = false;
      effect2(g, "fox_burst", f.x, f.y, { side: p.side, life: 0.45 });
      for (const q of g.players) if (hostile3(g, p, q) && vulnerable2(q) && Math.hypot(q.x - f.x, q.y - f.y) < 90) {
        let dx = q.x - f.x, dy = q.y - f.y;
        if (Math.hypot(dx, dy) < 1) {
          dx = p.fx;
          dy = p.fy;
        }
        hit(g, p, q, dx, dy, 850, effect2);
      }
    }
  }
  if (s.fakes.every((f) => !f.active)) clearFoxTrick(g);
}
__name(updateFoxes, "updateFoxes");

// shared/monkey.mjs
var BANANA_LIFE = 7;
var BANANA_LIMIT = 16;
var clamp5 = /* @__PURE__ */ __name((v, a, b) => Math.max(a, Math.min(b, v)), "clamp");
function throwBanana(g, p, volley = false, index = 0) {
  g.bananas ??= [];
  const own = g.bananas.filter((b) => b.owner === p.id);
  if (own.length >= BANANA_LIMIT) g.bananas.splice(g.bananas.indexOf(own[0]), 1);
  const tx = volley ? 210 + index % 4 * 325 + (Math.random() - 0.5) * 140 : clamp5(p.x + p.fx * 300, 115, 1285), ty = volley ? 160 + Math.floor(index / 4) * 220 + (Math.random() - 0.5) * 90 : clamp5(p.y + p.fy * 300, 90, 670);
  const dx = tx - p.x, dy = ty - p.y, d = Math.hypot(dx, dy) || 1;
  g.bananas.push({ id: ++g.eventId, owner: p.id, side: p.side, x: p.x, y: p.y, fromX: p.x, fromY: p.y, tx, ty, fx: dx / d, fy: dy / d, t: 0, duration: volley ? 0.65 : Math.max(0.18, d / 780), life: BANANA_LIFE, arm: 0.3, phase: "flight", volley });
}
__name(throwBanana, "throwBanana");
function eligible(g, p, q, ball) {
  return ball ? !(q.z > 0 || q.held || q.flight) : q.id !== p.id && !q.forfeited && !(g.mode === "teams" && q.side % 2 === p.side % 2) && !q.ultGuard && !q.knockGuard && !q.grabbedBy && !q.carriedBy && !q.pulledBy;
}
__name(eligible, "eligible");
function hit2(g, p, b, q, trap, effect2) {
  const ball = q === g.ball;
  let dx = trap ? q.vx + (ball ? 0 : q.input.x * q.runSpeed) : b.fx, dy = trap ? q.vy + (ball ? 0 : q.input.y * q.runSpeed) : b.fy;
  let d = Math.hypot(dx, dy);
  if (d < 1) {
    dx = b.fx;
    dy = b.fy;
    d = Math.hypot(dx, dy) || 1;
  }
  const power = ball ? 1050 : trap ? 850 : 700;
  q.vx = dx / d * power;
  q.vy = dy / d * power;
  if (ball) q.lastTouch = p.side;
  else {
    q.stun = trap ? 0.5 : 0.18;
    q.tumble = trap ? 0.5 : 0.18;
    q.knockGuard = trap ? 0.6 : 0.35;
    q.runSpeed = 0;
    q.impactId = ++g.eventId;
    if (q.mode !== "charge") {
      q.mode = "";
      q.modeTime = 0;
    }
  }
  effect2(g, "banana_hit", q.x, q.y, { side: p.side, life: 0.35 });
}
__name(hit2, "hit");
function updateMonkeys(g, dt, effect2) {
  g.bananas ??= [];
  for (const p of g.players) {
    if (p.animal !== "monkey" || p.forfeited) continue;
    if (p.mode === "banana_throw") {
      if (p.stun > 0) {
        p.mode = "";
        continue;
      }
      p.vx = p.vy = 0;
      p.modeTime -= dt;
      if (!p.bananaFired && p.modeTime <= 0.24) {
        throwBanana(g, p);
        p.bananaFired = true;
      }
      if (p.modeTime <= 0) p.mode = "";
    } else if (p.mode === "banana_storm") {
      p.vx = p.vy = 0;
      p.modeTime -= dt;
      const age = 1.2 - p.modeTime;
      while (p.bananaShots < 12 && age >= 0.15 + p.bananaShots * 0.065) {
        throwBanana(g, p, true, p.bananaShots++);
      }
      if (p.modeTime <= 0) p.mode = "";
    }
  }
  for (const b of g.bananas) {
    const p = g.players.find((p2) => p2.id === b.owner && !p2.forfeited);
    if (!p) {
      b.life = 0;
      continue;
    }
    if (b.phase === "flight") {
      const before = b.t;
      b.t = Math.min(b.duration, b.t + dt);
      const steps = Math.max(1, Math.ceil(Math.hypot(b.tx - b.fromX, b.ty - b.fromY) * (b.t - before) / b.duration / 10));
      for (let i = 1; i <= steps && b.phase === "flight"; i++) {
        const k = (before + (b.t - before) * i / steps) / b.duration;
        b.x = b.fromX + (b.tx - b.fromX) * k;
        b.y = b.fromY + (b.ty - b.fromY) * k;
        if (!b.volley) {
          for (const q of [...g.players, g.ball]) if (eligible(g, p, q, q === g.ball) && Math.hypot(q.x - b.x, q.y - b.y) <= 18 + (q === g.ball ? 28 : 24)) {
            hit2(g, p, b, q, false, effect2);
            b.phase = "trap";
            break;
          }
        }
      }
      if (b.t >= b.duration) b.phase = "trap";
    } else {
      b.life -= dt;
      b.arm = Math.max(0, b.arm - dt);
      if (b.life <= 0 || b.arm > 0) continue;
      for (const q of [...g.players, g.ball]) if (eligible(g, p, q, q === g.ball) && Math.hypot(q.x - b.x, q.y - b.y) <= 22 + (q === g.ball ? 28 : 24)) {
        hit2(g, p, b, q, true, effect2);
        b.life = 0;
        break;
      }
    }
  }
  g.bananas = g.bananas.filter((b) => b.life > 0);
}
__name(updateMonkeys, "updateMonkeys");

// shared/trex.mjs
var ROAR_RADIUS = 480;
var clamp6 = /* @__PURE__ */ __name((v, a, b) => Math.max(a, Math.min(b, v)), "clamp");
var hostile4 = /* @__PURE__ */ __name((g, p, q) => p.id !== q.id && !q.forfeited && !(g.mode === "teams" && p.side % 2 === q.side % 2), "hostile");
var available = /* @__PURE__ */ __name((q) => !q.ultGuard && !q.knockGuard && !q.grabbedBy && !q.carriedBy && !q.pulledBy, "available");
function aim(p) {
  const d = Math.hypot(p.input.x, p.input.y);
  if (d > 0.05) {
    p.fx = p.input.x / d;
    p.fy = p.input.y / d;
  }
}
__name(aim, "aim");
function spitTrex(g, p, launch = true) {
  aim(p);
  const q = g.players.find((q2) => q2.id === p.grabTarget && q2.grabbedBy === p.id);
  if (q) {
    q.grabbedBy = null;
    q.lift = 0;
    q.x = clamp6(p.x + p.fx * 65, 104, 1296);
    q.y = clamp6(p.y + p.fy * 65, 79, 681);
    q.vx = launch ? p.fx * 1140 : 0;
    q.vy = launch ? p.fy * 1140 : 0;
    q.stun = launch ? 0.85 : 0.15;
    q.tumble = launch ? 0.7 : 0;
    q.knockGuard = launch ? 0.9 : 0.2;
    q.runSpeed = 0;
    if (launch) q.impactId = ++g.eventId;
  }
  p.grabTarget = null;
  p.grabHold = 0;
  if (launch) {
    p.mode = "mawspit";
    p.modeTime = 0.24;
  } else if (p.mode === "mawhold") p.mode = "";
}
__name(spitTrex, "spitTrex");
function roar(g, p, effect2) {
  for (const q of [...g.players, g.ball]) {
    const ball = q === g.ball;
    if (ball ? q.z > 0 || q.held || q.flight : !hostile4(g, p, q) || !available(q)) continue;
    const dx = q.x - p.x, dy = q.y - p.y, d = Math.hypot(dx, dy);
    if (d > ROAR_RADIUS) continue;
    const near = 1 - d / ROAR_RADIUS, nx = d > 1 ? dx / d : p.fx, ny = d > 1 ? dy / d : p.fy, power = 350 + (ball ? 1e3 : 1450) * near;
    q.vx = nx * power;
    q.vy = ny * power;
    if (ball) q.lastTouch = p.side;
    else {
      q.stun = 0.25 + near * 1.55;
      q.tumble = 0.3 + near * 0.5;
      q.knockGuard = 1;
      q.runSpeed = 0;
      q.impactId = ++g.eventId;
      if (q.mode !== "charge") {
        q.mode = "";
        q.modeTime = 0;
      }
    }
  }
  effect2(g, "trex_roar", p.x, p.y, { side: p.side, life: 0.7 });
}
__name(roar, "roar");
function updateTrexes(g, dt, effect2) {
  for (const p of g.players) {
    if (p.animal !== "trex") continue;
    if (p.forfeited || p.stun > 0 || p.grabbedBy || p.carriedBy || p.pulledBy) {
      spitTrex(g, p, false);
      if (p.mode.startsWith("maw")) p.mode = "";
      continue;
    }
    if (p.mode !== "mawhold" && p.grabTarget) spitTrex(g, p, false);
    if (p.mode === "mawrun") {
      p.vx = p.vy = 0;
      const steps = Math.max(1, Math.ceil(620 * dt / 10));
      for (let i = 0; i < steps && p.mode === "mawrun"; i++) {
        p.x = clamp6(p.x + p.fx * 620 * dt / steps, 104, 1296);
        p.y = clamp6(p.y + p.fy * 620 * dt / steps, 79, 681);
        const q = g.players.filter((q2) => hostile4(g, p, q2) && available(q2) && Math.hypot(q2.x - p.x - p.fx * 28, q2.y - p.y - p.fy * 28) < 55).sort((a, b) => Math.hypot(a.x - p.x, a.y - p.y) - Math.hypot(b.x - p.x, b.y - p.y))[0];
        if (q) {
          p.grabTarget = q.id;
          p.grabHold = 1;
          p.mode = "mawhold";
          p.modeTime = 1;
          q.grabbedBy = p.id;
          q.vx = q.vy = q.runSpeed = q.tumble = 0;
          if (q.mode !== "charge") q.mode = "";
          if (g.ball.held === q.id) {
            g.ball.held = null;
            g.ball.z = 0;
          }
          effect2(g, "trex_bite", p.x, p.y, { side: p.side, life: 0.3 });
        }
      }
      if (p.mode === "mawrun") {
        p.modeTime -= dt;
        if (p.modeTime <= 0) p.mode = "";
      }
    }
    if (p.mode === "mawhold") {
      p.vx = p.vy = 0;
      aim(p);
      const q = g.players.find((q2) => q2.id === p.grabTarget && q2.grabbedBy === p.id);
      if (!q || q.forfeited) {
        spitTrex(g, p, false);
        continue;
      }
      q.x = p.x;
      q.y = p.y;
      q.stun = 0.1;
      q.vx = q.vy = 0;
      p.grabHold -= dt;
      p.modeTime = p.grabHold;
      if (p.grabHold <= 0) spitTrex(g, p);
    } else if (p.mode === "mawspit") {
      p.modeTime -= dt;
      if (p.modeTime <= 0) p.mode = "";
    } else if (p.mode === "roar") {
      p.vx = p.vy = 0;
      const before = p.modeTime;
      p.modeTime -= dt;
      if (before > 0.48 && p.modeTime <= 0.48) roar(g, p, effect2);
      if (p.modeTime <= 0) p.mode = "";
    }
  }
}
__name(updateTrexes, "updateTrexes");

// shared/turtle.mjs
var HIDE_TIME = 2;
var SHELL_TIME = 4;
var SHELL_RADIUS = 72;
var SHELL_SPEED = 1800;
var clamp7 = /* @__PURE__ */ __name((x, a, b) => Math.max(a, Math.min(b, x)), "clamp");
var hideRadius = /* @__PURE__ */ __name((p) => 25 + 41 * Math.min(1, (HIDE_TIME - p.modeTime) / 0.2, p.modeTime / 0.15), "hideRadius");
function launchShell(g, p) {
  let fx = p.fx, fy = p.fy;
  if (Math.abs(fx) < 0.32) fx = (fx < 0 ? -1 : 1) * 0.32;
  if (Math.abs(fy) < 0.32) fy = (fy < 0 ? -1 : 1) * 0.32;
  const d = Math.hypot(fx, fy);
  g.shells.push({ id: ++g.eventId, owner: p.id, side: p.side, x: clamp7(p.x + p.fx * 60, 152, 1248), y: clamp7(p.y + p.fy * 60, 127, 633), vx: fx / d * SHELL_SPEED, vy: fy / d * SHELL_SPEED, life: SHELL_TIME, hits: {} });
  p.shellAway = 4.35;
  p.shellFired = true;
}
__name(launchShell, "launchShell");
function updateTurtles(g, dt, effect2) {
  g.shells ??= [];
  function hit3(owner, x, y, r, hits, projectile) {
    for (const q of [...g.players, g.ball]) {
      const ball = q === g.ball, key = ball ? "ball" : q.id;
      if (ball ? q.z > 0 || q.held || q.flight : q.id === owner.id || q.forfeited || g.mode === "teams" && q.side % 2 === owner.side % 2 || q.ultGuard > 0 || q.knockGuard > 0 || q.grabbedBy || q.pulledBy || q.carriedBy) continue;
      const dx = q.x - x, dy = q.y - y, d = Math.hypot(dx, dy);
      if (d > r + (ball ? 28 : 24) || (hits[key] ?? -1) > g.clock) continue;
      hits[key] = g.clock + 0.45;
      const nx = d > 1 ? dx / d : owner.fx, ny = d > 1 ? dy / d : owner.fy;
      q.vx = nx * (ball ? 1050 : projectile ? 850 : 720);
      q.vy = ny * (ball ? 1050 : projectile ? 850 : 720);
      if (ball) q.lastTouch = owner.side;
      else {
        q.stun = projectile ? 0.95 : 0.2;
        q.tumble = projectile ? 0.85 : 0;
        q.knockGuard = 0.45;
        q.runSpeed = 0;
        q.impactId = ++g.eventId;
        if (q.mode !== "charge") {
          q.mode = "";
          q.modeTime = 0;
        }
      }
      effect2(g, ball ? "turtle_ball" : "turtle_hit", q.x, q.y, { side: owner.side, life: 0.3 });
    }
  }
  __name(hit3, "hit");
  for (const p of g.players) {
    if (p.animal !== "turtle") continue;
    p.shellAway = Math.max(0, (p.shellAway || 0) - dt);
    if (p.forfeited) {
      p.shellAway = 0;
      continue;
    }
    if (p.mode === "hide") {
      p.runSpeed = 0;
      p.modeTime -= dt;
      if (p.modeTime <= 0) p.mode = "";
      else hit3(p, p.x, p.y, hideRadius(p), p.hits, false);
    }
    if (p.mode === "shellthrow") {
      p.vx = p.vy = 0;
      p.modeTime -= dt;
      if (!p.shellFired && p.modeTime <= 0.15) launchShell(g, p);
      if (p.modeTime <= 0) p.mode = "";
    }
  }
  for (const s of g.shells) {
    const owner = g.players.find((p) => p.id === s.owner && !p.forfeited);
    if (!owner) {
      s.life = 0;
      continue;
    }
    const travel = Math.min(dt, s.life), steps = Math.max(1, Math.ceil(Math.hypot(s.vx, s.vy) * travel / 12));
    for (let i = 0; i < steps; i++) {
      s.x += s.vx * travel / steps;
      s.y += s.vy * travel / steps;
      let bounce = false;
      if (s.x < 152 || s.x > 1248) {
        s.x = s.x < 152 ? 304 - s.x : 2496 - s.x;
        s.vx = -s.vx;
        bounce = true;
      }
      if (s.y < 127 || s.y > 633) {
        s.y = s.y < 127 ? 254 - s.y : 1266 - s.y;
        s.vy = -s.vy;
        bounce = true;
      }
      if (bounce) effect2(g, "turtle_bounce", s.x < 164 ? 80 : s.x > 1236 ? 1320 : s.x, s.y < 139 ? 55 : s.y > 621 ? 705 : s.y, { side: s.side, life: 0.25 });
      hit3(owner, s.x, s.y, SHELL_RADIUS, s.hits, true);
    }
    s.life -= dt;
    if (s.life <= 0) owner.shellAway = 0.35;
  }
  g.shells = g.shells.filter((s) => s.life > 0);
}
__name(updateTurtles, "updateTurtles");

// shared/elephant.mjs
var ELEPHANT_RANGE = Math.hypot(1192, 602);
var ELEPHANT_RADIUS = 145;
var GRAB_RANGE = 180;
var GRAB_DURATION = 1.45;
var AIM_DURATION = 4;
var clamp8 = /* @__PURE__ */ __name((v, a, b) => Math.max(a, Math.min(b, v)), "clamp");
var elephantAir = /* @__PURE__ */ __name((p) => p.mode === "eleaim" || p.mode === "eledive", "elephantAir");
function elephantTarget(p, x, y) {
  return { x: clamp8(x, 104, 1296), y: clamp8(y, 79, 681) };
}
__name(elephantTarget, "elephantTarget");
function elephantDive(p) {
  p.aim = elephantTarget(p, p.aim.x, p.aim.y);
  p.leapX = p.x;
  p.leapY = p.y;
  p.mode = "eledive";
  p.modeTime = 0.42;
  p.ultGuard = 0.85;
}
__name(elephantDive, "elephantDive");
var hostile5 = /* @__PURE__ */ __name((g, p, q) => p.id !== q.id && !q.forfeited && !(g.mode === "teams" && p.side % 2 === q.side % 2), "hostile");
var available2 = /* @__PURE__ */ __name((q) => !q.ultGuard && !q.knockGuard && !q.carriedBy && !q.pulledBy && !q.grabbedBy, "available");
function release(g, p, launch = false) {
  const q = g.players.find((q2) => q2.id === p.grabTarget && q2.grabbedBy === p.id);
  if (q) {
    q.grabbedBy = null;
    q.lift = 0;
    q.stun = Math.max(q.stun, launch ? 1.3 : 0.15);
    q.vx = launch ? p.fx * 625 : 0;
    q.vy = launch ? p.fy * 625 : 0;
    if (launch) {
      q.tumble = 0.55;
      q.knockGuard = 1.3;
      q.thrownTime = 1;
      q.throwOwner = p.id;
      q.throwX = q.x;
      q.throwY = q.y;
      q.throwHits = {};
      q.impactId = ++g.eventId;
      q.runSpeed = 0;
      if (q.mode !== "charge") q.mode = "";
    }
  }
  p.grabTarget = null;
}
__name(release, "release");
function slam(g, p, effect2) {
  for (const q of [...g.players, g.ball]) {
    const ball = q === g.ball;
    if (ball ? q.z > 0 || q.held || q.flight : !hostile5(g, p, q) || !available2(q)) continue;
    const dx = q.x - p.x, dy = q.y - p.y, d = Math.hypot(dx, dy);
    if (d > ELEPHANT_RADIUS + (ball ? 28 : 25)) continue;
    const nx = d > 1 ? dx / d : p.fx, ny = d > 1 ? dy / d : p.fy;
    q.vx = nx * (ball ? 1050 : 1150);
    q.vy = ny * (ball ? 1050 : 1150);
    if (ball) q.lastTouch = p.side;
    else {
      q.stun = 1.1;
      q.tumble = 0.55;
      q.knockGuard = 1.2;
      q.impactId = ++g.eventId;
      q.runSpeed = 0;
      if (q.mode !== "charge") {
        q.mode = "";
        q.modeTime = 0;
      }
    }
  }
  effect2(g, "elephant_slam", p.x, p.y, { side: p.side, color: "#ffd27a", life: 0.65 });
}
__name(slam, "slam");
function updateElephants(g, dt, effect2) {
  for (const p of g.players) {
    if (p.animal !== "elephant") continue;
    if (p.forfeited) {
      release(g, p);
      p.lift = 0;
      p.thrownTime = 0;
      continue;
    }
    if (p.mode === "trunk") {
      if (p.stun > 0 || p.grabbedBy || p.pulledBy || p.carriedBy) {
        release(g, p);
        p.mode = "";
        p.modeTime = 0;
        continue;
      }
      const age = GRAB_DURATION - p.modeTime;
      if (p.grabTarget && Math.hypot(p.input.x, p.input.y) > 0.05) {
        const d = Math.hypot(p.input.x, p.input.y);
        p.fx = p.input.x / d;
        p.fy = p.input.y / d;
      }
      if (!p.grabChecked && age >= 0.18) {
        p.grabChecked = true;
        let nearest = null, best = GRAB_RANGE + 1;
        for (const q of g.players) {
          if (!hostile5(g, p, q) || !available2(q)) continue;
          const dx = q.x - p.x, dy = q.y - p.y, d = Math.hypot(dx, dy);
          if (d <= GRAB_RANGE && dx * p.fx + dy * p.fy >= d * 0.5 && d < best) {
            nearest = q;
            best = d;
          }
        }
        if (nearest) {
          p.grabTarget = nearest.id;
          p.grabHold = 1;
          p.grabX = nearest.x;
          p.grabY = nearest.y;
          nearest.grabbedBy = p.id;
          nearest.stun = 0.1;
          nearest.vx = nearest.vy = nearest.runSpeed = 0;
          if (g.ball.held === nearest.id) {
            g.ball.held = null;
            g.ball.z = 0;
          }
        }
      }
      if (p.grabTarget) {
        const q = g.players.find((q2) => q2.id === p.grabTarget && q2.grabbedBy === p.id);
        if (!q || q.forfeited || q.ultGuard > 0) release(g, p);
        else {
          const k = clamp8((age - 0.18) / 0.28, 0, 1), ease = k * k * (3 - 2 * k);
          q.x = clamp8(p.grabX + (p.x + p.fx * 62 - p.grabX) * ease, 104, 1296);
          q.y = clamp8(p.grabY + (p.y + p.fy * 62 - p.grabY) * ease, 79, 681);
          q.lift = 65 * Math.sin(clamp8(k, 0, 1) * Math.PI * 0.5);
          q.stun = 0.1;
          q.vx = q.vy = 0;
          p.grabHold = Math.max(0, p.grabHold - dt);
          if (p.grabHold <= 0) {
            release(g, p, true);
            effect2(g, "elephant_throw", q.x, q.y, { angle: Math.atan2(p.fy, p.fx), side: p.side, life: 0.4 });
          }
        }
      }
      p.modeTime -= dt;
      if (p.modeTime <= 0) {
        release(g, p);
        p.mode = "";
      }
    } else {
      release(g, p);
      if (p.mode === "eleaim") {
        p.modeTime -= dt;
        p.aim = elephantTarget(p, p.aim.x + p.input.x * 650 * dt, p.aim.y + p.input.y * 650 * dt);
        p.lift = 100 * Math.min(1, (AIM_DURATION - p.modeTime) / 0.3);
        if (p.modeTime <= 0) elephantDive(p);
      } else if (p.mode === "eledive") {
        p.modeTime -= dt;
        const k = clamp8(1 - p.modeTime / 0.42, 0, 1), ease = k * k;
        p.x = p.leapX + (p.aim.x - p.leapX) * ease;
        p.y = p.leapY + (p.aim.y - p.leapY) * ease;
        p.lift = 100 * (1 - ease);
        if (p.modeTime <= 0) {
          p.lift = 0;
          p.mode = "elerecover";
          p.modeTime = 0.32;
          slam(g, p, effect2);
        }
      } else if (p.mode === "elerecover") {
        p.modeTime -= dt;
        if (p.modeTime <= 0) p.mode = "";
      } else if (!p.grabbedBy && !p.thrownTime) p.lift = 0;
    }
  }
  for (const q of g.players) if (q.grabbedBy && !q.grabbedBy.startsWith("vortex:") && !g.players.some((p) => p.id === q.grabbedBy && !p.forfeited && (p.mode === "trunk" || p.mode === "mawhold") && p.grabTarget === q.id)) {
    q.grabbedBy = null;
    q.lift = 0;
  }
}
__name(updateElephants, "updateElephants");
function updateThrownPlayers(g, dt, effect2) {
  for (const body of g.players) {
    if (!(body.thrownTime > 0)) continue;
    const owner = g.players.find((p) => p.id === body.throwOwner && !p.forfeited);
    if (!owner || body.forfeited || body.grabbedBy || body.carriedBy || body.pulledBy) {
      body.thrownTime = 0;
      body.lift = 0;
      continue;
    }
    const ax = body.throwX, ay = body.throwY, dx = body.x - ax, dy = body.y - ay, dd = dx * dx + dy * dy, speed = Math.hypot(body.vx, body.vy), nx = speed ? body.vx / speed : owner.fx, ny = speed ? body.vy / speed : owner.fy;
    for (const q of [...g.players, g.ball]) {
      const ball = q === g.ball, key = ball ? "ball" : q.id;
      if (q === body || body.throwHits[key] || (ball ? q.held || q.z > 0 || q.flight : !hostile5(g, owner, q) || !available2(q))) continue;
      const t = dd ? clamp8(((q.x - ax) * dx + (q.y - ay) * dy) / dd, 0, 1) : 0;
      if (Math.hypot(q.x - ax - dx * t, q.y - ay - dy * t) > (ball ? 56 : 52)) continue;
      body.throwHits[key] = true;
      q.vx = nx * (ball ? 1450 : 1100);
      q.vy = ny * (ball ? 1450 : 1100);
      if (ball) q.lastTouch = owner.side;
      else {
        q.stun = Math.max(q.stun, 0.75);
        q.tumble = 0.55;
        q.knockGuard = 0.9;
        q.impactId = ++g.eventId;
        q.runSpeed = 0;
        if (q.mode !== "charge") {
          q.mode = "";
          q.modeTime = 0;
        }
      }
      effect2(g, "elephant_collision", q.x, q.y, { side: owner.side, color: "#ffd27a", life: 0.4 });
    }
    body.throwX = body.x;
    body.throwY = body.y;
    body.thrownTime = Math.max(0, body.thrownTime - dt);
    if (body.x <= 104 && body.vx < 0 || body.x >= 1296 && body.vx > 0 || body.y <= 79 && body.vy < 0 || body.y >= 681 && body.vy > 0) body.thrownTime = 0;
    body.lift = body.thrownTime > 0 ? Math.sin((1 - body.thrownTime) * Math.PI) * 32 : 0;
  }
}
__name(updateThrownPlayers, "updateThrownPlayers");

// shared/game.mjs
var BALL_RADIUS = 28;
var RABBIT_RANGE = 260;
function rabbitTarget(p, x, y) {
  const dx = clamp9(x, LEFT + 20, RIGHT - 20) - p.x, dy = clamp9(y, TOP + 20, BOTTOM - 20) - p.y;
  const scale = Math.min(1, RABBIT_RANGE / (Math.hypot(dx, dy) || 1));
  return { x: p.x + dx * scale, y: p.y + dy * scale };
}
__name(rabbitTarget, "rabbitTarget");
var LEFT = 80;
var RIGHT = 1320;
var TOP = 55;
var BOTTOM = 705;
var GOAL_TOP = 280;
var GOAL_BOTTOM = 480;
var ANIMALS = {
  rudolph: { name: "\uB8E8\uB3CC\uD504", skill: "\uD2B8\uB9AC \uC18C\uD658", ult: "\uC0B0\uD0C0", color: "#df735e", cost: 1800, cd: 8, description: "\uD2B8\uB9AC\uB85C \uAE38\uC744 \uB9C9\uACE0 \uC544\uAD70\uACFC \uC370\uB9E4\uB97C \uD0C0\uACE0 \uB3CC\uD30C\uD574\uC694.", role: "\uB3CC\uD30C\uD615" },
  unicorn: { name: "\uC720\uB2C8\uCF58", skill: "\uBCC4\uD68C\uC624\uB9AC", ult: "\uBB34\uC9C0\uAC1C\uAE38", color: "#d6a7eb", cost: 1650, cd: 9, description: "\uBCC4\uD68C\uC624\uB9AC\uB85C \uD754\uB4E4\uACE0 \uBB34\uC9C0\uAC1C\uAE38\uB85C \uC544\uAD70\uC744 \uAC15\uD654\uD574\uC694.", role: "\uC9C0\uC6D0\uD615" },
  cat: { name: "\uACE0\uC591\uC774", skill: "\uC0AC\uB0E5", ult: "\uB0E5\uB0E5\uD380\uCE58", color: "#c4bfc8", cost: 1500, cd: 8, description: "\uAC00\uAE4C\uC6B4 \uC0C1\uB300\uB97C \uB36E\uCE58\uACE0 \uC5F0\uC18D \uD380\uCE58\uB85C \uC804\uBC29\uC744 \uC9C0\uCF1C\uC694.", role: "\uC81C\uC555\uD615" },
  fox: { name: "\uC5EC\uC6B0", skill: "\uC794\uC0C1", ult: "\uD658\uC601\uC758 \uACF5", color: "#f89c52", cost: 1350, cd: 7, description: "\uC794\uC0C1\uC73C\uB85C \uC18D\uC774\uACE0 \uAC00\uC9DC \uACF5\uC73C\uB85C \uAE30\uD68C\uB97C \uB9CC\uB4E4\uC5B4\uC694.", role: "\uAD50\uB780\uD615" },
  monkey: { name: "\uC6D0\uC22D\uC774", skill: "\uD22C\uCC99", ult: "\uBC14\uB098\uB098\uBC1C\uC0AC", color: "#c48c64", cost: 1200, cd: 5, description: "\uBC14\uB098\uB098 \uAECD\uC9C8\uC744 \uB358\uC9C0\uACE0 \uC124\uCE58\uD574 \uACBD\uAE30\uC7A5\uC744 \uB4A4\uD754\uB4E4\uC5B4\uC694.", role: "\uC124\uCE58\uD615" },
  trex: { name: "\uD2F0\uB77C\uB178", skill: "\uD3EC\uC2DD", ult: "\uD3EC\uD6A8", color: "#ef956d", cost: 1050, cd: 8, description: "\uC0C1\uB300\uB97C \uC0BC\uCF1C \uBC49\uACE0, \uAC00\uAE4C\uC6B4 \uC801\uC744 \uD3EC\uD6A8\uB85C \uB0A0\uB824\uC694.", role: "\uB3CC\uD30C\uD615" },
  turtle: { name: "\uAC70\uBD81\uC774", skill: "\uC228\uAE30", ult: "\uAECD\uC9C8\uBC1C\uC0AC", color: "#88c89c", cost: 900, cd: 4, description: "\uD070 \uAECD\uC9C8\uB85C \uB9C9\uC544\uB0B4\uACE0, \uD295\uAE30\uB294 \uAECD\uC9C8\uB85C \uACBD\uAE30\uC7A5\uC744 \uD754\uB4E4\uC5B4\uC694.", role: "\uC218\uBE44\uD615" },
  elephant: { name: "\uCF54\uB07C\uB9AC", skill: "\uCF54\uAC00\uC190", ult: "\uD30C\uBA78\uC758 \uC77C\uACA9", color: "#91aecf", cost: 750, cd: 9, description: "\uCF54\uB85C \uC7A1\uC544 \uB358\uC9C0\uACE0, \uD558\uB298\uC5D0\uC11C \uBB35\uC9C1\uD558\uAC8C \uB0B4\uB824\uCC0D\uC5B4\uC694.", role: "\uAC15\uC2B5\uD615" },
  goat: { name: "\uC5FC\uC18C", skill: "\uB4E4\uC774\uBC1B\uAE30", ult: "\uC0AC\uD0C4\uD654", color: "#f8d06a", cost: 0, cd: 6, description: "\uC9E7\uACE0 \uAC15\uD55C \uB3CC\uC9C4\uC73C\uB85C \uACBD\uAE30\uC758 \uD750\uB984\uC744 \uB4A4\uC9D1\uC5B4\uC694.", role: "\uB3CC\uD30C\uD615" },
  penguin: { name: "\uD3AD\uADC4", skill: "\uC370\uB9E4", ult: "\uD669\uC81C\uD3AD\uADC4\uC29B", color: "#67dce8", cost: 0, cd: 7, description: "\uC5BC\uC74C \uC704\uB97C \uBBF8\uB044\uB7EC\uC9C0\uBA70 \uC790\uC2E0\uB9CC\uC758 \uAE38\uC744 \uB9CC\uB4E4\uC5B4\uC694.", role: "\uCEE8\uD2B8\uB864\uD615" },
  rabbit: { name: "\uD1A0\uB07C", skill: "\uB300\uC2DC", ult: "\uCA5C\uD504\uD0A5", color: "#f4a4c7", cost: 300, cd: 9, description: "\uC138 \uBC88\uC758 \uB300\uC26C, \uADF8\uB9AC\uACE0 \uC608\uCE21\uD560 \uC218 \uC5C6\uB294 \uD55C \uBC29.", role: "\uC2A4\uD53C\uB4DC\uD615" },
  octopus: { name: "\uBB38\uC5B4", skill: "\uCD09\uC218 \uB2F9\uAE30\uAE30", ult: "\uBA39\uBB3C \uD3ED\uBC1C", color: "#b77bd9", cost: 600, cd: 8, description: "\uCD09\uC218\uB85C \uB2F9\uAE30\uACE0 \uBA39\uBB3C\uB85C \uAE30\uD68C\uB97C \uB9CC\uB4E4\uC5B4\uC694.", role: "\uBC29\uD574\uD615" },
  giraffe: { name: "\uAE30\uB9B0", skill: "\uB125\uC2AC\uB77C\uC774\uC2A4", ult: "\uD68C\uC804\uD68C\uC624\uB9AC", color: "#ffc765", cost: 450, cd: 7, description: "\uAE34 \uBAA9\uC73C\uB85C \uB113\uAC8C! \uAC00\uAE4C\uC774 \uC624\uBA74 \uBAA8\uB450 \uCCD0\uB0B4\uC694.", role: "\uBC94\uC704\uD615" }
};
var clamp9 = /* @__PURE__ */ __name((v, a, b) => Math.max(a, Math.min(b, v)), "clamp");
var len = /* @__PURE__ */ __name((x, y) => Math.hypot(x, y), "len");
var norm = /* @__PURE__ */ __name((x, y) => {
  const d = len(x, y) || 1;
  return { x: x / d, y: y / d };
}, "norm");
function player(id, animal, side, name) {
  return { id, animal, side, name, x: side ? 870 : 530, y: 380, vx: 0, vy: 0, fx: side ? -1 : 1, fy: 0, cd: { dash: 0, bump: 0, skill: 0 }, energy: 25, mode: "", modeTime: 0, stun: 0, runSpeed: 0, bumpCharge: 0, bumpReleaseQueued: false, tumble: 0, knockGuard: 0, impactId: 0, charges: animal === "rabbit" ? 3 : 0, chain: 0, ultGuard: 0, slideTrail: 0, rideBy: null, sleighAngle: 0, carriedBy: null, pulledBy: null, grabbedBy: null, grabTarget: null, shellAway: 0, shellFired: false, huntTarget: null, catShots: 0, catFinal: false, stealth: 0, bananaFired: false, bananaShots: 0, lift: 0, grabHold: 0, thrownTime: 0, throwOwner: null, throwHits: {}, hookTarget: null, hookX: 0, hookY: 0, ink: 0, inkId: 0, hits: {}, input: { x: 0, y: 0 } };
}
__name(player, "player");
function createGame(players, duration = 120, mode = "duel", mapId = "stadium") {
  const tieOrder = players.map((p) => p.side);
  for (let i = tieOrder.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [tieOrder[i], tieOrder[j]] = [tieOrder[j], tieOrder[i]];
  }
  const g = { mapId: ["jungle", "glacier", "mushroom", "beach"].includes(mapId) ? mapId : "stadium", mode, players, ball: { x: 700, y: 380, vx: 0, vy: 0, z: 0 }, score: mode === "royale" ? [0, 0, 0, 0] : [0, 0], conceded: [0, 0, 0, 0], ranking: [], tieOrder, goalId: 0, lastScorer: -1, lastGoal: -1, remaining: duration, phase: "playing", freeze: 0, kickoff: 0, cutin: null, trees: [], starMeteors: [], vortices: [], rainbows: [], catPaws: [], foxClones: [], foxTrick: null, bananas: [], shells: [], projectiles: [], ice: [], effects: [], clock: 0, eventId: 0, goalDelay: 0, winner: null };
  resetJungle(g);
  resetGlacier(g);
  resetMushroom(g);
  resetBeach(g);
  if (mode !== "duel") resetPositions(g);
  else g.ball.lastTouch = -1;
  return g;
}
__name(createGame, "createGame");
function effect(g, type, x, y, extra = {}) {
  g.effects.push({ id: ++g.eventId, type, x, y, life: 0.55, ...extra });
  if (g.effects.length > 40) g.effects.shift();
}
__name(effect, "effect");
function bumpQuality(p, x, y) {
  const d = norm(x - p.x - p.fx * 24, y - p.y - p.fy * 24);
  return d.x * p.fx + d.y * p.fy < 0.85 ? "glance" : p.bumpCharge >= 0.7 ? "clean" : "light";
}
__name(bumpQuality, "bumpQuality");
function push(g, p, x, y, r, power, heavy = false) {
  for (const q of [...g.players, g.ball]) {
    if (q.id === p.id || q.forfeited || q.id && g.mode === "teams" && q.side % 2 === p.side % 2 || q.z > 0 || q.held || q.knockGuard > 0 || q.ultGuard > 0 || q.carriedBy || q.pulledBy || q.grabbedBy) continue;
    const d = len(q.x - x, q.y - y);
    if (d > r + (q === g.ball ? BALL_RADIUS : 25)) continue;
    const key = q.id || "ball";
    if (p.hits[key] > g.clock) continue;
    p.hits[key] = g.clock + (p.mode === "headbutt" ? 0.6 : 0.22);
    let dir = norm(q.x - x, q.y - y);
    if (d < 5) dir = { x: p.fx, y: p.fy };
    const forward = q === g.ball && p.mode === "satan";
    if (forward) {
      dir = norm(p.fx, p.fy);
      q.x = p.x + dir.x * 70;
      q.y = p.y + dir.y * 70;
    }
    q.vx = dir.x * (forward ? 1900 : power);
    q.vy = dir.y * (forward ? 1900 : power);
    if (q !== g.ball) {
      if (p.mode === "satan") q.carriedBy = p.id;
      q.stun = Math.max(q.stun, heavy ? 0.95 : 0.24);
      q.runSpeed = 0;
      if (q.mode !== "charge") {
        q.mode = "";
        q.modeTime = 0;
      }
      if (g.ball.held === q.id) {
        delete g.ball.held;
        g.ball.z = 0;
        g.ball.x = q.x;
        g.ball.y = q.y;
      }
      if (heavy) {
        q.tumble = 0.55;
        q.knockGuard = 1.2;
        q.impactId = ++g.eventId;
      }
    } else {
      p.energy = Math.min(100, p.energy + 5);
      g.ball.lastTouch = p.side;
    }
    effect(g, p.mode === "headbutt" ? "bump_hit" : "hit", q.x, q.y, { color: ANIMALS[p.animal].color, side: p.side, quality: p.mode === "headbutt" ? bumpQuality(p, q.x, q.y) : null, angle: Math.atan2(p.fy, p.fx) });
  }
}
__name(push, "push");
function input(g, id, data) {
  const p = g.players.find((p2) => p2.id === id);
  if (!p || p.forfeited || g.phase !== "playing") return;
  let x = Number.isFinite(data.x) ? data.x : 0, y = Number.isFinite(data.y) ? data.y : 0;
  const d = Math.max(1, len(x, y));
  p.input = { x: clamp9(x / d, -1, 1), y: clamp9(y / d, -1, 1) };
  if (p.animal !== "elephant" && p.mode !== "eledive" && data.aim && Number.isFinite(data.aim.x) && Number.isFinite(data.aim.y)) {
    p.aim = p.animal === "rabbit" ? rabbitTarget(p, data.aim.x, data.aim.y) : p.animal === "elephant" ? elephantTarget(p, data.aim.x, data.aim.y) : { x: clamp9(data.aim.x, LEFT + 20, RIGHT - 20), y: clamp9(data.aim.y, TOP + 20, BOTTOM - 20) };
  }
  if (data.action) action(g, p, data.action);
}
__name(input, "input");
function action(g, p, a) {
  if (p.forfeited || p.rideBy) return false;
  if (a === "bump_cancel") {
    if (p.mode === "charge") {
      p.mode = "";
      p.bumpCharge = 0;
      p.bumpReleaseQueued = false;
    }
    return true;
  }
  if (a === "bump_release" && p.mode === "charge" && (g.freeze > 0 || p.stun > 0)) {
    p.bumpReleaseQueued = true;
    return true;
  }
  if (g.phase !== "playing" || g.freeze > 0 || g.goalDelay > 0 || g.kickoff > 0 || p.stun > 0 || p.grabbedBy || p.pulledBy || p.carriedBy) return false;
  if (a === "skill" && p.animal === "turtle" && p.mode === "hide") {
    p.mode = "";
    p.modeTime = 0;
    p.ultGuard = 0;
    p.vx = p.vy = 0;
    return true;
  }
  if (p.mode === "mawhold") {
    if (a === "skill") {
      spitTrex(g, p);
      return true;
    }
    return false;
  }
  if (p.mode === "eleaim") {
    if (a === "ult" && p.modeTime <= AIM_DURATION - 0.3) {
      elephantDive(p);
      return true;
    }
    return false;
  }
  if (p.mode === "aim") {
    if (a === "ult") {
      launchRabbit(g, p);
      return true;
    }
    return false;
  }
  if (a === "ult") {
    if (p.energy < 100 || p.mode || p.shellAway > 0) return false;
    if (p.animal === "fox" && (g.ball.held || g.ball.flight || g.ball.z > 0)) return false;
    if (p.animal === "rabbit" && (len(p.x - g.ball.x, p.y - g.ball.y) > 100 || g.ball.z || g.ball.held)) return false;
    p.ultGuard = 0.1;
    p.vx = p.vy = 0;
    p.stun = p.tumble = 0;
    if (p.animal === "goat") {
      p.fx = p.fx < 0 ? -1 : p.fx > 0 ? 1 : p.side % 2 ? -1 : 1;
      p.fy = 0;
    }
    p.energy = 0;
    g.freeze = 0.7;
    g.cutin = { id: ++g.eventId, animal: p.animal, name: p.name, side: p.side, playerId: p.id };
    g.pending = p.id;
    return true;
  }
  if (a === "bump_start") {
    if (p.cd.bump > 0 || p.mode) return false;
    p.mode = "charge";
    p.modeTime = 3;
    p.bumpCharge = 0;
    p.bumpReleaseQueued = false;
    return true;
  }
  if (a === "bump_release") {
    if (p.mode !== "charge") return false;
    releaseBump(g, p);
    return true;
  }
  if (!["dash", "bump", "skill"].includes(a) || p.cd[a] > 0) return false;
  if (a === "bump") {
    if (p.mode) return false;
    p.bumpCharge = 0;
    releaseBump(g, p);
    return true;
  }
  if (p.mode && p.mode !== "slide") return false;
  if (a === "dash") {
    if (p.animal === "rabbit") {
      if (p.charges <= 0) return false;
      p.charges--;
      p.cd.dash = p.charges > 0 ? 0.24 : 9;
      if (!p.charges) p.cd.skill = 9;
    } else p.cd.dash = 3;
    p.mode = "dash";
    p.modeTime = 0.19;
    return true;
  }
  if (p.animal === "rudolph") castTree(g, p);
  if (p.animal === "unicorn") castVortex(g, p);
  if (p.animal === "cat" && !startCatHunt(g, p)) return false;
  if (p.animal === "fox") castAfterimage(g, p);
  if (p.animal === "monkey") {
    p.mode = "banana_throw";
    p.modeTime = 0.4;
    p.bananaFired = false;
    p.vx = p.vy = 0;
  }
  if (p.animal === "trex") {
    p.mode = "mawrun";
    p.modeTime = 0.28;
    p.grabTarget = null;
    p.vx = p.vy = 0;
  }
  if (p.animal === "turtle") {
    if (p.shellAway > 0) return false;
    p.mode = "hide";
    p.modeTime = 2;
    p.ultGuard = 2;
    const slide = norm(p.input.x, p.input.y);
    p.vx = slide.x * 300;
    p.vy = slide.y * 300;
    p.hits = {};
  }
  if (p.animal === "goat") {
    p.mode = "ram";
    p.modeTime = 0.28;
  }
  if (p.animal === "penguin") {
    p.mode = "slide";
    p.modeTime = 1.6;
    p.slideTrail = 0;
  }
  if (p.animal === "rabbit") return false;
  if (p.animal === "elephant") {
    p.mode = "trunk";
    p.modeTime = GRAB_DURATION;
    p.grabTarget = null;
    p.grabChecked = false;
    p.vx = p.vy = 0;
  }
  if (p.animal === "octopus") {
    p.mode = "hook";
    p.modeTime = 0.65;
    p.hookTarget = null;
    p.hookX = p.x;
    p.hookY = p.y;
    p.vx = p.vy = 0;
  }
  if (p.animal === "giraffe") {
    push(g, p, p.x + p.fx * 30, p.y + p.fy * 30, 130, 800, true);
    effect(g, "sweep", p.x, p.y, { angle: Math.atan2(p.fy, p.fx), color: "#ffcf64" });
  }
  p.cd.skill = ANIMALS[p.animal].cd;
  return true;
}
__name(action, "action");
function releaseBump(g, p) {
  p.bumpReleaseQueued = false;
  p.mode = "headbutt";
  p.modeTime = 0.16;
  p.cd.bump = 0.65;
  p.runSpeed = 0;
  p.hits = {};
  effect(g, "arc", p.x, p.y, { angle: Math.atan2(p.fy, p.fx), color: "#fff" });
}
__name(releaseBump, "releaseBump");
function startUltimate(g, p) {
  p.hits = {};
  p.stun = p.tumble = 0;
  p.vx = p.vy = 0;
  p.ultGuard = { goat: 2, penguin: 2.2, rabbit: 2.55, giraffe: 2.3, octopus: 0.9, elephant: AIM_DURATION + 0.85, turtle: 4.7, trex: 1.1, monkey: 1.6, fox: 1.1, cat: 2.4, unicorn: 1, rudolph: 4.1 }[p.animal];
  if (p.animal === "goat") {
    p.mode = "satan";
    p.modeTime = 2;
    p.fy = 0;
    p.fx = p.fx < 0 ? -1 : 1;
  }
  if (p.animal === "penguin") {
    const angle = Math.atan2(p.fy, p.fx);
    for (const offset of [-0.16, 0.16]) g.projectiles.push({ x: p.x, y: p.y, vx: Math.cos(angle + offset) * 620, vy: Math.sin(angle + offset) * 620, life: 2.2, trail: 0, owner: p.id, side: p.side, hits: {} });
    effect(g, "burst", p.x, p.y, { color: "#b9f6ff" });
  }
  if (p.animal === "rabbit") {
    p.mode = "aim";
    p.modeTime = 1.8;
    p.aim = rabbitTarget(p, p.x + p.fx * RABBIT_RANGE, p.y + p.fy * RABBIT_RANGE);
    g.ball.lastTouch = p.side;
    g.ball.held = p.id;
    g.ball.vx = 0;
    g.ball.vy = 0;
    g.ball.z = 50;
  }
  if (p.animal === "giraffe") {
    p.mode = "spin";
    p.modeTime = 2.3;
  }
  if (p.animal === "rudolph") startSleigh(g, p);
  if (p.animal === "unicorn") startRainbow(g, p);
  if (p.animal === "cat") {
    p.mode = "cat_punch";
    p.modeTime = 1.85;
    p.catShots = 0;
    p.catFinal = false;
  }
  if (p.animal === "fox") startFoxTrick(g, p);
  if (p.animal === "monkey") {
    p.mode = "banana_storm";
    p.modeTime = 1.2;
    p.bananaShots = 0;
  }
  if (p.animal === "trex") {
    p.mode = "roar";
    p.modeTime = 0.85;
  }
  if (p.animal === "turtle") {
    p.mode = "shellthrow";
    p.modeTime = 0.35;
    p.shellFired = false;
    p.shellAway = 4.55;
  }
  if (p.animal === "elephant") {
    p.mode = "eleaim";
    p.modeTime = AIM_DURATION;
    p.lift = 0;
    p.aim = elephantTarget(p, p.x, p.y);
  }
  if (p.animal === "octopus") {
    p.mode = "ink";
    p.modeTime = 0.6;
    p.inkFired = false;
  }
}
__name(startUltimate, "startUltimate");
function launchRabbit(g, p) {
  p.ultGuard = 0.75;
  p.aim = rabbitTarget(p, p.aim.x, p.aim.y);
  p.mode = "";
  p.modeTime = 0;
  delete g.ball.held;
  g.ball.flight = { from: { x: g.ball.x, y: g.ball.y }, to: { ...p.aim }, t: 0, owner: p.id };
  g.ball.z = 60;
}
__name(launchRabbit, "launchRabbit");
function spawnPosition(g, p) {
  if (g.mode === "royale") return [{ x: 260, y: 380, fx: 1, fy: 0 }, { x: 1140, y: 380, fx: -1, fy: 0 }, { x: 700, y: 210, fx: 0, fy: 1 }, { x: 700, y: 550, fx: 0, fy: -1 }][p.side];
  return { x: p.side % 2 ? 870 : 530, y: g.mode === "teams" ? p.side < 2 ? 270 : 490 : 380, fx: p.side % 2 ? -1 : 1, fy: 0 };
}
__name(spawnPosition, "spawnPosition");
function resetPositions(g) {
  resetJungle(g);
  resetGlacier(g);
  resetMushroom(g);
  resetBeach(g);
  releaseRiders(g);
  g.trees = [];
  for (const p of g.players) {
    Object.assign(p, spawnPosition(g, p));
    p.vx = p.vy = 0;
    p.mode = "";
    p.modeTime = 0;
    p.input = { x: 0, y: 0 };
    p.stun = p.tumble = p.knockGuard = p.runSpeed = p.bumpCharge = 0;
    p.bumpReleaseQueued = false;
    p.ultGuard = 0;
    p.carriedBy = null;
    p.pulledBy = null;
    p.hookTarget = null;
    p.grabbedBy = null;
    p.grabTarget = null;
    p.lift = 0;
    p.shellAway = 0;
    p.shellFired = false;
    p.bananaFired = false;
    p.bananaShots = 0;
    p.stealth = 0;
    p.huntTarget = null;
    p.catShots = 0;
    p.catFinal = false;
    p.grabHold = p.thrownTime = 0;
    p.throwOwner = null;
    p.throwHits = {};
    p.ink = 0;
    p.slideTrail = 0;
    p.hits = {};
  }
  g.ball = { x: 700, y: 380, vx: 0, vy: 0, z: 0, lastTouch: -1 };
  g.starMeteors = [];
  g.vortices = [];
  g.rainbows = [];
  g.catPaws = [];
  g.foxClones = [];
  g.foxTrick = null;
  g.projectiles = [];
  g.bananas = [];
  g.shells = [];
  g.ice = [];
}
__name(resetPositions, "resetPositions");
function rankPlayers(g) {
  return [...g.players].sort((a, b) => Number(!!a.forfeited) - Number(!!b.forfeited) || g.score[b.side] - g.score[a.side] || g.conceded[a.side] - g.conceded[b.side] || g.tieOrder.indexOf(a.side) - g.tieOrder.indexOf(b.side)).map((p, i) => ({ side: p.side, rank: i + 1, name: p.name, goals: g.score[p.side], conceded: g.conceded[p.side], forfeited: !!p.forfeited }));
}
__name(rankPlayers, "rankPlayers");
function finishGame(g) {
  releaseRiders(g);
  g.phase = "finished";
  if (g.mode === "royale") {
    g.ranking = rankPlayers(g);
    g.winner = g.ranking[0].side;
  } else g.winner = g.score[0] === g.score[1] ? -1 : g.score[0] > g.score[1] ? 0 : 1;
}
__name(finishGame, "finishGame");
function goal(g, defender) {
  const touch = g.players.find((p) => p.side === g.ball.lastTouch);
  const scorer = g.mode === "royale" ? touch && touch.side !== defender && !touch.forfeited ? touch.side : -1 : 1 - defender;
  if (scorer >= 0) g.score[scorer]++;
  g.conceded[defender]++;
  releaseRiders(g);
  g.goalToucher = touch ? touch.side : -1;
  g.lastScorer = g.mode === "royale" ? scorer : touch && touch.side % 2 === scorer ? touch.side : scorer;
  g.lastGoal = defender;
  g.goalId++;
  g.goalDelay = 1.6;
  effect(g, "goal", g.ball.x, g.ball.y, { side: scorer, life: 1.6 });
}
__name(goal, "goal");
function goalMouthX(g, b) {
  return g.mode === "royale" && b.x > 600 + BALL_RADIUS && b.x < 800 - BALL_RADIUS;
}
__name(goalMouthX, "goalMouthX");
function syncCarried(g) {
  for (const p of g.players) {
    if (!p.carriedBy) continue;
    const owner = g.players.find((q) => q.id === p.carriedBy && !q.forfeited);
    if (owner) {
      p.x = clamp9(owner.x + owner.fx * 52, LEFT + 24, RIGHT - 24);
      p.y = owner.y;
      p.vx = p.vy = 0;
      p.runSpeed = 0;
    }
    if (!owner || owner.mode !== "satan") {
      p.carriedBy = null;
      p.stun = 0.6;
      p.tumble = 0.55;
      p.knockGuard = 1.2;
      p.impactId = ++g.eventId;
    } else {
      p.stun = 0.1;
      p.tumble = 0;
    }
  }
}
__name(syncCarried, "syncCarried");
var hostile6 = /* @__PURE__ */ __name((g, p, q) => q.id !== p.id && !q.forfeited && !(g.mode === "teams" && p.side % 2 === q.side % 2), "hostile");
function releaseHook(g, p, launch = false) {
  if (p.hookTarget === "ball" && g.ball.held === p.id) {
    g.ball.held = null;
    g.ball.vx = launch ? -p.fx * 1050 : 0;
    g.ball.vy = launch ? -p.fy * 1050 : 0;
    g.ball.lastTouch = p.side;
  }
  const q = g.players.find((q2) => q2.id === p.hookTarget && q2.pulledBy === p.id);
  if (q) {
    q.pulledBy = null;
    q.stun = Math.max(q.stun, launch ? 0.7 : 0.15);
    q.vx = launch ? -p.fx * 850 : 0;
    q.vy = launch ? -p.fy * 850 : 0;
    if (launch) {
      q.tumble = 0.55;
      q.knockGuard = 0.7;
      q.impactId = ++g.eventId;
      q.runSpeed = 0;
      if (q.mode !== "charge") q.mode = "";
    }
  }
  p.hookTarget = null;
}
__name(releaseHook, "releaseHook");
function inkBlast(g, p) {
  for (const q of [...g.players, g.ball]) {
    const ball = q === g.ball;
    if (ball ? q.z > 0 || q.held || q.flight : !hostile6(g, p, q) || q.ultGuard > 0 || q.knockGuard > 0 || q.carriedBy || q.pulledBy || q.grabbedBy) continue;
    const dx = q.x - p.x, dy = q.y - p.y, d = len(dx, dy);
    if (d > 300 + (ball ? BALL_RADIUS : 25) || dx * p.fx + dy * p.fy < Math.max(0, d * 0.6)) continue;
    const n = d ? norm(dx, dy) : { x: p.fx, y: p.fy };
    q.vx = n.x * (ball ? 1e3 : 720);
    q.vy = n.y * (ball ? 1e3 : 720);
    if (ball) q.lastTouch = p.side;
    else {
      q.ink = 1.5;
      q.inkId = ++g.eventId;
      q.stun = Math.max(q.stun, 0.35);
      q.knockGuard = 0.55;
      q.impactId = ++g.eventId;
      q.runSpeed = 0;
      if (q.mode !== "charge") q.mode = "";
    }
  }
  effect(g, "ink_burst", p.x, p.y, { angle: Math.atan2(p.fy, p.fx), color: "#8f51bb", life: 0.6 });
}
__name(inkBlast, "inkBlast");
function updateOctopus(g, dt) {
  for (const p of g.players) {
    if (p.animal !== "octopus") continue;
    if (p.forfeited || p.stun > 0 || !["hook", "ink"].includes(p.mode)) {
      releaseHook(g, p);
      if (p.mode === "hook") {
        p.mode = "";
        p.modeTime = 0;
      }
      continue;
    }
    if (p.mode === "ink") {
      p.modeTime -= dt;
      if (!p.inkFired && p.modeTime <= 0.48) {
        p.inkFired = true;
        inkBlast(g, p);
      }
      if (p.modeTime <= 0) p.mode = "";
      continue;
    }
    const t = 0.65 - p.modeTime, reach = 360 * clamp9(t / 0.22, 0, 1);
    if (!p.hookTarget && t <= 0.25) {
      let best = null, bestAlong = Infinity;
      for (const q of [...g.players, g.ball]) {
        const ball = q === g.ball;
        if (ball ? q.held || q.z > 0 || q.flight : !hostile6(g, p, q) || q.ultGuard > 0 || q.knockGuard > 0 || q.carriedBy || q.pulledBy || q.grabbedBy) continue;
        const dx = q.x - p.x, dy = q.y - p.y, along = dx * p.fx + dy * p.fy, across = Math.abs(dx * p.fy - dy * p.fx);
        if (along >= 18 && along <= reach + (ball ? BALL_RADIUS : 25) && along <= 360 && across <= (ball ? BALL_RADIUS : 25) + 32 && along < bestAlong) {
          best = q;
          bestAlong = along;
        }
      }
      if (best) {
        p.hookTarget = best === g.ball ? "ball" : best.id;
        p.hookX = best.x;
        p.hookY = best.y;
        p.hookAt = t;
        best.vx = best.vy = 0;
        if (best === g.ball) {
          best.held = p.id;
          best.lastTouch = p.side;
        } else {
          best.pulledBy = p.id;
          best.stun = 0.1;
          best.runSpeed = 0;
        }
      }
    }
    if (p.hookTarget) {
      const q = p.hookTarget === "ball" ? g.ball : g.players.find((q2) => q2.id === p.hookTarget);
      if (!q || q.forfeited || q.ultGuard > 0 || (q === g.ball ? q.held !== p.id : q.pulledBy !== p.id)) {
        releaseHook(g, p);
      } else {
        const k = clamp9((t - p.hookAt) / 0.28, 0, 1), ease = k * k * (3 - 2 * k);
        q.x = clamp9(p.hookX + (p.x - p.fx * 65 - p.hookX) * ease, LEFT + 28, RIGHT - 28);
        q.y = clamp9(p.hookY + (p.y - p.fy * 65 - p.hookY) * ease, TOP + 28, BOTTOM - 28);
        q.vx = q.vy = 0;
        if (q !== g.ball) q.stun = 0.1;
        if (k >= 1) releaseHook(g, p, true);
      }
    }
    p.modeTime -= dt;
    if (p.modeTime <= 0) {
      releaseHook(g, p);
      p.mode = "";
    }
  }
  for (const q of g.players) if (q.pulledBy && !g.players.some((p) => p.id === q.pulledBy && !p.forfeited && p.mode === "hook" && p.hookTarget === q.id)) q.pulledBy = null;
}
__name(updateOctopus, "updateOctopus");
function tick(g, dt) {
  if (g.phase !== "playing") return;
  dt = clamp9(dt, 0, 0.05);
  if (g.freeze > 0) {
    g.freeze = Math.max(0, g.freeze - dt);
    if (!g.freeze) {
      const p = g.players.find((p2) => p2.id === g.pending);
      if (p && !p.forfeited) startUltimate(g, p);
      g.pending = null;
    }
    return;
  }
  if (g.goalDelay > 0) {
    g.goalDelay -= dt;
    if (g.goalDelay <= 0) {
      resetPositions(g);
      g.kickoff = 3;
    }
    return;
  }
  if (g.kickoff > 0) {
    g.kickoff = Math.max(0, g.kickoff - dt);
    return;
  }
  g.clock += dt;
  g.remaining = Math.max(0, g.remaining - dt);
  if (g.remaining === 0) {
    finishGame(g);
    return;
  }
  const treeBefore = new Map([...g.players, g.ball].map((q) => [q, { x: q.x, y: q.y }]));
  updateBeach(g, dt);
  updateMushroom(g, dt);
  updateJungle(g, dt);
  updateGlacier(g, dt, effect);
  for (const p of g.players) {
    if (p.forfeited) continue;
    for (const k in p.cd) p.cd[k] = Math.max(0, p.cd[k] - dt * (k === "skill" && onRainbow(g, p) ? 1.5 : 1));
    p.stun = Math.max(0, p.stun - dt);
    p.tumble = Math.max(0, p.tumble - dt);
    p.knockGuard = Math.max(0, p.knockGuard - dt);
    p.energy = Math.min(100, p.energy + dt * 3.4);
    p.ultGuard = Math.max(0, (p.ultGuard || 0) - dt);
    if (p.animal === "rabbit" && !p.charges && p.cd.skill <= 0) {
      p.charges = 3;
      p.cd.dash = 0;
    }
    p.ink = Math.max(0, (p.ink || 0) - dt);
    if (p.carriedBy || p.pulledBy || p.grabbedBy || p.rideBy || p.mode === "sleigh") continue;
    if (p.input.x || p.input.y) {
      if (!["satan", "ram", "headbutt", "hook", "ink", "hide", "shellthrow", "mawrun", "mawhold", "mawspit", "roar", "banana_throw", "banana_storm", "tree_cast", "star_cast", "rainbow_cast", "cat_hunt", "cat_recover", "trunk", "eleaim", "eledive", "elerecover"].includes(p.mode)) {
        const n = norm(p.input.x, p.input.y);
        p.fx = n.x;
        p.fy = n.y;
      }
    }
    const icy = g.ice.some((i) => len(i.x - p.x, i.y - p.y) < i.r), ownIce = p.animal === "penguin" && g.ice.some((i) => i.owner === p.id && len(i.x - p.x, i.y - p.y) < i.r), friction = p.thrownTime > 0 ? 0.65 : p.tumble > 0 ? 3.2 : icy && !ownIce ? 1.3 : onGlacier(g, p.x, p.y) ? 0.35 : 9;
    p.vx *= Math.exp(-friction * dt);
    p.vy *= Math.exp(-friction * dt);
    const running = !p.stun && (!p.mode || p.mode === "charge") && (p.input.x || p.input.y);
    p.runSpeed = running ? Math.min(340, Math.max(220, p.runSpeed) + 240 * dt) : 0;
    let speed = p.stun ? 0 : p.runSpeed, mx = p.input.x, my = p.input.y;
    if (p.mode === "charge" && p.bumpReleaseQueued && !p.stun) releaseBump(g, p);
    if (p.mode === "charge") {
      p.bumpCharge = Math.min(1, p.bumpCharge + dt);
    }
    if (["headbutt", "hook", "ink", "hide", "shellthrow", "mawrun", "mawhold", "mawspit", "roar", "banana_throw", "banana_storm", "tree_cast", "star_cast", "rainbow_cast", "cat_hunt", "cat_recover", "trunk", "eleaim", "eledive", "elerecover"].includes(p.mode)) {
      speed = 0;
      mx = my = 0;
    }
    if (p.mode === "cat_punch") {
      speed = 40;
      p.vx = p.vy = 0;
      const mag = Math.hypot(mx, my);
      if (mag > 1) {
        mx /= mag;
        my /= mag;
      }
    }
    if (["dash", "ram", "satan", "slide", "spin"].includes(p.mode)) {
      speed = { dash: 730, ram: 850, satan: 1450, slide: 460, spin: 330 }[p.mode];
      mx = p.fx;
      my = p.fy;
      if (p.mode === "slide" && p.input.x === 0 && p.input.y === 0) speed = 350;
    }
    if (p.mode === "aim") {
      speed = 0;
      g.ball.x = p.x;
      g.ball.y = p.y - 25;
      g.ball.z = 60;
    }
    if (icy && !ownIce && (!p.mode || p.mode === "charge") && !p.stun) {
      p.vx += mx * 240 * dt;
      p.vy += my * 240 * dt;
      speed = 30;
    }
    if (ownIce && (!p.mode || p.mode === "charge" || p.mode === "slide")) speed *= 1.35;
    if (onRainbow(g, p)) speed *= 1.25;
    const web = p.ultGuard > 0 ? 1 : webMultiplier(g, p.x, p.y);
    speed *= web;
    if (web < 1) {
      p.vx *= Math.exp(-3.5 * dt);
      p.vy *= Math.exp(-3.5 * dt);
    }
    if (p.stun) {
      speed = 0;
      mx = my = 0;
    }
    if (!icy || ownIce) speed = glacierMove(g, p, mx, my, speed, dt);
    else p.glacierSliding = false;
    if (p.springTime > 0 && (!p.mode || p.mode === "charge")) speed = 0;
    if (p.surfTime > 0 && (!p.mode || p.mode === "charge")) speed *= 0.45;
    p.x += (mx * speed + p.vx) * dt;
    p.y += (my * speed + p.vy) * dt;
    const wall = p.x < LEFT + 24 || p.x > RIGHT - 24 || p.y < TOP + 24 || p.y > BOTTOM - 24;
    p.x = clamp9(p.x, LEFT + 24, RIGHT - 24);
    p.y = clamp9(p.y, TOP + 24, BOTTOM - 24);
    if (p.mode === "headbutt") push(g, p, p.x + p.fx * 24, p.y + p.fy * 24, 48, (400 + 650 * p.bumpCharge) * (onRainbow(g, p) ? 1.2 : 1));
    if (["ram", "satan", "spin"].includes(p.mode)) push(g, p, p.x, p.y, p.mode === "spin" ? 100 : 40, p.mode === "satan" ? 1250 : 800, ["ram", "satan", "spin"].includes(p.mode));
    if (p.mode === "slide") {
      p.slideTrail -= dt;
      if (p.slideTrail <= 0) {
        g.ice.push({ x: p.x, y: p.y, r: 43, life: 7, owner: p.id });
        p.slideTrail = 0.1;
      }
    }
    if (p.mode && !["charge", "hook", "ink", "hide", "shellthrow", "mawrun", "mawhold", "mawspit", "roar", "banana_throw", "banana_storm", "tree_cast", "star_cast", "rainbow_cast", "cat_hunt", "cat_recover", "cat_punch", "trunk", "eleaim", "eledive", "elerecover"].includes(p.mode)) {
      p.modeTime -= dt;
      if (p.modeTime <= 0 || wall && p.mode === "satan") {
        if (p.mode === "aim") launchRabbit(g, p);
        else p.mode = "";
      }
    }
  }
  updateOctopus(g, dt);
  updateThrownPlayers(g, dt, effect);
  updateElephants(g, dt, effect);
  updateTurtles(g, dt, effect);
  updateTrexes(g, dt, effect);
  updateMonkeys(g, dt, effect);
  updateFoxes(g, dt, effect);
  updateRudolph(g, dt, effect);
  updateCats(g, dt, effect);
  updateUnicorns(g, dt, effect);
  syncCarried(g);
  for (let i = 0; i < g.players.length; i++) for (let j = i + 1; j < g.players.length; j++) {
    const a = g.players[i], b2 = g.players[j];
    if (a.forfeited || b2.forfeited || a.carriedBy || b2.carriedBy || a.pulledBy || b2.pulledBy || a.grabbedBy || b2.grabbedBy || a.thrownTime > 0 || b2.thrownTime > 0 || a.ultGuard > 0 || b2.ultGuard > 0) continue;
    const d = len(a.x - b2.x, a.y - b2.y);
    if (d < 48) {
      const n = d ? norm(b2.x - a.x, b2.y - a.y) : { x: 1, y: 0 };
      const push2 = (48 - d) / 2;
      a.x -= n.x * push2;
      a.y -= n.y * push2;
      b2.x += n.x * push2;
      b2.y += n.y * push2;
    }
  }
  for (const s of g.projectiles) {
    s.x += s.vx * dt;
    s.y += s.vy * dt;
    s.life -= dt;
    s.trail -= dt;
    if (s.trail <= 0) {
      g.ice.push({ x: s.x, y: s.y, r: 43, life: 7, owner: s.owner });
      s.trail = 0.12;
    }
    const owner = g.players.find((p) => p.id === s.owner);
    if (owner) push(g, { ...owner, hits: s.hits }, s.x, s.y, 35, 900, true);
    if (s.x < LEFT || s.x > RIGHT || s.y < TOP || s.y > BOTTOM) s.life = 0;
  }
  g.projectiles = g.projectiles.filter((s) => s.life > 0);
  for (const i of g.ice) i.life -= dt;
  g.ice = g.ice.filter((i) => i.life > 0).slice(-90);
  const b = g.ball;
  if (!b.held && !b.flight && b.z <= 0 && webMultiplier(g, b.x, b.y) < 1) {
    b.vx *= Math.exp(-3.5 * dt);
    b.vy *= Math.exp(-3.5 * dt);
  }
  if (b.flight) {
    b.flight.t += dt;
    const f = b.flight, t = clamp9(f.t / 0.75, 0, 1);
    b.x = f.from.x + (f.to.x - f.from.x) * t;
    b.y = f.from.y + (f.to.y - f.from.y) * t;
    b.z = Math.sin(t * Math.PI) * 170 + 20 * (1 - t);
    if (t >= 1) {
      const p = g.players.find((p2) => p2.id === f.owner);
      delete b.flight;
      b.z = 0;
      const shot = g.mode === "royale" ? norm(f.to.x - f.from.x, f.to.y - f.from.y) : { x: p?.side % 2 ? -1 : 1, y: 0 };
      b.vx = shot.x * 950;
      b.vy = shot.y * 950;
      if (p) {
        b.lastTouch = p.side;
        push(g, p, b.x, b.y, 95, 750, true);
      }
      effect(g, "burst", b.x, b.y, { color: "#ffb9e0" });
    }
  } else if (!b.held) {
    b.x += b.vx * dt;
    b.y += b.vy * dt;
    b.vx *= Math.exp(-(onGlacier(g, b.x, b.y) ? 0.1 : 0.65) * dt);
    b.vy *= Math.exp(-(onGlacier(g, b.x, b.y) ? 0.1 : 0.65) * dt);
    treeObstacles(g, treeBefore);
    if (b.y < TOP + BALL_RADIUS || b.y > BOTTOM - BALL_RADIUS) {
      if (goalMouthX(g, b)) {
        goal(g, b.y < 380 ? 2 : 3);
        return;
      }
      b.y = clamp9(b.y, TOP + BALL_RADIUS, BOTTOM - BALL_RADIUS);
      b.vy = b.y <= TOP + BALL_RADIUS ? Math.abs(b.vy) * 0.9 : -Math.abs(b.vy) * 0.9;
    }
    if (b.x < LEFT + BALL_RADIUS || b.x > RIGHT - BALL_RADIUS) {
      if (b.y > GOAL_TOP + BALL_RADIUS && b.y < GOAL_BOTTOM - BALL_RADIUS) {
        goal(g, b.x < 700 ? 0 : 1);
        return;
      } else {
        b.x = clamp9(b.x, LEFT + BALL_RADIUS, RIGHT - BALL_RADIUS);
        b.vx = b.x <= LEFT + BALL_RADIUS ? Math.abs(b.vx) * 0.9 : -Math.abs(b.vx) * 0.9;
      }
    }
    for (const p of g.players) {
      if (p.forfeited || p.rideBy || p.mode === "sleigh" || p.carriedBy || p.pulledBy || p.grabbedBy || elephantAir(p) || p.thrownTime > 0 || p.mode === "hide") continue;
      const d = len(b.x - p.x, b.y - p.y);
      if (d < 24 + BALL_RADIUS) {
        b.lastTouch = p.side;
        const n = d ? norm(b.x - p.x, b.y - p.y) : { x: p.fx, y: p.fy };
        b.x = p.x + n.x * (24 + BALL_RADIUS);
        b.y = p.y + n.y * (24 + BALL_RADIUS);
        const speed = Math.max(180, len(b.vx, b.vy) * 0.75);
        b.vx = n.x * speed + p.input.x * 140;
        b.vy = n.y * speed + p.input.y * 140;
        const bx = b.x, by = b.y;
        if (!goalMouthX(g, b)) b.y = clamp9(b.y, TOP + BALL_RADIUS, BOTTOM - BALL_RADIUS);
        if (!(b.y > GOAL_TOP + BALL_RADIUS && b.y < GOAL_BOTTOM - BALL_RADIUS)) b.x = clamp9(b.x, LEFT + BALL_RADIUS, RIGHT - BALL_RADIUS);
        if (bx !== b.x) b.vx = b.x <= LEFT + BALL_RADIUS ? Math.abs(b.vx) * 0.9 : -Math.abs(b.vx) * 0.9;
        if (by !== b.y) b.vy = b.y <= TOP + BALL_RADIUS ? Math.abs(b.vy) * 0.9 : -Math.abs(b.vy) * 0.9;
        if ((bx !== b.x || by !== b.y) && !p.ultGuard) {
          p.x = clamp9(b.x - n.x * (24 + BALL_RADIUS), LEFT + 24, RIGHT - 24);
          p.y = clamp9(b.y - n.y * (24 + BALL_RADIUS), TOP + 24, BOTTOM - 24);
        }
      }
    }
  }
  treeObstacles(g, treeBefore);
  jungleContacts(g, treeBefore, effect);
  mushroomContacts(g, treeBefore, effect);
  beachContacts(g, treeBefore, effect);
  for (const p of g.players) {
    p.x = clamp9(p.x, LEFT + 24, RIGHT - 24);
    p.y = clamp9(p.y, TOP + 24, BOTTOM - 24);
  }
  for (const e of g.effects) e.life -= dt;
  g.effects = g.effects.filter((e) => e.life > 0);
}
__name(tick, "tick");
function snapshot(g) {
  return JSON.parse(JSON.stringify(g, (k, v) => ["input", "hits", "throwHits", "pending"].includes(k) ? void 0 : typeof v === "number" ? Math.round(v * 100) / 100 : v));
}
__name(snapshot, "snapshot");

// shared/draw.mjs
var DRAW_COST = 300;
function uniformIndex(count, next = () => crypto.getRandomValues(new Uint32Array(1))[0]) {
  if (!Number.isInteger(count) || count < 1) throw Error("Empty draw pool");
  const limit = 4294967296 - 4294967296 % count;
  let n;
  do {
    n = next();
  } while (n >= limit);
  return n % count;
}
__name(uniformIndex, "uniformIndex");

// server/accounts.mjs
var enc = new TextEncoder();
var hex = /* @__PURE__ */ __name((b) => Array.from(new Uint8Array(b), (v) => v.toString(16).padStart(2, "0")).join(""), "hex");
var random = /* @__PURE__ */ __name(() => crypto.randomUUID(), "random");
var WELCOME_MAIL = "welcome-draw-ticket-v1";
var mails = /* @__PURE__ */ __name((u) => {
  const entries = [{ id: WELCOME_MAIL, title: "\uC2E0\uADDC \uBCF4\uC0C1", description: "\uB3D9\uBB3C \uBF51\uAE30\uC640 \uC0C8\uB85C\uC6B4 \uC120\uC218\uB4E4\uC744 \uB9CC\uB098\uBCF4\uC138\uC694!", tickets: 1 }, ...Array.isArray(u.mail) ? u.mail : []];
  const seen = /* @__PURE__ */ new Set();
  return entries.filter((m) => m && typeof m.id === "string" && m.id && !seen.has(m.id) && (seen.add(m.id), true) && Number.isSafeInteger(m.tickets) && m.tickets >= 0).map((m) => ({ id: m.id, title: String(m.title || "\uAD6C\uB2E8 \uC120\uBB3C"), description: String(m.description || ""), tickets: m.tickets, claimed: (u.claimedMail || []).includes(m.id) }));
}, "mails");
async function digest(s) {
  return hex(await crypto.subtle.digest("SHA-256", enc.encode(s)));
}
__name(digest, "digest");
async function passwordHash(password, salt) {
  const key = await crypto.subtle.importKey("raw", enc.encode(password), "PBKDF2", false, ["deriveBits"]);
  return hex(await crypto.subtle.deriveBits({ name: "PBKDF2", salt: enc.encode(salt), iterations: 1e5, hash: "SHA-256" }, key, 256));
}
__name(passwordHash, "passwordHash");
var safeEqual = /* @__PURE__ */ __name((a, b) => {
  let v = a.length ^ b.length;
  for (let i = 0; i < a.length; i++) v |= a.charCodeAt(i) ^ (b.charCodeAt(i) || 0);
  return v === 0;
}, "safeEqual");
function json(value, status = 200, headers = {}) {
  return new Response(JSON.stringify(value), { status, headers: { "content-type": "application/json; charset=utf-8", "cache-control": "no-store", ...headers } });
}
__name(json, "json");
var profile = /* @__PURE__ */ __name((u) => ({ id: u.id, name: u.name, nicknameSet: u.nicknameSet === true, supporter: u.supporter === true, username: u.username, coins: u.coins, unlocked: u.unlocked, played: u.played, wins: u.wins, drawCost: DRAW_COST, pendingDraw: u.pendingDraw || null, tickets: u.tickets || 0, unreadMail: mails(u).filter((m) => !m.claimed).length }), "profile");
var AccountService = class {
  static {
    __name(this, "AccountService");
  }
  constructor(store, env = {}, firebase = new FirebasePurchases(env)) {
    this.store = store;
    this.queue = Promise.resolve();
    this.payments = new Payments(store, firebase);
  }
  run(fn) {
    const p = this.queue.then(fn);
    this.queue = p.catch(() => {
    });
    return p;
  }
  async user(request) {
    const token = (request.headers.get("cookie") || "").match(/(?:^|;\s*)af_session=([a-f0-9-]+)/)?.[1];
    if (!token) return null;
    const session = await this.store.get("session:" + await digest(token));
    if (!session || session.expires < Date.now()) return null;
    return this.store.get("user:" + session.id);
  }
  async session(u, request) {
    const token = random() + random();
    await this.store.put("session:" + await digest(token), { id: u.id, expires: Date.now() + 6048e5 });
    return json({ user: profile(u) }, 200, { "set-cookie": `af_session=${token}; HttpOnly; SameSite=Strict; Path=/; Max-Age=604800${new URL(request.url).protocol === "https:" ? "; Secure" : ""}` });
  }
  async event(u, type, data = {}) {
    const key = "events:" + u.id, events = await this.store.get(key) || [];
    events.push({ type, at: Date.now(), ...data });
    await this.store.put(key, events.slice(-300));
  }
  async reward(id, receipt, won, eligible2 = true) {
    return this.run(async () => {
      const key = "reward:" + receipt + ":" + id;
      if (await this.store.get(key)) return 0;
      const u = await this.store.get("user:" + id);
      if (!u) return 0;
      const amount = eligible2 ? won ? 80 : 40 : 0;
      u.coins += amount;
      u.played++;
      if (won) u.wins++;
      await this.store.put("user:" + id, u);
      await this.store.put(key, { amount, at: Date.now() });
      await this.event(u, "match_complete", { won, amount });
      return amount;
    });
  }
  async handle(request) {
    return this.run(async () => {
      try {
        return await this.route(request);
      } catch (e) {
        return json({ error: e.message || "\uC694\uCCAD\uC744 \uCC98\uB9AC\uD558\uC9C0 \uBABB\uD588\uC5B4\uC694." }, 400);
      }
    });
  }
  async route(request) {
    const path = new URL(request.url).pathname;
    if (request.method === "POST" && Number(request.headers.get("content-length")) > 8192) return json({ error: "\uC694\uCCAD\uC774 \uB108\uBB34 \uCEE4\uC694." }, 413);
    let body = {};
    if (request.method === "POST") {
      const raw = await request.text();
      if (raw.length > 8192) return json({ error: "\uC694\uCCAD\uC774 \uB108\uBB34 \uCEE4\uC694." }, 413);
      body = JSON.parse(raw || "{}");
    }
    if (["/api/auth/register", "/api/auth/login"].includes(path) && request.method === "POST") {
      const username = String(body.username || "").trim().toLowerCase(), password = String(body.password || "");
      if (!/^[a-z0-9_]{3,20}$/.test(username) || password.length < 8 || password.length > 128) throw Error("\uC544\uC774\uB514\uB294 \uC601\uBB38\xB7\uC22B\uC790\xB7\uBC11\uC904 3~20\uC790, \uBE44\uBC00\uBC88\uD638\uB294 8~128\uC790\uB85C \uC785\uB825\uD574\uC8FC\uC138\uC694.");
      const rateKey = "rate:" + await digest((request.headers.get("cf-connecting-ip") || "local") + username);
      let rate = await this.store.get(rateKey) || { count: 0, until: Date.now() + 6e4 };
      if (rate.until < Date.now()) rate = { count: 0, until: Date.now() + 6e4 };
      if (rate.count >= 8) return json({ error: "\uC7A0\uC2DC \uD6C4 \uB2E4\uC2DC \uB85C\uADF8\uC778\uD574\uC8FC\uC138\uC694." }, 429);
      rate.count++;
      await this.store.put(rateKey, rate);
      const id = await this.store.get("name:" + username);
      if (path.endsWith("register")) {
        if (id) throw Error("\uC774\uBBF8 \uC0AC\uC6A9 \uC911\uC778 \uC544\uC774\uB514\uC608\uC694.");
        const salt = random(), u3 = { id: random(), username, name: String(body.name || username).trim().slice(0, 16) || username, salt, hash: await passwordHash(password, salt), coins: 150, unlocked: [], played: 0, wins: 0 };
        await this.store.put("user:" + u3.id, u3);
        await this.store.put("name:" + username, u3.id);
        await this.event(u3, "register");
        return this.session(u3, request);
      }
      const u2 = id ? await this.store.get("user:" + id) : null;
      const h = await passwordHash(password, u2?.salt || "missing-account");
      if (!u2 || !safeEqual(u2.hash, h)) return json({ error: "\uC544\uC774\uB514 \uB610\uB294 \uBE44\uBC00\uBC88\uD638\uB97C \uD655\uC778\uD574\uC8FC\uC138\uC694." }, 401);
      await this.event(u2, "login");
      return this.session(u2, request);
    }
    const u = await this.user(request);
    if (path === "/api/me") return json({ user: u ? profile(u) : null });
    if (!u) return json({ error: "\uB85C\uADF8\uC778\uC774 \uD544\uC694\uD574\uC694." }, 401);
    if (path.startsWith("/api/payments/")) {
      if (path.endsWith("/buy") && request.method !== "POST" || !path.endsWith("/buy") && request.method !== "GET") return json({ error: "Method not allowed" }, 405);
      const result = await this.payments.route(u, path, body);
      return json({ ...result, user: profile(u) });
    }
    if (path === "/api/mail" && request.method === "GET") return json({ user: profile(u), mail: mails(u) });
    if (path === "/api/mail/claim" && request.method === "POST") {
      const item = mails(u).find((m) => m.id === body.mailId);
      if (!item) throw Error("\uC6B0\uD3B8\uC744 \uCC3E\uC9C0 \uBABB\uD588\uC5B4\uC694.");
      if (!item.claimed) {
        u.tickets = (u.tickets || 0) + item.tickets;
        u.claimedMail = [...u.claimedMail || [], item.id];
        await this.store.put("user:" + u.id, u);
      }
      return json({ user: profile(u), mail: mails(u) });
    }
    if (path === "/api/profile/nickname" && request.method === "POST") {
      const name = String(body.name || "").trim().normalize("NFC");
      if (!/^[\p{L}\p{N}_]{2,10}$/u.test(name)) throw Error("\uB2C9\uB124\uC784\uC740 \uD55C\uAE00\xB7\uC601\uBB38\xB7\uC22B\uC790\xB7\uBC11\uC904 2~10\uC790\uB85C \uC785\uB825\uD574\uC8FC\uC138\uC694.");
      if (u.nicknameSet && u.name !== name) return json({ error: "\uC774\uBBF8 \uB2C9\uB124\uC784\uC744 \uC124\uC815\uD588\uC5B4\uC694." }, 409);
      u.name = name;
      u.nicknameSet = true;
      await this.store.put("user:" + u.id, u);
      return json({ user: profile(u) });
    }
    if (path === "/api/auth/logout" && request.method === "POST") {
      const token = (request.headers.get("cookie") || "").match(/af_session=([a-f0-9-]+)/)?.[1];
      if (token) await this.store.delete("session:" + await digest(token));
      return json({ ok: true }, 200, { "set-cookie": "af_session=; HttpOnly; SameSite=Strict; Path=/; Max-Age=0" });
    }
    if (path === "/api/unlock") return json({ error: "\uCE90\uB9AD\uD130\uB294 \uC0C1\uC810\uC758 \uB79C\uB364 \uBF51\uAE30\uB85C \uC601\uC785\uD574\uC8FC\uC138\uC694." }, 410);
    if (path === "/api/draw" && request.method === "POST") {
      const requestId = String(body.requestId || "");
      if (!/^[a-zA-Z0-9_-]{16,80}$/.test(requestId)) throw Error("\uBF51\uAE30 \uC694\uCCAD\uC744 \uB2E4\uC2DC \uD655\uC778\uD574\uC8FC\uC138\uC694.");
      const previous = (u.drawHistory || []).find((d) => d.id === requestId);
      if (previous) return json({ user: profile(u), draw: previous });
      if (u.pendingDraw) return json({ user: profile(u), draw: u.pendingDraw });
      const pool = Object.keys(ANIMALS).filter((a) => !u.unlocked.includes(a));
      if (!pool.length) throw Error("\uBAA8\uB4E0 \uB3D9\uBB3C\uC744 \uBCF4\uC720\uD558\uACE0 \uC788\uC5B4\uC694!");
      const ticketUsed = u.unlocked.length > 0 && (u.tickets || 0) > 0;
      if (body.payment === "ticket" && !ticketUsed) throw Error("\uBF51\uAE30\uAD8C \uC218\uB7C9\uC774 \uBCC0\uACBD\uB410\uC5B4\uC694. \uC0C1\uC810\uC5D0\uC11C \uB2E4\uC2DC \uD655\uC778\uD574\uC8FC\uC138\uC694.");
      if (body.payment === "free" && u.unlocked.length > 0) throw Error("\uCCAB \uBB34\uB8CC \uBF51\uAE30\uB294 \uC774\uBBF8 \uC644\uB8CC\uD588\uC5B4\uC694.");
      const cost = u.unlocked.length === 0 || ticketUsed ? 0 : DRAW_COST;
      if (u.coins < cost) throw Error("\uCF54\uC778\uC774 \uBD80\uC871\uD574\uC694. \uACBD\uAE30\uB97C \uD50C\uB808\uC774\uD558\uBA70 \uBAA8\uC544\uBCF4\uC138\uC694.");
      const draw = { id: requestId, animal: pool[uniformIndex(pool.length)], cost, poolSize: pool.length, ticketUsed };
      if (ticketUsed) u.tickets--;
      u.coins -= cost;
      u.unlocked.push(draw.animal);
      u.pendingDraw = draw;
      u.drawHistory = [...u.drawHistory || [], draw];
      await this.store.put("user:" + u.id, u);
      return json({ user: profile(u), draw });
    }
    if (path === "/api/draw/ack" && request.method === "POST") {
      if (u.pendingDraw && u.pendingDraw.id === body.requestId) {
        u.pendingDraw = null;
        await this.store.put("user:" + u.id, u);
      }
      return json({ user: profile(u) });
    }
    if (path === "/api/demo/start" && request.method === "POST") {
      if (!["ad", "payment"].includes(body.kind)) throw Error("\uC798\uBABB\uB41C \uCCB4\uD5D8\uC774\uC5D0\uC694.");
      if (Date.now() - (u.lastDemo || 0) < 15e3) throw Error("\uCCB4\uD5D8 \uBCF4\uC0C1\uC740 15\uCD08 \uD6C4 \uB2E4\uC2DC \uBC1B\uC744 \uC218 \uC788\uC5B4\uC694.");
      const receipt = random();
      await this.store.put("demo:" + receipt, { uid: u.id, kind: body.kind, at: Date.now(), claimed: false });
      return json({ receipt, seconds: body.kind === "ad" ? 5 : 0, amount: body.kind === "ad" ? 50 : 300 });
    }
    if (path === "/api/demo/complete" && request.method === "POST") {
      const key = "demo:" + String(body.receipt), r = await this.store.get(key);
      if (!r || r.uid !== u.id || r.claimed || Date.now() - r.at > 6e5) throw Error("\uC774\uBBF8 \uBC1B\uC558\uAC70\uB098 \uB9CC\uB8CC\uB41C \uBCF4\uC0C1\uC774\uC5D0\uC694.");
      if (r.kind === "ad" && Date.now() - r.at < 5e3) throw Error("\uAD11\uACE0 \uCCB4\uD5D8\uC774 \uC544\uC9C1 \uB05D\uB098\uC9C0 \uC54A\uC558\uC5B4\uC694.");
      if (Date.now() - (u.lastDemo || 0) < 15e3) throw Error("\uCCB4\uD5D8 \uBCF4\uC0C1\uC740 \uC7A0\uC2DC \uD6C4 \uB2E4\uC2DC \uBC1B\uC744 \uC218 \uC788\uC5B4\uC694.");
      const amount = r.kind === "ad" ? 50 : 300;
      r.claimed = true;
      u.coins += amount;
      u.lastDemo = Date.now();
      await this.store.put(key, r);
      await this.store.put("user:" + u.id, u);
      await this.event(u, "demo_" + r.kind, { amount });
      return json({ user: profile(u), amount });
    }
    if (path === "/api/events" && request.method === "POST") {
      if (!["load", "animal_select", "match_start", "ad_open", "payment_open"].includes(body.type)) throw Error("\uC9C0\uC6D0\uD558\uC9C0 \uC54A\uB294 \uC774\uBCA4\uD2B8\uC608\uC694.");
      if (Date.now() - (u.lastEvent || 0) < 500) return json({ ok: true });
      u.lastEvent = Date.now();
      await this.store.put("user:" + u.id, u);
      await this.event(u, body.type, { value: String(body.value ?? "").slice(0, 80) });
      return json({ ok: true });
    }
    if (path === "/api/events" && request.method === "GET") return json({ events: await this.store.get("events:" + u.id) || [] });
    return json({ error: "\uCC3E\uC744 \uC218 \uC5C6\uB294 \uC694\uCCAD\uC774\uC5D0\uC694." }, 404);
  }
};

// server/room.mjs
var MODES = ["duel", "teams", "royale"];
var Room = class {
  static {
    __name(this, "Room");
  }
  constructor(code, reward, dispose = () => {
  }, mode = "duel") {
    this.code = code;
    this.reward = reward;
    this.dispose = dispose;
    this.mode = MODES.includes(mode) ? mode : "duel";
    this.capacity = this.mode === "duel" ? 2 : 4;
    this.clients = /* @__PURE__ */ new Map();
    this.game = null;
    this.id = crypto.randomUUID();
    this.created = Date.now();
    this.timer = setInterval(() => this.step(), 1e3 / 30);
    this.finished = false;
    this.frame = 0;
  }
  send(socket, data) {
    try {
      if (socket.readyState === 1) socket.send(JSON.stringify(data));
    } catch {
    }
  }
  broadcast(data) {
    const raw = JSON.stringify(data);
    for (const c of this.clients.values()) try {
      if (c.socket.readyState === 1) c.socket.send(raw);
    } catch {
    }
  }
  waiting() {
    this.broadcast({ type: "waiting", code: this.code, mode: this.mode, count: this.clients.size, capacity: this.capacity, roster: [...this.clients.values()].map((c) => ({ side: c.side, name: c.u.name, animal: c.animal })) });
  }
  preparation() {
    return { type: "prepare", mode: this.mode, mapId: this.game.mapId, introSeconds: 3.6, animals: this.game.players.map((p) => p.animal), roster: this.game.players.map((p) => ({ id: p.id, side: p.side, name: p.name, animal: p.animal })) };
  }
  join(socket, u, animal) {
    let c = this.clients.get(u.id);
    if (this.finished || c?.forfeited) {
      this.send(socket, { type: "error", message: "\uC885\uB8CC\uB418\uC5C8\uAC70\uB098 \uBCF5\uADC0 \uC2DC\uAC04\uC774 \uC9C0\uB09C \uBC29\uC774\uC5D0\uC694." });
      socket.close(1e3);
      return false;
    }
    if (c) {
      if (c.socket?.readyState === 1) {
        this.send(socket, { type: "error", message: "\uC774 \uACC4\uC815\uC740 \uC774\uBBF8 \uC774 \uBC29\uC5D0 \uC811\uC18D \uC911\uC774\uC5D0\uC694." });
        socket.close(1e3);
        return false;
      }
      c.socket = socket;
      c.disconnected = 0;
      c.lastInput = Date.now();
      c.ready = false;
      c.pendingInput = null;
      c.lastSequence = 0;
      if (this.game) {
        const p = this.game.players.find((p2) => p2.id === u.id);
        p.inputAck = 0;
      }
    } else {
      if (this.clients.size >= this.capacity || this.game) {
        this.send(socket, { type: "error", message: "\uBC29\uC774 \uAC00\uB4DD \uCC3C\uAC70\uB098 \uC774\uBBF8 \uC2DC\uC791\uD588\uC5B4\uC694." });
        socket.close(1e3);
        return false;
      }
      const occupied = new Set([...this.clients.values()].map((c2) => c2.side));
      let side = this.reserved ? this.reserved.findIndex((m) => m.id === u.id) : 0;
      if (this.reserved && side < 0) {
        this.send(socket, { type: "error", message: "\uBC30\uC815\uB41C \uACBD\uAE30\uB9CC \uCC38\uAC00\uD560 \uC218 \uC788\uC5B4\uC694." });
        socket.close(1e3);
        return false;
      }
      if (!this.reserved) while (occupied.has(side)) side++;
      c = { socket, u, animal, side, lastInput: Date.now(), disconnected: 0 };
      this.clients.set(u.id, c);
    }
    this.send(socket, { type: "welcome", id: u.id, side: c.side, code: this.code, mode: this.mode, capacity: this.capacity });
    if (this.clients.size === this.capacity && !this.game) {
      const seats = [...this.clients.values()].sort((a, b) => a.side - b.side);
      this.game = createGame(seats.map((c2) => player(c2.u.id, c2.animal, c2.side, c2.u.name)), 120, this.mode, chooseMap());
      this.game.phase = "loading";
      this.loadingAt = Date.now();
      this.broadcast(this.preparation());
    } else if (this.game) {
      if (this.game.phase === "loading") this.send(socket, this.preparation());
      else this.send(socket, { type: "start", state: snapshot(this.game) });
    } else this.waiting();
    return true;
  }
  message(uid, raw) {
    if (String(raw).length > 1024) return;
    const c = this.clients.get(uid);
    if (!c || c.forfeited) return;
    try {
      const d = JSON.parse(String(raw));
      if (d.type === "ready" && this.game?.phase === "loading") {
        c.ready = true;
        if ([...this.clients.values()].every((c2) => c2.ready && !c2.disconnected)) {
          this.game.phase = "playing";
          this.game.kickoff = 3;
          this.started = Date.now();
          this.broadcast({ type: "start", state: snapshot(this.game) });
        }
        return;
      }
      if (d.type === "ping") {
        this.send(c.socket, { type: "pong", at: d.at });
        return;
      }
      if (d.type === "input" && this.game) {
        const now = Date.now();
        if (d.seq !== void 0 && d.seq !== 0) {
          if (!Number.isSafeInteger(d.seq) || d.seq < 1 || d.seq > 2147483647 || d.seq <= (c.lastSequence || 0) || d.action) return;
          c.lastSequence = d.seq;
          c.lastInput = now;
          c.pendingInput = d;
        } else {
          c.lastInput = now;
          if (d.action) input(this.game, uid, d);
          else c.pendingInput = d;
        }
      }
    } catch {
    }
  }
  leave(uid, socket) {
    const c = this.clients.get(uid);
    if (c && c.socket === socket) {
      c.disconnected = Date.now();
      c.pendingInput = null;
      c.appliedSequence = 0;
      if (this.game) {
        input(this.game, uid, { x: 0, y: 0, action: "bump_cancel" });
        this.broadcast({ type: "notice", message: c.u.name + " \uC5F0\uACB0 \uB04A\uAE40 \xB7 12\uCD08 \uB3D9\uC548 \uC7AC\uC811\uC18D\uC744 \uAE30\uB2E4\uB9BD\uB2C8\uB2E4." });
      } else {
        this.clients.delete(uid);
        if (!this.clients.size) this.close();
        else this.waiting();
      }
    }
  }
  async finish() {
    if (this.finished) return;
    this.finished = true;
    this.finishedAt = Date.now();
    this.onFinished?.();
    const eligible2 = !!this.started && Date.now() - this.started > 15e3;
    for (const [uid, c] of this.clients) {
      let coins = 0;
      const won = this.game.winner === (this.mode === "teams" ? c.side % 2 : c.side);
      try {
        coins = await this.reward(uid, this.id, won, eligible2 && !c.forfeited);
      } catch {
      }
      this.send(c.socket, { type: "result", score: this.game.score, winner: this.game.winner, ranking: this.game.ranking, mode: this.mode, coins, reason: this.game.reason || "time" });
    }
  }
  step() {
    if (this.finished) {
      if (Date.now() - this.finishedAt > 2e4) this.close();
      return;
    }
    if (this.reserved && !this.game && Date.now() - this.created > 3e4) {
      this.broadcast({ type: "error", message: "\uCC38\uAC00\uC790 \uC5F0\uACB0\uC744 \uC644\uB8CC\uD558\uC9C0 \uBABB\uD588\uC5B4\uC694. \uB2E4\uC2DC \uB9E4\uCE6D\uD574\uC8FC\uC138\uC694." });
      this.close();
      return;
    }
    if (Date.now() - this.created > 6e5) {
      this.broadcast({ type: "error", message: "\uB300\uAE30 \uC2DC\uAC04\uC774 \uB9CC\uB8CC\uB418\uC5C8\uC5B4\uC694." });
      this.close();
      return;
    }
    if (!this.game) return;
    if (this.game.phase === "loading") {
      if (Date.now() - this.loadingAt > 3e4) {
        this.broadcast({ type: "error", message: "\uBAA8\uB4E0 \uD50C\uB808\uC774\uC5B4\uC758 \uC900\uBE44\uB97C \uD655\uC778\uD558\uC9C0 \uBABB\uD588\uC5B4\uC694. \uC0C8 \uBC29\uC744 \uB9CC\uB4E4\uC5B4\uC8FC\uC138\uC694." });
        this.close();
      }
      return;
    }
    for (const [uid, c] of this.clients) {
      if (c.pendingInput) {
        input(this.game, uid, c.pendingInput);
        c.appliedSequence = c.pendingInput.seq || 0;
        c.pendingInput = null;
      }
      const inputAge = Date.now() - c.lastInput;
      if (inputAge > 350) input(this.game, uid, { x: 0, y: 0, ...inputAge > 2e3 ? { action: "bump_cancel" } : {} });
      if (!c.forfeited && c.disconnected && Date.now() - c.disconnected > 12e3) {
        c.forfeited = true;
        const p = this.game.players.find((p2) => p2.id === uid);
        p.forfeited = true;
        p.input = { x: 0, y: 0 };
        p.mode = "";
        p.vx = p.vy = 0;
        if (this.game.ball.held === uid) {
          delete this.game.ball.held;
          this.game.ball.z = 0;
        }
        this.game.projectiles = this.game.projectiles.filter((s) => s.owner !== uid);
        if (this.mode === "duel") {
          this.game.phase = "finished";
          this.game.winner = 1 - c.side;
          this.game.reason = "disconnect";
        }
      }
    }
    if (this.mode === "teams") {
      const alive = [0, 1].map((team) => [...this.clients.values()].some((c) => c.side % 2 === team && !c.forfeited));
      if (!alive[0] || !alive[1]) {
        this.game.phase = "finished";
        this.game.winner = alive[0] ? 0 : alive[1] ? 1 : -1;
        this.game.reason = "disconnect";
      }
    } else if (this.mode === "royale" && this.game.players.filter((p) => !p.forfeited).length <= 1) {
      finishGame(this.game);
      this.game.reason = "disconnect";
    }
    const now = Date.now(), tickGapMs = this.lastStepAt ? now - this.lastStepAt : 0;
    this.lastStepAt = now;
    tick(this.game, 1 / 30);
    for (const [uid, c] of this.clients) {
      if (c.appliedSequence) {
        this.game.players.find((p) => p.id === uid).inputAck = c.appliedSequence;
        c.appliedSequence = 0;
      }
    }
    this.frame++;
    this.broadcast({ type: "state", frame: this.frame, tickGapMs, state: snapshot(this.game) });
    if (this.game.phase === "finished") void this.finish();
  }
  close() {
    clearInterval(this.timer);
    for (const c of this.clients.values()) try {
      c.socket.close(1e3, "Room closed");
    } catch {
    }
    this.clients.clear();
    this.dispose();
  }
};

// server/matchmaker.mjs
var MatchQueue = class {
  static {
    __name(this, "MatchQueue");
  }
  constructor(createRoom, persist = async () => {
  }, random2 = () => crypto.getRandomValues(new Uint32Array(1))[0] / 4294967296) {
    this.createRoom = createRoom;
    this.persist = persist;
    this.random = random2;
    this.waiting = /* @__PURE__ */ new Map();
    this.assigned = /* @__PURE__ */ new Map();
    this.busy = false;
  }
  send(socket, data) {
    try {
      if (socket.readyState === 1) socket.send(JSON.stringify(data));
    } catch {
    }
  }
  notify() {
    for (const c of this.waiting.values()) this.send(c.socket, { type: "match_waiting", count: Math.min(4, this.waiting.size), capacity: 4 });
  }
  join(socket, user, animal) {
    const old = this.assigned.get(user.id);
    if (old && old.until > Date.now()) {
      this.send(socket, { type: "error", message: "\uC774\uBBF8 \uBC30\uC815\uB41C \uACBD\uAE30\uAC00 \uC788\uC5B4\uC694. \uACBD\uAE30\uAC00 \uB05D\uB09C \uB4A4 \uB2E4\uC2DC \uB9E4\uCE6D\uD574\uC8FC\uC138\uC694." });
      socket.close(1e3);
      return false;
    }
    if (this.waiting.has(user.id)) {
      this.send(socket, { type: "error", message: "\uC774 \uACC4\uC815\uC740 \uC774\uBBF8 \uB9E4\uCE6D\uC744 \uAE30\uB2E4\uB9AC\uACE0 \uC788\uC5B4\uC694." });
      socket.close(1e3);
      return false;
    }
    this.assigned.delete(user.id);
    this.waiting.set(user.id, { socket, user, animal, lastSeen: Date.now() });
    this.send(socket, { type: "welcome", mode: "queue" });
    this.notify();
    void this.drain();
    return true;
  }
  message(id, socket, raw) {
    const c = this.waiting.get(id);
    if (!c || c.socket !== socket || String(raw).length > 1024) return;
    try {
      const m = JSON.parse(String(raw));
      if (m.type === "ping") {
        c.lastSeen = Date.now();
        this.send(socket, { type: "pong", at: m.at });
      }
    } catch {
    }
  }
  leave(id, socket) {
    if (this.waiting.get(id)?.socket === socket) {
      this.waiting.delete(id);
      this.notify();
    }
  }
  sweep() {
    for (const [id, c] of this.waiting) if (c.socket.readyState !== 1 || Date.now() - c.lastSeen > 45e3) {
      this.waiting.delete(id);
      try {
        c.socket.close(1e3, "Queue expired");
      } catch {
      }
    }
    this.notify();
  }
  async release(code) {
    for (const [id, a] of this.assigned) if (a.code === code) this.assigned.delete(id);
    await this.persist(this.assigned);
  }
  async drain() {
    if (this.busy) return;
    this.busy = true;
    try {
      while (this.waiting.size >= 4) {
        const group = [...this.waiting.values()].slice(0, 4);
        for (const c of group) this.waiting.delete(c.user.id);
        const ticket = crypto.randomUUID();
        for (const c of group) this.assigned.set(c.user.id, { code: ticket, until: Date.now() + 3e5 });
        for (let i = 3; i > 0; i--) {
          const j = Math.floor(this.random() * (i + 1));
          [group[i], group[j]] = [group[j], group[i]];
        }
        const mode = this.random() < 0.5 ? "teams" : "royale";
        try {
          const code = await this.createRoom(mode, group.map((c) => ({ id: c.user.id, animal: c.animal })));
          if (group.some((c) => c.socket.readyState !== 1)) {
            for (const c of group) {
              this.assigned.delete(c.user.id);
              if (c.socket.readyState === 1) this.waiting.set(c.user.id, c);
            }
            await this.persist(this.assigned);
            this.notify();
            continue;
          }
          for (const c of group) this.assigned.set(c.user.id, { code, until: Date.now() + 3e5 });
          await this.persist(this.assigned);
          for (const c of group) this.send(c.socket, { type: "matched", code, mode });
        } catch {
          for (const c of group) {
            this.assigned.delete(c.user.id);
            this.send(c.socket, { type: "error", message: "\uACBD\uAE30\uB97C \uC900\uBE44\uD558\uC9C0 \uBABB\uD588\uC5B4\uC694. \uB2E4\uC2DC \uB9E4\uCE6D\uD574\uC8FC\uC138\uC694." });
            try {
              c.socket.close(1e3);
            } catch {
            }
          }
          await this.persist(this.assigned);
        }
        this.notify();
      }
    } finally {
      this.busy = false;
    }
  }
};

// server/worker.mjs
var accountsFor = /* @__PURE__ */ __name((env) => env.ACCOUNTS.get(env.ACCOUNTS.idFromName("accounts")), "accountsFor");
var matcherFor = /* @__PURE__ */ __name((env) => env.MATCHMAKER.get(env.MATCHMAKER.idFromName("casual-v1"), { locationHint: "apac-ne" }), "matcherFor");
var Accounts = class extends DurableObject {
  static {
    __name(this, "Accounts");
  }
  constructor(ctx, env) {
    super(ctx, env);
    this.ctx = ctx;
    this.service = new AccountService(ctx.storage, env);
  }
  async fetch(request) {
    if (new URL(request.url).pathname.startsWith("/api/payments/")) await this.ctx.storage.setAlarm(Date.now() + 3e4);
    return this.service.handle(request);
  }
  async alarm() {
    await this.ctx.storage.setAlarm(Date.now() + 6e4);
    const count = await this.service.run(() => this.service.payments.retry());
    if (!count) await this.ctx.storage.deleteAlarm();
  }
  user(request) {
    return this.service.user(request);
  }
  reward(id, receipt, won, eligible2) {
    return this.service.reward(id, receipt, won, eligible2);
  }
};
var Matchmaker = class extends DurableObject {
  static {
    __name(this, "Matchmaker");
  }
  constructor(ctx, env) {
    super(ctx, env);
    this.env = env;
    this.queue = new MatchQueue(async (mode, members) => {
      const code = crypto.randomUUID().slice(0, 6).toUpperCase();
      const room = env.ROOMS.get(env.ROOMS.idFromName(code), { locationHint: "apac-ne" });
      const response = await room.fetch(new Request("https://room/init?mode=" + mode, { method: "POST", body: JSON.stringify({ members }) }));
      if (!response.ok) throw Error("Room creation failed");
      return code;
    }, (assigned) => ctx.storage.put("assigned", Object.fromEntries(assigned)));
    ctx.blockConcurrencyWhile(async () => {
      this.queue.assigned = new Map(Object.entries(await ctx.storage.get("assigned") || {}));
    });
    this.timer = null;
  }
  arm() {
    if (!this.timer && this.queue.waiting.size) this.timer = setTimeout(() => {
      this.timer = null;
      this.queue.sweep();
      this.arm();
    }, 5e3);
  }
  release(code) {
    return this.queue.release(code);
  }
  async fetch(request) {
    if (request.headers.get("upgrade")?.toLowerCase() !== "websocket") return new Response("WebSocket required", { status: 426 });
    const u = await accountsFor(this.env).user(request), animal = new URL(request.url).searchParams.get("animal");
    if (!u || !ANIMALS[animal] || !u.unlocked.includes(animal)) return new Response("Unauthorized", { status: 403 });
    const [client, server] = Object.values(new WebSocketPair());
    server.accept();
    if (this.queue.join(server, u, animal)) {
      this.arm();
      server.addEventListener("message", (e) => this.queue.message(u.id, server, e.data));
      server.addEventListener("close", () => this.queue.leave(u.id, server));
      server.addEventListener("error", () => this.queue.leave(u.id, server));
    }
    return new Response(null, { status: 101, webSocket: client });
  }
};
var GameRoom = class extends DurableObject {
  static {
    __name(this, "GameRoom");
  }
  constructor(ctx, env) {
    super(ctx, env);
    this.ctx = ctx;
    this.env = env;
    this.room = null;
  }
  async fetch(request) {
    const url = new URL(request.url);
    if (url.pathname === "/init") {
      const body = request.method === "POST" ? await request.json() : {};
      await this.ctx.storage.put({ created: Date.now(), mode: url.searchParams.get("mode") || "duel", members: body.members || null });
      return json({ ok: true });
    }
    if (request.headers.get("upgrade")?.toLowerCase() !== "websocket") return new Response("WebSocket required", { status: 426 });
    if (!await this.ctx.storage.get("created")) return new Response("Room not found", { status: 404 });
    if (await this.ctx.storage.get("ended")) return new Response("Room finished", { status: 410 });
    const accounts = accountsFor(this.env), u = await accounts.user(request), animal = url.searchParams.get("animal");
    if (!u || !ANIMALS[animal] || !u.unlocked.includes(animal)) return new Response("Unauthorized", { status: 403 });
    const members = await this.ctx.storage.get("members"), mode = await this.ctx.storage.get("mode") || "duel";
    if (members && !members.some((m) => m.id === u.id && m.animal === animal)) return new Response("Reserved match", { status: 403 });
    if (!this.room) {
      const code = url.pathname.split("/")[2];
      const release2 = /* @__PURE__ */ __name(() => {
        if (members) void matcherFor(this.env).release(code).catch(() => {
        });
      }, "release");
      this.room = new Room(code, (...args) => accounts.reward(...args), () => {
        this.room = null;
        void this.ctx.storage.put("ended", true);
        release2();
      }, mode);
      this.room.reserved = members;
      this.room.onFinished = release2;
    }
    const [client, server] = Object.values(new WebSocketPair());
    server.accept();
    if (this.room.join(server, u, animal)) {
      const room = this.room;
      server.addEventListener("message", (e) => room.message(u.id, e.data));
      server.addEventListener("close", () => room.leave(u.id, server));
      server.addEventListener("error", () => room.leave(u.id, server));
    }
    return new Response(null, { status: 101, webSocket: client });
  }
};
var worker_default = { async fetch(request, env) {
  const url = new URL(request.url);
  if (url.pathname.startsWith("/unity/Build/") && url.pathname.endsWith(".br")) {
    const asset = await env.ASSETS.fetch(request);
    if (!asset.ok) return asset;
    const headers = new Headers(asset.headers);
    headers.set("content-encoding", "br");
    headers.set("content-type", url.pathname.endsWith(".wasm.br") ? "application/wasm" : url.pathname.endsWith(".js.br") ? "application/javascript" : "application/octet-stream");
    headers.delete("content-length");
    return new Response(asset.body, { status: asset.status, headers, encodeBody: "manual" });
  }
  const origin = request.headers.get("origin");
  if (origin && origin !== url.origin) return new Response("Forbidden", { status: 403 });
  if (url.pathname === "/ws/match") return matcherFor(env).fetch(request);
  if (url.pathname.startsWith("/api/")) {
    const accounts = accountsFor(env);
    if (url.pathname === "/api/room" && request.method === "POST") {
      if (!await accounts.user(request.clone())) return json({ error: "\uB85C\uADF8\uC778\uC774 \uD544\uC694\uD574\uC694." }, 401);
      const body = await request.json().catch(() => ({})), mode = body.mode || "duel";
      if (!MODES.includes(mode)) return json({ error: "\uC9C0\uC6D0\uD558\uC9C0 \uC54A\uB294 \uBAA8\uB4DC\uC608\uC694." }, 400);
      const code = crypto.randomUUID().slice(0, 6).toUpperCase(), room = env.ROOMS.get(env.ROOMS.idFromName(code), ["KR", "JP", "TW"].includes(request.cf?.country) ? { locationHint: "apac-ne" } : {});
      await room.fetch(new Request("https://room/init?mode=" + mode));
      return json({ code, mode });
    }
    return accounts.fetch(request);
  }
  if (/^\/ws\/[A-F0-9]{6}$/.test(url.pathname)) return env.ROOMS.get(env.ROOMS.idFromName(url.pathname.split("/")[2])).fetch(request);
  return env.ASSETS.fetch(request);
} };
export {
  Accounts,
  GameRoom,
  Matchmaker,
  worker_default as default
};
//# sourceMappingURL=worker.js.map
