# Курсовое проектирование. Этап 3. Разработка и интеграция модулей проекта в режиме командной работы

**МДК:** 02.02 «Инструментальные средства разработки программного обеспечения»  
**Продолжительность:** 4 часа  
**Основной стек:** C# / .NET 11, WPF, PostgreSQL, Docker Compose, Git  
**Форма:** этап курсового проектирования

## 1. Цель

Разработать и интегрировать модули системы управления туристическим агентством. Проверяемый результат этапа — бронирование поездки в WPF, сохранение заказа в PostgreSQL, отправка учебной оплаты клиентом и подтверждение администратором. Дополнительно проверяются отказы по неполному профилю, роли пользователя и текущему статусу заказа.

## 2. Предварительные условия

- Курсовой проект — «Разработка системы управления туристическим агентством».
- Исходники находятся в [репозитории TravelAgencyManagementSystem](https://github.com/Loliki123232/travel-agency-management-system). Решение [TravelAgencyManagementSystem.sln](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/TravelAgencyManagementSystem.sln) расположено в его корне.
- Для разработки нужны Windows, .NET SDK 11 и Git. Для запуска приложения и интеграционных тестов требуется доступ к PostgreSQL.
- Перед проверкой фиксируются текущая ветка и версия исходников командами `git status --short --branch` и `git rev-parse --short HEAD`.
- Настройка подключения и запуск приложения описаны в [README](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/README.md).

---

## 3. Выполнение требований этапа

## 3.1. У каждого модуля есть ясная ответственность

Решение содержит шесть проектов приложения и два проекта тестов.

| Проект | Ответственность |
|---|---|
| `TravelAgencyManagementSystem.Contracts` | DTO запросов и ответов, результат операций, разбивка стоимости поездки. |
| `TravelAgencyManagementSystem.Domain` | Сущности клиента, рейса, отеля, заказа и истории статусов. Правила переходов и проверки форматов данных. |
| `TravelAgencyManagementSystem.Services` | Регистрация, вход, смена и восстановление пароля, расчёт стоимости, проверка и изменение заказов. Интерфейсы репозиториев и внешних сервисов. |
| `TravelAgencyManagementSystem.Data` | `TourDbContext`, конфигурации EF Core, миграции и репозитории PostgreSQL. |
| `TravelAgencyManagementSystem.Infrastructure` | HTTP-запросы к Nominatim и OSRM, расчёт расстояния по прямой и отправка кода через SMTP. |
| `TravelAgencyManagementSystem.Wpf` | Интерфейс клиента и администратора, команды ViewModel и регистрация зависимостей при запуске. |
| `TravelAgencyManagementSystem.UnitTests` | Изолированные тесты бизнес-правил, переходов статусов, расчётов и валидации. |
| `TravelAgencyManagementSystem.IntegrationTests` | Проверки репозиториев, миграций, истории статусов и восстановления пароля на PostgreSQL. |

WPF и сервисы работают в одном процессе. `TripService` обращается к данным через интерфейсы репозиториев, а их реализации регистрируются в контейнере зависимостей приложения. HTTP используется для внешних сервисов геокодинга и маршрутизации.

---

## 3.2. Контракт зафиксирован до окончательного объединения

Интерфейс `ITripService` появился в истории проекта в [коммите `3d50050`](https://github.com/Loliki123232/travel-agency-management-system/commit/3d50050). Позднее в него вошли операции со статусами и подтверждение расчёта стоимости. Основная граница интеграции проходит между `MainViewModel` и `TripService`. Ниже приведены фрагменты [контракта сервиса](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/src/TravelAgencyManagementSystem.Services/Interfaces/ITripService.cs) и [DTO расчёта](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/src/TravelAgencyManagementSystem.Contracts/DTOs/TripPriceQuote.cs).

```csharp
public record OperationResult(bool Success, string? ErrorCode);

public record TripPriceQuote(
    int Nights,
    decimal Transport,
    decimal Accommodation,
    decimal Services,
    bool IsTransportDistanceEstimated)
{
    public decimal Total => Transport + Accommodation + Services;
}
```

```csharp
Task<OperationResult> CreateAsync(
    CreateTripRequest request,
    Func<TripPriceQuote, bool> confirmQuote,
    CancellationToken cancellationToken = default);

Task<OperationResult> ChangeStatusAsync(
    Guid tripId,
    int actorId,
    TripStatus target,
    CancellationToken cancellationToken = default,
    string? reason = null);

Task<OperationResult> ReversePaymentAsync(
    Guid tripId,
    int actorId,
    CancellationToken cancellationToken = default);
```

Запрос [`CreateTripRequest`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/src/TravelAgencyManagementSystem.Contracts/DTOs/CreateTripRequest.cs) передаёт идентификаторы клиента, рейса, отеля и услуг, маршрут, дату отправления и число ночей. Тарифы и цены берутся из каталога. Расчёт передаётся в WPF для подтверждения. Сохранение выполняется после согласия клиента.

---

## 3.3. Для интеграционной границы реализован успешный и минимум один отрицательный сценарий

[Сервис поездок](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/src/TravelAgencyManagementSystem.Services/Services/TripService.cs) проверяет профиль, параметры запроса, расписание и принадлежность услуг выбранному отелю. При сохранении бронь получает статус `Draft`. Отель и рейс выбираются независимо. Отправка учебной оплаты и её подтверждение — отдельные операции.

| Сценарий | Ожидаемый результат |
|---|---|
| Профиль заполнен, рейс и отель доступны, клиент подтвердил расчёт | Создан заказ `Draft` и первая запись истории. |
| Клиент пытается оформить заказ или отправить оплату с неполным профилем | `PROFILE_INCOMPLETE`. |
| Клиент отказался от расчёта в окне подтверждения | `BOOKING_NOT_CONFIRMED`, заказ отсутствует в базе. |
| Клиент отправил учебную оплату подтверждённого заказа | `Confirmed → PaymentPending`. |
| Администратор подтвердил отправленную оплату | `PaymentPending → Paid`. |
| Администратор подтверждает оплату до её отправки клиентом | `INVALID_STATUS_TRANSITION`. |
| Клиент пытается подтвердить оплату как администратор | `ACCESS_DENIED`. |
| Администратор отменил подтверждённую оплату | `Paid → Confirmed`. |
| Статус изменился после чтения записи, до попытки сохранения | `STATUS_CONFLICT`; повторная запись истории не создаётся. |

### Реализация проверки и сохранения

Фрагмент `TripService.ChangeStatusCoreAsync` показывает, как сервис передаёт ожидаемый статус репозиторию:

```csharp
var previous = trip.Status;
if (!await _tripRepository.TryChangeStatusAsync(
        trip.Id, previous, target, actor.Id, reason, cancellationToken))
    return new(false, "STATUS_CONFLICT");

trip.Status = target;
return new(true, null);
```

Репозиторий обновляет только запись с ожидаемым статусом. Если состояние уже изменилось, операция возвращает отказ. При успешном обновлении запись истории сохраняется в той же транзакции.

---

## 3.4. Добавлено журналирование с контекстом

Контекст операций хранится в [`TripStatusChange`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/src/TravelAgencyManagementSystem.Domain/Entities/TripStatusChange.cs). Это журнал предметной области в PostgreSQL. Администратор открывает его в карточке бронирования. Клиенту показывается текущий статус его заказа.

В [`TripRepository.TryChangeStatusAsync`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/src/TravelAgencyManagementSystem.Data/Repositories/TripRepository.cs) формируется запись:

```csharp
var change = new TripStatusChange
{
    TripId = id,
    ActorId = actorId,
    PreviousStatus = expected,
    Status = target,
    ChangedAtUtc = DateTime.UtcNow,
    Reason = reason
};
```

Журнал позволяет определить, кто и когда изменил заказ, и прочитать причину, если она указана. Успешная запись истории и новый статус фиксируются атомарно. Коды отказов сервис возвращает в интерфейс. Отдельного журнала всех отклонённых вызовов в текущей реализации нет.

---

## 3.5. Добавлен минимум один модульный и интеграционный тест

В [`TripServiceTests`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/tests/TravelAgencyManagementSystem.UnitTests/Services/TripServiceTests.cs) репозитории подменяются через Moq. Это позволяет проверять бизнес-правила без базы данных. Например, тест проверяет, что клиент с пустыми паспортными данными не может отправить оплату:

```csharp
[Fact]
public async Task CustomerCannotSendPaymentWithoutProfile()
{
    _customer.PassportNumber = "";
    var trip = new Trip
    {
        Id = Guid.NewGuid(),
        CustomerId = _customer.Id,
        Status = TripStatus.Confirmed
    };
    _tripRepositoryMock
        .Setup(r => r.GetByIdAsync(trip.Id, It.IsAny<CancellationToken>()))
        .ReturnsAsync(trip);

    var result = await _tripService.ChangeStatusAsync(
        trip.Id, _customer.Id, TripStatus.PaymentPending);

    Assert.Equal("PROFILE_INCOMPLETE", result.ErrorCode);
    Assert.Equal(TripStatus.Confirmed, trip.Status);
}
```

В [`TripHistoryTests`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/tests/TravelAgencyManagementSystem.IntegrationTests/Repositories/TripHistoryTests.cs) используется PostgreSQL с применёнными миграциями. Тест `TransitionPersistsOnceAndIsVisibleToBothReaders` параметризован для отклонения брони, отправки оплаты, подтверждения и отмены оплаты.

Фрагмент интеграционной проверки повторного перехода:

```csharp
Assert.True(await repository.TryChangeStatusAsync(
    trip.Id, before, after, actor.Id, reason));
Assert.False(await repository.TryChangeStatusAsync(
    trip.Id, before, after, actor.Id, reason));
```

Затем из другого контекста EF Core читаются клиентская и административная выборки. В обеих проверяются новый статус, единственная запись истории, её инициатор и причина.

---

## 3.6. После объединения выполняются `dotnet build` и `dotnet test`

**Результат проверки версии `d4ac79f`:**

```text
Сборка успешно завершена. 0 предупреждений, 0 ошибок.
Модульные тесты: 84 успешно.
Интеграционные тесты: 6 успешно.
Всего: 90 успешно.
```

Для воспроизведения из корня репозитория:

```powershell
dotnet build .\TravelAgencyManagementSystem.sln
dotnet test .\TravelAgencyManagementSystem.sln --no-build
```

Интеграционный набор запускает временный PostgreSQL через Testcontainers. При заданном `TRAVEL_TEST_POSTGRES` тесты подключаются к указанному серверу и создают отдельные временные базы. PostgreSQL должен быть доступен, а у тестового пользователя должны быть права на создание базы.

Windows-сборка для скачивания отдельно проверена [заданием GitHub Actions](https://github.com/Loliki123232/travel-agency-management-system/actions/runs/48385110975). В [релизе `v1.1.0`](https://github.com/Loliki123232/travel-agency-management-system/releases/tag/v1.1.0) опубликован самодостаточный ZIP для Windows x64, сценарий запуска и контрольная сумма SHA-256. Сборка релиза и отчёт о прохождении тестов — две отдельные проверки.

---

## 3.7. Схема потока данных

Схема показывает оформление заказа, сохранение в PostgreSQL и обновление текущего статуса в интерфейсе.

```mermaid
flowchart TD
    C["Клиент"] --> UI["WPF / MainViewModel"]
    A["Администратор"] --> UI
    UI -->|"CreateTripRequest / действия со статусом"| S["ITripService / TripService"]
    S -->|"Рассчитать и показать"| Q["TripPriceQuote"]
    Q --> UI
    S -->|"Уточнить расстояние при необходимости"| D["IDistanceService"]
    D --> I["Infrastructure: Nominatim и OSRM"]
    S -->|"Прочитать каталоги и сохранить заказ"| R["Интерфейсы репозиториев"]
    R --> P["Data: EF Core / TourDbContext"]
    P <-->|SQL| DB[("PostgreSQL")]
    UI -->|"Обновить список и текущий статус"| R
```

После изменения статуса интерфейс перечитывает данные заказа из PostgreSQL. WPF также периодически обновляет списки поездок. Журнал статусов доступен в административной карточке.

---

## 3.8. Найденные интеграционные проблемы и способ их устранения

1. **Подтверждение оплаты до действий клиента.** Введён промежуточный статус `PaymentPending`. Клиент отправляет оплату, а сервис разрешает переход в `Paid` только администратору и только из этого статуса. Кнопки администратора учитывают тот же порядок. [Исправление](https://github.com/Loliki123232/travel-agency-management-system/commit/c7614f8)
2. **После отмены оплаты карточка могла отображать прежнее действие.** Отмена возвращает заказ в `Confirmed`. Повторная загрузка перечитывает статус, а ответ фонового запроса, начатого до обновления, отбрасывается. [Исправление](https://github.com/Loliki123232/travel-agency-management-system/commit/8840c78)
3. **Бронь и оплата были возможны без корректных данных клиента.** Проверка перенесена в сервис и усилена проверками имени, телефона и паспортных данных. Пользователь получает сообщение `PROFILE_INCOMPLETE`, а заказ или оплата не меняют состояние. [Проверка бронирования](https://github.com/Loliki123232/travel-agency-management-system/commit/9b9c8f2), [валидация формата](https://github.com/Loliki123232/travel-agency-management-system/commit/d4ac79f)
4. **Выбор по одному городу сужал доступный каталог.** По уточнению заказчика снята обязательная связь города отеля с городом прибытия. Ручные фильтры по городу сохранились. [Исправление](https://github.com/Loliki123232/travel-agency-management-system/commit/83b0231)

Изменения разделены по назначению в истории `main`. Сборка Windows подготовлена в ветке `release/windows-v1.1.0`. Такое разделение позволяет проверять контракт, реализацию, тесты и поставку приложения по связанным коммитам.

---

## 4. Контрольные вопросы

1. Какой конкретный результат этапа можно независимо проверить?
2. Какие артефакты были созданы или обновлены?
3. Какими командами или тестами подтверждается результат?
4. Какие интеграционные риски уменьшены?
5. Какие изменения в будущем потребуют обновления артефактов этого этапа?
6. Как по истории Git определить выполненные действия?
7. Какие ошибки были найдены при самопроверке?
8. Что необходимо другому разработчику для повторения результата?

## 5. Вывод

Модули WPF, бизнес-логики и PostgreSQL объединены через проверяемые контракты. Клиент оформляет поездку и отправляет учебную оплату, администратор управляет заказом, а изменения статусов сохраняются вместе с контекстом. Успешные сценарии и отказы подтверждены модульными и интеграционными тестами.

---

## Актуализация итоговой структуры

Текущая версия решения включает шесть проектов приложения и два проекта тестов. Исходники приложения находятся в `src`, тесты — в `tests`, материалы курсового проекта — в `Docs`. Версия кода для проверки — `d4ac79f`, распространяемая Windows-сборка — релиз `v1.1.0`. Схема в разделе 3.7 построена по текущим интерфейсам и реализациям проекта.
