# Чеклист по файлам (PA4)

Ниже — практичный список: где файл лежит, когда используется, за что отвечает.

## 1) Solution / сборка

- [ ] `ds-2026.sln`  
  - Используется: при общей сборке/запуске решения (`dotnet build ds-2026.sln`)  
  - Отвечает за: состав проектов (`Valuator`, `Redis`, `Valuator.Events`, `RankCalculator`, `EventsLogger`)

---

## 2) Общая библиотека хранилища Redis

- [ ] `Redis/Redis.csproj`  
  - Используется: как зависимость веба и воркера  
  - Отвечает за: сборку общего слоя Redis

- [ ] `Redis/IRedisStorage.cs`  
  - Используется: интерфейс в `Valuator` и `RankCalculator`  
  - Отвечает за: контракт `Store/Load/GetKeys`

- [ ] `Redis/RedisStorage.cs`  
  - Используется: реальная работа с Redis  
  - Отвечает за: чтение/запись ключей `TEXT-*`, `SIMILARITY-*`, `RANK-*`

- [ ] `Redis/Configs.cs`  
  - Используется: `RedisStorage`  
  - Отвечает за: host/port Redis

---

## 3) Общая библиотека событий (PA4)

- [ ] `Valuator.Events/Valuator.Events.csproj`  
  - Используется: как dependency для `Valuator`, `RankCalculator`, `EventsLogger`  
  - Отвечает за: общий модуль pub/sub

- [ ] `Valuator.Events/EventEnvelope.cs`  
  - Используется: сериализация/десериализация сообщения события  
  - Отвечает за: структуру payload (`eventType`, `textId`, `rank`, `similarity`)

- [ ] `Valuator.Events/IEventPublisher.cs`  
  - Используется: абстракция публикации событий  
  - Отвечает за: методы `PublishSimilarityCalculated`, `PublishRankCalculated`

- [ ] `Valuator.Events/RabbitMqEventPublisher.cs`  
  - Используется: в вебе и воркере при публикации событий  
  - Отвечает за: публикацию в RabbitMQ exchange `pa4_events` (fanout)

---

## 4) Valuator (веб-приложение)

- [ ] `Valuator/Valuator.csproj`  
  - Используется: сборка веба  
  - Отвечает за: пакеты, project references (`Redis`, `Valuator.Events`)

- [ ] `Valuator/Program.cs`  
  - Используется: точка входа веба  
  - Отвечает за: DI-регистрацию `IRedisStorage`, `IMessageSender`, `IEventPublisher`

- [ ] `Valuator/IMessageSender.cs`  
  - Используется: контракт отправки задач rank  
  - Отвечает за: метод `SendRankCalculationTask(id)`

- [ ] `Valuator/Pages/Services/RabbitMqProducer.cs`  
  - Используется: при POST в `Index`  
  - Отвечает за: отправку `id` в очередь `rank_calculation`

- [ ] `Valuator/Pages/Index.cshtml.cs`  
  - Используется: обработка формы текста  
  - Отвечает за:  
    - сохранение `TEXT-*`, `SIMILARITY-*` в Redis  
    - публикацию `SimilarityCalculated`  
    - отправку задачи rank в очередь  
    - redirect на `Summary`

- [ ] `Valuator/Pages/Summary.cshtml.cs`  
  - Используется: GET страницы результата  
  - Отвечает за: чтение `RANK-*` и `SIMILARITY-*`, отображение статуса готовности rank

- [ ] `Valuator/Pages/Summary.cshtml`  
  - Используется: рендер результата в браузере  
  - Отвечает за: показ `Rank`/`Similarity` и сообщения «оценка не завершена»

---

## 5) RankCalculator (фоновый вычислитель)

- [ ] `RankCalculator/RankCalculator.csproj`  
  - Используется: сборка воркера  
  - Отвечает за: зависимости (`RabbitMQ.Client`, `Redis`, `Valuator.Events`)

- [ ] `RankCalculator/Program.cs`  
  - Используется: точка входа воркера  
  - Отвечает за: создание `RedisStorage`, `RabbitMqEventPublisher`, запуск consumer

- [ ] `RankCalculator/RabbitMqConsumer.cs`  
  - Используется: постоянно слушает очередь `rank_calculation`  
  - Отвечает за:  
    - чтение `id` задачи  
    - загрузку `TEXT-*`  
    - расчет rank  
    - запись `RANK-*`  
    - публикацию `RankCalculated`  
    - `nack + requeue`, если текст не найден

---

## 6) EventsLogger (новый PA4-компонент)

- [ ] `EventsLogger/EventsLogger.csproj`  
  - Используется: сборка логгера событий  
  - Отвечает за: зависимости на RabbitMQ и `Valuator.Events`

- [ ] `EventsLogger/Program.cs`  
  - Используется: отдельный процесс-подписчик  
  - Отвечает за:  
    - подписку на `pa4_events`  
    - логирование `SimilarityCalculated` и `RankCalculated`  
    - поддержку нескольких экземпляров (`EVENTS_LOGGER_INSTANCE`)

---

## 7) Скрипты запуска/остановки

- [ ] `scripts/start.cmd`  
  - Используется: быстрый локальный старт стенда  
  - Отвечает за запуск:  
    - 2x `Valuator`  
    - 2x `RankCalculator`  
    - 2x `EventsLogger`  
    - `nginx`

- [ ] `scripts/stop.cmd`  
  - Используется: остановка стенда  
  - Отвечает за: завершение `dotnet.exe` и `nginx.exe`

---

## 8) Инфраструктура / брокер

- [ ] `nginx/conf/nginx.conf`  
  - Используется: reverse proxy перед Valuator-инстансами  
  - Отвечает за: маршрутизацию/балансировку HTTP-трафика

- [ ] `rabbitmq_example/docker-compose.yaml`  
  - Используется: подъем RabbitMQ в Docker  
  - Отвечает за: брокер AMQP (порт `5672`) и UI (`15672`)

---

## Мини-проверка перед защитой

- [ ] Сборка проходит: `dotnet build ds-2026.sln`  
- [ ] Подняты Redis + RabbitMQ  
- [ ] Запущены все процессы из `start.cmd`  
- [ ] В `EventsLogger` видно оба типа событий  
- [ ] В `Summary` rank сначала может быть «не завершен», потом появляется значение
