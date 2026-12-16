![Логотип Sunmeat.Morph](https://raw.githubusercontent.com/sunmeat/morph/main/docs/morph.png)

# Sunmeat.Morph

**Change the shape. Keep the essence.**

**Transform anything. Configure only what matters.**

Morph зіставляє публічні моделі .NET, перетворює типи, клонує підтримувані графи й застосовує захищені оновлення.

[![NuGet](https://img.shields.io/nuget/v/Sunmeat.Morph?label=NuGet)](https://www.nuget.org/packages/Sunmeat.Morph)
[![CI](https://github.com/sunmeat/morph/actions/workflows/ci.yml/badge.svg)](https://github.com/sunmeat/morph/actions/workflows/ci.yml)
[![MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/sunmeat/morph/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8%20%7C%209%20%7C%2010%20%7C%2011-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Підтримати розробку](https://img.shields.io/badge/Support_development-EA4AAA?logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)

[English](https://github.com/sunmeat/morph/blob/main/README.md)

## Встановлення

Поточна опублікована версія — **1.0.0**. Пакет доступний на NuGet; також можна зібрати й установити його локально. [Пакування й публікація](https://github.com/sunmeat/morph/blob/main/docs/uk/publishing.md)

Встановіть цю версію через .NET CLI:

```shell
dotnet add package Sunmeat.Morph --version 1.0.0
```

Morph орієнтовано на .NET 8, 9, 10 і 11. Матриця CI показує перевірені поєднання .NET та ОС. [Сумісність](https://github.com/sunmeat/morph/blob/main/docs/uk/compatibility.md)

## Швидкий старт

### Маппінг незмінного DTO

```csharp
using Sunmeat.Morph;

var source = new { Id = 12, Name = "Example", Address = new { City = "Kyiv" } };
var dto = Morph.Map<MemberView>(source);
Console.WriteLine(dto.AddressCity);

record MemberView(int Id, string Name, string AddressCity);
```

### Клонування публічного графа

```csharp
using Sunmeat.Morph;

var original = new Project { Tags = ["draft"] };
var copy = Morph.DeepClone(original);
copy.Tags.Add("reviewed");
Console.WriteLine(original.Tags.Count);

sealed class Project
{
    public List<string> Tags { get; set; } = [];
}
```

### Оновлення лише дозволених полів

```csharp
using Sunmeat.Morph;

var member = new Member { Name = "Before" };
Morph.Update(member, new { Name = "After", IsAdmin = true },
    options => options.Allow(x => x.Name));

Console.WriteLine(member.Name);

sealed class Member
{
    public string Name { get; set; } = "";
    public bool IsAdmin { get; set; }
}
```

### Перегляд плану

```csharp
using Sunmeat.Morph;

var plan = Morph.GetPlan<Source, Destination>();
plan.ThrowIfInvalid();
Console.WriteLine(plan.ToText());

record Source(int Id, string Name);
record Destination(long Id, string Name);
```

## Підтримувані операції

| Операція | Можливості |
| --- | --- |
| Маппінг об’єктів | Публічні поля й властивості, вкладені об’єкти, конструктори, записи, init-only та required |
| Колекції й дані | Масиви, списки, словники, поширені незмінні контейнери, JSON, шляхи з крапками й потоки елементів |
| Перетворення й налаштування | Перевірені числові перетворення, культура, конвертори, іменування й умови для полів |
| Оновлення об’єктів | Глибоке й поверхове клонування, копіювання, об’єднання за ключем та оновлення за allowlist із явним null |
| Діагностика | Структурні плани, результати перевірки та подання в тексті, JSON, Markdown і HTML |

## Документація та приклади

[Початок роботи](https://github.com/sunmeat/morph/blob/main/docs/uk/getting-started.md) · [Конструктори](https://github.com/sunmeat/morph/blob/main/docs/uk/constructors.md) · [Клонування](https://github.com/sunmeat/morph/blob/main/docs/uk/deep-cloning.md) · [Захищені оновлення](https://github.com/sunmeat/morph/blob/main/docs/uk/partial-updates.md) · [Безпека](https://github.com/sunmeat/morph/blob/main/docs/uk/security.md) · [Вимірювання](https://github.com/sunmeat/morph/blob/main/docs/uk/benchmarks.md)

## Екосистема Sunmeat

Незалежні бібліотеки .NET зі спільною філософією: простий API, модульність і відкритий код.

| Бібліотека | Призначення | NuGet / Статус |
| --- | --- | --- |
| [Sunmeat.Prism](https://github.com/sunmeat/prism) | Серіалізація та перетворення форматів | [NuGet](https://www.nuget.org/packages/Sunmeat.Prism) |
| [Sunmeat.Pulse](https://github.com/sunmeat/pulse) | Структуроване логування | [NuGet](https://www.nuget.org/packages/Sunmeat.Pulse) |
| [Sunmeat.Nexus](https://github.com/sunmeat/nexus) | HTTP-запити та взаємодія з API | [NuGet](https://www.nuget.org/packages/Sunmeat.Nexus) |
| [Sunmeat.Lens](https://github.com/sunmeat/lens) | Аналіз коду та візуалізація архітектури | [NuGet](https://www.nuget.org/packages/Sunmeat.Lens) · [Roslyn](https://www.nuget.org/packages/Sunmeat.Lens.Roslyn) · [Raster](https://www.nuget.org/packages/Sunmeat.Lens.Raster) |
| [Sunmeat.Guard](https://github.com/sunmeat/guard) | Валідація та перевірка аргументів | [NuGet](https://www.nuget.org/packages/Sunmeat.Guard) |
| [Sunmeat.Diff](https://github.com/sunmeat/diff) | Порівняння даних і патчі | [NuGet](https://www.nuget.org/packages/Sunmeat.Diff) |
| [Sunmeat.Morph](https://github.com/sunmeat/morph) **(цей проєкт)** | Зіставлення та перетворення об’єктів | [NuGet](https://www.nuget.org/packages/Sunmeat.Morph) |
| [Sunmeat.Forge](https://github.com/sunmeat/forge) | Синтетичні та тестові дані | [NuGet](https://www.nuget.org/packages/Sunmeat.Forge) |
| [Sunmeat.Signal](https://github.com/sunmeat/signal) | Багатоканальні сповіщення | [NuGet](https://www.nuget.org/packages/Sunmeat.Signal) · [Extensions.DependencyInjection](https://www.nuget.org/packages/Sunmeat.Signal.Extensions.DependencyInjection) |
| [Sunmeat.Vault](https://github.com/sunmeat/vault) | Криптографія та зберігання секретів | [NuGet](https://www.nuget.org/packages/Sunmeat.Vault) |
| [Sunmeat.Portal](https://github.com/sunmeat/portal) | Файлові системи, сховища та резервні копії | [NuGet](https://www.nuget.org/packages/Sunmeat.Portal/) |
| [Sunmeat.Scribe](https://github.com/sunmeat/scribe) | Створення та обробка документів | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Scribe/1.0.0) |
| [Sunmeat.Flux](https://github.com/sunmeat/flux) | Внутрішньопроцесний Mediator, CQRS та Event Bus | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Flux/) |
| [Sunmeat.Synapse](https://github.com/sunmeat/synapse) | Єдиний API для хмарних і локальних ШІ-моделей, маршрутизація та контроль витрат | [NuGet 1.0.0](https://www.nuget.org/packages/Sunmeat.Synapse/) |

[Усі опубліковані пакети](https://www.nuget.org/profiles/sunmeat) · [Сайт екосистеми](https://sunmeat.dev/dotnet)


---

## ❤️ Підтримайте проєкт

Sunmeat.Morph — безкоштовне програмне забезпечення
з відкритим вихідним кодом, яке створює та підтримує
незалежний розробник.

Якщо Morph заощаджує ваш час, допомагає позбутися
повторюваного коду або стає корисною частиною ваших
проєктів, ви можете підтримати його подальший розвиток.

Створення та підтримка безкоштовних інструментів
для розробників потребують часу, зусиль і ресурсів.

Ваша підтримка допомагає фінансувати:

- Нові можливості зіставлення та перетворення об’єктів.
- Покращення продуктивності й оптимізацію.
- Генератори вихідного коду та сумісність із Native AOT.
- Документацію, приклади й автоматизовані тести.
- Довгострокову підтримку та сумісність.
- Інструменти розробки, інфраструктуру та підписки
  на сервіси штучного інтелекту.
- Нові відкриті .NET-бібліотеки для спільноти.

Кожен внесок, незалежно від його розміру, має значення.

Навіть невеликий донат може допомогти перетворити
наступну ідею на ще один безкоштовний інструмент
для розробників.

[![Підтримати розробку](https://img.shields.io/badge/Support_development-EA4AAA?style=for-the-badge&logo=githubsponsors&logoColor=white)](https://sunmeat.dev/support)
[![Patreon](https://img.shields.io/badge/Patreon-000000?style=for-the-badge&logo=patreon&logoColor=white)](https://www.patreon.com/sunmeat)
[![Monobank](https://img.shields.io/badge/Monobank-181717?style=for-the-badge&logoColor=white)](https://send.monobank.ua/2YRyvEGWAn)
[![Зірка на GitHub](https://img.shields.io/badge/Star_on_GitHub-181717?style=for-the-badge&logo=github&logoColor=white)](https://github.com/sunmeat/morph)
[![Сайт розробника](https://img.shields.io/badge/sunmeat.dev-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://sunmeat.dev/)


Фінансова підтримка є цілком добровільною.
Усі можливості бібліотеки залишаються безкоштовними
та відкритими.

Ви також можете підтримати проєкт, поставивши зірочку
на GitHub, повідомивши про помилки, долучившись до
розробки або розповівши про Morph іншим розробникам.


---

**Створено з допитливістю. Відкрито для спільноти.**

Copyright © 2026 Oleksandr Zahoruiko · [sunmeat.dev](https://sunmeat.dev/)
