# AI Book Reader

Сервис-читалка с автоматическим переводом китайских книг на русский через локальную LLM (Ollama + Hy-MT2-1.8B).

## Архитектура

Модульный монолит (backend) + отдельный AI-контейнер + Blazor-админка + инфраструктура. Всё работает локально на одном ПК.

| Контейнер | Роль | Порт (host) |
|---|---|---|
| `backend` | ASP.NET Core: REST Api, SignalR, MassTransit consumers, Watchdog, EF Core | 9910 |
| `frontend` | Blazor Server: админка | 9911 |
| `postgres` | PostgreSQL 16 | 9901 |
| `redis` | Кэш + distributed locks + SignalR backplane | 9902 |
| `rabbitmq` | Очередь задач (AMQP + management UI) | 9903 / 9904 |
| `ai-worker` | Ollama + Hy-MT2-1.8B (GPU) + MassTransit consumer | 9912 / 9913 |

## Стек

- .NET 10, ASP.NET Core Minimal Api, Blazor Server
- EF Core 10 + Npgsql, PostgreSQL 16
- MediatR (CQRS), FluentValidation
- MassTransit + RabbitMQ 3 (retry, DLQ, идемпотентность)
- Redis 7 (HybridCache, distributed lock, SignalR backplane)
- SignalR (real-time статусы)
- JWT (auth)
- xUnit + FluentAssertions + NSubstitute (тесты)
- Ollama + Hy-MT2-1.8B Q8_0 (context 16K, ~2 ГБ VRAM)

## Быстрый старт

```bash
cd deploy
cp .env.example .env   # заполнить пароли, JWT_KEY, OLLAMA_MODEL
docker compose up -d --build