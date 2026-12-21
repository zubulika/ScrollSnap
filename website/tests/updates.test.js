import assert from "node:assert/strict";
import { test } from "node:test";
import handler from "../api/updates.js";

const releaseUrl = "https://api.github.com/repos/zubulika/ScrollSnap/releases/latest";

function prepare(t, fetchImplementation, token = "test-token") {
  const originalFetch = globalThis.fetch;
  const originalToken = process.env.GITHUB_TOKEN;
  globalThis.fetch = fetchImplementation;
  if (token === null) delete process.env.GITHUB_TOKEN;
  else process.env.GITHUB_TOKEN = token;
  t.after(() => {
    globalThis.fetch = originalFetch;
    if (originalToken === undefined) delete process.env.GITHUB_TOKEN;
    else process.env.GITHUB_TOKEN = originalToken;
  });
}

function responseRecorder() {
  return {
    headers: {},
    statusCode: 0,
    setHeader(name, value) { this.headers[name.toLowerCase()] = value; },
    end(body) { this.body = body; }
  };
}

function request(path, method = "GET") {
  return { method, url: `/api/updates?path=${encodeURIComponent(path)}`, headers: { host: "scroll-snap-gray.vercel.app" } };
}

function releaseResponse(assets) {
  return new Response(JSON.stringify({ assets }), { status: 200 });
}

test("serves authenticated Velopack feed metadata", async t => {
  const feed = "{\"releases\":[]}";
  const calls = [];
  prepare(t, async (url, options) => {
    calls.push({ url, options });
    if (url === releaseUrl) {
      return releaseResponse([{ name: "releases.win.json", browser_download_url: "https://github.com/zubulika/ScrollSnap/releases/download/v1.0.2/releases.win.json" }]);
    }
    return new Response(feed, { status: 200 });
  });

  const result = responseRecorder();
  await handler(request("releases.win.json"), result);

  assert.equal(result.statusCode, 200);
  assert.equal(result.body.toString(), feed);
  assert.equal(result.headers["content-type"], "application/json; charset=utf-8");
  assert.equal(result.headers["cache-control"], "public, s-maxage=60, stale-while-revalidate=300");
  assert.equal(calls[0].url, releaseUrl);
  assert.equal(calls[0].options.headers.Authorization, "Bearer test-token");
});

test("redirects Velopack package downloads to GitHub", async t => {
  const packageUrl = "https://github.com/zubulika/ScrollSnap/releases/download/v1.0.2/ScrollSnap-1.0.2-full.nupkg";
  prepare(t, async url => {
    assert.equal(url, releaseUrl);
    return releaseResponse([{ name: "ScrollSnap-1.0.2-full.nupkg", browser_download_url: packageUrl }]);
  });

  const result = responseRecorder();
  await handler(request("ScrollSnap-1.0.2-full.nupkg"), result);

  assert.equal(result.statusCode, 302);
  assert.equal(result.headers.location, packageUrl);
  assert.equal(result.headers["cache-control"], "public, s-maxage=3600, stale-while-revalidate=86400");
  assert.equal(result.body, undefined);
});

test("reports rate limiting without exposing upstream details", async t => {
  prepare(t, async () => new Response("rate limited", { status: 403, headers: { "retry-after": "60" } }));

  const result = responseRecorder();
  await handler(request("RELEASES"), result);

  assert.equal(result.statusCode, 503);
  assert.equal(result.headers["retry-after"], "60");
  assert.equal(result.body, JSON.stringify({ error: "GitHub could not provide release information." }));
});

test("rejects unknown asset names without calling GitHub", async t => {
  let called = false;
  prepare(t, async () => { called = true; return new Response("unexpected"); });

  const result = responseRecorder();
  await handler(request("../../secret"), result);

  assert.equal(result.statusCode, 404);
  assert.equal(called, false);
});

test("reports a missing production token", async t => {
  let called = false;
  prepare(t, async () => { called = true; return new Response("unexpected"); }, null);

  const result = responseRecorder();
  await handler(request("RELEASES"), result);

  assert.equal(result.statusCode, 503);
  assert.equal(called, false);
});