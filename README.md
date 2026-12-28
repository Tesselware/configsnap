<p align="center">
  <img src="https://raw.githubusercontent.com/Tesselware/.github/main/assets/tesselware-mark.svg" width="72" alt="Tesselware" />
</p>
# ConfigSnap 0.2.0

[Product page](https://tesselware.github.io/site/apps/configsnap/) · [Latest release](https://github.com/Tesselware/configsnap/releases/latest) · [Actions](https://github.com/Tesselware/configsnap/actions)

ConfigSnap, локальный менеджер резервных копий настроек программ от Tesselware Labs. Версия 0.2.0 хранит профили и историю в SQLite, создает ZIP-снимки и восстанавливает файлы через preview с safety snapshot.

Фраза Tesselware Labs звучит так: "Open-source tools for a calmer Windows".

## Что входит в релиз

- нативное WPF-приложение на .NET 8
- Fluent UI для Windows 11
- русский интерфейс, светлая и темная тема
- каталог известных программ и пользовательские профили
- нативный выбор папки Windows
- SQLite persistence в %LOCALAPPDATA%\Tesselware\ConfigSnap
- история снимков и фоновых задач
- ZIP-архивы с manifest и SHA-256
- ограничения размера и количества файлов
- preview восстановления
- safety snapshot перед восстановлением
- атомарная замена файлов и undo через safety snapshot
- подтверждение удаления архивов
- retention для обычных снимков
- xUnit unit и integration tests
- portable ZIP и исходник Inno Setup

## Границы записи

ConfigSnap записывает только базу, архивы и временные файлы в собственное локальное хранилище. Исходные конфигурационные файлы не меняются при создании снимка.

Восстановление требует preview и подтверждения. Перед восстановлением по умолчанию создается safety snapshot. Пути внутри хранилища ConfigSnap и конфликтующие цели блокируются.

## Требования

- Windows 11
- .NET 8 Desktop Runtime для framework-dependent portable сборки
- права обычного пользователя
- доступ к папкам, которые пользователь добавляет в профиль

Приложение не требует администратора и не делает сетевых запросов.

## Запуск из исходников

~~~powershell
dotnet restore .\ConfigSnap.sln
dotnet build .\ConfigSnap.sln --configuration Release
dotnet run --project .\src\ConfigSnap.Desktop\ConfigSnap.Desktop.csproj --configuration Release
~~~

## Тесты

~~~powershell
dotnet test .\ConfigSnap.sln --configuration Release
~~~

## Публикация и упаковка

~~~powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\package.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1
~~~

Portable ZIP появится в release\Tesselware-ConfigSnap-0.2.0-win-x64.zip.

## Основные сценарии

1. Откройте "Программы" и добавьте профиль через "Добавить профиль".
2. Запустите проверку Ctrl+R.
3. Нажмите "Создать снимок" и подтвердите название.
4. Откройте "Снимки", выберите "Восстановить" и изучите preview.
5. Подтвердите восстановление с safety snapshot.
6. Для undo откройте созданный safety snapshot и восстановите его.
7. Настройте retention и safety snapshot в "Настройки".

## Документы

- docs/architecture.md описывает слои, SQLite, snapshots и restore flow
- docs/ux-ui.md описывает Fluent UI, диалоги и состояния
- docs/threat-model.md фиксирует границы записи и восстановления
- docs/visual-qa.md содержит runtime smoke-check и ограничения DPI
- installer/README.md описывает portable и installer-сценарии
- PRIVACY.md содержит privacy note
- RELEASE_NOTES_0.2.0.md перечисляет изменения релиза
- LICENSE содержит MIT License

## Ограничения

Планировщик Windows, облачные хранилища, шифрование архивов и английская локализация пока не включены. Снимки ограничены 1 500 файлами и 200 МБ на каждое правило пути.
