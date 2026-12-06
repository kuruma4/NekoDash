# NekoAPI — MVP панели управления LLM API-шлюзом

Учебный веб-проект: **ASP.NET Core MVC (Razor) + AJAX (fetch / JSON)**.
Аналог дашборда `999555999.com/dashboard` (NekoAPI / new-api): личный кабинет API-шлюза —
баланс квоты, ключи, журнал запросов, каталог моделей с ценами.

Внешних NuGet-пакетов нет вообще: ставится и запускается одной командой на чистом .NET SDK.

---

## Запуск на другом компьютере

1. Установите [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), если его ещё нет. Проверьте с помощью `dotnet --list-sdks`: в выводе должна быть версия `10.0.x`.
2. На GitHub нажмите **Code → Download ZIP** и распакуйте архив (Git для этого не нужен). Для закрытого репозитория войдите в аккаунт с доступом.
3. Откройте терминал в распакованной папке, где лежит `NekoDash.csproj`, и выполните:

```powershell
dotnet run --launch-profile http
```

4. Когда в терминале появится `Now listening on`, откройте в браузере [http://localhost:5066](http://localhost:5066). Не закрывайте терминал до окончания показа.

**Демо-доступ:** `demo@neko.ru` / `demo1234`
На странице входа есть кнопка «Заполнить демо-доступ».

При первом запуске создаётся `App_Data/store.json` с демо-данными: 30 дней истории
(≈560 запросов), три ключа, каталог из 14 моделей. Чтобы сбросить данные — удалить этот файл.

---

## Что умеет

| Экран | Возможности |
|---|---|
| **Дашборд** | Баланс, расход и число запросов за 7 дней с дельтой к прошлой неделе, успешность и средняя задержка, график «расход + запросы» (7/14/30 дней, SVG-графика без библиотек, тултипы), топ моделей по расходу, последние запросы |
| **API-ключи** | Список, создание (без лимита или с лимитом в ₽), включение/отключение, удаление, копирование ключа, прогресс-бар расхода |
| **Журнал запросов** | Постранично (15 на страницу), фильтры по модели / статусу / периоду, поиск с debounce, итоги по выборке |
| **Модели и цены** | Каталог с ценами за 1M токенов, фильтр по названию/вендору |
| **Вход/регистрация** | E-mail + пароль, PBKDF2-SHA256 хеш, cookie-аутентификация, регистрация даёт 100 ₽ на баланс |

Кнопка **«+ сымитировать трафик»** в сайдбаре генерирует 14 запросов: пишет логи,
списывает квоту с баланса и ключей — дашборд сразу перерисовывается.
Так MVP демонстрирует живое обновление без реального проксирования к провайдерам LLM.

---

## Архитектура

```
Program.cs                  DI, cookie-аутентификация, маршруты, CSRF-middleware
Models/Domain.cs            User, ApiToken, UsageLog, ModelPrice, AppData
Services/
  Store.cs                  «БД»: JSON-файл App_Data/store.json + lock + атомарная запись
  PasswordHasher.cs         PBKDF2-SHA256, генерация ключей sk-neko-…
  Seed.cs                   демо-данные (детерминированный Random(20261030))
  UsageSimulator.cs         генератор трафика
Controllers/
  HomeController.cs         страница дашборда (Razor, [Authorize])
  AccountController.cs      страницы входа/регистрации
  Api/ApiBaseController.cs  база: Store + UserId из Claims
  Api/AuthApiController.cs      POST /api/auth/login|register|logout
  Api/DashboardApiController.cs GET  /api/dashboard/summary|series|models|recent, POST /api/simulate
  Api/TokensApiController.cs    GET|POST /api/tokens, POST /api/tokens/{id}/toggle, DELETE /api/tokens/{id}
  Api/LogsApiController.cs      GET  /api/logs (пагинация + фильтры)
  Api/ModelsApiController.cs    GET  /api/models
Views/
  Shared/_Layout.cshtml     каркас панели (сайдбар, топбар)
  Shared/_AuthLayout.cshtml каркас страниц входа
  Home/Index.cshtml         разметка всех вкладок дашборда
  Account/Login|Register.cshtml
wwwroot/
  css/app.css               тёмная тема, без CSS-фреймворков
  js/api.js                 обёртка над fetch + форматтеры (₽, ru-RU)
  js/overview.js            карточки, SVG-график, топ моделей, последние запросы
  js/tokens.js              таблица ключей + модалка создания
  js/logs.js                журнал: фильтры, debounce-поиск, пагинация
  js/models.js              каталог моделей
  js/app.js                 вкладки (hash-роутинг), часы, выход, имитация трафика
  js/ui.js                  тосты
```

### Где именно AJAX

Все данные приходят JSON-ом через `fetch`, HTML — только каркас страницы:

```js
// wwwroot/js/api.js
const res = await fetch('/api/dashboard/summary', { credentials: 'same-origin' });
```

* Каждая вкладка (`overview` / `tokens` / `logs` / `models`) подгружает свои данные при активации
  и переключается без перезагрузки страницы (`history.replaceState`, hash-роутинг).
* Формы входа и создания ключа отправляют JSON на `/api/...` и обрабатывают ответ в JS.
* Поиск в журнале — с `setTimeout`-debounce 300 мс, пагинация — запрос `/api/logs?page=N`.
* Изменяющие запросы шлют заголовок `X-Api-Request: 1` (простая CSRF-защита: сторонний сайт
  такой заголовок не поставит, а cookie авторизации браузер приложит).
* Для `/api/*` при истёкшей сессии сервер отдаёт `401 JSON` вместо редиректа на логин.

---

## Стек и решения

* **.NET 10 / ASP.NET Core MVC** — контроллеры + Razor-представления.
  JSON-эндпоинты — обычные MVC-контроллеры с `[ApiController]`, а не отдельный Web API-проект.
* **Без Entity Framework** — самодельное JSON-хранилище (`Store`), чтобы проект собирался
  без NuGet и его можно было показать/запустить на любой машине с .NET SDK.
  Замена на EF Core + SQLite — один слой (`Store`), остальной код не меняется.
* **Аутентификация** — cookie-схема `Microsoft.AspNetCore.Authentication.Cookies`,
  пароли — PBKDF2-SHA256 (120 000 итераций), ключи — 20 случайных байт в hex.
* **Без jQuery и CSS-фреймворков** — чистый `fetch` и CSS-переменные, тёмная тема.
* График нарисован вручную в SVG: библиотеки чартов не нужны, работает офлайн.

## Идеи для расширения (если нужно на защиту)

* Реальный проксирующий эндпоинт `POST /v1/chat/completions` с проверкой ключа и подсчётом токенов.
* EF Core + SQLite вместо JSON-файла, миграции.
* Роли/админка: список пользователей, начисление квоты.
* SSE или WebSocket для «живого» графика вместо кнопки имитации.
