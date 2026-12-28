# BE-02a. Хранение избранного в PostgreSQL

Задача для младшего разработчика в рамках [BE-02](implementation-plan.md#этап-2-backend-домен-база-данных-и-общие-сервисы). Ориентир — 3–5 часов с тестами при установленном .NET 10 SDK и Docker.

Борис добавляет опубликованный рецепт Анны в избранное. Приложение должно помнить эту связь после перезапуска. Два одновременных запроса могут пройти проверки в C#, поэтому от дублей защищает и сама база. Если Борис удалит аккаунт или Анна удалит рецепт, PostgreSQL должен убрать связь.

## Подготовь окружение

1. Начни с версии проекта, где есть [CookAppDbContext](../backend/src/CookApp.Infrastructure/CookAppDbContext.cs) и миграция `InitialCreate`. Создай свою ветку, например `backend-02a-favorite`.
2. В PowerShell 7 из корня репозитория выполни [локальный запуск PostgreSQL](../README.md#локальный-postgresql) до конца раздела. Нужны Docker с Linux-контейнерами, Compose, локальный `.env`, переменная `ConnectionStrings__CookApp` и `dotnet-ef`. Работай с локальной базой для разработки. API и frontend запускать не нужно. Пароли и `.env` в Git не добавляй.
3. В том же окне проверь, что `InitialCreate` применена (без отметки `Pending`) и исходные тесты сохранения проходят без пропусков.

```powershell
dotnet restore backend/CookApp.slnx
dotnet ef migrations list --project backend/src/CookApp.Infrastructure --startup-project backend/src/CookApp.Api
dotnet test backend/tests/CookApp.IntegrationTests --filter FullyQualifiedName~PersistenceTests
```

Прочитай [Favorite.cs](../backend/src/CookApp.Domain/Entities/Favorite.cs), [FavoriteTests.cs](../backend/tests/CookApp.UnitTests/FavoriteTests.cs) и [сценарии публикации и избранного](acceptance-criteria.md#4-публикация-и-избранное). В [PersistenceTests.cs](../backend/tests/CookApp.IntegrationTests/PersistenceTests.cs) есть примеры работы с реальной БД, транзакцией и ошибкой уникальности.

## Настрой модель

| Где | Что сделать |
|---|---|
| `backend/src/CookApp.Domain/Entities/Favorite.cs` | Добавь закрытый конструктор без параметров для чтения из БД по примеру `RecipeIngredient`. Публичный конструктор и его проверки сохрани |
| `backend/src/CookApp.Infrastructure/CookAppDbContext.cs` | Добавь `DbSet<Favorite> Favorites` и вызови новый метод `ConfigureFavorites(modelBuilder)` из `OnModelCreating` |
| `backend/src/CookApp.Infrastructure/Migrations/` | Сгенерируй миграцию `AddFavorites` и обнови снимок модели командой ниже |
| `backend/tests/CookApp.IntegrationTests/FavoritePersistenceTests.cs` | Добавь класс `FavoritePersistenceTests` в пространстве имён `CookApp.IntegrationTests` с тестами xUnit |

Когда пользователь добавляет рецепт, конструктор принимает целый `Recipe` и проверяет автора и видимость. При чтении существующей строки EF располагает только значениями колонок. Закрытый конструктор позволит восстановить запись даже после скрытия рецепта модератором. В домен не добавляй зависимости от EF.

В `ConfigureFavorites` получи конфигурацию через `modelBuilder.Entity<Favorite>()`. Посмотри, как настроены составной ключ у `RecipeStep` и связь с пользователем у `RefreshToken`. Для таблицы `Favorites` нужны ровно три обязательные колонки.

| Колонка | PostgreSQL | Правило |
|---|---|---|
| `UserId` | `uuid` | Внешний ключ на `Users.Id`, владелец избранного |
| `RecipeId` | `uuid` | Внешний ключ на `Recipes.Id`, сохранённый рецепт |
| `CreatedAt` | `timestamp with time zone` | Момент добавления в UTC из конструктора |

- Задай первичный ключ через `HasKey` в порядке `(UserId, RecipeId)`. Его индекс уже подходит для поиска по `UserId`. Отдельные `Id`, уникальный индекс на ту же пару и копия рецепта не нужны.
- Для каждой связи используй `HasOne<…>().WithMany()`, `HasForeignKey` и `OnDelete(DeleteBehavior.Cascade)`. Зависимая сторона — `Favorite`. Удаление самой записи избранного должно оставить пользователя и рецепт на месте.
- Проверь, что EF создал обычный индекс на `RecipeId` для обратного поиска. Уникальность одного `RecipeId` помешала бы разным людям сохранить один рецепт.

## Создай и проверь миграцию

```powershell
dotnet ef migrations add AddFavorites --project backend/src/CookApp.Infrastructure --startup-project backend/src/CookApp.Api
```

Проект `Infrastructure` содержит контекст и миграции. Проект `Api` предоставляет конфигурацию подключения. Проверь изменения перед применением. В `Up` ожидаются только новая таблица, её ключи и индекс. В `Down` удаляется только `Favorites`. В Git должны попасть оба новых файла `*_AddFavorites.cs`, `*_AddFavorites.Designer.cs` и обновлённый `CookAppDbContextModelSnapshot.cs`. Не переписывай `InitialCreate` и не редактируй снимок вручную.

```powershell
dotnet ef database update --project backend/src/CookApp.Infrastructure --startup-project backend/src/CookApp.Api
dotnet ef migrations list --project backend/src/CookApp.Infrastructure --startup-project backend/src/CookApp.Api
dotnet ef migrations has-pending-model-changes --project backend/src/CookApp.Infrastructure --startup-project backend/src/CookApp.Api
```

Обе миграции должны быть применены. Последняя команда сверяет модель со снимком. Если получил пустую миграцию, проверь регистрацию сущности и вызов `ConfigureFavorites`. До применения ошибочную последнюю миграцию можно убрать через `dotnet ef migrations remove` с теми же двумя параметрами проектов. Не удаляй базу или том Docker.

## Проверь поведение в PostgreSQL

Возьми за основу `PersistenceTests`. Для каждого теста сохрани условие запуска из атрибута `Fact`, создай отдельный scope и начни транзакцию через `await using`. Не вызывай `CommitAsync`, тогда после теста изменения откатятся. Используй `TestContext.Current.CancellationToken`, уникальные email и название продукта с `Guid.NewGuid():N`. В запросах фильтруй строки по созданным идентификаторам.

Создай Анну, Бориса и одобренный продукт. Создай рецепт от имени Анны с ингредиентом и шагом, вызови `Publish()`. Сохрани данные через `SaveChangesAsync`. Для записи избранного используй `new Favorite(boris.Id, recipe, createdAt)`. Для проверки времени возьми фиксированный момент с целыми секундами и смещением `+03:00`.

| Сценарий | Что проверить после записи и нового чтения |
|---|---|
| 1. Борис сохранил рецепт | Совпали оба идентификатора, момент равен `createdAt.ToUniversalTime()`, а `CreatedAt.Offset` равен `TimeSpan.Zero` |
| 2. Борис повторил добавление | Вторая вставка той же пары с другим временем завершается `DbUpdateException`. Внутри — `PostgresException` с `SqlState == PostgresErrorCodes.UniqueViolation` (`23505`) и `ConstraintName == "PK_Favorites"` |
| 3. Второй читатель сохранил тот же рецепт | В базе две связи с разными пользователями |
| 4. Борис сохранил два разных рецепта | В базе две связи с разными рецептами |
| 5. Анна удалила рецепт | Связь исчезла, Борис остался |
| 6. Удалён аккаунт Бориса | Его связь исчезла, рецепт Анны и запись второго читателя остались |
| 7. Модератор скрыл рецепт через `Hide()` | Связь по-прежнему читается из БД |

После сохранения вызывай `db.ChangeTracker.Clear()`, чтобы прочитать данные заново. Особенно важно очистить отслеживание **до второй вставки** в сценарии 2. Иначе EF заметит две сущности с одним ключом в памяти и запрос не дойдёт до PostgreSQL. В сценариях 5–6 удали только нужную родительскую строку через `Where(…).ExecuteDeleteAsync(token)`. Это проверит каскад базы без помощи EF. Не удаляй связи вручную.

## Перед ревью

```powershell
dotnet test backend/tests/CookApp.IntegrationTests --filter FullyQualifiedName~FavoritePersistenceTests
dotnet format backend/CookApp.slnx --verify-no-changes --no-restore
dotnet build backend/CookApp.slnx -c Release --no-restore -warnaserror
dotnet test backend/CookApp.slnx -c Release --no-build
git status --short
```

Если Windows выдаёт `Win32Exception (5)` в `testhost`, после Release-сборки запусти xUnit напрямую.

```powershell
dotnet backend/tests/CookApp.IntegrationTests/bin/Release/net10.0/CookApp.IntegrationTests.dll -class CookApp.IntegrationTests.FavoritePersistenceTests
dotnet backend/tests/CookApp.UnitTests/bin/Release/net10.0/CookApp.UnitTests.dll
dotnet backend/tests/CookApp.IntegrationTests/bin/Release/net10.0/CookApp.IntegrationTests.dll
```

Готово к ревью, когда семь сценариев проходят на PostgreSQL без пропусков, модель совпадает со снимком, миграция не затрагивает старые таблицы, форматирование, сборка и весь набор тестов проходят. В описании PR укажи результаты и объясни, почему ключ начинается с `UserId` и как проверен именно каскад PostgreSQL.

API, авторизация, идемпотентность запросов, очистка при снятии с публикации и фильтрация скрытых рецептов относятся к FAV-01. В этой задаче не меняй методы `Recipe`, не добавляй контроллеры, сервисы или новые пакеты.
