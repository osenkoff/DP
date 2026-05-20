# Scripts (PA7)

## Start

```text
scripts\docker-up.cmd -reset
scripts\start.cmd
```

## Passwords (local dev, in appsettings / docker-compose)

| Service  | Login     | Password    |
|----------|-----------|-------------|
| Redis    | —         | `123321qwe` |
| RabbitMQ | `valuator`| `123321qwe` |

Valuator website users: register at `/Register` (any login/password you choose).

## URLs

- http://localhost:8080 — nginx
- http://localhost:5001 , http://localhost:5002 — Valuator
- http://localhost:15672 — RabbitMQ UI
