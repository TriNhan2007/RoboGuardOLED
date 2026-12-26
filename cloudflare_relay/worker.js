/**
 * RoboGuard OLED — Cloudflare Workers Relay (ZERO-BINDING, Single-file, Free Tier)
 * No Durable Object or KV binding required!
 * Just paste into Cloudflare Worker editor -> Deploy -> add Secret ADMIN_SECRET.
 */

const STATE = {
  requests: [],      // [{ id, devName, modName, summary, code, sha256, status, complaint, timestamp, sessionToken }]
  blockedDevs: new Set(),
  approvedDevs: new Set(["Admin"]),
  frames: new Map(), // sessionToken -> { bytes: ArrayBuffer, ts: number, devName: string }
};

function isAdmin(request, env) {
  const secret = String((env && env.ADMIN_SECRET) || "").trim();
  if (!secret) return false;
  const provided = String(request.headers.get("X-Admin-Secret") || "").trim();
  return provided.length > 0 && provided === secret;
}

function json(obj, status = 200) {
  return new Response(JSON.stringify(obj), {
    status,
    headers: {
      "Content-Type": "application/json; charset=utf-8",
      "Cache-Control": "no-store",
      "Access-Control-Allow-Origin": "*",
      "Access-Control-Allow-Headers": "Content-Type, X-Admin-Secret",
      "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
    },
  });
}

export default {
  async fetch(request, env) {
    if (request.method === "OPTIONS") return json({ ok: true });

    const url = new URL(request.url);
    const path = url.pathname;

    if (path === "/" || path === "/health") {
      return json({
        ok: true,
        service: "roboguard-relay",
        requests: STATE.requests.length,
        activeStreams: STATE.frames.size,
      });
    }

    // DEV submits a .rgmod / patch request
    if (path === "/api/patch/submit" && request.method === "POST") {
      const body = await request.json().catch(() => null);
      if (!body || !body.devName) return json({ ok: false, error: "Missing devName" }, 400);
      const dev = String(body.devName).trim();
      if (STATE.blockedDevs.has(dev.toLowerCase())) {
        return json({ ok: false, blocked: true, error: "Developer is blocked by Admin" }, 403);
      }

      const id = Math.random().toString(36).slice(2, 8).toUpperCase();
      const item = {
        id,
        devName: dev,
        modName: String(body.modName || "CustomMod").slice(0, 80),
        summary: String(body.summary || "").slice(0, 400),
        code: String(body.code || "").slice(0, 60000),
        sha256: String(body.sha256 || "").slice(0, 80),
        sessionToken: String(body.sessionToken || "").slice(0, 40),
        status: "Pending",
        complaint: "",
        timestamp: new Date().toISOString(),
      };
      STATE.requests.unshift(item);
      if (STATE.requests.length > 100) STATE.requests.length = 100;
      return json({ ok: true, id, status: "Pending" });
    }

    // DEV checks whether they are blocked/approved
    if (path === "/api/dev/status" && request.method === "GET") {
      const dev = (url.searchParams.get("dev") || "").trim().toLowerCase();
      return json({
        ok: true,
        blocked: STATE.blockedDevs.has(dev),
        approved: STATE.approvedDevs.has(dev),
      });
    }

    // ADMIN lists all requests + active screen sessions
    if (path === "/api/patch/list" && request.method === "GET") {
      if (!isAdmin(request, env)) return json({ ok: false, error: "Unauthorized" }, 401);
      const now = Date.now();
      const activeSessions = [];
      for (const [token, info] of STATE.frames.entries()) {
        if (now - info.ts < 15000) {
          activeSessions.push({ sessionToken: token, devName: info.devName, ageMs: now - info.ts });
        }
      }
      return json({
        ok: true,
        requests: STATE.requests,
        blockedDevs: Array.from(STATE.blockedDevs),
        activeSessions,
      });
    }

    // ADMIN approves or blocks a request/developer
    if (path === "/api/patch/decision" && request.method === "POST") {
      if (!isAdmin(request, env)) return json({ ok: false, error: "Unauthorized" }, 401);
      const body = await request.json().catch(() => null);
      if (!body || !body.id || !body.status) return json({ ok: false, error: "Missing id/status" }, 400);

      const req = STATE.requests.find((r) => r.id === body.id);
      if (!req) return json({ ok: false, error: "Request not found" }, 404);

      const status = body.status === "Approved" ? "Approved" : "Blocked";
      req.status = status;
      req.complaint = String(body.complaint || "");
      const devKey = req.devName.toLowerCase();
      if (status === "Blocked") {
        STATE.blockedDevs.add(devKey);
        STATE.approvedDevs.delete(devKey);
        if (req.sessionToken) STATE.frames.delete(req.sessionToken);
      } else {
        STATE.approvedDevs.add(devKey);
      }
      return json({ ok: true, id: req.id, status });
    }

    // DEV pushes live JPEG frame
    if (path === "/api/screen/frame" && request.method === "POST") {
      const session = (url.searchParams.get("session") || "").trim();
      const dev = (url.searchParams.get("dev") || "Dev").trim();
      if (!session) return json({ ok: false, error: "Missing session" }, 400);
      if (STATE.blockedDevs.has(dev.toLowerCase())) {
        STATE.frames.delete(session);
        return json({ ok: false, blocked: true }, 403);
      }
      const bytes = await request.arrayBuffer();
      if (bytes.byteLength > 500 && bytes.byteLength < 600000) {
        STATE.frames.set(session, { bytes, ts: Date.now(), devName: dev });
      }
      return json({ ok: true, blocked: false });
    }

    // ADMIN fetches latest JPEG frame for live monitoring
    if (path === "/api/screen/latest" && request.method === "GET") {
      if (!isAdmin(request, env)) return json({ ok: false, error: "Unauthorized" }, 401);
      const session = (url.searchParams.get("session") || "").trim();
      const info = STATE.frames.get(session);
      if (!info) return new Response(null, { status: 204 });
      return new Response(info.bytes, {
        status: 200,
        headers: {
          "Content-Type": "image/jpeg",
          "Cache-Control": "no-store",
          "Access-Control-Allow-Origin": "*",
        },
      });
    }

    return json({ ok: false, error: "Not found" }, 404);
  },
};
