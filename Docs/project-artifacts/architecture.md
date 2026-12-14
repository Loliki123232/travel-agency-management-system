# 5. Архитектурная схема

```mermaid
flowchart LR
    WPF["Wpf / MVVM"] -->|"HTTP JSON, сеанс пользователя"| API["TravelAgencyManagementSystem.Api"]
    API --> S[Services]
    S --> D[Domain]
    API --> R[Data]
    S -.->|"интерфейсы репозиториев"| R
    R --> P[("PostgreSQL 17")]
    S -.-> I[Infrastructure]
    I -->|"HTTP / SMTP"| E["Nominatim / OSRM / внешний почтовый сервер"]
```

Клиент и сервер разделены процессами. Сервер выдаёт cookie сеанса и проверяет владельца, роль и актуальность пароля. Идентификатор инициатора сервер определяет из сеанса. Для показа своего заказа клиент получает текущий статус. API возвращает историю администратору.

Хранилище PostgreSQL находится во внутренней сети Docker Compose. Доступный клиенту порт на Windows привязан к loopback. Удалённые подключения WPF поддерживаются по HTTPS.

[Решение о переходе на API](decisions/ADR-004-http-api.md).
