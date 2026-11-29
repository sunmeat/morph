# Автономні звіти плану

[English](../html-reports.md) · [README](../../README.uk.md)

`MorphPlan.ToHtml()` і `SaveHtml(path)` створюють автономний HTML-документ. Засіб відображення екранує текст плану й не звертається до мережевих ресурсів. `SaveJson(path)` зберігає структурований план для інструментів. План описує метадані без вмісту вихідних полів.

## Знімки Playground

На знімках показано фактичний результат роботи демонстраційної програми. Запустіть `dotnet run --project samples/Morph.Playground -- --examples reports`, щоб згенерувати файли, або виберіть пункт 7 в інтерактивному меню для виведення плану.

![Маппінг об’єкта в незмінний DTO](../screenshots/object-mapping.png)

![Глибока й поверхнева копії після редагування копії адреси](../screenshots/deep-cloning.png)

![План маппінгу у виведенні Playground](../screenshots/mapping-plan.png)

![Автономний звіт про план маппінгу у форматі HTML](../screenshots/html-report.png)

![Маппінг колекції в незмінні DTO](../screenshots/collection-mapping.png)
