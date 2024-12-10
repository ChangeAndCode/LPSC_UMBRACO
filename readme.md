# Next.js + Umbraco Monorepo

This repository contains a modern web application built with Next.js frontend and Umbraco CMS backend.

## Project Structure

```
/
├── lpsc-front/          # Next.js application
├── umbraco/          # Umbraco CMS
└── README.md
```

## Prerequisites

- Node.js 18.x or later
- .NET 7.0 SDK or later
- SQL Server (LocalDB or higher)

## Getting Started

### Frontend (Next.js)

1. Navigate to the frontend directory:
   ```bash
   cd frontend
   ```

2. Install dependencies:
   ```bash
   npm install
   ```

3. Start the development server:
   ```bash
   npm run dev
   ```

The Next.js application will be available at `http://localhost:3000`

### Backend (Umbraco)

1. Navigate to the backend directory:
   ```bash
   cd backend
   ```

2. Restore dependencies:
   ```bash
   dotnet restore
   ```

3. Start the Umbraco application:
   ```bash
   dotnet run
   ```

Umbraco will be available at `http://localhost:[PORT]`

## Development Notes

- The frontend communicates with Umbraco via its headless API
- Environment variables should be configured in:
  - Frontend: `.env.local`
  - Backend: `appsettings.Development.json`

## Git Configuration

This repository comes with pre-configured `.gitignore` and `.gitattributes` files suited for a Next.js + Umbraco monorepo. The `.gitattributes` file ensures proper line endings and text file handling across different operating systems.

## Contributing

1. Create a new branch for your feature: `git checkout -b feature/your-feature-name`
2. Make your changes
3. Push to your branch: `git push origin feature/your-feature-name`
4. Create a Pull Request
