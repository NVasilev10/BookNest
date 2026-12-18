# BookNest - Personal Book Collection Management System

BookNest is a professional ASP.NET Core web application for managing a personal book collection. It allows users to organize, search, rate, and track their reading progress with a comprehensive set of features.

## Project Overview

BookNest implements advanced ASP.NET Core concepts and follows best practices for web application development. The application is built with .NET 10, uses Entity Framework Core for data access, and incorporates ASP.NET Identity for user management.

**Course:** ASP.NET Advanced - SoftUni October 2026
**Technology Stack:** ASP.NET Core .NET 10, Entity Framework Core, SQL Server, Bootstrap 5

## Features

### Core Features
- **Book Management:** Browse and search books; administrators can add, edit and delete books
- **Author Management:** Browse author profiles; administrators can manage authors
- **Category Management:** Browse categories; administrators can manage categories
- **Book Search & Filtering:**
  - Search by title, description, or author name
  - Filter by author and category
  - Sort by rating, publish date, and title
  - Favorites-only view
- **Rating System:** 1-5 star rating system with user reviews
- **Book Collections:** Create custom book collections
- **Personal Library:** Track favorite books and mark as read
- **Pagination:** Navigate catalog pages while retaining active filters and sort order; CSV/JSON exports use the same filters and order.

### User Features
- **Registration and login:** Register an account and sign in using a username and password. New registrations are assigned the `User` role.
- **Remember me:** Check the option at login to keep the session across application restarts. Without it, the session is invalidated when the application restarts.
- **Personal library:** Signed-in users can manage favorites, collections and ratings.
- **Reading progress:** Signed-in users can save their own status, pages read and dates from a book's details page. Total pages remain shared catalog data. Old shared progress columns are retained but are not automatically assigned to any user because their owner is unknown.

### Admin Features
- **Admin Dashboard:** Administrators see a link in the navigation bar and can open `/Admin` for statistics and quick actions.
- **Catalog:** Add, edit and delete books, authors and categories from their respective pages. These actions require `Administrator`.
- **Users:** Create accounts, edit names and email, reset passwords, delete accounts and manage `User` and `Administrator` roles under **Manage Users**.
- **Roles:** The dashboard also lists users and provides buttons to grant or remove administrator access. The current administrator cannot remove their own administrator role or delete their own account.
- **Reviews:** **Manage Reviews** lists all reviews and supports deleting them and changing approval status. New reviews are approved by default; unapproved reviews are excluded from public pages, exports and community ratings. Users can still see their own review history.

## Architecture

### Project Structure
```
BookNest/
├── Controllers/           # MVC Controllers (Home, Books, Authors, Categories, Account, Error)
├── Areas/Admin/           # Admin area with administration features
│   ├── Controllers/       # Admin controllers (Dashboard, Users, Reviews)
│   └── Views/            # Admin views
├── Models/               # Entity models (Book, Author, Category, Review, etc.)
├── Views/                # Razor views (HTML/CSS UI)
├── Data/                 # Database context (seeding is in Program.cs)
├── Services/             # Catalog, reading progress, collections, reviews, statistics and exports
├── ViewModels/           # Form, catalog-list and reporting view models
├── Migrations/           # EF Core database migrations
├── BookNest.Tests/       # Separate xUnit test project (references the web project)
└── wwwroot/              # Static files (CSS, JavaScript)
```

### Database Models
- **ApplicationUser** - Custom user model extending IdentityUser
- **Book** - Main entity for books
- **Author** - Authors of books
- **Category** - Book categories
- **Review** - User reviews and ratings
- **BookCollection** - Custom user collections
- **BookFavorite** and **BookReadingProgress** - Per-user favorites and reading progress

### Relationships
- One Author to Many Books
- One Category to Many Books
- Many Books to Many BookCollections (Many-to-Many)
- One ApplicationUser to Many Reviews
- One ApplicationUser to Many BookCollections

## Technologies Used

- **Framework:** ASP.NET Core .NET 10
- **Database:** SQL Server + Entity Framework Core 10.0.12
- **ORM:** Entity Framework Core with migrations
- **UI Framework:** Bootstrap 5
- **Authentication:** ASP.NET Core Identity
- **Testing:** xUnit + Moq
- **Validation:** Data annotations and ASP.NET Core model validation

## Setup Instructions

### Prerequisites
- .NET 10 SDK
- Visual Studio with .NET 10 support or another compatible IDE
- SQL Server or SQL Server LocalDB

### Installation Steps

1. **Clone the repository**
   ```bash
   git clone https://github.com/NVasilev10/BookNest.git
   cd BookNest
   ```

2. **Configure Database Connection**
   - Update connection string in `appsettings.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=YOUR_SERVER;Database=BookNestDb;Trusted_Connection=true;"
   }
   ```

3. **Database setup**
   - The application applies its EF Core migrations when it starts. Make sure SQL Server is running and the configured account can create and update the database.
   - If startup reports an error seeding the database, check the connection and permissions. You can also apply migrations manually with `dotnet ef database update` when the `dotnet-ef` tool is installed.

4. **Run the Application**
   ```bash
   dotnet run
   ```

5. **Access the Application**
   - Open `https://localhost:7281` (or `http://localhost:5112`, which redirects to HTTPS). For local development, trust the .NET development HTTPS certificate if prompted.

### Create the first administrator

There is **no default administrator account or password**. To bootstrap one, provide `BootstrapAdmin__Email` and `BootstrapAdmin__Password` through environment variables or a secret store before starting the application. On startup, BookNest creates the account if that email is not registered, then grants it the `Administrator` role. If the account already exists, its password is not changed. The configuration is optional; when either value is set, both are required. Do not commit the password or place it in tracked configuration files.

For example, in PowerShell set the values for the current session before running `dotnet run`:

```powershell
$env:BootstrapAdmin__Email = "admin@example.com"
$securePassword = Read-Host "Bootstrap administrator password" -AsSecureString
$env:BootstrapAdmin__Password = [System.Net.NetworkCredential]::new("", $securePassword).Password
```

Use a secret manager or deployment environment variable for production, and sign out and back in after a role is granted so the authentication cookie refreshes. Administrators can manage users and roles in the browser after bootstrap.

## MVC Routes

### Public Endpoints
- `GET /` - Home page
- `GET /Books` - Book list with search/filter
- `GET /Books/Details/{id}` - Book details
- `GET /Authors` - Author list
- `GET /Categories` - Category list
- `GET /Account/Register` - User registration
- `GET /Account/Login` - User login

### Authenticated Routes
- `POST /Books/ToggleFavorite/{id}` - Add or remove a favorite
- `GET /Books/MyCollections` and `GET /Books/MyRatings` - Personal collections and ratings
- `POST /Books/CreateReview` - Add a review

### Administrator Routes
- `GET /Admin` or `GET /Admin/Dashboard` - Dashboard and administrator role actions
- `GET /Admin/Users` - Create, edit, delete and manage users and roles
- `GET /Admin/Reviews` - Manage review approval status and delete reviews
- `POST /Books/Create`, `/Books/Edit/{id}`, `/Books/Delete/{id}` - Modify books; equivalent administrator actions exist for authors and categories

## Data Validation

### Client-Side Validation
- HTML5 form validation
- JavaScript validation
- ASP.NET Razor validation messages

### Server-Side Validation
- Data annotations and model binding
- Reading progress page-count and date checks
- Entity Framework constraints

## Security Features

- **CSRF protection:** State-changing administrative forms use antiforgery validation.
- **Authentication and authorization:** ASP.NET Core Identity and role-based access control.
- **Password policy:** The configured minimum is six characters; digits, mixed case and special characters are not required. Strengthen this policy before production use.
- **Sessions:** Persistent cookies are issued only when Remember me is selected. Temporary sessions are tied to the running application instance.
- **Account lockout:** After 5 failed login attempts the account is locked for 5 minutes.
- **Single sign-in UI:** Only the application's own `/Account` pages are used; the default Identity UI pages are not included.
- **CSV export:** Cell values starting with `=`, `+`, `-` or `@` are prefixed with `'` so spreadsheet applications do not evaluate them as formulas.
- **Safe catalog deletion:** Authors and categories that still have books cannot be deleted, which prevents their books, reviews and reading progress from being removed by cascade.

## Error Handling

- **Custom Error Pages:**
  - 404 Not Found page
  - 500 Internal Server Error page
  - General error page
- **Exception Handling:** Production uses a global exception handler; development retains the developer exception page. Status-code pages are enabled in both environments.
- **Logging:** Error logging for debugging

## Testing

### Unit Tests
The tests live in the separate `BookNest.Tests` project, so xUnit, Moq and EF Core InMemory are not part of the published web application. The xUnit tests exercise the application services and controllers rather than EF Core itself:

- **Services** (EF Core InMemory): catalog search by title, description and author with every sort order; pagination; book details and CRUD including missing books; author and category management, including refusing to delete entries that still have books; reviews and moderation, "My Ratings" (latest review per book, sorting, community averages without hidden reviews); collection ownership; favorites; personal reading progress validation; statistics; CSV/JSON exports including CSV formula escaping; and role management (own-account and last-administrator protection) through ASP.NET Identity.
- **Controllers** (Moq): mapping of service results to HTTP responses and status messages for catalog deletion, review creation, book details, role changes and reading progress.
- **SQL translation:** catalog queries are checked to translate to SQL Server without connecting to a database.

The automated tests do not verify SQL execution, browser form submissions, migrations against a live database, or complete end-to-end administrative workflows.

### Running Tests
```bash
dotnet test BookNest.slnx
```

## Seeding

On startup, the application applies migrations and creates the `User` and `Administrator` roles if needed. If the author or category tables are empty, it adds five sample authors or six categories respectively. Three sample books are added whenever the books table is empty, using the sample author and category when available and valid existing catalog entries otherwise. Existing shared reading progress is retained in the database but is not assigned to a user. There is no default administrator account; follow the bootstrap instructions above.

## Performance Considerations

- **Pagination:** Limits data retrieval per page
- **Lazy Loading Prevention:** Explicit includes in queries
- **Indexing:** Database indexes on frequently searched columns
- **Caching:** Static asset caching with browser caching

## Future Enhancements

- Recommendation system based on ratings
- Import collections (CSV, JSON)
- REST API for mobile clients
- SignalR real-time notifications
- Cloud deployment (Azure)

## Contributing

To contribute to BookNest:
1. Fork the repository
2. Create a feature branch
3. Commit changes
4. Push to the branch
5. Create a Pull Request

## Code Style & Conventions

- **Naming:** PascalCase for classes/methods, camelCase for variables
- **Comments:** Only for complex logic
- **Formatting:** .NET Code Analyzer compliance
- **Best Practices:** SOLID principles, DRY, KISS

## Deployment

### Prerequisites for Deployment
- .NET 10 Runtime
- SQL Server database
- Web server (IIS / App Service)

### Deployment Steps
1. Publish the application: `dotnet publish -c Release`
2. Configure connection string for production
3. Run database migrations: `dotnet ef database update`
4. Deploy to hosting platform

## Licensing

This project is created for educational purposes as part of the ASP.NET Advanced Course at SoftUni.

## Contact

For questions or issues, please open an issue on GitHub or contact the repository owner.

---

**Version:** 1.0.0
