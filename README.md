# ВышBuild — проверка сдач «на сборку»

> Домашнее задание №3 по КПО: синхронное межсервисное взаимодействие. «Если зелёное — можно спать».

Студент загружает архив с домашкой → система сохраняет файл → сразу проверяет, похож ли он на собираемый C#-проект → записывает отчёт. Преподаватель смотрит сводку по заданию: у кого билд зелёный, у кого красный и почему.

## Запуск

Нужен Docker.

```bash
docker compose up --build
```

| Что | Адрес |
|---|---|
| Swagger (все API) | http://localhost:8080/swagger |
| Сводка по заданию hw1 в браузере | http://localhost:8080/assignments/hw1/reports/view |

Наружу открыт только Gateway (порт 8080). Store и Analyze доступны лишь внутри сети compose. Данные лежат в docker-томах `store-data` и `analyze-data` и переживают перезапуск. Полная очистка: `docker compose down -v`.

Демо-файлы для сдачи — в папке [`demo/`](demo): рабочий проект, архив без `Program.cs`, архив из одного README, PDF и пустой файл. Postman-коллекция: [`VyshBuild.postman_collection.json`](VyshBuild.postman_collection.json).

Тесты (12 штук, xUnit): `dotnet test`.

## Архитектура

```
             Клиент (Postman / Swagger / браузер)
                          │  :8080
                          ▼
                    ┌───────────┐
                    │  Gateway  │  маршрутизация, оркестрация, склейка сводки, HTML
                    └───┬───┬───┘
          POST/GET      │   │      POST/GET
        ┌───────────────┘   └───────────────┐
        ▼                                   ▼
  ┌───────────┐   GET /submissions/{id}/file ┌───────────┐
  │   Store   │ ◄──────────────────────────── │  Analyze  │
  └─────┬─────┘                               └─────┬─────┘
 submissions.json + files/                    reports.json
   (том store-data)                          (том analyze-data)
```

Три отдельных ASP.NET Core проекта, три контейнера, общение только по HTTP/JSON. Общего кода и общей базы нет.

### Как разрезаны ответственности

| Сервис | Отвечает за | Хранит | Не знает про |
|---|---|---|---|
| **File Storing Service** (`VyshBuild.Store`) | приём и выдачу сдач и файлов | сдачи (кто, когда, задание, имя файла) в `submissions.json`, файлы в `files/{id}` | проверки и отчёты |
| **File Analysis Service** (`VyshBuild.Analyze`) | проверку «на сборку», хранение и выдачу отчётов | отчёты в `reports.json`, по одному на сдачу | студентов и задания |
| **API Gateway** (`VyshBuild.Gateway`) | единую точку входа, сценарий «сохранить → проверить», сводку по заданию, Swagger и HTML | ничего | как устроены проверки и хранение |

Каждый сервис владеет **своими** данными. Analyze не читает папку Store, а скачивает файл по HTTP. Сводку по заданию не хранит никто: Gateway собирает её на лету из двух сервисов (API Composition). Поэтому данные не дублируются и не расходятся: имя и задание сдачи знает только Store, статус проверки — только Analyze.

Внутри Store и Analyze — облегчённая луковая архитектура папками: `Domain` (модель и порты хранилищ) → `Application` (сценарии и порты к внешнему миру) → `Infrastructure` (JSON, диск, HTTP-клиенты) → `Program.cs` (endpoint'ы и DI). Зависимости направлены внутрь, но это держится на дисциплине, а не на компиляторе: слои — папки одного проекта, а не отдельные проекты.

### API

**Gateway** (для клиентов):

| Endpoint | Кто | Что делает |
|---|---|---|
| `POST /submissions` — форма `firstName`, `lastName`, `assignmentId`, `file` | студент | Store сохраняет → Analyze проверяет → `201` со сдачей и отчётом |
| `GET /assignments/{assignmentId}/reports` | преподаватель | сводка JSON: все сдачи задания со статусом и флагом `isSuccess` |
| `GET /assignments/{assignmentId}/reports/view` | преподаватель | та же сводка HTML-страницей с карточками билдов |

**Store** (внутренний):

| Endpoint | Вызывает |
|---|---|
| `POST /submissions` — форма с файлом → `201` + сдача | Gateway |
| `GET /submissions?assignmentId=hw1` → сдачи по заданию | Gateway (сводка) |
| `GET /submissions/{id}/file` → файл с оригинальным именем в `Content-Disposition` | Analyze |
| `GET /submissions/{id}` → одна сдача | — (для отладки) |

**Analyze** (внутренний):

| Endpoint | Вызывает |
|---|---|
| `POST /reports` — `{ "submissionId": "…" }` → проверить и вернуть отчёт | Gateway (сдача) |
| `GET /reports?submissionIds=a,b,c` → отчёты списком одним запросом | Gateway (сводка) |
| `GET /reports/{submissionId}` → один отчёт | — (для отладки) |

Все ошибки сервисы отдают в одном формате: `{ "error": "текст" }`.

## User flow и сценарии обмена

### Сдача работы (end-to-end)

```
1. Студент        → Gateway  POST /submissions  (имя, фамилия, задание, файл)
2. Gateway        → Store    POST /submissions  (та же форма)
   Store: проверяет поля → создаёт id (Guid) → сохраняет файл files/{id} → дописывает запись в submissions.json
   Store          → Gateway  201 { id, firstName, lastName, assignmentId, fileName, timestamp }
3. Gateway        → Analyze  POST /reports { submissionId: id }
4. Analyze        → Store    GET /submissions/{id}/file
   Store          → Analyze  200, байты + Content-Disposition: filename=hw1.zip
   Analyze: разбирает файл → прогоняет правила → сохраняет отчёт в reports.json
   Analyze        → Gateway  201 { submissionId, status, details, checkedAt, isSuccess }
5. Gateway        → Студент  201 { submission, report, warning: null }
```

Порядок в Store — сначала файл, потом запись. Если запись не удалась, на диске останется только невидимый файл. Наоборот было бы хуже: в сводке появилась бы сдача без файла.

### Сводка по заданию

```
1. Преподаватель  → Gateway  GET /assignments/hw1/reports
2. Gateway        → Store    GET /submissions?assignmentId=hw1        → сдачи задания
3. Gateway        → Analyze  GET /reports?submissionIds=a,b,c         → отчёты одним запросом (без N+1)
4. Gateway: склейка по submissionId, сортировка по фамилии
5. Gateway        → Преподаватель  { assignmentId, total, successful, warning, submissions: [...] }
```

Каждая строка сводки: студент, имя файла, время сдачи, `status`, `isSuccess`, `details`, время проверки. Повторные сдачи одного студента показываются отдельными строками, у каждой свой отчёт.

## Что происходит, если сервис недоступен

Gateway ходит в сервисы через `HttpClient` с таймаутом (Store — 10 с, Analyze — 30 с). Отказ соединения, таймаут и ответ `5xx` он считает «сервис недоступен». Ответ `4xx` значит «сервис отклонил запрос», и Gateway пересылает его клиенту как есть.

| Ситуация | Ответ клиенту | Сдача сохранена? |
|---|---|---|
| всё работает | `201` + сдача + отчёт | да |
| Store отклонил данные (например, пустая фамилия) | `400` + текст ошибки Store | нет |
| **Store недоступен** при сдаче | **`503`** `{"error":"File Storing Service is unavailable: not reachable"}` | нет — нужно сдать заново |
| **Analyze недоступен** при сдаче | **`201`** + сдача + `report: null` + `warning`: «Submission is saved, but the build check was not performed» | **да** |
| Analyze работает, но не может достучаться до Store | `201` + отчёт со статусом **`Error`** и причиной в `details` | да |
| **Store недоступен** при сводке | **`503`** с текстом | — |
| **Analyze недоступен** при сводке | `200`: все сдачи видны со статусом `Unknown` + общий `warning` | — |

Почему сдача при упавшем Analyze — успех, а не ошибка: для студента главное, что работа **принята** и время сдачи зафиксировано. Проверка просто не случилась, и в сводке такая сдача отображается как `NotChecked`.

Отчёт `Error` не затирает прошлый результат. Если сдачу уже проверяли и при перепроверке Store недоступен, старый отчёт остаётся.

Проверить вручную:

```bash
docker compose stop analyze      # сдача → 201 без отчёта, сводка → статусы Unknown
docker compose stop store        # сдача и сводка → 503
docker compose start store analyze
```

## Алгоритм «проверки на сборку»

Настоящей компиляции нет — только эвристика по структуре архива, как разрешает ТЗ. Принимается **только zip**: остальные правила проверяют структуру C#-проекта, а она бывает только у архива.

Правила выполняются по порядку и **останавливаются на первой неудаче**. Следующие правила зависят от предыдущих: заглянуть внутрь PDF нельзя, поэтому для него в отчёте одна понятная строка, а не три.

| № | Правило | Не прошло → `Failed`, например |
|---|---|---|
| 1 | `NotEmptyRule` — файл не пустой | `File is empty (0 bytes)` |
| 2 | `ZipArchiveRule` — расширение `.zip` **и** архив реально открывается | `Expected a .zip archive, got homework.pdf` / `File hw1.zip is not a valid zip archive` |
| 3 | `ProjectFileRule` — внутри есть `*.csproj` | `No project file (.csproj) found in the archive` — ловит «архив из одного README» |
| 4 | `EntryPointRule` — внутри есть `Program.cs`, имя сравнивается целиком (`MyProgram.cs` не подходит) | `No entry point (Program.cs) found in the archive` |

Регистр не важен: `LAB.CSPROJ` с Windows засчитывается. Файлы ищутся в любой папке архива. Пройденные правила тоже пишут сообщение, поэтому у зелёного билда видно, что именно нашли: `Found project file: Lab1/Lab1.csproj`.

**Статусы отчёта:**
- `Success` — все правила выполнены;
- `Failed` — студент сдал не то: пустой файл, не zip, нет проекта или точки входа;
- `Error` — проверку не удалось выполнить по вине системы (Store недоступен). Это не повод снижать оценку, сдачу нужно перепроверить.

Флаг `isSuccess` не хранится отдельно, а вычисляется как `status == Success`, поэтому противоречить статусу не может.

**Почему так.** Пустой файл, PDF вместо кода и «архив из одного README» — ровно те случаи, что описаны в ТЗ. `.csproj` и `Program.cs` — минимальные признаки того, что `dotnet build` вообще есть что собирать. Правила — классы с общим интерфейсом `IBuildRule` (стратегии, OCP), Analyze получает их списком из DI. Новая проверка — это новый класс и одна строка регистрации в `VyshBuild.Analyze/Program.cs`, а порядок регистрации задаёт порядок проверки.

## Визуализация

`GET /assignments/{assignmentId}/reports/view` — страница с карточкой билда на каждую сдачу: зелёная «собралось», красная «не собралось», жёлтая «ошибка проверки / не проверялось». В карточке — студент, файл, время сдачи и все строки отчёта. Всё, что прислал студент, экранируется, поэтому имя вида `<script>` не выполнится.

## Структура репозитория

```
VyshBuild/
├── docker-compose.yml
├── VyshBuild.postman_collection.json
├── demo/                         файлы для демо-сдач
├── VyshBuild.Store/              Domain · Application · Infrastructure · Program.cs · Dockerfile
├── VyshBuild.Analyze/            Domain (+ Rules) · Application · Infrastructure · Program.cs · Dockerfile
├── VyshBuild.Gateway/            Clients · Orchestration · Contracts · Visualization · Program.cs · Dockerfile
└── VyshBuild.Tests/              правила и сценарий проверки Analyze, сценарии Store
```

## Роль ИИ

Использовался ИИ-ассистент Claude.

- **Проектирование — вместе, решения принимал я.** Ассистент задавал вопросы по шагам (что хранит Store, какие endpoint'ы, где лежат сдачи, по каким правилам проверять, как вести себя при падении сервисов), я выбирал вариант.
- **Написано ассистентом целиком:** тесты, демо-файлы и этот README.

