# ConfigSnap 0.1.0
[Product page](https://tesselware.github.io/site/apps/configsnap/) · [Latest release](https://github.com/Tesselware/configsnap/releases/latest) · [Actions](https://github.com/Tesselware/configsnap/actions)


ConfigSnap, локальный менеджер резервных копий настроек программ от Tesselware Labs. Релиз 0.1.0 выполняет безопасную проверку известных конфигурационных папок в режиме только чтения.

Tesselware это временный бренд студии. Фраза бренда звучит так: "Open-source tools for a calmer Windows".

## Что входит в релиз

- нативное WPF-приложение на .NET 8
- Fluent-направление Windows 11
- русский интерфейс
- светлая и темная тема
- каталог пяти известных программ
- раскрытие %APPDATA% и %LOCALAPPDATA%
- read-only сканирование путей
- подсчет файлов и размера
- лимит сканирования на путь
- состояния загрузки, ошибок и отсутствующих папок
- список операций текущего сеанса
- клавиатурные сокращения
- xUnit-тесты core-слоя
- portable ZIP и исходник Inno Setup

Архивы, расписания и восстановление в 0.1.0 не включены. Экран "Снимки" показывает эту границу явно.

## Требования

- Windows 11
- .NET 8 Desktop Runtime для portable-сборки
- права обычного пользователя
- доступ к локальным папкам, которые пользователь хочет проверить

Приложение не требует прав администратора и не делает сетевых запросов.

## Запуск из исходников

~~~powershell
dotnet restore .\ConfigSnap.sln
dotnet build .\ConfigSnap.sln --configuration Release
dotnet run --project .\src\ConfigSnap.Desktop\ConfigSnap.Desktop.csproj --configuration Release
~~~

## Тесты

~~~powershell
dotnet test .\tests\ConfigSnap.Core.Tests\ConfigSnap.Core.Tests.csproj --configuration Release
~~~

## Публикация и упаковка

~~~powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\package.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1
~~~

Portable ZIP появится в release\Tesselware-ConfigSnap-0.1.0-win-x64.zip.

Если Inno Setup 6 доступен через iscc, скрипт также создает установщик в release\installer. Подробности находятся в installer\README.md.

## Использование

1. Откройте "Обзор".
2. Нажмите "Проверить конфигурации" или Ctrl+R.
3. Перейдите в "Программы", чтобы посмотреть найденные пути.
4. Откройте "Задачи", чтобы увидеть результат операции.
5. Переключите тему в "Настройки".

Проверка перечисляет файлы, но не копирует, не удаляет и не перезаписывает их.

## Структура

~~~text
12-configsnap/
├─ src/
│  ├─ ConfigSnap.Core/
│  └─ ConfigSnap.Desktop/
├─ tests/
│  └─ ConfigSnap.Core.Tests/
├─ docs/
│  ├─ architecture.md
│  ├─ ux-ui.md
│  ├─ threat-model.md
│  └─ visual-qa.md
├─ scripts/
├─ installer/
├─ release/
├─ .github/workflows/
├─ ConfigSnap.sln
├─ Directory.Build.props
├─ LICENSE
├─ PRIVACY.md
└─ ROADMAP.md
~~~

## Документы

- docs/architecture.md описывает слои, данные и системные API
- docs/ux-ui.md описывает Fluent UI, состояния, темы и клавиатуру
- docs/threat-model.md фиксирует безопасные границы MVP
- docs/visual-qa.md содержит фактический runtime smoke-check
- installer/README.md описывает portable и installer-сценарии
- PRIVACY.md содержит privacy note
- LICENSE содержит MIT License

## Ограничения

Результаты проверки живут в памяти до закрытия приложения. Каталог программ статический и хранится рядом с приложением. ConfigSnap 0.1.0 не создает каталог хранения и не обращается к сети.

