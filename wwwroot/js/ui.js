/* ============================================================
   ui.js — тосты и мелкие DOM-хелперы (используется на всех страницах)
   ============================================================ */

function toast(message, kind = 'info') {
    let wrap = document.getElementById('toasts');

    // на страницах авторизации контейнера нет — создаём
    if (!wrap) {
        wrap = document.createElement('div');
        wrap.className = 'toast-wrap';
        wrap.id = 'toasts';
        document.body.appendChild(wrap);
    }

    const el = document.createElement('div');
    el.className = 'toast ' + kind;
    el.textContent = message;
    wrap.appendChild(el);

    setTimeout(() => {
        el.style.opacity = '0';
        el.style.transform = 'translateY(6px)';
        setTimeout(() => el.remove(), 200);
    }, 3200);
}

async function copyToClipboard(text) {
    try {
        await navigator.clipboard.writeText(text);
        toast('Ключ скопирован', 'ok');
    } catch {
        toast('Не удалось скопировать', 'err');
    }
}
