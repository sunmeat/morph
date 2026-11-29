# Збирання, встановлення й публікація в NuGet

[English](../publishing.md) · [README](../../README.uk.md)

Пакований проєкт `src/Sunmeat.Morph/Sunmeat.Morph.csproj` задає ідентифікатор і опис пакета та вмикає XML-документацію. MSBuild імпортує `Directory.Build.props` із цільовими платформами та `Directory.Build.targets` з метаданими й файлами пакета. Версію, примітки до випуску, автора й адреси змінюйте в `Directory.Build.targets`.

З кореня репозиторію виконайте перевірки випуску.

```shell
dotnet restore
dotnet format --verify-no-changes --no-restore
dotnet build -c Release
dotnet test -c Release
dotnet pack -c Release -o artifacts
bash scripts/check-readme.sh
bash scripts/check-package.sh artifacts
```

У Windows запустіть `./scripts/check-readme.ps1` і `./scripts/check-package.ps1 artifacts`. Щоб зібрати лише основний пакет, виконайте таку команду.

```shell
dotnet pack src/Sunmeat.Morph/Sunmeat.Morph.csproj -c Release -o artifacts
```

Файли з’являться в `artifacts/Sunmeat.Morph.1.0.0.nupkg` та `artifacts/Sunmeat.Morph.1.0.0.snupkg`. Для локального встановлення в окремому проєкті виконайте `dotnet add package Sunmeat.Morph --version 1.0.0 --source /absolute/path/to/morph/artifacts`.

Після погодження налаштуйте політику довіреної публікації на NuGet.org для `sunmeat/morph`, `publish.yml` і середовища `nuget`. Для першого випуску дозвольте створення ідентифікатора пакета. У змінній `NUGET_USER` задайте ім’я користувача NuGet.org. Запустіть **Publish NuGet** з гілки `main` і введіть `Sunmeat.Morph`. Після індексації перевірте файли пакета й відображення README. [Довірена публікація](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing)

Автоматична перевірка README охоплює Markdown, посилання та запуск прикладів. Для офіційного перегляду відображення на NuGet.org потрібен доступ до порталу завантаження пакетів. Скористайтеся ним під час підготовки погодженого випуску.
