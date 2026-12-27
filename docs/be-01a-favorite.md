# BE-01a. Избранное в домене

Задача для младшего разработчика в рамках [BE-01](implementation-plan.md#этап-2-backend-домен-база-данных-и-общие-сервисы). Ориентир — 2–3 часа с тестами при установленном .NET 10 SDK.

Борис хочет сохранить опубликованный рецепт Анны. Заведи класс `Favorite`, который проверяет, можно ли создать такую запись. Если Анна потом изменит рецепт, Борис должен увидеть его актуальную версию. Поэтому в избранном достаточно хранить идентификаторы и время добавления.

## С чего начать

1. Начни с версии проекта, в которой есть [Recipe.cs](../backend/src/CookApp.Domain/Entities/Recipe.cs) и [RecipeTests.cs](../backend/tests/CookApp.UnitTests/RecipeTests.cs). Все команды ниже запускай из корня репозитория.
2. Установи .NET 10 SDK. Проверь окружение и убедись, что исходные тесты проходят.

   ```powershell
   dotnet --version
   dotnet restore backend/CookApp.slnx
   dotnet test backend/tests/CookApp.UnitTests --no-restore
   ```

3. Прочитай [правила избранного в README](../README.md#66-личная-кулинарная-книга-и-избранное), [AC-04-02–04](acceptance-criteria.md#4-публикация-и-избранное) и [AC-09-02](acceptance-criteria.md#9-администрирование). Посмотри, как устроены `Recipe.AuthorId`, `Recipe.IsPubliclyVisible` и [Guard.Id](../backend/src/CookApp.Domain/Guard.cs).

## Что написать

Добавь два файла. Проекты уже связаны, новые пакеты не нужны. Для класса `Favorite`, его конструктора и каждого свойства напиши XML-комментарии `/// <summary>…</summary>` на русском языке по примеру [Recipe.cs](../backend/src/CookApp.Domain/Entities/Recipe.cs).

| Файл | Содержимое |
|---|---|
| `backend/src/CookApp.Domain/Entities/Favorite.cs` | `namespace CookApp.Domain.Entities;`, класс `public sealed class Favorite` |
| `backend/tests/CookApp.UnitTests/FavoriteTests.cs` | `namespace CookApp.UnitTests;`, модульные тесты xUnit, импорт `using CookApp.Domain.Entities;` |

Единственный публичный конструктор — `public Favorite(Guid userId, Recipe recipe, DateTimeOffset createdAt)`. Принимай объект рецепта, чтобы проверить автора и текущую видимость. Отдельный конструктор с двумя идентификаторами позволил бы обойти эти проверки.

| Свойство | Тип | Откуда взять |
|---|---|---|
| `UserId` | `Guid` | Пользователь, который нажал «В избранное». В будущем его определит сервер по сессии |
| `RecipeId` | `Guid` | `recipe.Id` |
| `CreatedAt` | `DateTimeOffset` | Аргумент `createdAt`, приведённый к UTC через `ToUniversalTime()` |

Дай свойствам публичное чтение и закрой запись извне. Пара `(UserId, RecipeId)` станет ключом в БД. Отдельный `Id`, копия рецепта, порции, отметки «Есть дома» и цена здесь лишние.

## Как проверить

Подготовка данных для одного теста. Каждый тест начинает со свежего рецепта.

```csharp
var annaId = Guid.NewGuid();
var borisId = Guid.NewGuid();
var rice = Product.CreateApproved("Рис", BaseUnit.Gram);
var recipe = new Recipe(annaId, "Гарнир", 4, [(rice, 400m)], ["Отварить рис"]);
var addedAt = new DateTimeOffset(2026, 10, 1, 12, 0, 0, TimeSpan.FromHours(3));
```

Для каждой строки таблицы напиши тест с `[Fact]`. Проверяй результат через `Assert.Equal`, а ошибки через `Assert.Throws<T>`. Достаточно проверить тип исключения, текст сообщения может меняться.

| Подготовка и действие | Ожидаемый результат |
|---|---|
| Вызвать `recipe.Publish()`, добавить от имени Бориса | `UserId == borisId`, `RecipeId == recipe.Id`, время 09:00 UTC того же дня. Отдельно проверь `CreatedAt.Offset == TimeSpan.Zero`, так как сравнение `DateTimeOffset` учитывает момент времени |
| Опубликовать, добавить от имени Анны | `InvalidOperationException` — собственный рецепт |
| Борис добавляет новый личный рецепт | `InvalidOperationException` |
| Вызвать `Publish()`, затем `Hide()`, добавить от имени Бориса | `InvalidOperationException`. У скрытого рецепта `Visibility` по-прежнему `Public`, поэтому используй готовое свойство `IsPubliclyVisible` |
| Вызвать `Publish()`, `Hide()`, `Restore()`, добавить от имени Бориса | Запись создаётся |
| Вызвать `Publish()`, затем `Unpublish()`, добавить от имени Бориса | `InvalidOperationException` |
| Передать `Guid.Empty` вместо идентификатора Бориса для опубликованного рецепта | `ArgumentException` от `Guard.Id(userId)` |
| Передать `null!` вместо рецепта при корректном `borisId` | `ArgumentNullException` от `ArgumentNullException.ThrowIfNull(recipe)` |

Конструктор ничего не меняет в рецепте. Не дублируй проверку статусов и не вызывай `Publish()` из `Favorite`.

## Где заканчивается задача

В BE-02 появится уникальный ключ в PostgreSQL. В FAV-01 появятся API, авторизация, повторные запросы без дублей и работа с уже сохранёнными записями. При снятии с публикации или удалении рецепта запись удаляется. При скрытии модератором запись сохраняется и временно не показывается. Проверять это в конструкторе или хранить общий список в памяти не нужно.

## Перед ревью

```powershell
dotnet test backend/tests/CookApp.UnitTests --filter FullyQualifiedName~FavoriteTests
dotnet format backend/CookApp.slnx --verify-no-changes --no-restore
dotnet build backend/CookApp.slnx -c Release --no-restore -warnaserror
dotnet test backend/tests/CookApp.UnitTests -c Release --no-build
```

Если в Windows `dotnet test` прерывается до старта тестов с `Win32Exception (5)` в `testhost`, собери проект и запусти xUnit напрямую. Для первой проверки до создания `FavoriteTests` пропусти строку с `-class`.

```powershell
dotnet build backend/tests/CookApp.UnitTests -c Release --no-restore -warnaserror
dotnet backend/tests/CookApp.UnitTests/bin/Release/net10.0/CookApp.UnitTests.dll -class CookApp.UnitTests.FavoriteTests
dotnet backend/tests/CookApp.UnitTests/bin/Release/net10.0/CookApp.UnitTests.dll
```

Задача готова к ревью, когда все восемь сценариев покрыты, сборка, форматирование и тесты проходят и в изменениях только два новых файла. В описании работы укажи результаты проверок и объясни, почему для добавления в избранное одной проверки `Visibility` недостаточно. Docker, PostgreSQL, запуск API и веб-клиента для этой задачи не требуются.
