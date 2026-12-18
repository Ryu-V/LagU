<p align="center">
  <img style="border-radius:15px" src="./LagU/wwwroot/favicon.ico" alt="LagU app icon" width="112">
</p>

<h1 align="center">LagU</h1>

<p align="center"><b>Know what's open before you walk over.</b><br>
A centralized campus marketplace for daily "latag" stalls at the PUP Lagoon.</p>

<p align="center">
  <img alt=".NET 11" src="https://img.shields.io/badge/.NET-11-512BD4?style=flat&logo=dotnet&logoColor=white">
  <img alt="Language: C#" src="https://img.shields.io/badge/Language-C%23-239120?style=flat&logo=csharp&logoColor=white">
  <img alt="Architecture: MVC" src="https://img.shields.io/badge/Architecture-ASP.NET%20Core%20MVC-5C2D91?style=flat">
  <img alt="Database: SQL Server" src="https://img.shields.io/badge/Database-SQL%20Server-CC2927?style=flat&logo=microsoftsqlserver&logoColor=white">
  <img alt="ORM: EF Core 11" src="https://img.shields.io/badge/ORM-EF%20Core%2011-6DB33F?style=flat">
  <img alt="Tests: NUnit" src="https://img.shields.io/badge/Tests-NUnit-22A06B?style=flat">
</p>

<p align="center">
  <a href="#system-description">System Description</a> ·
  <a href="#features">Features</a> ·
  <a href="#tech-stack">Tech Stack</a> ·
  <a href="#getting-started">Getting Started</a> ·
  <a href="#testing">Testing</a> ·
  <a href="#the-team">Team</a>
</p>

---

## System Description

**LagU** is a responsive **C# ASP.NET Core MVC** web application that centralizes the daily "latag" (temporary campus stall) listings, item availability, and stall locations at the **Polytechnic University of the Philippines (PUP)**, with a primary focus on the **Lagoon** area.

### The problem

Finding out what is being sold on campus today usually means relying on word of mouth, bumping into a stall by chance, or digging through fragmented social media groups, Reddit threads, and short-form videos. Listings go stale, stalls move, and buyers often walk across campus only to find a stall closed or an item sold out.

### The solution

LagU consolidates this information into **one organized, real-time hub** that works on both desktop and mobile browsers. Sellers publish what they are selling, where, and for how long; buyers check what is actually open and what is actually in stock *before* heading to the selling area. Payment and pickup still happen in person. LagU only removes the guesswork.

### Who it is for

| User | How they use LagU |
|---|---|
| **Student entrepreneurs (sellers)** | Open a stall, publish a daily post with the day's location and hours, manage menu items and prices, toggle the stall open or closed, update stock status, and reply to buyers. |
| **Campus buyers** (students, faculty, staff) | Browse the live "Open Today" directory, filter by category or budget, view stall details, like and comment on stalls, and message sellers to ask questions or reserve items. |

### How it works

1. **A seller signs up and opens a stall.** Registering as a seller creates the stall profile (name, category, cover photo, payment methods, external links). A buyer account is converted to a seller account when a stall is created.
2. **The seller posts for the day.** The "Today's daily post" form announces where and when the stall is selling, with a live preview of what buyers will see.
3. **The stall goes live.** Flipping the stall to *Open today* lists it on the **Open Today** feed; flipping it to *Closed today* hides it immediately.
4. **Buyers discover and engage.** They filter by category, budget, or payment method, open a stall page to see its menu and stock, then like, comment, or message the seller.
5. **The transaction happens in person.** Reservations and questions are settled through in-app chat or the seller's external links; payment (Cash, GCash, or Maya) and pickup take place at the stall.

---

## Features

| Feature | Description | Status |
|---|---|---|
| **"Open Today" live feed** | Shows only stalls marked open, so buyers are not confused by outdated posts. Sellers toggle their status on or off. | Partially implemented: status does not reset automatically each day |
| **Stall and product catalog cards** | Stall location, operating hours, daily post, cover photo, item prices, and accepted payment methods. | Implemented |
| **Real-time stock status** | Color-coded item labels: **Available** (green), **Low Stock** (yellow), **Sold Out** (red). | Implemented (updated manually by sellers) |
| **Category and price filtering** | Filter by Food, Drinks, Crafts, or Thrift, and by budget range; sort stall cards. | Implemented |
| **Direct messaging and reservation links** | Built-in buyer-seller inbox, plus external links for orders and reservations. | Implemented |
| **Likes and comments** | One like per account per stall; comments with seller replies. | Implemented |
| **Authentication** | Registration, login, and logout with role-based access (buyer or seller). | Implemented |
| **Password reset** | Emailed, hashed, expiring one-time reset tokens. | Implemented |
| **Seller dashboard** | Overview, daily post, my stall, comments, and messages. | Implemented |
| **User account edit** | Replaced by the stall/latag update feature. | Partially implemented |

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core **.NET 11** |
| Language | **C#** |
| Architecture | **MVC** (Model-View-Controller) |
| Views | Razor, Tag Helpers, Bootstrap, jQuery validation |
| Database | **Microsoft SQL Server** (`LagUDb`) |
| ORM | **Entity Framework Core 11**, Code-First with migrations |
| Testing | **NUnit** (model layer) plus manual functional QA |
| Workflow | Scrum, Git feature branches, GitHub |

---

## Architecture

LagU follows the MVC pattern, with controllers kept thin and business logic placed in injected services.

- **Models:** domain entities (`AppUser`, `Stall`, `StallItem`, `StallLink`, `StallComment`, `StallMessage`, `StallLike`, `PasswordResetToken`) and input models (`LoginModel`, `RegisterModel`, `ForgotPasswordModel`, `ResetPasswordModel`) validated with Data Annotations.
- **Views:** Razor views grouped by area: `Account`, `Home`, `Sellers`, `Stalls`, and `Shared`.
- **Controllers:** `AccountController`, `HomeController`, `SellerController`, and `StallsController`.

### OOP and SOLID in practice

- **Encapsulation:** private setters, with state changed only through methods such as `SetPasswordHash()` and `MarkUsed()`.
- **Inheritance:** `StallItem`, `StallLink`, `StallComment`, `StallMessage`, and `StallLike` extend `StallOwnedEntity`, which extends `Entity`.
- **Abstraction and polymorphism:** the abstract `ConversationThread` is specialized by `SellerConversationThread` and `BuyerConversationThread`.
- **Dependency Inversion:** controllers depend on interfaces (`IAccountService`, `IPasswordResetService`, `IEmailSender`) registered in `ServiceCollectionExtensions.cs`.
- **Single Responsibility:** each service owns one job (account handling, password-reset tokens, email delivery).

### Database

The schema is generated Code-First from the C# models. `AppDbContext` exposes `AppUser`, `Stalls`, `StallItems`, `StallLinks`, `StallLikes`, `StallComments`, `StallMessages`, and `PasswordResetTokens`. A unique composite index on `StallId` and `UserId` in `StallLikes` prevents duplicate likes.

---

## Getting Started

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2026 (recommended) with the ASP.NET workload
- Microsoft SQL Server (Express or LocalDB works) and SSMS

### Run locally

```bash
# 1. Clone the repository
git clone https://github.com/Ryu-V/LagU.git
cd LagU

# 2. Check the connection string (DefaultConnection) in appsettings.json
#    It should point to your local SQL Server, database name: LagUDb

# 3. Apply the migrations to create the database
dotnet ef database update
#    or, in Visual Studio's Package Manager Console:  Update-Database

# 4. Run the app
dotnet run
```

> **Password reset emails:** configure the SMTP/email settings in `appsettings.json` (or user secrets) to enable delivery. Do not commit real credentials.

---

## Testing

LagU combines automated and manual testing.

- **Automated (NUnit):** the `LagUTests` project has one test class for each of the seven model classes (`ErrorViewModel`, `ForgotPasswordModel`, `LoginModel`, `PasswordResetToken`, `RegisterModel`, `ResetPasswordModel`, `StallModel`). In the final run, **all 42 tests passed**.
- **Manual QA:** seven functional cases (TC-01 to TC-07) covering login and registration, invalid input, password reset, menu item management, filtering and sorting, buyer-seller messaging, and likes and comments. All passed.

Run the automated tests with:

```bash
dotnet test
```

Automated coverage currently targets the model layer only. Extending it to services and controllers is planned.

---

## Branches

| Branch | Purpose |
|---|---|
| `master` | Stable, consolidated version of the platform |
| `Interactivity_Features_Phase_1` | Likes and comments with database support |
| `Interactivity_Features_Phase_2` | Buyer-seller messaging, `AppUser` migration, search fixes |
| `Forget_Password_Feature` | Password reset, SOLID/OOP refactor, mobile-responsive seller views, Terms page |
| `UnitTesting_NUnit_QATesting` | NUnit tests and QA, merged back into `master` |

---

## Known Limitations and Roadmap

- The "Open Today" status does not reset automatically each day.
- Stock status updates are manual.
- Some form validation issues remain to be fixed.
- A user account edit page is not yet available.
- Planned: automatic stock updates, a countdown feature, and automated tests for services and controllers.

---

## The Team

**Group 11, BSCS 2-1**, College of Computer and Information Sciences, Polytechnic University of the Philippines.

| Member | Role |
|---|---|
| Ryoko L. Victohay | Scrum Master |
| Ram R. Lazaro | Full-Stack Developer |
| Paulo Andrew B. Capili | Quality Assurance Tester |
| Cessie N. Capon | Business Analyst, UI/UX, Frontend |
| Reiu R. Sanchez | Documentation, UI/UX |

---

<p align="center">
  Developed as a final project for <b>COMP 019: Applications Development and Emerging Technologies</b><br>
  Polytechnic University of the Philippines · December 2026
</p>
