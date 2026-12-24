let database;

const visitCookie = 'captain-roger-last-visit';
const visitMaxAge = 400 * 24 * 60 * 60;
const threeDays = 3 * 24 * 60 * 60 * 1000;
const greetingKey = 'captain-roger-greeting';
const nicknames = ['mush', 'shag', 'hen'];
let greeting;

function pick(items) {
  return items[Math.floor(Math.random() * items.length)];
}

function chooseGreeting(now, lastVisit) {
  const hour = now.getHours();
  const timeGreeting = hour < 12 ? 'Morning' : hour < 18 ? 'Afternoon' : 'Evening';
  const away = lastVisit > 0 && now.getTime() - lastVisit >= threeDays;
  const [words, punctuation] = away
    ? ['Where the fuck have you been', '?']
    : pick([["Y'right", '?'], [timeGreeting, '.'], ['How are ya', '?']]);
  return `${words}, ${pick(nicknames)}${punctuation}`;
}

function readLastVisit() {
  try {
    const prefix = `${visitCookie}=`;
    const cookie = document.cookie.split(/;\s*/).find(entry => entry.startsWith(prefix));
    return Number(cookie?.slice(prefix.length)) || 0;
  } catch {
    return 0;
  }
}

function recordVisit() {
  try {
    const secure = location.protocol === 'https:' ? '; Secure' : '';
    document.cookie = `${visitCookie}=${Date.now()}; Path=/; Max-Age=${visitMaxAge}; SameSite=Lax${secure}`;
  } catch {
    // Browsers that block cookies can still choose a normal greeting.
  }
}

function recordVisibleVisit() {
  if (document.visibilityState === 'visible') recordVisit();
}

export function openGreeting() {
  if (greeting) return greeting;

  const entry = performance.getEntriesByType('navigation')[0];
  try {
    if (entry?.type === 'reload' || entry?.type === 'back_forward') {
      greeting = sessionStorage.getItem(greetingKey);
    }
    greeting ||= chooseGreeting(new Date(), readLastVisit());
    sessionStorage.setItem(greetingKey, greeting);
  } catch {
    greeting ||= chooseGreeting(new Date(), readLastVisit());
  }

  recordVisit();
  document.addEventListener('visibilitychange', recordVisit);
  window.addEventListener('pagehide', recordVisibleVisit);
  window.setInterval(recordVisibleVisit, 60_000);
  return greeting;
}

function getDatabase() {
  database ??= new Promise((resolve, reject) => {
    const open = indexedDB.open('captain-roger', 1);
    open.onupgradeneeded = () => open.result.createObjectStore('attempts', { keyPath: 'id' });
    open.onsuccess = () => resolve(open.result);
    open.onerror = () => reject(open.error);
  }).catch(error => {
    database = undefined;
    throw error;
  });
  return database;
}

export async function readAttempts() {
  const db = await getDatabase();
  return new Promise((resolve, reject) => {
    const request = db.transaction('attempts').objectStore('attempts').getAll();
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
}

export async function saveAttempt(attempt) {
  const db = await getDatabase();
  await new Promise((resolve, reject) => {
    const transaction = db.transaction('attempts', 'readwrite');
    transaction.objectStore('attempts').put(attempt);
    transaction.oncomplete = resolve;
    transaction.onabort = () => reject(transaction.error);
    transaction.onerror = () => reject(transaction.error);
  });
}

export async function offlineReady() {
  if (!('serviceWorker' in navigator)) return false;
  await navigator.serviceWorker.ready;
  if (navigator.serviceWorker.controller) return true;
  await new Promise(resolve => navigator.serviceWorker.addEventListener('controllerchange', resolve, { once: true }));
  return true;
}

export function showSelection() {
  if (matchMedia('(max-width: 760px)').matches) {
    document.querySelector('#selected-rule')?.scrollIntoView({ block: 'nearest' });
  }
}

export function focusControl(selector) {
  document.querySelector(selector)?.focus();
}

export function insertLineBreak() {
  const editor = document.querySelector('.recall-editor textarea:not([readonly])');
  if (!editor) return;
  editor.focus();
  editor.setRangeText('\n', editor.selectionStart, editor.selectionEnd, 'end');
  editor.dispatchEvent(new Event('input', { bubbles: true }));
}

document.addEventListener('keydown', event => {
  const practice = document.querySelector('[data-practice]');
  if (!practice || event.defaultPrevented || event.isComposing || event.ctrlKey || event.metaKey) return;

  const target = event.target;
  if (target instanceof HTMLTextAreaElement && !event.altKey && event.key !== 'Escape') {
    if (event.key === 'Enter' && !event.shiftKey && target.dataset.submitOnEnter === 'true') {
      event.preventDefault();
      if (!event.repeat) target.form?.querySelector('[data-shortcut="Enter"]')?.click();
    }
    return;
  }

  if (event.key === 'Enter' && target instanceof Element && target.closest('button, a, summary')) {
    // Enter keeps its native behaviour when an interactive control has focus.
    return;
  }

  let key = event.key.length === 1 ? event.key.toUpperCase() : event.key;
  if (event.altKey && /^(Key[A-Z]|Digit[0-9])$/.test(event.code)) {
    key = event.code.slice(-1);
  }
  if (event.shiftKey) key = 'Shift+' + key;
  if (event.altKey) key = 'Alt+' + key;

  const control = Array.from(practice.querySelectorAll('[data-shortcut]')).find(candidate =>
    candidate.dataset.shortcut === key && !candidate.matches(':disabled') && candidate.getClientRects().length);
  if (control) {
    event.preventDefault();
    if (!event.repeat) control.click();
  }
});

document.addEventListener('scroll', event => {
  const editor = event.target;
  if (editor instanceof HTMLTextAreaElement && editor.parentElement?.classList.contains('recall-editor')) {
    editor.previousElementSibling.scrollTop = editor.scrollTop;
    editor.previousElementSibling.scrollLeft = editor.scrollLeft;
  }
}, true);

let audio;

export async function playBlasts(lengths) {
  audio ??= new AudioContext();
  await audio.resume();
  let at = audio.currentTime + 0.03;
  for (const seconds of lengths) {
    const whistle = audio.createOscillator();
    const gain = audio.createGain();
    whistle.type = 'triangle';
    whistle.frequency.value = 240;
    whistle.connect(gain).connect(audio.destination);
    gain.gain.setValueAtTime(0, at);
    gain.gain.linearRampToValueAtTime(0.13, at + 0.025);
    gain.gain.setValueAtTime(0.13, at + seconds - 0.04);
    gain.gain.linearRampToValueAtTime(0, at + seconds);
    whistle.start(at);
    whistle.stop(at + seconds);
    at += seconds + (seconds >= 4 ? 2 : 0.35);
  }
}
