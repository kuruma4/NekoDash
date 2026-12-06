/* ============================================================
   models.js — вкладка "Модели и цены"
   ============================================================ */

const Models = (() => {
    let all = [];
    let timer;

    async function load() {
        try {
            all = await API.get('/api/models');
            render(all);
        } catch (e) {
            toast('Не удалось загрузить каталог: ' + e.message, 'err');
        }
    }

    function render(items) {
        const body = document.getElementById('modelsBody');

        if (!items.length) {
            body.innerHTML = '<tr><td colspan="6" class="empty">Модели не найдены</td></tr>';
            return;
        }

        body.innerHTML = items.map(m => `
            <tr>
                <td><b class="mono">${Fmt.escape(m.name)}</b></td>
                <td>${Fmt.escape(m.vendor)}</td>
                <td>${m.type === 'embed'
                    ? '<span class="badge badge-off">embedding</span>'
                    : '<span class="badge badge-ok">chat</span>'}</td>
                <td class="num">${Fmt.num(m.input, 2)}</td>
                <td class="num">${m.output ? Fmt.num(m.output, 2) : '—'}</td>
                <td class="num mono">${Fmt.compact(m.context)}</td>
            </tr>`).join('');
    }

    function init() {
        const search = document.getElementById('modelSearch');
        search.addEventListener('input', () => {
            clearTimeout(timer);
            timer = setTimeout(() => {
                const q = search.value.trim().toLowerCase();
                render(!q ? all : all.filter(m =>
                    m.name.toLowerCase().includes(q) || m.vendor.toLowerCase().includes(q)));
            }, 180);
        });
    }

    return { load, init };
})();
