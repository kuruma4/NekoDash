/* ============================================================
   tokens.js — вкладка "API-ключи": список, создание, вкл/выкл, удаление
   ============================================================ */

const Tokens = (() => {
    let cache = [];

    async function load() {
        try {
            cache = await API.get('/api/tokens');
            render(cache);
        } catch (e) {
            toast('Не удалось загрузить ключи: ' + e.message, 'err');
        }
    }

    function maskKey(key) {
        return key.length > 16 ? key.slice(0, 11) + '…' + key.slice(-4) : key;
    }

    function render(items) {
        const body = document.getElementById('tokensBody');

        if (!items.length) {
            body.innerHTML = '<tr><td colspan="7" class="empty">Ключей пока нет — создайте первый</td></tr>';
            return;
        }

        body.innerHTML = items.map(t => {
            const limitCell = t.unlimited
                ? '<span class="badge badge-off">без лимита</span>'
                : `<div>${Fmt.num(t.used, 2)} / ${Fmt.int(t.quotaLimit)} ₽</div>
                   <div class="progress"><i style="width:${Math.min(100, t.used / t.quotaLimit * 100)}%"></i></div>`;

            return `
            <tr data-id="${t.id}">
                <td><b>${Fmt.escape(t.name)}</b></td>
                <td>
                    <div class="key-cell">
                        <span class="key-text" title="${Fmt.escape(t.key)}">${Fmt.escape(maskKey(t.key))}</span>
                        <button class="btn btn-link" data-copy="${Fmt.escape(t.key)}">копировать</button>
                    </div>
                </td>
                <td class="num">${t.unlimited ? '∞' : Fmt.int(t.quotaLimit) + ' ₽'}</td>
                <td class="num">${limitCell}</td>
                <td>${t.enabled
                    ? '<span class="badge badge-ok">активен</span>'
                    : '<span class="badge badge-off">отключён</span>'}</td>
                <td class="mono">${t.createdAt}</td>
                <td class="num">
                    <button class="btn btn-ghost btn-sm" data-toggle="${t.id}">
                        ${t.enabled ? 'Отключить' : 'Включить'}
                    </button>
                    <button class="btn btn-ghost btn-sm" data-remove="${t.id}">Удалить</button>
                </td>
            </tr>`;
        }).join('');

        body.querySelectorAll('[data-copy]').forEach(b =>
            b.addEventListener('click', () => copyToClipboard(b.dataset.copy)));

        body.querySelectorAll('[data-toggle]').forEach(b =>
            b.addEventListener('click', async () => {
                try {
                    const res = await API.post('/api/tokens/' + b.dataset.toggle + '/toggle');
                    toast(res.enabled ? 'Ключ включён' : 'Ключ отключён', 'ok');
                    await load();
                } catch (e) {
                    toast(e.message, 'err');
                }
            }));

        body.querySelectorAll('[data-remove]').forEach(b =>
            b.addEventListener('click', async () => {
                if (!confirm('Удалить ключ? Запросы с него перестанут работать.')) return;
                try {
                    await API.del('/api/tokens/' + b.dataset.remove);
                    toast('Ключ удалён', 'ok');
                    await load();
                } catch (e) {
                    toast(e.message, 'err');
                }
            }));
    }

    /* ---------- Модалка создания ---------- */
    function init() {
        const modal = document.getElementById('tokenModal');
        const form = document.getElementById('tokenForm');
        const err = document.getElementById('tokenError');
        const unlimited = document.getElementById('tokenUnlimited');
        const limitField = document.getElementById('limitField');

        const open = () => {
            modal.hidden = false;
            err.hidden = true;
            document.getElementById('tokenName').value = '';
            document.getElementById('tokenName').focus();
        };
        const close = () => { modal.hidden = true; };

        document.getElementById('btnNewToken')?.addEventListener('click', open);
        document.getElementById('modalClose')?.addEventListener('click', close);
        document.getElementById('modalCancel')?.addEventListener('click', close);
        modal?.addEventListener('click', e => { if (e.target === modal) close(); });

        unlimited.addEventListener('change', () => {
            limitField.hidden = unlimited.checked;
        });

        form.addEventListener('submit', async e => {
            e.preventDefault();
            err.hidden = true;

            try {
                const created = await API.post('/api/tokens', {
                    name: document.getElementById('tokenName').value.trim(),
                    unlimited: unlimited.checked,
                    quotaLimit: unlimited.checked ? 0 : +document.getElementById('tokenLimit').value
                });

                close();
                toast('Ключ создан — скопируйте его', 'ok');
                copyToClipboard(created.key);
                await load();
            } catch (ex) {
                err.textContent = ex.message;
                err.hidden = false;
            }
        });
    }

    return { load, init, getCache: () => cache };
})();
