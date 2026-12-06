/* ============================================================
   logs.js — вкладка "Журнал запросов": фильтры + пагинация через AJAX
   ============================================================ */

const Logs = (() => {
    const state = { page: 1, size: 15, model: '', status: '', q: '', days: 30, pages: 1 };
    let timer;

    async function load(page = state.page) {
        state.page = page;

        const qs = new URLSearchParams({
            page: state.page,
            size: state.size,
            days: state.days
        });
        if (state.model) qs.set('model', state.model);
        if (state.status) qs.set('status', state.status);
        if (state.q) qs.set('q', state.q);

        try {
            const data = await API.get('/api/logs?' + qs.toString());
            state.pages = Math.max(1, data.pages);
            render(data);
        } catch (e) {
            toast('Не удалось загрузить журнал: ' + e.message, 'err');
        }
    }

    function render(data) {
        const body = document.getElementById('logsBody');

        document.getElementById('logsSummary').textContent =
            `${Fmt.int(data.total)} запросов · ${Fmt.int(data.sumTokens)} токенов · ${Fmt.money(data.sumCost)} за период`;

        if (!data.items.length) {
            body.innerHTML = '<tr><td colspan="8" class="empty">Ничего не найдено по этим фильтрам</td></tr>';
        } else {
            body.innerHTML = data.items.map(l => `
                <tr>
                    <td class="mono">${l.at}</td>
                    <td>${Fmt.escape(l.model)}</td>
                    <td><span class="badge badge-off">${Fmt.escape(l.token)}</span></td>
                    <td class="num mono">${Fmt.int(l.prompt)} / ${Fmt.int(l.completion)}</td>
                    <td class="num">${Fmt.int(l.tokens)}</td>
                    <td class="num">${Fmt.num(l.cost, 4)}</td>
                    <td class="num">${Fmt.int(l.latency)}</td>
                    <td>${Fmt.statusBadge(l.status)}</td>
                </tr>`).join('');
        }

        // селект моделей заполняем один раз
        const sel = document.getElementById('logModel');
        if (sel.options.length <= 1 && data.models.length) {
            data.models.forEach(m => {
                const o = document.createElement('option');
                o.value = m;
                o.textContent = m;
                sel.appendChild(o);
            });
        }

        document.getElementById('pageInfo').textContent =
            `стр. ${data.page} из ${Math.max(1, data.pages)}`;
        document.getElementById('prevPage').disabled = data.page <= 1;
        document.getElementById('nextPage').disabled = data.page >= Math.max(1, data.pages);
    }

    function init() {
        const search = document.getElementById('logSearch');
        const model = document.getElementById('logModel');
        const status = document.getElementById('logStatus');
        const days = document.getElementById('logDays');

        // поиск с debounce — классический AJAX-паттерн
        search.addEventListener('input', () => {
            clearTimeout(timer);
            timer = setTimeout(() => {
                state.q = search.value;
                load(1);
            }, 300);
        });

        model.addEventListener('change', () => { state.model = model.value; load(1); });
        status.addEventListener('change', () => { state.status = status.value; load(1); });
        days.addEventListener('change', () => { state.days = +days.value; load(1); });

        document.getElementById('prevPage').addEventListener('click', () => load(state.page - 1));
        document.getElementById('nextPage').addEventListener('click', () => load(state.page + 1));
    }

    return { load, init, reset: () => load(1) };
})();
