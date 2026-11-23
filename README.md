# FreeTeachClass

Нативное Windows-приложение — «умный» клиент Google Classroom для ученика и учителя:
загружает курсы, задания, темы и объявления через официальный Google Classroom API,
кэширует их локально и показывает в удобном интерфейсе (WinUI 3). Сейчас — MVP:
OAuth-вход, синхронизация, дашборд, список предметов и заданий с расширенными
фильтрами, просмотр задания целиком, лента объявлений курсов, автоматическое
распознавание приглашений на онлайн-уроки из объявлений («Предстоящие уроки»)
и список подтверждённых уроков («План»). AI-функции, XP и достижения
на этом этапе намеренно не реализованы.

Это не сайт и не Electron: обычный .NET/WinUI 3 процесс, запускающийся как
обычная Windows-программа (self-contained, отдельная установка .NET не нужна).

## Архитектура

Четыре слоя, зависимость всегда «внутрь», UI никогда не ходит в Google API напрямую:

```text
src/
├── FreeTeachClass.Domain          # Модели (User, Course, Assignment, CourseMaterial,
│                                  # Announcement, CourseTopic, StudentSubmissionSummary,
│                                  # UpcomingLesson) и интерфейсы: IClassroomDataSource,
│                                  # ILocalDataStore, ISecureTokenStore. Никаких зависимостей.
├── FreeTeachClass.Application     # Сервисы и сценарии: ClassroomSyncService,
│                                  # DashboardService, AuthenticationService,
│                                  # AssignmentFilterService (фильтры/сортировки заданий),
│                                  # LessonInvitationParser (распознавание приглашений
│                                  # на онлайн-уроки), UpcomingLessonMerger (дедупликация).
│                                  # Определяет контракты IGoogleAuthGateway и др.
├── FreeTeachClass.Infrastructure  # Реализации: GoogleAuthGateway (OAuth 2.0 +
│                                  # PKCE), GoogleClassroomDataSource (Classroom API:
│                                  # курсы, coursework, темы, объявления, submission states),
│                                  # GoogleClassroomMapper, JsonLocalDataStore,
│                                  # DpapiTokenStore (DPAPI Windows).
└── FreeTeachClass.App             # WinUI 3 / MVVM: страницы, ViewModel’и, DI,
                                   # навигация, тема, лог-файл, crash-лог,
                                   # локализация (Strings\ru|uk|en\Resources.resw).
tests/
├── FreeTeachClass.Application.Tests   # Юнит-тесты синхронизации, фильтров и парсера
└── FreeTeachClass.Infrastructure.Tests # Маппинг API, JSON-хранилище, DPAPI-токены
```

Поток данных синхронизации:

```
Google Classroom API → IClassroomDataSource → ClassroomSyncService (Application)
    → ILocalDataStore (JSON-кэш в %LOCALAPPDATA%) → ViewModel → UI
```

Экраны читают кэш, а не API: Google вызывается только при ручной/фоновой
синхронизации, поэтому открытие страницы не «долгое» и не упирается в квоты API.
Все внешние зависимости подключены через интерфейсы — реализации взаимозаменяемы.

## Стек

| Компонент | Выбор |
|---|---|
| Рантайм | .NET 8 (приложение self-contained, включая Windows App SDK) |
| UI | WinUI 3 + Windows App SDK 2.5.1, MVVM |
| MVVM | CommunityToolkit.Mvvm 8.4 |
| DI / логирование | Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Logging |
| Google API | `Google.Apis.Classroom.v1` (официальный клиент) |
| OAuth 2.0 | Системный браузер + loopback-редирект + PKCE (для installed apps) |
| Тесты | xunit (124 теста: 81 Application + 43 Infrastructure) |
| Сборка | .NET SDK 10 (нужен для сборки), решение `FreeTeachClass.slnx` |

## Сборка и запуск

Требования: Windows 10 (1809+), .NET SDK 10.x (для сборки; для запуска SDK не нужен).

```powershell
# Сборка всего решения
dotnet build FreeTeachClass.slnx -c Debug -p:Platform=x64

# Запуск (проверенный путь сборки решения)
.\src\FreeTeachClass.App\bin\Debug\net8.0-windows10.0.19041.0\win-x64\FreeTeachClass.App.exe
```

> Замечание: при сборке проекта напрямую
> (`dotnet build src\FreeTeachClass.App\FreeTeachClass.App.csproj -c Debug -p:Platform=x64`)
> выход лежит в `bin\x64\Debug\...`. Оба каталога — валидная сборка; убедиться, что
> exe свежий, можно по времени файла (и в случае сомнений просто пересоберите решение).

Тесты:

```powershell
dotnet test FreeTeachClass.slnx -c Debug -p:Platform=x64
```

Ожидаемый результат: `Failed: 0` для обоих тестовых проектов (81 + 43 = 124 тестов).

## Настройка Google Cloud и OAuth

Приложение без OAuth-креденшелов запускается и показывает экран входа с подсказкой;
вход в Google доступен после одноразовой настройки.

### 1. Проект Google Cloud

1. Откройте <https://console.cloud.google.com/> и создайте новый проект.
2. **APIs & Services → Library** → включите **Google Classroom API**.
   (Google People API не нужен: почта и имя берутся из OpenID Connect userinfo.)

### 2. OAuth-консентент

1. **APIs & Services → OAuth consent screen**:
   тип **External**, заполните имя приложения, e-mail поддержки.
2. **Test users** → добавьте Google-аккаунты, которыми будете пользоваться
   (пока приложение в статусе Testing, другие аккаунты не смогут войти).
3. **Scopes → Add or remove scopes** — добавьте ровно эти (минимальный набор,
   только чтение; проверен по официальной документации Google, 2026-10):

   | Scope | Зачем |
   |---|---|
   | `openid` | Идентификация (OpenID Connect) |
   | `https://www.googleapis.com/auth/userinfo.profile` | Имя пользователя |
   | `https://www.googleapis.com/auth/userinfo.email` | E-mail пользователя |
   | `https://www.googleapis.com/auth/classroom.courses.readonly` | Список курсов |
   | `https://www.googleapis.com/auth/classroom.coursework.me.readonly` | Задания, назначенные пользователю |
   | `https://www.googleapis.com/auth/classroom.announcements.readonly` | Объявления курсов |
   | `https://www.googleapis.com/auth/classroom.topics.readonly` | Темы курсов (фильтр заданий по темам) |

   Никаких write-скоупов не используется — приложение ничего не меняет в Classroom.

### 3. OAuth-клиент

1. **APIs & Services → Credentials → Create credentials → OAuth client ID**.
2. Тип приложения: **Desktop app**.
3. Скопируйте Client ID и Client secret.

Официальная документация:
[OAuth 2.0 for installed apps](https://developers.google.com/identity/protocols/oauth2/native-app),
[Google Classroom API](https://developers.google.com/classroom/reference/rest).

## Передача OAuth-креденшелов приложению

Три способа (порядок загрузки: переменные окружения → файл → код). Первый
непустой вариант и определяет настройки приложения.

**Вариант A — переменные окружения:**

```powershell
$env:FREETEACHCLASS_GOOGLE_CLIENT_ID = "<client-id>.apps.googleusercontent.com"
$env:FREETEACHCLASS_GOOGLE_CLIENT_SECRET = "<client-secret>"
```

**Вариант B — файл** `%LOCALAPPDATA%\FreeTeachClass\oauth-client.json`
(формат Google-клиента; принимается и «плоский» вид
`{"clientId": "…", "clientSecret": "…"}`):

```json
{
  "installed": {
    "client_id": "<client-id>.apps.googleusercontent.com",
    "client_secret": "<client-secret>"
  }
}
```

Этот файл (и каталог `%LOCALAPPDATA%\FreeTeachClass\` целиком) исключён из git через
`.gitignore`.

**Вариант C — прямо в коде** (для сборки «под себя», без файла и переменных
окружения). Откройте файл
`src/FreeTeachClass.Infrastructure/Google/GoogleOAuthDefaults.cs` и впишите
значения из Google Cloud Console:

```csharp
public static class GoogleOAuthDefaults
{
    public static string ClientId { get; set; } = "<client-id>.apps.googleusercontent.com";
    public static string? ClientSecret { get; set; } = "<client-secret>";
}
```

После правки пересоберите приложение — вход заработает сразу, экран настроек
и дизайн не меняются.

> Оговорка по безопасности: для desktop-клиента client secret Google считает
> несекретным (public client не может хранить секреты), а подпись запросов всё
> равно выполняется на серверах Google. Встраивание в код удобно для личного
> использования, но для публичной раздачи приложения варианты A и B
> предпочтительнее.

Пустые или «заглушечные» значения (`<client-id>`, `PASTE_ME`, `YOUR_…` и т.п.)
игнорируются: приложение в этом случае запускается как обычно и показывает
на экране входа подсказку по настройке OAuth.

### Что происходит при входе

- Открывается системный браузер (учётные данные Google вводятся только на сайте
  Google — пароль приложение никогда не запрашивает и не хранит).
- Redirect идёт на локальный loopback-адрес (`http://127.0.0.1:<порт>/`),
  авторизация — по OAuth 2.0 для installed apps с PKCE.
- Токены сохраняются только в защищённом хранилище Windows (DPAPI, текущий
  пользователь); токены и личные данные никогда не пишутся в логи в открытом виде.

## Локальные данные

Каталог `%LOCALAPPDATA%\FreeTeachClass\`:

| Файл/папка | Назначение |
|---|---|
| `cache\` | JSON-кэш курсов, заданий, тем, объявлений, состояний сдачи и уроков (заполняется синхронизацией) |
| `tokens.dat` | Токены OAuth, зашифрованные DPAPI |
| `ui-settings.json` | Настройки интерфейса (тема и т.п.) |
| `crash.log` | Последний шанс лога: необработанные исключения (без токенов и PII) |
| `app-ГГГГММДД.log` | Обычный ход работы (уровень Information и выше, без чувствительных данных) |
| `oauth-client.json` | OAuth-клиент (создаётся вами, в репозиторий не попадает) |

## Структура экранов (MVP)

- **Welcome** — вход через Google или подсказка по настройке OAuth.
- **Dashboard** — статус синхронизации, ближайшие задания, сводка по курсам.
- **Courses** — список предметов.
- **Assignments** — задания с комбинируемыми фильтрами: курс, тема
  («По темам», включая «без темы»), статус (Все / Новые / Невыполненные /
  Выполненные / Просроченные) и сортировка (по сроку сдачи — работы без
  дедлайна всегда в конце — или по дате публикации). «Новые» — задания,
  опубликованные за последние 7 дней, сортировка по дате публикации
  (не путается со сроком сдачи).
- **Announcements** — лента объявлений всех курсов: курс, автор, текст,
  дата, материалы/ссылки, кнопка «открыть исходное объявление»;
  фильтр по курсам, сортировка от новых к старым.
- **Upcoming lessons** — уроки, автоматически распознанные в объявлениях
  (даты вида 16.11.26 / 16/11/2026 или «16 листопада», время «13.10» /
  «13:10» / «о 13 10», ссылки Meet/Zoom/Teams/Jitsi, текст ru/uk).
  Распознанное попадает сюда как черновик и попадает в «План» только после
  подтверждения или исправления пользователем; неоднозначные распознавания
  помечены и требуют ручного подтверждения; при повторной синхронизации
  дубли не создаются, а подтверждённые и отклонённые уроки не перетираются.
- **Assignment detail** — полное описание задания и вложения. Ссылки в заголовке,
  описании и вложениях кликабельны и открываются в браузере.
- **Plan** — подтверждённые уроки; кнопка «В Google Calendar» открывает
  браузер с готовой template-ссылкой события (без новых скоупов).
- **Settings** — тема, повторная синхронизация, выход.
- **AI-помощник / Achievements** — заглушки (этапы следующих версий).

## Локализация

Интерфейс локализован через `.resw`-ресурсы (`Strings\ru|uk|en\Resources.resw`).
Язык следует языковым настройкам Windows (без переключателя внутри приложения),
«en» — запасной. Основные новые экраны и элементы переведены полностью; часть
более старых строк пока осталась только в русской версии (например, тексты на
Dashboard и отдельные подписи) — их перенос в ресурсы выполняется постепенно.

## Ограничения MVP

- Только чтение данных Google Classroom (нет создания/изменения заданий).
- AI-функции, XP и достижения не реализованы (следующие этапы).
- Синхронизация курсов и заданий публикуемых в курсах; черновики не отображаются.
- Имя автора объявления определяется best-effort через `userProfiles.get`:
  на некоторых аккаунтах Google возвращает 403 — тогда автор показывается
  как «неизвестный».
- Даты в объявлениях распознаются только с годом (`16.11.26`, `16/11/2026`,
  `16 листопада 2026`) или по названию месяца; «16.11» без года намеренно
  не считается датой, чтобы не путать дату со временем.
- Ссылки на неизвестные платформы считаются приглашением на урок только при
  наличии «урочных» слов в тексте («урок», «заняття», «консультация»…);
  такие распознавания помечаются как неоднозначные.
- «План» — внутренний список подтверждённых уроков; экспорт в Google Calendar
  выполняется через ссылку-шаблон события в браузере, без записи в календарь
  через API.
