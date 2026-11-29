# Ланцюжкова конфігурація

[English](../fluent-configuration.md) · [README](../../README.uk.md)

`Morph.Configure<TSource, TDestination>()` налаштовує кореневу пару за допомогою `Map`, `Ignore`, `Constant`, `When` і `ConstructUsing`. Цільові селектори мають прямо вказувати публічний член. Вихідні вирази можуть обчислювати значення, але прямий доступ до члена з `MorphIgnore` відхиляється. `Build` фіксує набір правил. Делегати й фабрики працюють як довірений код застосунку.
