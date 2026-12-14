# Secon-SBTi

A digital tool for collecting and visualizing sustainability data (SBTi) for Secon

# About the project

SeconScope is a web application developed for Svensk Energi Consult AB (Secon). It simplifies the collection, calculation and visualization of greenhouse gas emissions data for Scope 1, 2 and 3 in accordance with Science Based Targets initiative (SBTi) standards.

The goal is to remove delays caused by manual calculations so Secon can manage its own sustainability reporting, track monthly performance and share environmental impact data with clients and internal stakeholders.

# Built with

Frontend: React, JavaScript

Backend: C#, .NET [Core / 10.0]

Database: 

# How to run the project

To run the project locally, start the PostgreSQL database, then the .NET backend and React frontend. Follow the setup steps in order.

> [!TIP]
> If you ask an AI for help with an error, include the error message and this README so it has the project setup details.

### You need

- Git
- [PostgreSQL](https://www.postgresql.org/download/)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/), LTS version (npm comes with it)
- A terminal. Git Bash or the built-in Terminal on macOS

## 1. Get the code

Clone this repo and switch to the `develop` branch.

## 2. Set up the PostgreSQL database

1. Install PostgreSQL and choose a password for the `postgres` user. Keep it for the backend setup.

2. Create a database called `secon_sbti`. You can use pgAdmin for this.

## 3. Run the database migrations

Run the SQL files in `infrastructure/migrations/` one at a time, in version order (`V1__...`, then `V2__...` and so on), to create the tables. You can run them in pgAdmin's Query Tool. When a new migration is added, run only the new file.

## 4. Start the backend

1. In `backend/`, make a copy of `appsettings.Development.json.example` and name it `appsettings.Development.json`.

2. In the copy, replace `DB_NAME`, `USERNAME` and `PASSWORD` with your database name (`secon_sbti`), `postgres` and your password. The file is listed in `.gitignore` to keep your password out of commits.

3. Open a terminal in `backend/` and run:

   ```
   dotnet run
   ```

   The backend starts at http://localhost:5101, with API documentation at http://localhost:5101/scalar. To run over HTTPS instead, see [Local HTTPS](#local-https-optional-183).

If the backend cannot connect to the database, it stops and prints an explanation, such as an incorrect password or a missing database.

## 5. Start the frontend

1. Keep the backend running and open a new terminal in `frontend/`.

2. Run these commands in order:

   ```
   npm install
   npm run dev
   ```

3. Open http://localhost:5173. Vite forwards `/api` to the backend. If the port is already in use, Vite stops and keeps the configured port unchanged.

   Chrome, Edge and Firefox accept the `Secure` sign-in cookie on http://localhost. Safari may not. If sign-in does not stick there, use another browser or [Local HTTPS](#local-https-optional-183).

The frontend loads its data from the backend, so keep the backend running while you use it. Run `npm install` on first setup and whenever `package.json` changes.

## Starting again later

1. Make sure PostgreSQL is running.
2. Run `dotnet run` in `backend/`.
3. Run `npm run dev` in `frontend/`.

Run any new migration files before starting the backend (see step 3).

## Local HTTPS (optional, #183)

By default both servers run over plain HTTP. Use this setup only when you need to check the application over HTTPS, for example for #183.

1. Run this once per computer in PowerShell:

   ```powershell
   $seconHttpsDirectory = Join-Path ([Environment]::GetFolderPath('UserProfile')) '.aspnet/https'
   New-Item -ItemType Directory -Force -Path $seconHttpsDirectory | Out-Null
   dotnet dev-certs https --trust --export-path (Join-Path $seconHttpsDirectory 'secon-local.pem') --format PEM --no-password
   ```

   Accept the Windows prompt to trust the .NET development certificate. The command saves `secon-local.pem` and `secon-local.key` outside the repository. The key is unencrypted and for local development only. Do not share or commit it. On macOS, run the command in PowerShell 7 and follow the certificate trust prompt.

2. Add this `Kestrel` property at the top level of your existing `appsettings.Development.json`. Keep `ConnectionStrings` and the other properties. Replace `YOUR_USER` with your Windows username. On macOS, use absolute paths under `/Users/YOUR_USER/.aspnet/https/`.

   ```json
   "Kestrel": {
     "Certificates": {
       "Default": {
         "Path": "C:/Users/YOUR_USER/.aspnet/https/secon-local.pem",
         "KeyPath": "C:/Users/YOUR_USER/.aspnet/https/secon-local.key"
       }
     }
   }
   ```

   Separate the properties with a comma. The backend and Vite use the same certificate, and Vite checks the backend certificate against its public certificate. The backend reads this certificate even when it runs over HTTP, so if you delete the certificate files, remove the `Kestrel` property too.

3. Start the backend with `dotnet run --launch-profile https` and the frontend with `npm run dev -- --mode https`, then open https://localhost:5173. Use both HTTPS commands or neither: an HTTP frontend cannot reach an HTTPS backend, and an HTTPS frontend cannot reach an HTTP backend. In HTTPS mode, startup fails if a certificate is missing. Neither server falls back to HTTP.

### Verify local HTTPS

Open https://localhost:5173 and check that there is no certificate warning. Sign in, reload the page, read and save a registration you have permission to change, then sign out. Use the browser's Network and Application tools to check that API requests use HTTPS and the `secon.auth` cookie has `Secure` and `HttpOnly`. In HTTPS mode, the application and API must not be accessible over plain HTTP on these ports.

Run the existing backend tests and `npm run build` in `frontend/`. The frontend build does not need a development certificate. Check certificate trust, TLS handshakes and the signed-in flow with the application running, since an in-memory test client does not check TLS.

Use these certificates and the Vite development server for local development only. Set up hosting, server names and certificates for Secon's agreed environment under #14. Verify HTTPS in that environment before closing #183, and keep the development private key out of deployment.

## Database backup and restore

For PostgreSQL backup and restore commands, prerequisites and the verification record, see [Säkerhetskopiering och återställning](docs/backup-restore.md).
