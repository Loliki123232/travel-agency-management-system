# Курсовое проектирование. Этап 5. Инспекция кода модулей проекта

> Этот этап фиксирует ход разработки. Актуальная версия описана в [технической документации](implementation-status.md).

**МДК:** 02.02 «Инструментальные средства разработки программного обеспечения»  
**Продолжительность:** 4 часа  
**Основной стек:** C# / .NET 11, WPF, PostgreSQL, Docker Compose, Git  
**Форма:** этап курсового проектирования

## 1. Цель

Проверить структуру и код системы управления туристическим агентством по 14 критериям инспекции, зафиксировать исправленные замечания и отделить их от ограничений текущей версии.

## 2. Предварительные условия

- Курсовой проект — «Разработка системы управления туристическим агентством».
- Исходники и тесты находятся в [репозитории проекта](https://github.com/Loliki123232/travel-agency-management-system). Решение `TravelAgencyManagementSystem.sln` находится в корне.
- Для воспроизведения нужны Windows, .NET SDK 11 и Git. Для интеграционных тестов нужна PostgreSQL. Запуск приложения и настройка подключения описаны в [README](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/README.md).
- Исходное состояние проверяется с помощью `git status --short --branch` и `git log -1 --oneline`. Версия кода, по которой приведены актуальные фрагменты, — `d4ac79f`.

---


## 3. Выполнение задания по инспекции кода

### 3.1. Исходное состояние и рабочая ветка

Инспекция выполнена по опубликованной ветке `main`, снимок [`d4ac79f`](https://github.com/Loliki123232/travel-agency-management-system/commit/d4ac79f). Для воспроизведения состояния используются команды:

```powershell
git status --short --branch
git log -1 --oneline
dotnet sln .\TravelAgencyManagementSystem.sln list
```

Осмотрены границы учётной записи, каталога, бронирования, оплаты, хранения и интерфейса. Исправления прослеживаются по опубликованным коммитам. Работа над отчётом не меняла код приложения.

### 3.2. Проверка модулей по всем 14 критериям инспекции

| Проект | Область инспекции |
|---|---|
| `TravelAgencyManagementSystem.Domain` | Профиль клиента, правила статусов и валидация. |
| `TravelAgencyManagementSystem.Contracts` | Запросы, результаты операций и стоимость. |
| `TravelAgencyManagementSystem.Services` | Авторизация, проверка роли, расчёт и сохранение заказа, переходы оплаты. |
| `TravelAgencyManagementSystem.Data` | Репозитории EF Core, транзакции и миграции. |
| `TravelAgencyManagementSystem.Infrastructure` | Обработка ответов HTTP, таймауты и SMTP. |
| `TravelAgencyManagementSystem.Wpf` | Привязки, формы, команды и обновление списков. |
| `TravelAgencyManagementSystem.UnitTests` | Проверки правил и ошибок. |
| `TravelAgencyManagementSystem.IntegrationTests` | Проверки сохранения в PostgreSQL и контекста истории. |

| № | Критерий | Результат сопоставления с текущей реализацией |
|---:|---|---|
| 1 | Понятность имён | `ChangeStatusAsync`, `ReversePaymentAsync`, `TryChangeStatusAsync` отражают назначение операций. `FlightId` в запросе брони используется для рейса любого поддерживаемого типа. |
| 2 | Ответственность классов и методов | Правила переходов находятся в Domain, бизнес-операции — в Services, сохранение — в Data. `MainViewModel` координирует несколько экранов. Часть функций вынесена в отдельные partial-файлы. |
| 3 | Направление зависимостей | Services определяет интерфейсы. Data и Infrastructure реализуют их. WPF связывает слои через DI. |
| 4 | Дублирование логики | `InputValidation` используется в формах и доменной модели. Допустимые переходы описаны в `TripStatusRules`. |
| 5 | Обработка null | В проверенных методах используются nullable-типы, проверки результата репозитория и `ArgumentNullException.ThrowIfNull` для запросов. |
| 6 | Валидация входных данных | Проверяются формат профиля, идентификаторы, допустимость рейса, число ночей, услуги и статус заказа. В формах каталогов проверяются цены и расписание. |
| 7 | Обработка исключений | Ожидаемые отказы возвращаются через `OperationResult`. Сервис расстояний преобразует ошибки HTTP, таймауты и ошибки JSON в коды результата. Часть исключений WPF показывается общим сообщением. |
| 8 | `CancellationToken` | Сервис поездок, асинхронный доступ к данным, геокодинг и восстановление пароля передают токен ниже по цепочке. Возможность отмены всех действий из интерфейса отдельно не проверялась. |
| 9 | Конфигурация и секреты | Git отслеживает `.env.example`. `.env` игнорируется. Настройки SMTP читаются из окружения, пароли хешируются. Проверка всех исторических ревизий на секреты в этот этап не входила. |
| 10 | Внешние контракты | WPF использует типизированные запросы и результаты. Nominatim и OSRM вызываются из Infrastructure, SMTP вынесен в отдельный адаптер. При отсутствии заданного расстояния для транспорта, кроме автобуса, клиент видит пометку о расчёте по прямой. |
| 11 | Наличие тестов | В последней зафиксированной проверке прошли 84 модульных и 6 интеграционных тестов. Интеграционные тесты используют PostgreSQL. |
| 12 | Мёртвый и закомментированный код | Проверены основные точки входа сервиса и связанных команд. Исчерпывающий анализ всех неиспользуемых символов не выполнялся. |
| 13 | Соответствие `.editorconfig` | Файл отслеживается, но в версии `d4ac79f` пуст. Соответствие проектным правилам форматирования пока не подтверждено. |
| 14 | Предупреждения компилятора | В последней зафиксированной сборке `d4ac79f` было 0 ошибок и 0 предупреждений. |

---

### 3.3. Таблица замечаний

| № | Место | Проблема | Риск | Решение / рекомендация | Статус |
|---:|---|---|---|---|---|
| 1 | `TripStatusRules`, `TripService` | Подтверждение оплаты было доступно до её отправки клиентом. | Неверное состояние заказа. | Ввести `PaymentPending`, проверить роль и исходный статус. | Исправлено в `c7614f8`. |
| 2 | Профиль, `Customer` | Ранние проверки принимали любые непустые значения. | Бронь и оплата с неверными контактами и паспортными данными. | Применить общий `InputValidation` в форме и доменной проверке. | Исправлено в `d4ac79f`. |
| 3 | `TripRepository.TryChangeStatusAsync` | Изменение статуса должно учитывать данные, прочитанные до обновления. | Двойная запись истории или потеря чужого изменения. | Обновлять строку по идентификатору и ожидаемому статусу, сохранять историю в той же транзакции. | Реализовано, покрыто тестом PostgreSQL. |
| 4 | `MainViewModel.RefreshVisibleOrdersAsync` | Фоновый ответ мог вернуть прежнее действие после отмены оплаты. | Виден устаревший статус и недопустимая команда. | Сравнивать версию списка до применения фоновой загрузки. | Исправлено в `8840c78`. |
| 5 | `DistanceService`, SMTP | Результат зависит от внешних сервисов и настроек. | Отказ расчёта или отсутствие доставки кода. | Показывать причину отказа. Для релизной проверки отдельно запустить SMTP с реальными настройками. | Расчёт и восстановление покрыты тестами с подменой внешних вызовов. |
| 6 | `.editorconfig` | Нет проектных правил форматирования. | Единый стиль исходников не подтверждён настройкой проекта. | Заполнить согласованные правила и выполнить `dotnet format --verify-no-changes`. | Открыто. |
| 7 | WPF, обработка ошибок | В ряде веток используется общее сообщение при исключении. | По сообщению трудно отличить сбой подключения от ошибки операции. | При дальнейшей отладке добавить технический контекст без персональных данных и секретов. | Ограничение текущей реализации. |

---

### 3.4. Внесённые исправления в код и обоснование решений

Ниже приведены фрагменты ранее опубликованных исправлений.

#### 1. Контракт результата и правила переходов

[`OperationResult`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/src/TravelAgencyManagementSystem.Contracts/DTOs/OperationResult.cs) возвращает признак успеха и код отказа:

```csharp
public record OperationResult(bool Success, string? ErrorCode);
```

Фрагмент [`TripStatusRules`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/src/TravelAgencyManagementSystem.Domain/Enums/TripStatusRules.cs):

```csharp
(TripStatus.Confirmed, TripStatus.PaymentPending or TripStatus.Cancelled) => true,
(TripStatus.PaymentPending, TripStatus.Paid or TripStatus.Cancelled) => true,
```

WPF отображает понятное пользователю состояние, а сервис повторно проверяет переход и роль. Ограничение действует и при прямом вызове сервиса.

#### 2. Общая валидация профиля

Форма показывает ошибку конкретного поля. [`Customer.HasRequiredBookingDetails`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/src/TravelAgencyManagementSystem.Domain/Entities/Customer.cs) использует те же правила, когда сервис проверяет данные из PostgreSQL:

```csharp
public static bool HasRequiredBookingDetails(
    string? firstName, string? lastName, string? phone, string? passportNumber) =>
    InputValidation.IsPersonName(firstName) &&
    InputValidation.IsPersonName(lastName) &&
    InputValidation.IsPhone(phone) &&
    InputValidation.IsPassportNumber(passportNumber);
```

Так проверка охватывает и новый ввод, и профиль, сохранённый до появления строгой валидации.

#### 3. Защита сохранения в PostgreSQL

Фрагмент [`TripRepository.TryChangeStatusAsync`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/src/TravelAgencyManagementSystem.Data/Repositories/TripRepository.cs):

```csharp
await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
var count = await _context.Trips.Where(t => t.Id == id && t.Status == expected)
    .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.Status, target), cancellationToken);
if (count != 1) return false;
```

Затем репозиторий добавляет запись истории и фиксирует транзакцию. Если статус уже изменился, запись истории для несостоявшегося перехода не создаётся.

#### 4. Автоматизированные проверки

[`TripServiceTests`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/tests/TravelAgencyManagementSystem.UnitTests/Services/TripServiceTests.cs) проверяет преждевременное подтверждение, роль и неполный профиль. [`InputValidationTests`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/tests/TravelAgencyManagementSystem.UnitTests/Services/InputValidationTests.cs) проверяет допустимые форматы. [`TripHistoryTests`](https://github.com/Loliki123232/travel-agency-management-system/blob/d4ac79fe997c477054c416e150778a5472cf7876/tests/TravelAgencyManagementSystem.IntegrationTests/Repositories/TripHistoryTests.cs) читает сохранённый заказ из другого контекста EF Core и проверяет, что повторный запрос не создаёт вторую запись истории.

---

### 3.5. Инструментальная проверка и фиксация в Git

| Проверка | Как воспроизвести | Зафиксированный результат |
|---|---|---|
| Форматирование | `dotnet format TravelAgencyManagementSystem.sln --verify-no-changes` | Повторный запуск в рамках отчёта не выполнялся. Проектный `.editorconfig` пуст. |
| Сборка | `dotnet build TravelAgencyManagementSystem.sln` | Последняя проверка `d4ac79f` — 0 ошибок и 0 предупреждений. |
| Модульные и интеграционные тесты | `dotnet test TravelAgencyManagementSystem.sln --no-build` | Последняя проверка `d4ac79f` — 84 модульных и 6 интеграционных тестов прошли. |
| Проверка релизной сборки | [GitHub Actions](https://github.com/Loliki123232/travel-agency-management-system/actions/runs/48385110975) | Выпуск Windows x64 `v1.1.0` собран и опубликован. |

Интеграционные тесты запускают временную базу PostgreSQL через Testcontainers или используют сервер из `TRAVEL_TEST_POSTGRES` для создания временных баз. Для отдельного отчёта в формате TRX можно выполнить:

```powershell
dotnet test .\TravelAgencyManagementSystem.sln --no-build --logger trx --results-directory .\TestResults
```

Коммиты для воспроизводимой инспекции:

```powershell
git show 16fa6df
git show 8840c78
git show c7614f8
git show d4ac79f
```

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

Инспекция подтвердила разделение ответственности между слоями и наличие проверок профиля, оплаты и транзакционного сохранения истории. Найденные ограничения описаны отдельно. Проектные правила форматирования и диагностика исключений WPF остаются направлениями дальнейшей работы.

---

## Актуализация результатов инспекции

Фрагменты и ссылки относятся к версии `d4ac79f`. Число тестов приведено по последнему зафиксированному запуску, а не по статическому подсчёту атрибутов в коде. Подготовка документа не включала повторный прогон сборки, форматирования или тестов.
