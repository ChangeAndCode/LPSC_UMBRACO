# Next.js + Umbraco Monorepo

This repository contains the backend portion of a modern web application built with Next.js frontend and Umbraco CMS backend.

## Prerequisites

- Node.js 18.x or later
- .NET 7.0 SDK or later
- SQL Server (LocalDB or higher)

## Getting Started

### NextJS frontend (not in this repo)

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

This repository comes with pre-configured `.gitignore` and
`.gitattributes` files suited for a Next.js + Umbraco monorepo. The
`.gitattributes` file ensures proper line endings and text file handling
across different operating systems.

## Environment Variables

The backend application relies on several environment variables for
configuration. These are typically set in the
`appsettings.Development.json` file during development.

### Required Variables

- **ConnectionStrings:umbracoDbDSN**: The connection string for the
    Umbraco database.  This should point to your SQL Server instance.
    Example:
    ```Server=localhost;Database=UmbracoCms;Integrated Security=true;TrustServerCertificate=true```
- **ConnectionStrings:umbracoDbDSN\_ProviderName**: The database provider
    name.  Should be set to `Microsoft.Data.SqlClient`.
- **Email:UserName**: The username for the SMTP server.
- **Email:Password**: The password for the SMTP server.
- **Email:SMTPClient**: The address of the SMTP server.

### Optional Variables

- **Umbraco:CMS:Global:Id**: A unique identifier for the Umbraco
    installation.  A default value is provided.
- **Umbraco:CMS:DeliveryApi:ApiKey**: API key for the Delivery API, you'll need this to call the CMS in the frontend.
- **Cors:PolicyName**: The name of the CORS policy. Defaults to
    `Default Policy`, which doesn't allow much of anything really.
- **Cors:AllowedOrigins**: An array of allowed origins for CORS.  This
    should include the URL of your Next.js frontend application (e.g.,
    `http://localhost:3000`).

## Email Endpoint Usage Examples

### Contact Forms

To send an email using the EmailRequest model, you can make a POST request to
the email endpoint with the following JSON payload.  The `templateName`
should correspond to a template set up in the backend, `contact-form`.  The
`templateData` will be passed to the template for rendering.

#### The `name`, `email`, and `phone` fields are **required** in the `templateData` object for the contact form

```json
{
  "templateName": "contact-form",
  "to": "contact@startup.example.com",
  "templateData": {
    "name": "John Doe",
    "email": "john.doe@example.com",
    "phone": "1234567890",
    "areasOfSpecialization": "Machine Learning",
    "topicsToFollowUp": ["AI Ethics", "Neural Networks"],
    "supportType": "Mentorship"
  }
}
```
