# PA7: безопасность распределённой системы — документация

Документ описывает **выполнение лабораторной PA7** на базе PA4–PA6 (Valuator, шардированный Redis, RabbitMQ), **связи между компонентами** и **назначение** основных частей кода и конфигурации.

---

## 1. Цель работы (формулировка)

1. **Задание 1.** Защитить промежуточное ПО (Redis, RabbitMQ) аутентификацией по паролю; пароли не хранить в исходном коде приложений, задавать через конфигурацию и/или переменные окружения.
2. **Задание 2.** Реализовать для веб-приложения Valuator: регистрацию, вход по логину/паролю (cookie, без ASP.NET Core Identity), хранение автора текста, авторизацию доступа к результатам (Summary) только для автора.

---

## 2. Задание 1 — аутентификация для промежуточного ПО

### 2.1. Что сделано

| Компонент | Механизм | Где задаётся пароль |
|-----------|----------|---------------------|
| **Redis** (4 сегмента + MAIN) | `requirepass` в командной строке контейнера | `docker-compose.yaml` (якорь `x-redis-password`), дублируется в `appsettings` / `start.cmd` как `REDIS_PASSWORD` |
| **RabbitMQ** | пользователь по умолчанию при первом создании тома | `RABBITMQ_DEFAULT_USER` / `RABBITMQ_DEFAULT_PASS` в `docker-compose.yaml`; в приложениях — `RABBITMQ_USERNAME`, `RABBITMQ_PASSWORD` |

Пароли **не зашиты в C#**; перед подключением к Redis/RabbitMQ приложения подставляют значения из окружения (которые при старте могут быть заполнены из JSON-конфигурации).

### 2.2. Docker (`docker-compose.yaml`)

- **RabbitMQ:** образ `rabbitmq:3.13.7-management` (нужен плагин management для UI на порту **15672**).
- **Redis:** на каждом инстансе в `command` добавлен `--requirepass` с тем же паролем, что и в приложениях.
- **Тома:** при смене логина/пароля RabbitMQ в compose нужно пересоздать том (`scripts\docker-up.cmd -reset`), иначе брокер продолжит использовать **старые** учётные данные из данных на диске.

### 2.3. Переменные окружения (связь «конфиг → код»)

| Переменная | Назначение |
|------------|------------|
| `DB_MAIN`, `DB_RU`, `DB_EU`, `DB_ASIA` | Хост:порт шардов Redis (PA6), без пароля в строке — пароль отдельно |
| `REDIS_PASSWORD` | Пароль AUTH для всех инстансов Redis |
| `RABBITMQ_HOSTNAME` | Хост брокера (часто `localhost`) |
| `RABBITMQ_USERNAME` | Имя пользователя AMQP |
| `RABBITMQ_PASSWORD` | Пароль AMQP |

### 2.4. Файлы и классы (задание 1)

| Файл / класс | За что отвечает |
|--------------|-----------------|
| `Valuator.Events/MiddlewareConfig.cs` | Читает секции `Redis` / `RabbitMQ` из конфигурации и выставляет переменные окружения; фабрика `CreateRabbitFactory()` для единообразного подключения к RabbitMQ. |
| `Redis/Configuration/RedisEndpoint.cs` | Сборка `ConfigurationOptions` для StackExchange.Redis: хост:порт + при наличии `REDIS_PASSWORD` — пароль. |
| `Redis/Storage/ShardedRedisStorage.cs` | Подключение ко всем Redis через `RedisEndpoint.ToConfigurationOptions(...)`. |
| `Valuator/Pages/Services/RabbitMqProducer.cs` | Очередь `rank_calculation` — использует `MiddlewareConfig.CreateRabbitFactory()`. |
| `Valuator.Events/RabbitMqEventPublisher.cs` | Fanout exchange `pa4_events` — тот же способ подключения. |
| `Valuator/RankEventsRelayService.cs` | Подписка на события ранга для SignalR — RabbitMQ через `CreateRabbitFactory()`. |
| `RankCalculator/RabbitMqConsumer.cs` | Чтение очереди рангов — RabbitMQ. |
| `RankCalculator/Program.cs` | Вызов `MiddlewareConfig.ApplyFromAppSettings()` до создания Redis/RabbitMQ-клиентов. |
| `EventsLogger/Program.cs` | То же для подписки на exchange событий. |
| `Valuator/appsettings.Development.json`, `RankCalculator/appsettings.json`, `EventsLogger/appsettings.json` | Локальные значения паролей (допустимо для dev по условию лабораторной). |
| `Valuator/Properties/launchSettings.json` | Env для запуска из IDE. |
| `scripts/start.cmd` | Единые `set` переменных перед `dotnet run` для всех процессов. |

---

## 3. Задание 2 — пользователи Valuator (регистрация, вход, авторизация)

### 3.1. Поток данных (кратко)

1. Пользователь **регистрируется** (`/register`) — в Redis MAIN записываются учётные данные (см. ключи ниже).
2. **Вход** (`/login`) — проверка пароля, выдача **cookie** (схема Cookie Authentication без Identity).
3. Отправка текста с главной (`/`, `Index`) — в Redis сохраняется **автор текста** (идентификатор пользователя).
4. Страница **Summary** и handler **Status** — доступ только если текущий пользователь совпадает с автором.
5. **SignalR** `SummaryHub` — событие о готовности ранга уходит только в группу с именем `userId` автора; релей `RankEventsRelayService` читает автора из Redis.

### 3.2. Маршруты Razor Pages

| URL | Страница | Доступ |
|-----|----------|--------|
| `/` | Главная (форма текста) | Только авторизованным (`[Authorize]` на `Index`) |
| `/login` | Вход | Анонимно; после входа редирект на `/` |
| `/register` | Регистрация | Анонимно; после успеха — редирект на `/login` |
| `/Logout` | Выход (GET) | После `SignOut` — редирект на `/login` |
| `/Summary` | Результаты | Только автору текста |
| `/AccessDenied` | Сообщение при отказе в доступе к Summary | Обычно после попытки открыть чужой `id` |

### 3.3. Хранение пользователей и автора в Redis (ключи в DB_MAIN)

| Ключ / шаблон | Содержимое |
|---------------|------------|
| `USERLOGIN:{login}` | Guid пользователя (уникальность логина через `SET NX`) |
| `USER:{userId}` | JSON: `id`, `login`, `passwordHash` |
| `AUTHOR:{textId}` | `userId` автора отправленного текста |
| `{textId}` (PA6) | Код шарда (RU / EU / ASIA) |

Пароли пользователей **не в открытом виде**: хеш PBKDF2 в `Valuator/Services/PasswordUtil.cs`.

### 3.4. Файлы и классы (задание 2)

| Файл / класс | За что отвечает |
|--------------|-----------------|
| `Valuator/Program.cs` | Регистрация cookie-auth, `LoginPath = /login`, `ForwardedHeaders` за nginx, **Data Protection** ключи в `DataProtection-Keys/` (общие для двух инстансов Valuator за балансировщиком). |
| `Valuator/Services/IUserStore.cs`, `RedisUserStore.cs` | Регистрация и проверка логина/пароля через `IRedisStorage`. |
| `Valuator/Pages/Register.cshtml(.cs)` | Форма регистрации. |
| `Valuator/Pages/Login.cshtml(.cs)` | Форма входа, `SignInAsync`. |
| `Valuator/Pages/Logout.cshtml(.cs)` | `SignOutAsync`, редирект на `/login`. |
| `Valuator/Pages/Index.cshtml.cs` | После POST — `SetTextAuthor`, шардирование и очередь ранга (как PA6). |
| `Valuator/Pages/Summary.cshtml.cs` | Проверка «мой ли текст» (`GetTextAuthor` vs `ClaimTypes.NameIdentifier`), иначе `Forbid` / редирект на AccessDenied. |
| `Valuator/SummaryHub.cs` | `[Authorize]`; при подключении клиент попадает в группу `userId`. |
| `Valuator/RankEventsRelayService.cs` | Для события `RankCalculated` — `Clients.Group(authorId)`, а не всем подряд. |
| `Redis/Abstractions/IRedisStorage.cs` | Контракт: пользователи + автор текста + PA6-операции. |
| `Redis/Storage/ShardedRedisStorage.cs` | Реализация ключей выше на MAIN и шардах. |

### 3.5. Связь с nginx и URL редиректов

- В `nginx/conf/nginx.conf` для прокси используется **`$http_host`**, а не `$host`, чтобы в заголовке `Host` / `X-Forwarded-Host` передавался **порт** (`localhost:8080`). Иначе cookie-редирект на логин уходил на `http://localhost/login` без `:8080`.
- В Valuator включён `UseForwardedHeaders()` — приложение «видит» внешний хост и схему как у браузера.

---

## 4. Схема системы (логическая)

```mermaid
flowchart LR
  subgraph client [Клиент]
    B[Браузер]
  end

  subgraph edge [Порт 8080]
    N[nginx]
  end

  subgraph web [Valuator x2]
    V1[5001]
    V2[5002]
  end

  subgraph workers [Воркеры]
    RC[RankCalculator x2]
    EL[EventsLogger x2]
  end

  subgraph mq [Docker]
    RMQ[RabbitMQ]
    RD[(Redis MAIN + RU + EU + ASIA)]
  end

  B --> N
  N --> V1
  N --> V2
  V1 --> RD
  V2 --> RD
  V1 --> RMQ
  V2 --> RMQ
  RC --> RD
  RC --> RMQ
  EL --> RMQ
```

- **Valuator** — UI, cookie-сессии, запись текста и автора в Redis, постановка задачи в очередь, публикация событий в exchange, SignalR для Summary.
- **RankCalculator** — читает очередь, считает ранг, пишет в Redis, публикует `RankCalculated`.
- **EventsLogger** — подписчик fanout (логирование в консоль).
- **RankEventsRelayService** (внутри процесса Valuator) — подписчик тех же событий → обновление SignalR только автору.

---

## 5. Очереди и обменники RabbitMQ (как в PA4)

| Имя | Тип | Кто использует |
|-----|-----|----------------|
| `rank_calculation` | очередь | `RabbitMqProducer`, `RabbitMqConsumer` |
| `pa4_events` | fanout exchange | `RabbitMqEventPublisher`, `RankEventsRelayService`, `EventsLogger` |

---

## 6. Запуск (порядок действий)

1. **Инфраструктура:** из папки `scripts` выполнить `docker-up.cmd` (при смене паролей RabbitMQ — `docker-up.cmd -reset`).
2. **Приложения:** `start.cmd` (сборка решения, два Valuator, два RankCalculator, два EventsLogger, nginx).
3. **Вход в систему:** в браузере `http://localhost:8080/` → редирект на `http://localhost:8080/login` (если не залогинен).
4. **RabbitMQ UI:** `http://localhost:15672` — учётные данные из `docker-compose` / `appsettings` (локальный dev).

Подробнее по скриптам — `scripts/README.md`.

---

## 7. Типичные проблемы

| Симптом | Причина | Что сделать |
|---------|---------|-------------|
| `ACCESS_REFUSED` RabbitMQ | Старый том, другой пароль в compose vs приложение | `docker-up.cmd -reset`, выровнять пароли в `appsettings` и `start.cmd` |
| Redis `WRONGPASS` | То же | Пересоздать тома или выровнять `REDIS_PASSWORD` |
| Редирект на `http://localhost/login` без порта | nginx передавал `$host` без порта | Уже исправлено: `$http_host` в `nginx.conf`; перезагрузить nginx |
| Два Valuator — «разлогин» при переключении | Разные ключи шифрования cookie | Общая папка `Valuator/DataProtection-Keys` + одинаковые пароли middleware |

---

## 8. Соответствие пунктам задания (чеклист)

**Задание 1**

- [x] Redis с паролем (`requirepass`).
- [x] RabbitMQ с паролем (пользователь по умолчанию в Docker).
- [x] Все сервисы получают секреты из конфигурации / env, не из литералов в C#.
- [x] Пароли для локальной разработки допустимо хранить в репозитории в открытом виде в JSON/compose (как оговорено в задании).

**Задание 2**

- [x] Регистрация: уникальный логин + пароль.
- [x] Вход: только логин/пароль (без восстановления и альтернатив).
- [x] Идентификация автора: связь `textId` → `userId` в Redis.
- [x] Авторизация Summary: только автор; API статуса и SignalR не «светят» чужим пользователям результат.

---

*Документ отражает состояние проекта на момент оформления PA7; при изменении портов или паролей обновляйте `docker-compose.yaml`, `appsettings*.json` и `scripts/start.cmd` согласованно.*
