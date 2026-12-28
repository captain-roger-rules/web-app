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

const liveCheckingKey = 'live-checking:' + document.baseURI;

export function readLiveChecking() {
  try {
    return localStorage.getItem(liveCheckingKey) !== 'false';
  } catch {
    return true;
  }
}

export function saveLiveChecking(enabled) {
  try {
    localStorage.setItem(liveCheckingKey, String(enabled));
  } catch {
    // Keep the switch usable for this session when browser storage is blocked.
  }
}

const tipKey = 'starting-letter-tip:' + document.baseURI;
let activeBuild;
let tipShown = false;

function rememberTip() {
  try {
    localStorage.setItem(tipKey, activeBuild ?? 'local');
  } catch {
    // The in-memory flag still prevents repeats while this page is open.
  }
}

export function shouldShowInitialsTip() {
  if (tipShown || navigator.maxTouchPoints === 0) return false;
  try {
    const seen = localStorage.getItem(tipKey);
    if (seen && (!activeBuild || seen === activeBuild)) return false;
  } catch {
    // Storage can be blocked even when the app is usable.
  }
  tipShown = true;
  rememberTip();
  return true;
}

export async function offlineReady() {
  if (!('serviceWorker' in navigator)) return false;
  await navigator.serviceWorker.ready;
  if (!navigator.serviceWorker.controller) {
    await new Promise(resolve => navigator.serviceWorker.addEventListener('controllerchange', resolve, { once: true }));
  }
  // Ask the controlling worker, since a newer build may still be waiting.
  if (navigator.maxTouchPoints > 0) {
    navigator.serviceWorker.addEventListener('message', event => {
      if (event.source !== navigator.serviceWorker.controller || !event.data?.buildVersion) return;
      activeBuild = event.data.buildVersion;
      if (tipShown) rememberTip();
    });
    navigator.serviceWorker.controller.postMessage('get-build-version');
  }
  return true;
}

export async function waitForUpdate() {
  const registration = await navigator.serviceWorker.ready;
  if (registration.waiting) return;

  await new Promise(resolve => {
    function check() {
      if (document.hidden || !navigator.onLine || registration.installing) return;
      registration.update().catch(() => { /* Retry when the app is online again. */ });
    }

    function watchInstall() {
      const worker = registration.installing;
      if (!worker) return;
      worker.addEventListener('statechange', () => {
        // The current worker is active. Its replacement must finish caching first.
        if (worker.state !== 'installed') return;
        clearInterval(timer);
        document.removeEventListener('visibilitychange', check);
        window.removeEventListener('online', check);
        registration.removeEventListener('updatefound', watchInstall);
        resolve();
      });
    }

    const timer = setInterval(check, 30 * 60 * 1000);
    document.addEventListener('visibilitychange', check);
    window.addEventListener('online', check);
    registration.addEventListener('updatefound', watchInstall);
    watchInstall();
  });
}

export function showSelection() {
  if (matchMedia('(max-width: 760px)').matches) {
    document.querySelector('#selected-rule')?.scrollIntoView({ block: 'nearest' });
  }
}

export function focusControl(selector) {
  const control = document.querySelector(selector);
  const attempts = control?.closest('.recall-attempts');
  if (attempts) attempts.scrollTop = attempts.scrollHeight;
  control?.focus();
}

export function showSettings(dialog) {
  dialog.showModal();
}

export function showResets(dialog) {
  // Only the backdrop targets the dialog itself. Its buttons have their own handlers.
  dialog.onclick = event => {
    if (event.target === dialog) dialog.close();
  };
  dialog.showModal();
}

export function closeResets(dialog) {
  dialog.close();
}

export function showTestHint(hint) {
  hint.animate({ visibility: ['visible', 'visible'] }, 500);
}

export function insertLineBreak() {
  const editor = document.querySelector('.recall-editor textarea:not([readonly])');
  if (!editor) return;
  editor.focus();
  editor.setRangeText('\n', editor.selectionStart, editor.selectionEnd, 'end');
  editor.dispatchEvent(new Event('input', { bubbles: true }));
}

// Complete before Blazor reads the input so live marking and submission see
// the same text and the caret stays immediately after the completed word.
function completeInitial(editor, letter) {
  if (!(editor instanceof HTMLTextAreaElement) || editor.readOnly || !editor.dataset.completionText) return false;
  if (!letter || !/^\p{L}$/u.test(letter)) return false;

  const end = editor.selectionStart;
  const start = end - letter.length;
  const before = editor.value.slice(0, start);
  if (editor.value.slice(start, end) !== letter || /\p{L}$/u.test(before) ||
      /^\p{L}/u.test(editor.value.slice(end))) return false;

  // Count words before the caret, so deleting and editing earlier words work.
  const index = before.match(/\p{L}+/gu)?.length ?? 0;
  const word = editor.dataset.completionText.match(/\p{L}+/gu)?.[index];
  if (!word || word[0].toLowerCase() !== letter.toLowerCase() ||
      editor.value.length - letter.length + word.length > editor.maxLength) return false;

  editor.setRangeText(word, start, end, 'end');
  return true;
}

document.addEventListener('input', event => {
  if (!event.isComposing && event.inputType === 'insertText') {
    completeInitial(event.target, event.data);
  }
}, true);

// Some phone keyboards commit a letter through composition instead of insertText.
document.addEventListener('compositionend', event => {
  if (completeInitial(event.target, event.data)) {
    event.target.dispatchEvent(new Event('input', { bubbles: true }));
  }
});

// Dismiss before the tap completes without cancelling the original control's action.
document.addEventListener('pointerdown', event => {
  const tip = document.querySelector('.initials-tip');
  if (tip && !tip.contains(event.target)) tip.click();
}, true);

document.addEventListener('keydown', event => {
  const practice = document.querySelector('[data-practice]');
  if (!practice || practice.querySelector('dialog[open]') || event.defaultPrevented || event.isComposing || event.ctrlKey || event.metaKey) return;

  const target = event.target;
  const tip = practice.querySelector('.initials-tip');
  if (tip && event.key === 'Escape') {
    event.preventDefault();
    tip.click();
    return;
  }
  if (target instanceof HTMLTextAreaElement && !target.readOnly && !event.altKey && event.key !== 'Escape') {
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

  // The marking switch keeps its shortcut while the settings dialog is closed.
  const control = Array.from(practice.querySelectorAll('[data-shortcut]')).find(candidate =>
    candidate.dataset.shortcut.split(' ').includes(key) && !candidate.matches(':disabled') &&
    (candidate.getClientRects().length || candidate.closest('.settings-dialog')));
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

export const matchMediaReduced = () => matchMedia('(prefers-reduced-motion: reduce)').matches;

export function observeScene() {
  const background = document.querySelector('.winter-background');
  const motion = matchMedia('(prefers-reduced-motion: reduce)');
  document.addEventListener('scroll', event => {
    if (!background || motion.matches) return;
    const scroller = event.target === document ? document.scrollingElement : event.target;
    const range = scroller.scrollHeight - scroller.clientHeight;
    if (range > 0) background.style.transform = 'translateY(' + (-14 * scroller.scrollTop / range) + 'px)';
  }, true);

  const tip = document.createElement('div');
  tip.className = 'wording-tip';
  tip.hidden = true;
  document.body.append(tip);
  document.addEventListener('pointermove', event => {
    const row = event.target.closest('[data-wording]');
    const wording = row?.dataset.wording;
    tip.hidden = !wording || event.pointerType === 'touch' || !!event.target.closest('.row-actions');
    if (tip.hidden) return;
    tip.textContent = wording;
    tip.style.left = Math.max(6, Math.min(event.clientX + 14, innerWidth - tip.offsetWidth - 8)) + 'px';
    tip.style.top = (event.clientY + 18 + tip.offsetHeight > innerHeight
      ? Math.max(6, event.clientY - tip.offsetHeight - 12) : event.clientY + 18) + 'px';
  });
  document.addEventListener('pointerout', () => tip.hidden = true);
  document.addEventListener('scroll', () => tip.hidden = true, true);
  document.addEventListener('click', () => tip.hidden = true, true);
}
