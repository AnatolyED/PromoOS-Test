# PromoOS-Test - Тестовое задание

REST API для управления задачами с интеграцией PostgreSQL, RabbitMQ и Docker

## Функциональность

- CRUD операции для задач
- Оптимистичная блокировка через PostgreSQL
- Публикация событий в RabbitMQ при завершении задач
- Graceful shutdown через IHostedService
- Интеграционные тесты через xUnit

## Запуск

```bash
docker compose up --build
```

## Доступ к API

Доступен на http://localhost:5000

API Endpoints:
- POST /api/tasks - создать задачу
- GET /api/tasks - получить все задачи
- PUT /api/tasks/{id}/complete - завершить задачу
- DELETE /api/tasks/{id} - удалить задачу

## Тесты

```bash
cd src/PromoOS.Tests
dotnet test
```