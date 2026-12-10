// The browser side of Questfall: a frame loop, the canvas, the keyboard and
// PC-speaker style sounds. All game logic and drawing happen in C#; this module
// copies the 320x200 palette-indexed framebuffer to the canvas each frame.

const W = 320;
const H = 200;
const pixels = new Uint8Array(W * H);
const palette = new Uint8Array(768);

let exports = null;
let canvas = null;
let ctx = null;
let image = null;
let rgba = null;
let running = false;
let started = performance.now();
let audio = null;
let keysBound = false;

// ------------------------------------------------------------------ settings

export function setting(name, fallback) {
  try {
    const v = localStorage.getItem(`questfall.${name}`);
    return v === null ? fallback : v === "1";
  } catch {
    return fallback;
  }
}

export function setSetting(name, value) {
  try {
    localStorage.setItem(`questfall.${name}`, value ? "1" : "0");
  } catch {
    // Private mode: the setting lasts for this visit only.
  }
  if (name === "crt") document.getElementById("screen-wrap")?.classList.toggle("crt", value);
}

const ZOOMS = ["fit", "2", "3", "4"];

/** Screen size: "fit" fills the window; "2", "3", "4" are sharp whole multiples of 320x200. */
export function zoom() {
  try {
    const z = localStorage.getItem("questfall.zoom");
    return ZOOMS.includes(z) ? z : "fit";
  } catch {
    return "fit";
  }
}

export function setZoom(z) {
  if (!ZOOMS.includes(z)) z = "fit";
  try {
    localStorage.setItem("questfall.zoom", z);
  } catch {
    // Lasts for this visit only.
  }
  applyZoom(z);
}

function applyZoom(z) {
  const wrap = document.getElementById("screen-wrap");
  if (!wrap) return;
  ZOOMS.forEach((name) => wrap.classList.toggle(`zoom-${name}`, name === z));
}

// ---------------------------------------------------------------- the screen

async function getExports() {
  if (exports) return exports;
  const { getAssemblyExports } = await globalThis.getDotnetRuntime(0);
  const all = await getAssemblyExports("Questfall.Web.dll");
  exports = all.Questfall.Web.Interop;
  return exports;
}

export function present(pixelView, paletteView) {
  pixelView.copyTo(pixels);
  paletteView.copyTo(palette);
  pixelView.dispose?.();
  paletteView.dispose?.();
}

function draw() {
  if (!ctx) return;
  for (let i = 0, j = 0; i < pixels.length; i++, j += 4) {
    const p = pixels[i] * 3;
    rgba[j] = palette[p];
    rgba[j + 1] = palette[p + 1];
    rgba[j + 2] = palette[p + 2];
    rgba[j + 3] = 255;
  }
  ctx.putImageData(image, 0, 0);
}

function loop(now) {
  if (!running) return;
  exports?.Frame((now - started) / 1000);
  draw();
  requestAnimationFrame(loop);
}

/** Attach to the canvas on the page (again after navigating back to it) and run the loop. */
export async function start() {
  await getExports();
  canvas = document.getElementById("screen");
  if (!canvas) return;
  ctx = canvas.getContext("2d", { alpha: false });
  image = ctx.createImageData(W, H);
  rgba = image.data;
  document.getElementById("screen-wrap")?.classList.toggle("crt", setting("crt", true));
  applyZoom(zoom());
  bindKeys();
  bindTouch();
  if (!running) {
    running = true;
    requestAnimationFrame(loop);
  }
}

export function stop() {
  running = false;
}

// ------------------------------------------------------------------- input

const HANDLED = new Set([
  "ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight", "KeyW", "KeyA", "KeyS", "KeyD", "Enter", "NumpadEnter", "Space",
  "KeyR", "KeyF", "KeyP", "KeyH", "F1", "Escape", "Backspace", "Digit1", "Digit2", "Digit3", "Digit4", "KeyN",
  "Numpad1", "Numpad2", "Numpad3", "Numpad4", "Numpad6", "Numpad8", "KeyQ",
]);

function bindKeys() {
  if (keysBound) return;
  keysBound = true;
  // Toolbar buttons should not keep the focus, or Enter would press them again.
  document.addEventListener("click", (e) => {
    const b = e.target instanceof Element ? e.target.closest(".toolbar button") : null;
    if (b instanceof HTMLElement) b.blur();
  });
  window.addEventListener("keydown", (e) => {
    if (!running || !document.getElementById("screen")) return;
    if (e.target instanceof HTMLElement && ["INPUT", "TEXTAREA", "BUTTON", "A"].includes(e.target.tagName) && e.code === "Enter") return;
    if (!HANDLED.has(e.code) || e.ctrlKey || e.metaKey || e.altKey) return;
    e.preventDefault();
    unlockAudio();
    exports?.Key(e.code);
  });
}

function bindTouch() {
  document.querySelectorAll("[data-key]").forEach((b) => {
    if (b.dataset.bound) return;
    b.dataset.bound = "1";
    b.addEventListener("pointerdown", (e) => {
      e.preventDefault();
      unlockAudio();
      exports?.Key(b.dataset.key);
    });
  });
}

// ------------------------------------------------------------------- sound

function unlockAudio() {
  if (!audio) {
    try {
      audio = new AudioContext();
    } catch {
      return;
    }
  }
  if (audio.state === "suspended") audio.resume();
}

/** A square-wave note, like the PC speaker: [frequency Hz, length s] in sequence. */
function tune(notes, volume = 0.06) {
  if (!audio || !setting("sound", true)) return;
  let t = audio.currentTime;
  for (const [freq, len] of notes) {
    if (freq > 0) {
      const o = audio.createOscillator();
      const g = audio.createGain();
      o.type = "square";
      o.frequency.value = freq;
      g.gain.setValueAtTime(volume, t);
      g.gain.setValueAtTime(volume, t + len * 0.8);
      g.gain.linearRampToValueAtTime(0, t + len);
      o.connect(g).connect(audio.destination);
      o.start(t);
      o.stop(t + len);
    }
    t += len;
  }
}

function slide(from, to, len, volume = 0.06) {
  if (!audio || !setting("sound", true)) return;
  const t = audio.currentTime;
  const o = audio.createOscillator();
  const g = audio.createGain();
  o.type = "square";
  o.frequency.setValueAtTime(from, t);
  o.frequency.exponentialRampToValueAtTime(to, t + len);
  g.gain.setValueAtTime(volume, t);
  g.gain.linearRampToValueAtTime(0, t + len);
  o.connect(g).connect(audio.destination);
  o.start(t);
  o.stop(t + len);
}

const SOUNDS = {
  Step: () => tune([[110, 0.03]], 0.03),
  Bump: () => tune([[70, 0.06]], 0.05),
  Encounter: () => tune([[220, 0.07], [0, 0.02], [220, 0.07], [330, 0.12]]),
  Hit: () => slide(600, 200, 0.08),
  Critical: () => slide(1200, 150, 0.16, 0.08),
  Miss: () => slide(300, 250, 0.06, 0.03),
  Hurt: () => slide(200, 60, 0.14, 0.08),
  Kill: () => tune([[392, 0.06], [523, 0.06], [659, 0.1]]),
  LevelUp: () => tune([[523, 0.08], [659, 0.08], [784, 0.08], [1047, 0.2]]),
  Gold: () => tune([[988, 0.05], [1319, 0.12]], 0.04),
  Food: () => tune([[440, 0.06], [554, 0.1]], 0.04),
  Item: () => tune([[659, 0.08], [784, 0.08], [988, 0.16]]),
  Potion: () => slide(300, 900, 0.25, 0.05),
  Heal: () => tune([[523, 0.1], [659, 0.1], [784, 0.1], [1047, 0.25]], 0.05),
  Fled: () => slide(500, 1200, 0.15, 0.04),
  FleeFailed: () => tune([[150, 0.1], [120, 0.15]]),
  Starving: () => tune([[90, 0.15]], 0.06),
  Clue: () => tune([[784, 0.06], [988, 0.06], [784, 0.1]], 0.035),
  Buy: () => tune([[1319, 0.05], [1568, 0.1]], 0.04),
  NoMoney: () => tune([[200, 0.08], [150, 0.12]], 0.05),
  Merchant: () => tune([[523, 0.07], [659, 0.07], [523, 0.1]], 0.04),
  Victory: () => tune([[523, 0.12], [523, 0.12], [523, 0.12], [698, 0.3], [0, 0.05], [659, 0.12], [698, 0.12], [784, 0.5]]),
  Death: () => tune([[392, 0.25], [370, 0.25], [349, 0.25], [330, 0.6]], 0.07),
};

export function play(names) {
  // Several events in one move: play the most important one.
  const order = ["Death", "Victory", "LevelUp", "Critical", "Kill", "Hurt", "Item", "Heal", "Encounter", "Hit", "Miss", "Potion", "Gold", "Food", "Fled", "FleeFailed", "Starving", "Clue", "Buy", "NoMoney", "Merchant", "Bump", "Step"];
  const list = names.split(",");
  const pick = order.find((n) => list.includes(n));
  if (pick) SOUNDS[pick]?.();
}
