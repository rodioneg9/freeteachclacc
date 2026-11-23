# FreeTeachClass

Нативное Windows-приложение — «умный» клиент Google Classroom для ученика и учителя:
загружает курсы, задания, темы и объявления через официальный Google Classroom API,
кэширует их локально и показывает в удобном интерфейсе (WinUI 3). Сейчас — MVP:
OAuth-вход, синхронизация, дашборд, список предметов и заданий с расширенными
фильтрами, просмотр задания целиком, лента объявлений курсов, автоматическое
распознавание приглашений на онлайн-уроки из объявлений («Предстоящие уроки»)
и список подтверждённых уроков («План»). AI-функции, XP и достижения
на этом этапе намеренно не реализованы.

This is neither a web app nor an Electron-based application; it is a standard .NET/WinUI 3 process
that runs as a native Windows program (self-contained—no separate .NET installation required).

## Architecture

The architecture consists of four layers, with dependencies always pointing inward.
The UI layer never interacts with the Google API directly:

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

Synchronization data flow:

```
Google Classroom API → IClassroomDataSource → ClassroomSyncService (Application)
→ ILocalDataStore (JSON cache in %LOCALAPPDATA%) → ViewModel → UI
```

Screens read from the cache rather than the API; Google is only called during manual or background synchronization. This ensures that opening a page is not "slow" and avoids hitting API quota limits. All external dependencies are injected via interfaces, making their implementations interchangeable.

## Stack

| Component | Choice |
|---|---|
| Runtime | .NET 8 (self-contained application, including Windows App SDK) |
| UI | WinUI 3 + Windows App SDK 2.5.1, MVVM |
| MVVM | CommunityToolkit.Mvvm 8.4 |
| DI / логирование | Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Logging |
| Google API | `Google.Apis.Classroom.v1` (официальный клиент) |
| OAuth 2.0 | Системный браузер + loopback-редирект + PKCE (для installed apps) |
| Тесты | xunit (124 теста: 81 Application + 43 Infrastructure) |
| Сборка | .NET SDK 10 (нужен для сборки), решение `FreeTeachClass.slnx` |

## Build and Run

Requirements: Windows 10 (1809+), .NET SDK 10.x (required for building; not needed for running the application). ```powershell
# Build the entire solution
dotnet build FreeTeachClass.slnx -c Debug -p:Platform=x64

# Run (verified build output path)
.\src\FreeTeachClass.App\bin\Debug\net8.0-windows10.0.19041.0\win-x64\FreeTeachClass.App.exe
```

> Note: If you build the project directly
> (`dotnet build src\FreeTeachClass.App\FreeTeachClass.App.csproj -c Debug -p:Platform=x64`),
> the output will be located in `bin\x64\Debug\...`. Both directories contain a valid build; you can verify that the
> .exe file is up-to-date by checking its timestamp (if in doubt, simply rebuild the solution).

Tests:

```powershell
dotnet test FreeTeachClass.slnx -c Debug -p:Platform=x64
```

Ожидаемый результат: `Failed: 0` для обоих тестовых проектов (81 + 43 = 124 тестов).

## Google Cloud and OAuth Setup

The application can be launched without OAuth credentials; it will display a login screen with a prompt.
Google login becomes available after a one-time setup process.

### 1. Google Cloud Project

1. Open <https://console.cloud.google.com/> and create a new project.
2. Go to **APIs & Services → Library** and enable the **Google Classroom API**. 
(The Google People API is not required; the email address and name are retrieved via OpenID Connect userinfo.)

### 2. OAuth Consent Screen

1. Go to **APIs & Services → OAuth consent screen**:
Select the **External** user type, then provide an application name and a support email address. 2. **Test users** → add the Google accounts you intend to use
(while the application is in "Testing" status, other accounts will not be able to sign in).
3. **Scopes → Add or remove scopes** — add exactly these (the minimum set,
read-only; verified against official Google documentation, as of October 2026):

   | Scope | Зачем |
   |---|---|
   | `openid` | Идентификация (OpenID Connect) |
   | `https://www.googleapis.com/auth/userinfo.profile` | Имя пользователя |
   | `https://www.googleapis.com/auth/userinfo.email` | E-mail пользователя |
   | `https://www.googleapis.com/auth/classroom.courses.readonly` | Список курсов |
   | `https://www.googleapis.com/auth/classroom.coursework.me.readonly` | Задания, назначенные пользователю |
   | `https://www.googleapis.com/auth/classroom.announcements.readonly` | Объявления курсов |
   | `https://www.googleapis.com/auth/classroom.topics.readonly` | Темы курсов (фильтр заданий по темам) |

No "write" scopes are used — the application does not modify anything in Classroom. 

### 3. OAuth Client

1. **APIs & Services → Credentials → Create credentials → OAuth client ID**.
2. Application type: **Desktop app**.
3. Copy the Client ID and Client secret.

Official documentation:
[OAuth 2.0 for installed apps](https://developers.google.com/identity/protocols/oauth2/native-app),
[Google Classroom API](https://developers.google.com/classroom/reference/rest).

## Providing OAuth Credentials to the Application

There are three methods (in order of precedence: environment variables → file → source code). The first non-empty option determines the application's configuration.

**Option A — Environment Variables:**

```powershell
$env:FREETEACHCLASS_GOOGLE_CLIENT_ID = "<client-id>.apps.googleusercontent.com"
$env:FREETEACHCLASS_GOOGLE_CLIENT_SECRET = "<client-secret>"
```

**Option B — File:** `%LOCALAPPDATA%\FreeTeachClass\oauth-client.json`
(uses the standard Google client format; a "flat" structure—`{"clientId": "…", "clientSecret": "…"}`—is also accepted):

```json
{
"installed": {
"client_id": "<client-id>.apps.googleusercontent.com",
"client_secret": "<client-secret>"
}
}
```

This file (and the entire `%LOCALAPPDATA%\FreeTeachClass\` directory) is excluded from Git via `.gitignore`.

**Option C — Directly in the source code** (for custom builds that do not rely on external files or environment variables). Open the file
`src/FreeTeachClass.Infrastructure/Google/GoogleOAuthDefaults.cs` and enter the
values ​​from the Google Cloud Console:

```csharp
public static class GoogleOAuthDefaults
{
public static string ClientId { get; set; } = "<client-id>.apps.googleusercontent.com"; 
public static string? ClientSecret { get; set; } = "<client-id>";
}
```

After making these changes, rebuild the application; the sign-in feature will work immediately. The settings screen and the application design remain unchanged.

> Security note: For a desktop client, Google considers the "client secret" to be non-sensitive (as a "public client" cannot securely store secrets), and request signing is handled by Google's servers regardless. While embedding these values ​​in the code is convenient for personal use, options A and B are preferable if you intend to distribute the application publicly.

Empty or placeholder values ​​(such as `<client-id>`, `PASTE_ME`, `YOUR_…`, etc.)
are ignored; in such cases, the application will launch as usual and display a prompt on the sign-in screen explaining how to configure OAuth.

## What happens during sign-in

- The system browser opens (Google credentials are entered exclusively on Google's website—the application never requests or stores your password).
- The flow redirects to a local loopback address (`http://127.0.0.1:<port>/`), using the OAuth 2.0 authorization flow for installed applications with PKCE.
- Tokens are stored only within secure Windows storage (DPAPI, scoped to the current user); tokens and personal data are never written to logs in plaintext.

## Local Data

Directory: `%LOCALAPPDATA%\FreeTeachClass\`

| File/Folder | Purpose |
|---|---|
| `cache\` | JSON-кэш курсов, заданий, тем, объявлений, состояний сдачи и уроков (заполняется синхронизацией) |
| `tokens.dat` | Токены OAuth, зашифрованные DPAPI |
| `ui-settings.json` | Настройки интерфейса (тема и т.п.) |
| `crash.log` | Последний шанс лога: необработанные исключения (без токенов и PII) |
| `app-YYYYMMDD.log` | Обычный ход работы (уровень Information и выше, без чувствительных данных) |
| `oauth-client.json` | OAuth-клиент (создаётся вами, в репозиторий не попадает) |

## Screen Structure (MVP)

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

## MVP Limitations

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
  такие распознавания помечаются как неоднозначными.
- «План» — внутренний список подтверждённых уроков; экспорт в Google Calendar
  выполняется через ссылку-шаблон события в браузере, без записи в календарь
  через API.
