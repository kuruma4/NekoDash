/* ============================================================
   overview.js — вкладка "Дашборд": карточки, SVG-график, топ моделей
   ============================================================ */

const Overview = (() => {
    let days = 14;
    let lastSeries = null;

    /* ---------- Загрузка данных ---------- */
    async function load(range = days) {
        days = range;
        try {
            const [summary, series, models, recent] = await Promise.all([
                API.get('/api/dashboard/summary'),
                API.get('/api/dashboard/series?days=' + days),
                API.get('/api/dashboard/models?days=' + days),
                API.get('/api/dashboard/recent?take=7')
            ]);

            renderSummary(summary);
            renderChart(series);
            renderModels(models);
            renderRecent(recent);
            document.getElementById('modelsHint').textContent = days + ' дней';
            document.getElementById('chartHint').textContent = 'За последние ' + days + ' дней';
        } catch (e) {
            toast('Не удалось загрузить статистику: ' + e.message, 'err');
        }
    }

    /* ---------- Карточки ---------- */
    function renderSummary(s) {
        document.getElementById('sBalance').textContent = Fmt.money(s.balance);
        document.getElementById('sideBalance').textContent = Fmt.money(s.balance);
        document.getElementById('sMemberSince').textContent =
            'с ' + s.memberSince + ' · потрачено ' + Fmt.money(s.spentTotal);

        document.getElementById('sSpent7').textContent = Fmt.money(s.spentWeek);
        document.getElementById('sSpentDelta').innerHTML =
            Fmt.delta(s.spentWeekDelta) + ' к прошлой неделе';

        document.getElementById('sReq7').textContent = Fmt.int(s.requestsWeek);
        document.getElementById('sReqDelta').innerHTML =
            Fmt.delta(s.requestsWeekDelta) + ' · сегодня ' + Fmt.int(s.requestsToday);

        document.getElementById('sSuccess').textContent = Fmt.num(s.successRate, 1) + '%';
        document.getElementById('sLatency').textContent =
            'средний отклик ' + Fmt.int(s.avgLatency) + ' мс · ' + Fmt.money(s.avgCost, 3) + '/запрос';
    }

    /* ---------- График (SVG руками, без библиотек) ---------- */
    function renderChart(series) {
        lastSeries = series;
        const host = document.getElementById('chart');
        if (!host) return;

        const W = Math.max(host.clientWidth || 640, 320);
        const H = host.clientHeight || 240;
        const pad = { l: 46, r: 50, t: 14, b: 28 };
        const plotW = W - pad.l - pad.r;
        const plotH = H - pad.t - pad.b;

        const req = series.requests;
        const spent = series.spent;
        const maxReq = Math.max(1, ...req);
        const maxSpent = Math.max(0.01, ...spent);

        const n = req.length;
        const slot = plotW / n;
        const barW = Math.max(3, Math.min(26, slot * 0.45));
        const x = i => pad.l + slot * i + slot / 2;
        const yReq = v => pad.t + plotH - (v / maxReq) * plotH;
        const ySpent = v => pad.t + plotH - (v / maxSpent) * plotH;

        let svg = `<svg viewBox="0 0 ${W} ${H}" preserveAspectRatio="none" role="img">`;

        // сетка + левая шкала (запросы)
        const steps = 4;
        for (let i = 0; i <= steps; i++) {
            const y = pad.t + (plotH / steps) * i;
            const vReq = Math.round(maxReq * (1 - i / steps));
            const vSpent = (maxSpent * (1 - i / steps));
            svg += `<line x1="${pad.l}" y1="${y}" x2="${W - pad.r}" y2="${y}"
                     stroke="#232938" stroke-width="1" stroke-dasharray="${i === steps ? '0' : '3 4'}"/>`;
            svg += `<text x="${pad.l - 8}" y="${y + 4}" fill="#6f7a8d" font-size="10"
                     text-anchor="end">${vReq}</text>`;
            svg += `<text x="${W - pad.r + 8}" y="${y + 4}" fill="#6f7a8d" font-size="10"
                     text-anchor="start">${vSpent.toFixed(1)}₽</text>`;
        }

        // столбцы = количество запросов
        req.forEach((v, i) => {
            const y = yReq(v);
            const h = Math.max(v > 0 ? 2 : 0, pad.t + plotH - y);
            svg += `<rect x="${x(i) - barW / 2}" y="${y}" width="${barW}" height="${h}"
                     rx="3" fill="url(#barGrad)" opacity="0.85"/>`;
        });

        // линия = расход
        const pts = spent.map((v, i) => `${x(i)},${ySpent(v)}`).join(' ');
        const area = `${pad.l},${pad.t + plotH} ${pts} ${x(n - 1)},${pad.t + plotH}`;

        svg += `<polygon points="${area}" fill="url(#areaGrad)" opacity="0.5"/>`;
        svg += `<polyline points="${pts}" fill="none" stroke="#ff5c8a" stroke-width="2"
                 stroke-linejoin="round" stroke-linecap="round"/>`;

        spent.forEach((v, i) => {
            svg += `<circle cx="${x(i)}" cy="${ySpent(v)}" r="${n > 20 ? 1.8 : 2.8}"
                     fill="#0b0d12" stroke="#ff5c8a" stroke-width="2"/>`;
        });

        // подписи по X (прореживаем, если точек много)
        const every = n <= 10 ? 1 : n <= 16 ? 2 : 4;
        series.labels.forEach((label, i) => {
            if (i % every !== 0 && i !== n - 1) return;
            svg += `<text x="${x(i)}" y="${H - 8}" fill="#6f7a8d" font-size="10"
                     text-anchor="middle">${label}</text>`;
        });

        // зоны наведения
        req.forEach((v, i) => {
            svg += `<rect class="hover-zone" data-i="${i}" x="${pad.l + slot * i}" y="${pad.t}"
                     width="${slot}" height="${plotH}" fill="transparent" style="cursor:pointer"/>`;
        });

        svg += `<defs>
                  <linearGradient id="barGrad" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="0%" stop-color="#9a6bff"/><stop offset="100%" stop-color="#6b46c1"/>
                  </linearGradient>
                  <linearGradient id="areaGrad" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="0%" stop-color="#ff5c8a" stop-opacity="0.35"/>
                    <stop offset="100%" stop-color="#ff5c8a" stop-opacity="0"/>
                  </linearGradient>
                </defs></svg>`;

        host.innerHTML = svg + '<div class="chart-tip" id="chartTip"></div>';

        // тултип
        const tip = document.getElementById('chartTip');
        host.querySelectorAll('.hover-zone').forEach(zone => {
            zone.addEventListener('mouseenter', ev => {
                const i = +zone.dataset.i;
                tip.innerHTML = `<b>${series.labels[i]}</b><br>запросов: ${Fmt.int(req[i])}<br>` +
                    `расход: ${Fmt.money(spent[i])}` +
                    (series.errors[i] ? `<br><span class="down">ошибок: ${series.errors[i]}</span>` : '');
                const rect = host.getBoundingClientRect();
                tip.style.left = (x(i) / W * rect.width) + 'px';
                tip.style.top = (Math.min(yReq(req[i]), ySpent(spent[i])) / H * rect.height) + 'px';
                tip.classList.add('show');
            });
            zone.addEventListener('mouseleave', () => tip.classList.remove('show'));
        });
    }

    /* ---------- Топ моделей ---------- */
    function renderModels(models) {
        const host = document.getElementById('modelBars');
        if (!models || models.length === 0) {
            host.innerHTML = '<div class="empty">Пока нет запросов за период</div>';
            return;
        }

        const top = models.slice(0, 6);
        const maxCost = Math.max(...top.map(m => m.cost), 0.01);

        host.innerHTML = top.map(m => `
            <div class="bar-row">
                <div class="bar-name">${Fmt.escape(m.model)}<small>${Fmt.escape(m.vendor)}</small></div>
                <div class="bar-val">${Fmt.money(m.cost)} · ${Fmt.int(m.requests)} зап.</div>
                <div class="bar-track">
                    <div class="bar-fill" style="width:${Math.max(3, m.cost / maxCost * 100)}%"></div>
                </div>
            </div>`).join('');
    }

    /* ---------- Последние запросы ---------- */
    function renderRecent(rows) {
        const body = document.getElementById('recentBody');
        if (!rows || rows.length === 0) {
            body.innerHTML = '<tr><td colspan="6" class="empty">Запросов ещё не было</td></tr>';
            return;
        }

        body.innerHTML = rows.map(r => `
            <tr>
                <td class="mono">${r.at}</td>
                <td>${Fmt.escape(r.model)}</td>
                <td class="num">${Fmt.int(r.tokens)}</td>
                <td class="num">${Fmt.num(r.cost, 3)}</td>
                <td class="num">${r.latency}</td>
                <td>${Fmt.statusBadge(r.status)}</td>
            </tr>`).join('');
    }

    /* ---------- Инициализация контролов ---------- */
    function init() {
        const sw = document.getElementById('rangeSwitch');
        sw.addEventListener('click', e => {
            const btn = e.target.closest('button[data-days]');
            if (!btn) return;
            sw.querySelectorAll('button').forEach(b => b.classList.remove('active'));
            btn.classList.add('active');
            load(+btn.dataset.days);
        });

        // перерисовка графика при изменении размера окна
        let t;
        window.addEventListener('resize', () => {
            clearTimeout(t);
            t = setTimeout(() => lastSeries && renderChart(lastSeries), 180);
        });
    }

    return { load, init, refresh: () => load(days) };
})();
