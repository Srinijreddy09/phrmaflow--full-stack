# PharmaFlow

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-15+-336791?logo=postgresql&logoColor=white)
![Frontend](https://img.shields.io/badge/Frontend-HTML%20%7C%20CSS%20%7C%20JS-F7DF1E?logo=javascript&logoColor=black)

A self-contained .NET 8 full-stack laboratory booking, testing, and management platform backed by PostgreSQL and a zero-dependency vanilla web frontend.

---

## Project Structure

| Directory | Description |
| :--- | :--- |
| `PharmaFlow.Api/` | ASP.NET Core 8 Web API with Entity Framework Core, Repository/Service layers, JWT authentication, Swagger/OpenAPI, and PostgreSQL (`dev` schema). |
| `PHRMAFLOW/` | Static HTML, CSS, and vanilla JavaScript frontend. Requires no `npm` or Node.js dependencies. |
| `global.json` | Pins the .NET SDK version (`8.0.412`). |

---

## Prerequisites

Make sure the following are installed before setting up the project:

1. **[.NET SDK 8.0.412](https://dotnet.microsoft.com/download/dotnet/8.0)** (or a compatible .NET 8 SDK)
2. **[PostgreSQL](https://www.postgresql.org/download/)** running locally on port `5432`
3. **[Python 3](https://www.python.org/downloads/)** (to serve the static frontend over HTTP)
4. **[Git](https://git-scm.com/)**

---

## Running from Scratch (Fresh Clone)

Follow these steps to clone and run the application on a new machine:

### Step 1: Clone the Repository

```powershell
git clone [https://github.com/Srinijreddy09/phrmaflow--full-stack.git](https://github.com/Srinijreddy09/phrmaflow--full-stack.git)
cd phrmaflow--full-stack
```

### Step 2: Configure PostgreSQL

Ensure your PostgreSQL service is running on `localhost:5432`.

By default, the API connects using:
```text
Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=1234
```

If your local PostgreSQL credentials differ, either update `ConnectionStrings:Postgres` in `PharmaFlow.Api/appsettings.Development.json` or set the environment variable before running the API:

```powershell
$env:PHARMAFLOW_CONNECTION_STRING="Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=YOUR_PASSWORD"
```

### Step 3: Restore, Apply Migrations, and Start the Backend API

Open a terminal in the repository root and run:

```powershell
cd .\PharmaFlow.Api
dotnet restore
dotnet ef database update
dotnet run --launch-profile http
```

> **Note:** If `dotnet ef` is not installed globally on your machine, install it once with:
> ```powershell
> dotnet tool install --global dotnet-ef
> ```
> Alternatively, running `dotnet run --launch-profile http` directly will automatically apply pending migrations and seed the default admin account on startup.

Once running:
* **API Base URL:** `http://localhost:5000/api`
* **Swagger UI:** `http://localhost:5000/swagger`

### Step 4: Start the Frontend Server

Keep the backend terminal running, open a **second terminal** at the repository root (`phrmaflow--full-stack`), and run:

```powershell
python -m http.server 5500 --directory .\PHRMAFLOW
```

### Step 5: Open & Log In

1. Open your browser and navigate to **`http://localhost:5500/`**.
2. Sign in with the default seeded administrator credentials:
   * **Email:** `admin@pharmaflow.local`
   * **Password:** `Admin@123`

> **Important:** Do not open the HTML files directly via `file://`. Always serve `PHRMAFLOW/` over HTTP (`localhost:5500`) so browser CORS and API requests work properly.

---

## Configuration Reference

| Setting / Environment Variable | Default Value | Purpose |
| :--- | :--- | :--- |
| `PHARMAFLOW_CONNECTION_STRING` | `Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=1234` | Overrides the default PostgreSQL connection string. |
| `PHARMAFLOW_SEED_ADMIN_PASSWORD` | `Admin@123` | Overrides the password for `admin@pharmaflow.local`. |
| `window.PHARMAFLOW_API_URL` | `http://localhost:5000/api` | Frontend API base URL override (also configurable via `localStorage` key `pharmaflow_api_url`). |

* **Development CORS:** Allows `http://localhost:5500` and `http://127.0.0.1:5500`.

---

## Build Verification

To compile and verify the backend project without starting the server:

```powershell
dotnet build .\PharmaFlow.Api\PharmaFlow.Api.csproj
```
