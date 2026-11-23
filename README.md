# 🏥 Hospital Management System

A full-stack Hospital Management System built with **ASP.NET Core Web API (.NET 10)** and **React.js**. The system provides hospital management functionality, authentication, role-based access, and a patient portal.

## 🚀 Technologies Used

### Backend
- C#
- ASP.NET Core Web API (.NET 10)
- Entity Framework Core
- SQL Server
- JWT Authentication
- Clean Architecture
- Repository Pattern
- Dependency Injection

### Frontend
- React.js
- Vite
- JavaScript
- CSS
- React Router

## ✨ Key Features

- **Authentication & Authorization:** User registration, login, and JWT-based authentication.
- **Role-Based Access:** Different access permissions based on user roles.
- **Doctor Management:** Create, view, update, and manage doctors.
- **Patient Management:** Manage patient records and information.
- **Patient Portal:** Dedicated portal for patients.
- **Doctor Portal:** Dedicated doctor-related functionality.
- **Database Management:** SQL Server integration using Entity Framework Core.
- **Clean Architecture:** Separation of concerns across application layers.
- **RESTful API:** Organized API endpoints and structured responses.

## 🏗️ Project Architecture

The backend follows Clean Architecture principles:

```text
Hospital Management System
│
├── Hospital.API
│   ├── Controllers
│   ├── Middlewares
│   └── Program.cs
│
├── Hospital.Application
│   ├── Abstractions
│   ├── DTOs
│   └── Services
│
├── Hospital.Domain
│   └── Entities
│
├── Hospital.Infrastructure
│   ├── Data
│   ├── Repositories
│   └── Security
│
└── Hospital.Client
    ├── src
    │   ├── components
    │   ├── context
    │   ├── pages
    │   ├── routes
    │   └── services
    └── package.json
```

## ⚙️ Getting Started

### Prerequisites

- .NET 10 SDK
- SQL Server
- Node.js and npm
- Visual Studio or VS Code

### 1. Clone the Repository

```bash
git clone https://github.com/omarbelal23/Hospital-Management-System.git
cd Hospital-Management-System
```

### 2. Configure the Backend

Configure your SQL Server connection string and JWT settings using User Secrets or environment variables.

Do not commit production credentials or secret keys.

### 3. Apply Database Migrations

From the solution directory, run:

```bash
dotnet ef database update --project Hospital.Infrastructure --startup-project Hospital.API
```

### 4. Run the Backend

```bash
dotnet run --project Hospital.API
```

### 5. Configure the Frontend

Navigate to the client directory:

```bash
cd Hospital.Client
```

Install dependencies:

```bash
npm install
```

Create a `.env` file based on `.env.example` and configure the API URL:

```env
VITE_API_BASE_URL=http://localhost:5136
```

### 6. Run the Frontend

```bash
npm run dev
```

## 📂 Database

The project uses Microsoft SQL Server with Entity Framework Core Code First migrations.

Database schema changes are managed through migrations.

## 🔐 Security

- JWT-based authentication.
- Role-based authorization.
- Password hashing.
- Environment-based configuration.
- Production secrets should never be committed to source control.

## 👨‍💻 Author

**Omar Belal**

GitHub: [@omarbelal23](https://github.com/omarbelal23)

---

⭐ If you find this project interesting, feel free to explore the repository.
