/* ============================================================
   api.js — тонкая обёртка над fetch + форматтеры
   Все обращения к серверу идут отсюда (AJAX, JSON).
   ============================================================ */

const API = {
    /**
     * GET/POST/DELETE к серверу.
     * @param {string} url
     * @param {{method?: string, body?: any}} [opts]
     */
    async request(url, opts = {}) {
        const method = (opts.method || 'GET').toUpperCase();

        const headers = { 'Accept': 'application/json' };
        // CSRF-защита на сервере: изменяющие запросы обязаны иметь этот заголовок
        if (method !== 'GET') headers['X-Api-Request'] = '1';
        if (opts.body !== undefined) headers['Content-Type'] = 'application/json';

        const res = await fetch(url, {
            method,
            headers,
            credentials: 'same-origin',
            body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined
        });

        // Сессия истекла -> на логин
        if (res.status === 401) {
            location.href = '/Account/Login';
            throw new Error('Требуется авторизация');
        }

        const text = await res.text();
        const data = text ? JSON.parse(text) : null;

        if (!res.ok) {
            throw new Error((data && data.error) || ('HTTP ' + res.status));
        }

        return data;
    },

    get(url) { return this.request(url); },
    post(url, body) { return this.request(url, { method: 'POST', body }); },
    del(url) { return this.request(url, { method: 'DELETE' }); }
};

/* ---------- Форматтеры ---------- */
const Fmt = {
    money(v, digits = 2) {
        return (v ?? 0).toLocaleString('ru-RU', {
            minimumFractionDigits: digits,
            maximumFractionDigits: digits
        }) + ' ₽';
    },

    int(v) {
        return (v ?? 0).toLocaleString('ru-RU');
    },

    /** Число с фиксированным количеством знаков и русским разделителем. */
    num(v, digits = 2) {
        return (v ?? 0).toLocaleString('ru-RU', {
            minimumFractionDigits: digits,
            maximumFractionDigits: digits
        });
    },

    compact(v) {
        const n = v ?? 0;
        if (n >= 1e9) return (n / 1e9).toFixed(1) + 'B';
        if (n >= 1e6) return (n / 1e6).toFixed(1) + 'M';
        if (n >= 1e3) return (n / 1e3).toFixed(1) + 'k';
        return String(Math.round(n));
    },

    delta(pct) {
        if (!pct || Math.abs(pct) < 0.05) return '<span class="muted">без изменений</span>';
        const up = pct > 0;
        const cls = up ? 'up' : 'down';
        const arrow = up ? '▲' : '▼';
        return `<span class="${cls}">${arrow} ${Fmt.num(Math.abs(pct), 1)}%</span>`;
    },

    escape(s) {
        return String(s ?? '').replace(/[&<>"']/g, c => ({
            '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
        }[c]));
    },

    statusBadge(code) {
        if (code === 200) return '<span class="badge badge-ok">200 OK</span>';
        if (code === 429) return '<span class="badge badge-warn">429 rate</span>';
        return `<span class="badge badge-err">${code} err</span>`;
    }
};
