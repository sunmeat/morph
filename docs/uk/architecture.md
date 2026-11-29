# Архітектура

[English](../architecture.md) · [README](../../README.uk.md)

Слабкі кеші типів зберігають публічні контракти, а повторно використовуваний маппер — незмінні плани. Рефлексія та скомпільовані делегати виконують той самий план. Колекції й перетворення використовують примітиви .NET. Стан запуску відстежує посилання й бюджети. Ядро не має сторонніх залежностей часу виконання. [Подальша робота](roadmap.md)

## Порівняння бібліотек і ліцензій

| Бібліотека | Розглянутий підхід | Ліцензія розглянутої версії |
| --- | --- | --- |
| AutoMapper 17.0.0 | Профілі маппінгу, плани виконання і проєкція запитів | [RPL-1.5 або окрема ліцензійна угода](https://github.com/LuckyPennySoftware/AutoMapper/blob/main/LICENSE.md) |
| Mapster 10.0.14 | Маппінг за домовленістю під час виконання, налаштування та інструменти генерації коду | [MIT](https://github.com/MapsterMapper/Mapster/blob/master/LICENSE) |
| Mapperly 4.3.1 | Реалізація маппера під час компіляції з анотованих часткових методів | [Apache-2.0](https://github.com/riok/mapperly/blob/main/LICENSE) |
| AgileMapper 1.8.1 | Маппінг за домовленістю під час виконання з багаторазовим використанням правил | [MIT](https://github.com/agileobjects/AgileMapper/blob/master/LICENCE.md) |
| ExpressMapper 1.9.1 | Маппінг за домовленістю з реєстрацією пар типів і LINQ-проєкцією | [Apache-2.0](https://github.com/fluentsprings/ExpressMapper/blob/master/LICENSE) |
| FastDeepCloner 1.3.6 | Глибоке клонування за допомогою рефлексії | [MIT](https://github.com/AlenToma/FastDeepCloner/blob/master/LICENSE) |
| DeepCloner 0.10.4 | Глибоке й поверхневе клонування зі скомпільованими операціями або рефлексією | [MIT](https://github.com/force-net/DeepCloner/blob/develop/LICENSE) |

Проєкт бенчмарків фіксує версії Mapster, Mapperly, AgileMapper і DeepCloner. AutoMapper 17.0.0 розглянуто за умовами його опублікованої ліцензії і виключено з вимірювань. Ядро має власну реалізацію маппінгу й клонування. [Результати вимірювань](benchmarks.md)
