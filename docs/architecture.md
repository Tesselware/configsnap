# Архитектура ConfigSnap 0.2.0

## Слои

- ConfigSnap.Core содержит доменные модели, SQLite persistence, scanner и SnapshotManager
- ConfigSnap.Desktop содержит WPF shell, MVVM, dialogs, themes and pages
- ConfigSnap.Core.Tests содержит unit и integration tests
- scripts и installer содержат reproducible release tooling

## Persistence

База находится в %LOCALAPPDATA%\Tesselware\ConfigSnap\configsnap.db.

Таблицы:

- profiles для известных и пользовательских профилей
- path_rules для путей
- snapshots для архивов и manifest metadata
- jobs для scan, snapshot и restore history
- settings для retention и safety defaults

## Snapshot flow

1. Пользователь выбирает профиль и задает label.
2. SnapshotManager создает рабочую папку внутри собственного storage root.
3. Каждое правило пути проверяется на существование и выход за storage root.
4. Файлы копируются в staging с ограничением 1 500 файлов и 200 МБ на путь.
5. Для каждого файла вычисляется SHA-256.
6. Создается manifest.json.
7. Staging архивируется в ZIP.
8. Metadata записывается в SQLite.
9. Временная папка удаляется.

Reparse points пропускаются. Ошибка одной папки превращается в warning, если архив в остальном можно создать.

## Restore flow

1. SnapshotManager читает manifest из ZIP.
2. Preview сравнивает SHA-256 архивных файлов с текущими целями.
3. UI показывает create, overwrite, unchanged и conflict counts.
4. Конфликтующие пути блокируют действие.
5. После подтверждения создается safety snapshot текущего профиля.
6. Архив извлекается во временную папку.
7. Каждый файл копируется во временный файл рядом с целью.
8. File.Replace используется при возможности. Затем применяется fallback File.Move с overwrite.
9. Safety snapshot остается в истории и служит undo точкой.

## Windows API и managed API

- WPF отвечает за native window, focus, keyboard, DPI и MessageBox
- FolderBrowserDialog дает нативный выбор пользовательской папки
- Environment.GetFolderPath определяет LocalAppData
- System.IO выполняет безопасные операции с файлами
- Microsoft.Data.Sqlite хранит локальное состояние
- сеть, registry, services, COM и elevated token не используются

## Error boundaries

- ошибки SQLite показываются как блокирующее состояние запуска
- ошибки чтения профиля не ломают другие профили
- ошибки архива сохраняются в job history и status message
- restore conflicts блокируют подтверждение
- cleanup временных папок выполняется в finally
- storage path проверяется перед каждой операцией архива

## Ограничения

- планировщик и уведомления отсутствуют
- include/exclude glob пока сохраняются в профиле, но не применяются при копировании
- архивы не шифруются
- restore не закрывает приложения, которые могут удерживать файлы
- retention удаляет только обычные снимки, safety snapshots сохраняются
