const repository = "zubulika/ScrollSnap";
const latestReleaseUrl = `https://api.github.com/repos/${repository}/releases/latest`;
const downloadPrefix = `https://github.com/${repository}/releases/download/`;
const feedFiles = new Set(["RELEASES", "assets.win.json", "releases.win.json"]);

function sendError(response, status, message) {
  response.statusCode = status;
  response.setHeader("Cache-Control", "no-store");
  response.setHeader("Content-Type", "application/json; charset=utf-8");
  response.end(JSON.stringify({ error: message }));
}

export default async function handler(request, response) {
  if (request.method !== "GET") {
    response.setHeader("Allow", "GET");
    sendError(response, 405, "Only GET requests are supported.");
    return;
  }

  const assetName = new URL(request.url ?? "/", `https://${request.headers.host ?? "localhost"}`).searchParams.get("path") ?? "";
  const isFeed = feedFiles.has(assetName);
  const isPackage = /^ScrollSnap-[A-Za-z0-9][A-Za-z0-9._-]*\.nupkg$/i.test(assetName);
  if (!/^[A-Za-z0-9._-]+$/.test(assetName) || (!isFeed && !isPackage)) {
    sendError(response, 404, "The requested update asset was not found.");
    return;
  }

  const token = process.env.GITHUB_TOKEN;
  if (!token) {
    sendError(response, 503, "The update service is not configured.");
    return;
  }

  let releaseResponse;
  try {
    releaseResponse = await fetch(latestReleaseUrl, {
      headers: {
        Accept: "application/vnd.github+json",
        Authorization: `Bearer ${token}`,
        "User-Agent": "Scroll-Snapper-Updater",
        "X-GitHub-Api-Version": "2022-11-28"
      }
    });
  } catch {
    sendError(response, 502, "Could not reach the release service.");
    return;
  }

  if (!releaseResponse.ok) {
    const retryAfter = releaseResponse.headers.get("retry-after");
    if (retryAfter) response.setHeader("Retry-After", retryAfter);
    sendError(response, releaseResponse.status === 403 || releaseResponse.status === 429 ? 503 : 502,
      "GitHub could not provide release information.");
    return;
  }

  let release;
  try {
    release = await releaseResponse.json();
  } catch {
    sendError(response, 502, "GitHub returned invalid release information.");
    return;
  }

  const asset = release.assets?.find(candidate => candidate.name === assetName);
  if (!asset || typeof asset.browser_download_url !== "string" || !asset.browser_download_url.startsWith(downloadPrefix)) {
    sendError(response, 404, "The requested update asset was not found in the latest release.");
    return;
  }

  if (!isFeed) {
    response.statusCode = 302;
    response.setHeader("Cache-Control", "public, s-maxage=3600, stale-while-revalidate=86400");
    response.setHeader("Location", asset.browser_download_url);
    response.end();
    return;
  }

  let feedResponse;
  try {
    feedResponse = await fetch(asset.browser_download_url);
  } catch {
    sendError(response, 502, "Could not download update information.");
    return;
  }

  if (!feedResponse.ok) {
    sendError(response, 502, "Could not download update information.");
    return;
  }

  const content = Buffer.from(await feedResponse.arrayBuffer());
  if (content.byteLength > 1024 * 1024) {
    sendError(response, 502, "The update feed is unexpectedly large.");
    return;
  }

  response.statusCode = 200;
  response.setHeader("Cache-Control", "public, s-maxage=60, stale-while-revalidate=300");
  response.setHeader("Content-Type", assetName === "RELEASES" ? "text/plain; charset=utf-8" : "application/json; charset=utf-8");
  response.end(content);
}