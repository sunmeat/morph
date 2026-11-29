# Початок роботи

[English](../getting-started.md) · [README](../../README.uk.md)

Установіть Morph із [локального джерела](publishing.md). Імпортуйте `Sunmeat.Morph` і викличте `Morph.Map<Destination>(source)`, щоб зіставити публічні члени. У [README](../../README.uk.md) є приклади незмінних DTO, клонування, обмежених оновлень і перегляду планів.

Команда `dotnet run --project samples/Morph.Playground` запускає консольні приклади. Виберіть сценарій або введіть власний JSON чи числовий рядок. Команда `dotnet run --project samples/Morph.Playground -- --examples reports --uk` записує зразки результатів із вигаданими даними.

Проєкт `samples/Morph.Web` показує маппінг DTO в ASP.NET Core і відхиляє поля PATCH поза явним списком дозволів. Запустіть `dotnet run --project samples/Morph.Web -- --urls http://localhost:5094` та перевірте `GET /profile` або `PATCH /profile/preview`. Для кожного запиту PATCH створюється окремий зразок об’єкта.

[Правила API](object-mapping.md) · [Захищені оновлення](partial-updates.md) · [Звіти](html-reports.md)
