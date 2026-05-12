# PA5. Publisher-Subscriber для браузера (Valuator)

## Цель работы

Реализовать схему, в которой браузер получает результат вычисления ранга асинхронно, сразу после готовности, без ручного обновления страницы.

---

## Что было сделано

### 1) Добавлена случайная задержка в RankCalculator

В обработчик задач добавлено ожидание от 3 до 15 секунд перед вычислением ранга.  
Это имитирует реальную долгую обработку и позволяет проверить асинхронное обновление страницы.

Логика:
- получаем `id` задания из очереди;
- читаем `TEXT-{id}` из Redis;
- ждём случайный интервал `3..15 сек`;
- считаем rank;
- сохраняем `RANK-{id}` в Redis;
- публикуем событие `RankCalculated`.

---

### 2) Подключён SignalR на сервере (Valuator)

В веб-приложение добавлен SignalR Hub для уведомлений браузера в реальном времени.

Добавлено:
- регистрация SignalR в DI (`AddSignalR`);
- маршрут хаба (`/hubs/summary`);
- отдельный Hub-класс для подключения клиентов;
- background service, который:
  - подписывается на RabbitMQ exchange событий;
  - слушает `RankCalculated`;
  - отправляет событие в браузер через SignalR.

---

### 3) Summary стала динамической

Страница `Summary` теперь работает так:

- при первом открытии:
  - если `RANK-{id}` уже есть — сразу показывает `Rank`;
  - если нет — показывает сообщение **«Ожидается оценка ранга»**;
- на клиенте подключается JS (`summary.js`), который:
  - опрашивает endpoint статуса (`?handler=Status&id=...`) раз в секунду;
  - обновляет DOM без перезагрузки;
  - дополнительно слушает SignalR-события для ускоренного обновления.

Итог: как только rank готов, сообщение ожидания автоматически заменяется на `Rank: ...`.

---

## Изменения по файлам

### Valuator

- `Valuator/Program.cs`
  - добавлены `AddSignalR()`, `AddHostedService<...>()`;
  - добавлен `MapHub<...>("/hubs/summary")`.

- `Valuator/SummaryHub.cs`
  - новый SignalR Hub.

- `Valuator/RankEventsRelayService.cs`
  - новый background service:
    - подписка на RabbitMQ fanout exchange;
    - при `RankCalculated` отправка `RankCalculated` в SignalR clients.

- `Valuator/Pages/Summary.cshtml.cs`
  - добавлено хранение `TextId`;
  - добавлен handler статуса `OnGetStatus(string id)`:
    - возвращает JSON: `rankReady`, `rank`, `similarity`.

- `Valuator/Pages/Summary.cshtml`
  - добавлены элементы с id для динамического обновления;
  - подключение `summary.js`.

- `Valuator/wwwroot/js/summary.js`
  - логика автообновления страницы (polling + SignalR).

### RankCalculator

- `RankCalculator/RabbitMqConsumer.cs`
  - добавлена случайная задержка `3..15 сек` перед расчётом;
  - публикация `RankCalculated` сохранена.

### Nginx

- `nginx/conf/nginx.conf`
  - добавлена поддержка WebSocket для `/hubs/`:
    - `proxy_http_version 1.1`;
    - `Upgrade` / `Connection`;
    - увеличенные таймауты;
    - `proxy_buffering off`.

### Скрипты

- `scripts/start.cmd`
  - улучшена обработка ошибки сборки.

- `scripts/stop.cmd`
  - усилена остановка процессов;
  - корректно завершаются процессы `EventsLogger` (включая дочерние).

---

## Как это работает (поток взаимодействия)

1. Пользователь отправляет текст в `Valuator`.
2. `Valuator`:
   - считает similarity;
   - сохраняет `TEXT-{id}` и `SIMILARITY-{id}` в Redis;
   - публикует событие `SimilarityCalculated`;
   - отправляет задачу ранга в очередь `rank_calculation`;
   - делает redirect на `/Summary?id={id}`.
3. `Summary` открывается:
   - если ранга нет — показывает «Ожидается оценка ранга».
4. `RankCalculator` получает задачу:
   - ждёт 3–15 сек;
   - считает rank;
   - сохраняет `RANK-{id}` в Redis;
   - публикует `RankCalculated`.
5. `Valuator` (relay service) получает `RankCalculated` из RabbitMQ и пушит событие в браузер через SignalR.
6. JS на `Summary` запрашивает актуальный статус и обновляет отображение до `Rank: ...` без F5.

---

## Проверка работоспособности

1. Запустить систему через `scripts/start.cmd`.
2. Открыть сайт через nginx (порт `8080`).
3. Отправить текст.
4. На `Summary` должно появиться:
   - сначала: **«Ожидается оценка ранга»**;
   - затем автоматически: **`Rank: ...`** (без обновления страницы).
5. В логах `RankCalculator` должны быть строки:
   - `Waiting 00:00:xx`
   - `Done: RANK-... = ...`

---

## C4 (Container) — что показать на диаграмме

На диаграмме нужно отразить:

- Browser
- Nginx
- Valuator (Razor + SignalR Hub + relay background service)
- RabbitMQ
- RankCalculator
- EventsLogger (2 экземпляра)
- Redis

Ключевые связи:

- Browser → Nginx → Valuator (HTTP)
- Browser ↔ Valuator (WebSocket/SignalR через nginx)
- Valuator ↔ Redis
- Valuator → RabbitMQ (задачи ранга + события)
- RankCalculator ← RabbitMQ (очередь задач)
- RankCalculator ↔ Redis (чтение текста / запись ранга)
- RankCalculator → RabbitMQ (`RankCalculated`)
- RabbitMQ → EventsLogger (fanout pub/sub)
- RabbitMQ → Valuator relay (подписка), затем Valuator → Browser (SignalR push)

---

## Вывод

В рамках PA5 реализован промышленный pub/sub-подход для браузера:

- вычисление ранга асинхронно;
- UI не блокируется;
- браузер получает обновление автоматически после готовности;
- использованы RabbitMQ + SignalR + Redis;
- обеспечена корректная работа через nginx с WebSocket upgrade.
