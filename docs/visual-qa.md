# Visual QA ConfigSnap 0.2.0

Проверка выполнена на Windows 11 в локальной среде проекта A:\20ads\12-configsnap.

## Команды перед smoke-check

~~~powershell
dotnet build .\ConfigSnap.sln --configuration Release
dotnet test .\tests\ConfigSnap.Core.Tests\ConfigSnap.Core.Tests.csproj --configuration Release
powershell -ExecutionPolicy Bypass -File .\scripts\package.ps1
~~~

Запускался portable exe из:

~~~text
release\portable\Tesselware-ConfigSnap-0.2.0-win-x64\ConfigSnap.exe
~~~

## Проверенные состояния

### Запуск и базовая компоновка

- окно открывается с заголовком ConfigSnap · Tesselware Labs
- в rail видны пять разделов
- версия v0.2.0 отображается в footer
- каталог из пяти профилей загружается без пустого экрана
- основной CTA доступен после загрузки каталога
- пустое состояние "Снимки" объясняет границу MVP
- detail state "Задачи" показывает пустой список до первого запуска

### Темная тема

- стартовое окно открывается в темной теме
- заголовки, вторичный текст и статусы различимы
- активный пункт rail виден на темном фоне
- длинные пути в списках обрезаются по ширине
- ScrollViewer доступен на страницах с длинным содержимым

### Светлая тема

- в "Настройки" фокус клавиатурой доходит до checkbox "Темная тема"
- Space переключает тему без перезапуска и без исключения
- после смены темы навигация и содержимое остаются доступны
- dynamic resource dictionary применяется в открытом окне

### Read-only действие

- Ctrl+R запускает проверку
- состояние операции меняется на завершенное
- сканирование обнаружило 4 из 5 профилей на машине проверки
- найденные профили показывают путь, число файлов и объем
- отсутствующий PowerToys показывает "Папка не найдена"
- сводка показывает 316 файлов и 219,1 МБ
- текст явно сообщает, что файлы не изменялись

### Навигация

С клавиатурными цифрами проверены переходы в "Обзор", "Программы", "Снимки", "Задачи" и "Настройки". После Ctrl+R раздел "Задачи" показал операцию "Проверка конфигураций" со статусом "Готово".

### Клавиатурный фокус

- Tab проходит по rail, кнопке проверки и элементам страницы
- фокус доходит до checkbox темы
- Space меняет состояние checkbox
- Ctrl+R запускает read-only проверку

## Масштабирование

В среде проверки AppliedDPI=96, что соответствует 100% Windows scaling. На этом масштабе окно проверено визуально и через accessibility tree.

125% и 200% Windows scaling не переключались глобально. Изменение системного масштаба потребовало бы вмешательства в настройки сеанса и не дает изолированного per-app отката в этом окружении. Для этих режимов выполнена статическая проверка разметки по ограничениям окна MinWidth=980, MinHeight=640, наличию ScrollViewer и обрезанию длинных путей.

Полная визуальная проверка именно при 125% и 200% остается ограничением текущего окружения. Перед внешним релизом стоит повторить ее на Windows-машине с физическим scaling 125% и 200%.

В компьютерном helper при переключении между несколькими открытыми Windows-приложениями отдельные screenshot-вызовы иногда возвращали соседнее окно. Состояния ConfigSnap подтверждались accessibility tree и focused native window. Один прямой screenshot ConfigSnap также проверен на странице "Задачи".

## Исправления, найденные во время QA

- добавлены конструкторы InitializeComponent для всех XAML pages, чтобы содержимое не оставалось пустым
- исправлена загрузка pack URI для тем
- кнопка проверки теперь активируется после загрузки каталога
- добавлена корректная скрытая пустая state для списка задач после первой операции
- исправлена русская формулировка статуса количества проблем
- технические подписи read-only в пользовательских местах заменены на "только чтение"
- версия в интерфейсе обновлена до 0.2.0

## 0.2.0 additions checked

- release 0.2.0 builds with SQLite dependency restored from NuGet
- local database is created at LocalAppData on first launch
- dashboard exposes "Создать снимок"
- Programs exposes "Добавить профиль" and per-profile "Снимок" actions
- Settings exposes safety snapshot default and retention count
- core integration tests cover create, preview, restore, undo and database round-trip

The shared desktop screenshot helper can foreground a neighboring app. Runtime state was therefore checked with the process window title, native window screenshots when focused and the integration tests.
