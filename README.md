# Енерго·Дневник (SchoolEnergyOptimizer)

Система за анализ и оптимизиране на енергопотреблението в училищна сграда.

Дипломен проект на Александър Игнатов, XII Г клас, ЧПГДН „СофтУни БУДИТЕЛ“, гр. София.

Приложението събира показанията на електромери, топломери и водомери по зони в сградата, изчислява разхода според тарифата и показва кога и къде се хаби енергия.

Сървърната част е ASP.NET Core Web API на C#, а клиентската част е написана на Angular и TypeScript.

## Технологии

| Част | Технологии |
|---|---|
| Сървър | C#, ASP.NET Core Web API (.NET 8), Entity Framework Core 8, ASP.NET Core Identity, JWT, Swagger |
| База данни | Microsoft SQL Server (LocalDB) |
| Клиент | Angular 21, TypeScript, SCSS |
| Тестове | xUnit (сървър), Vitest (клиент) |

## Структура

| Папка | Съдържание |
|---|---|
| `SchoolEnergyOptimizer.Data.Models` | Модели на данните |
| `SchoolEnergyOptimizer.Data` | Връзка с базата, конфигурации и миграции |
| `SchoolEnergyOptimizer.Services.Core` | Бизнес логика |
| `SchoolEnergyOptimizer.Web` | Web API |
| `SchoolEnergyOptimizer.Tests` | Тестове на сървъра |
| `school-energy-optimizer-client` | Angular клиент |

## Какво е необходимо

- Windows 10 или 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb) (може да се инсталира и с Visual Studio)
- [Node.js](https://nodejs.org) 22.12 или по-нова от версия 22 (работи и с 20.19 или по-нова от версия 20)

## Стартиране

Командите са за PowerShell.

### 1. Изтегляне

```powershell
git clone https://github.com/alexander22042009/Energo-Project.git
cd Energo-Project
```

### 2. Настройки на сървъра

Тайните стойности не са в хранилището. Задават се веднъж на всеки компютър с user-secrets.

Връзка към базата данни:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" 'Server=(localdb)\mssqllocaldb;Database=SchoolEnergyOptimizerDb;Trusted_Connection=True;MultipleActiveResultSets=true' --project SchoolEnergyOptimizer.Web
```

Ключ за подписване на JWT token-ите (случаен, поне 32 символа):

```powershell
dotnet user-secrets set "Jwt:Key" "$([guid]::NewGuid().ToString('N'))$([guid]::NewGuid().ToString('N'))" --project SchoolEnergyOptimizer.Web
```

Имейл и парола на първия администратор. Изберете своя парола с поне 8 символа, в която има главна буква, малка буква и цифра:

```powershell
dotnet user-secrets set "SeedAdministrator:Email" "admin@energo.local" --project SchoolEnergyOptimizer.Web
dotnet user-secrets set "SeedAdministrator:Password" "<вашата парола>" --project SchoolEnergyOptimizer.Web
```

### 3. Стартиране на сървъра

```powershell
dotnet run --project SchoolEnergyOptimizer.Web --launch-profile http
```

При първото стартиране базата данни се създава автоматично, заедно с администратора и демо данни за последните 45 дни. Това може да отнеме до минута. Сървърът е готов, когато в конзолата се появи `Now listening on: http://localhost:5156`.

Описанието на API-то е на http://localhost:5156/swagger.

### 4. Стартиране на клиента

В **нов** терминал, от основната папка на проекта:

```powershell
cd school-energy-optimizer-client
npm install
npm start
```

Отворете http://localhost:4200 и влезте с имейла и паролата на администратора от стъпка 2.

Другите потребители подават заявка от „Заявка за присъединяване“ на страницата за вход. Администраторът я одобрява в раздел „Потребители“.

## Роли

| Роля | Права |
|---|---|
| Оператор | Преглежда данните и въвежда показания |
| Анализатор | Преглежда данните |
| Ръководител | Преглежда данните |
| Администратор | Управлява сгради, зони, измервателни точки, показания и заявки за достъп |

## Тестове

Сървър (спрете работещия сървър преди това, иначе файловете му са заключени):

```powershell
dotnet test SchoolEnergyOptimizer.sln
```

Клиент:

```powershell
cd school-energy-optimizer-client
npm test -- --watch=false
```

## Чести проблеми

- **`'Jwt:Key' is missing or shorter than 32 characters`** – не е изпълнена командата за ключа от стъпка 2.
- **`Server=PLACEHOLDER` или грешка при свързване с базата** – не е зададена връзката от стъпка 2 или LocalDB не работи. Стартирайте я с `sqllocaldb start mssqllocaldb` и опитайте отново.
- **Входът с администратора не работи** – имейлът и паролата трябва да са зададени преди стартирането на сървъра. Задайте ги и го рестартирайте.
- **Клиентът се отваря, но не зарежда данни** – сървърът трябва да работи на порт 5156.

## Лиценз

[MIT](LICENSE)
