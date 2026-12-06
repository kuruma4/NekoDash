/* ============================================================
   app.js — переключение вкладок, шапка, выход, имитация трафика
   ============================================================ */

const TITLES = {
    overview: ['Обзор', 'Статистика использования API'],
    tokens: ['API-ключи', 'Доступы для ваших приложений'],
    logs: ['Журнал запросов', 'Каждый вызов модели с расходом и задержкой'],
    models: ['Модели и цены', 'Каталог доступных моделей']
};

const App = (() => {
    let current = 'overview';
    const loaded = new Set();

    function switchTab(tab) {
        current = tab;

        document.querySelectorAll('.tab-panel').forEach(p =>
            p.classList.toggle('active', p.id === 'tab-' + tab));

        document.querySelectorAll('#nav .nav-item').forEach(b =>
            b.classList.toggle('active', b.dataset.tab === tab));

        const [title, sub] = TITLES[tab] || TITLES.overview;
        document.getElementById('pageTitle').textContent = title;
        document.getElementById('pageSub').textContent = sub;
        document.title = title + ' · NekoAPI';

        history.replaceState(null, '', '#' + tab);
        refresh(tab);
    }

    function refresh(tab) {
        if (tab === 'overview') Overview.load();
        else if (tab === 'tokens') Tokens.load();
        else if (tab === 'logs') Logs.load(1);
        else if (tab === 'models') {
            if (!loaded.has('models')) Models.load();
            else Models.load(); // недорого: просто обновляем каталог
        }
        loaded.add(tab);
    }

    function startClock() {
        const el = document.getElementById('clock');
        const tick = () => {
            const d = new Date();
            el.textContent = d.toLocaleTimeString('ru-RU', { hour: '2-digit', minute: '2-digit' });
        };
        tick();
        setInterval(tick, 20000);
    }

    async function simulate() {
        const btn = document.getElementById('btnSimulate');
        btn.disabled = true;
        btn.textContent = 'генерируем…';

        try {
            const res = await API.post('/api/simulate', { count: 14 });
            toast('Сгенерировано запросов: ' + res.created, 'ok');
            await Overview.load();
            if (current !== 'overview') switchTab('overview');
        } catch (e) {
            toast(e.message, 'err');
        } finally {
            btn.disabled = false;
            btn.textContent = '+ сымитировать трафик';
        }
    }

    function init() {
        Overview.init();
        Tokens.init();
        Logs.init();
        Models.init();
        startClock();

        // навигация
        document.getElementById('nav').addEventListener('click', e => {
            const btn = e.target.closest('.nav-item');
            if (btn) switchTab(btn.dataset.tab);
        });

        // ссылки "весь журнал →"
        document.querySelectorAll('[data-goto]').forEach(el =>
            el.addEventListener('click', () => switchTab(el.dataset.goto)));

        document.getElementById('btnSimulate').addEventListener('click', simulate);

        document.getElementById('btnLogout').addEventListener('click', async () => {
            try { await API.post('/api/auth/logout'); } catch { /* игнорируем */ }
            location.href = '/Account/Login';
        });

        // стартовая вкладка из hash
        const hash = (location.hash || '#overview').slice(1);
        switchTab(TITLES[hash] ? hash : 'overview');
    }

    return { init, switchTab };
})();

document.addEventListener('DOMContentLoaded', App.init);
