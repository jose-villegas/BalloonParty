// Bakes the logo to frames and a video: opens logo_standalone.html in headless Chrome, holds it at each frame's
// time with at(ms), captures the frame, then has ffmpeg join the frames and sound/closet.wav into an MP4.
// Talks to Chrome over its DevTools protocol with Node's own WebSocket and fetch, so it needs no packages.
//
//   node build_standalone.js && node bake.js        # -> baked/frames/*.png, baked/studio_logo.mp4
//   node bake.js --mux                              # the frames already baked, with the sound again
//
// CHROME overrides where Chrome is; FFMPEG where ffmpeg is.
const { spawn, execFileSync } = require("child_process");
const fs = require("fs");
const os = require("os");
const path = require("path");
const { pathToFileURL } = require("url");

const FPS = 60;
const WIDTH = 1920;                  // the 1672×941 frame drawn 1920 wide, cropped to 1080 high for the video
const HEIGHT = 1080;
const PORT = 9333;
const HERE = __dirname;
const OUT = path.join(HERE, "baked");
const FRAMES = path.join(OUT, "frames");
const SOUND = path.join(HERE, "sound", "closet.wav");
const CHROME = process.env.CHROME || "C:/Program Files/Google/Chrome/Application/chrome.exe";
const FFMPEG = process.env.FFMPEG || "ffmpeg";

const sleep = ms => new Promise(r => setTimeout(r, ms));

async function devtools() {
  for (let i = 0; i < 100; i++) {
    try {
      const targets = await (await fetch(`http://127.0.0.1:${PORT}/json`)).json();
      const page = targets.find(t => t.type === "page");
      if (page) {
        return page.webSocketDebuggerUrl;
      }
    } catch {
      // Chrome is still starting.
    }
    await sleep(100);
  }
  throw new Error("Chrome did not open its DevTools port");
}

function session(url) {
  const ws = new WebSocket(url);
  const waiting = new Map();
  let next = 1;
  ws.onmessage = e => {
    const msg = JSON.parse(e.data);
    if (msg.id && waiting.has(msg.id)) {
      const { resolve, reject } = waiting.get(msg.id);
      waiting.delete(msg.id);
      if (msg.error) {
        reject(new Error(msg.error.message));
      } else {
        resolve(msg.result);
      }
    }
  };
  const send = (method, params = {}) => new Promise((resolve, reject) => {
    const id = next++;
    waiting.set(id, { resolve, reject });
    ws.send(JSON.stringify({ id, method, params }));
  });
  const opened = new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = reject; });
  return { opened, send, close: () => ws.close() };
}

async function evaluate(send, expression) {
  const r = await send("Runtime.evaluate", { expression, awaitPromise: true, returnByValue: true });
  if (r.exceptionDetails) {
    throw new Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text);
  }
  return r.result.value;
}

async function main() {
  if (!process.argv.includes("--mux")) {
    await bakeFrames();
  }
  mux();
}

async function bakeFrames() {
  const page = path.join(HERE, "logo_standalone.html");
  if (!fs.existsSync(page)) {
    throw new Error("logo_standalone.html is missing: run node build_standalone.js first");
  }
  fs.rmSync(FRAMES, { recursive: true, force: true });
  fs.mkdirSync(FRAMES, { recursive: true });

  const profile = fs.mkdtempSync(path.join(os.tmpdir(), "logo-bake-"));
  const chrome = spawn(CHROME, ["--headless=new", `--remote-debugging-port=${PORT}`, `--user-data-dir=${profile}`,
    "--hide-scrollbars", "--force-device-scale-factor=1", "about:blank"], { stdio: "ignore" });
  try {
    const { opened, send, close } = session(await devtools());
    await opened;
    await send("Emulation.setDeviceMetricsOverride", { width: WIDTH, height: 1200, deviceScaleFactor: 1, mobile: false });
    await send("Page.enable");
    await send("Page.navigate", { url: pathToFileURL(page).href });
    await evaluate(send, `new Promise(r => document.readyState === "complete" ? r() : addEventListener("load", r))`);
    // Every piece decoded before the first frame, so none is caught half drawn.
    await evaluate(send, `Promise.all([...document.querySelectorAll("image")].map(i => new Promise(r => {
      const img = new Image(); img.onload = img.onerror = r; img.src = i.getAttribute("href"); }))).then(() =>
      new Promise(r => setTimeout(r, 500)))`);
    const end = await evaluate(send, `(() => {
      document.getElementById("replay").style.display = "none";
      document.body.style.cssText += "display:block;margin:0;";
      const f = document.getElementById("frame");
      f.style.cssText += "width:${WIDTH}px;margin:0;";
      return T.end; })()`);
    const box = await evaluate(send, `(() => { const r = document.getElementById("frame").getBoundingClientRect();
      return { x: r.x, y: r.y, w: r.width, h: r.height }; })()`);
    const top = box.y + Math.floor((box.h - HEIGHT) / 2);
    const count = Math.round(end / 1000 * FPS) + 1;
    for (let i = 0; i < count; i++) {
      const ms = i * 1000 / FPS;
      await evaluate(send, `at(${ms})`);
      const shot = await send("Page.captureScreenshot",
        { format: "png", clip: { x: box.x, y: top, width: WIDTH, height: HEIGHT, scale: 1 } });
      fs.writeFileSync(path.join(FRAMES, `${String(i).padStart(4, "0")}.png`), Buffer.from(shot.data, "base64"));
      if (i % 30 === 0) {
        process.stdout.write(`frame ${i + 1}/${count}\r`);
      }
    }
    close();
    console.log(`${count} frames, ${WIDTH}×${HEIGHT} at ${FPS} fps`);
  } finally {
    chrome.kill();
  }
}

function mux() {
  const args = ["-y", "-loglevel", "error", "-framerate", String(FPS), "-i", path.join(FRAMES, "%04d.png")];
  if (fs.existsSync(SOUND)) {
    args.push("-i", SOUND, "-c:a", "aac", "-b:a", "192k", "-shortest");
  }
  args.push("-c:v", "libx264", "-preset", "slow", "-crf", "14", "-pix_fmt", "yuv420p", "-movflags", "+faststart",
    path.join(OUT, "studio_logo.mp4"));
  execFileSync(FFMPEG, args, { stdio: "inherit" });
  console.log("baked/studio_logo.mp4");
}

main().catch(e => { console.error(e.message); process.exit(1); });
