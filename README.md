# Example Package Feed Server

This repository contains an **example implementation** of a package feed server designed to work with Emulate3D. It demonstrates how to build a custom package feed server with authentication and package management capabilities.

> **Note:** This is a reference implementation intended for educational purposes and as a starting point for your own package feed server. It is not production-ready out of the box and should be customized and hardened according to your specific security and operational requirements.

## Table of Contents
- [Prerequisites](#prerequisites)
- [Setup](#setup)
- [Configuration](#configuration)
- [Running the Server](#running-the-server)
- [Authentication](#authentication)
- [API Endpoints](#api-endpoints)
- [Contributing](#contributing)
- [License](#license)

## Prerequisites

Before setting up the Package Feed Server, ensure you have the following installed:

- **.NET 9 SDK** - [Download here](https://dotnet.microsoft.com/download/dotnet/9.0)
- **Visual Studio 2022** (or later) or **Visual Studio Code** with C# extensions (optional but recommended)

## Setup

### 1. Clone the Repository

```bash
git clone https://github.com/RockwellAutomation/ra-emulate3d-package-feed-server-example.git
cd ra-emulate3d-package-feed-server-example
```

### 2. Restore Dependencies

```bash
dotnet restore
```

### 3. Configure Authentication

The server supports two authentication modes: **Basic Authentication** and **OAuth**. See the [Configuration](#configuration) section below for details.

### 4. Build the Project

```bash
dotnet build
```

## Configuration

Configuration is managed through the `appsettings.json` file located in the project root.

### Authentication Settings

#### Basic Authentication (Default)

Basic authentication uses a local SQLite database to store user credentials.

```json
{
  "Authentication": {
    "Mode": "Basic",
    "Basic": {
      "ConnectionString": "Data Source=auth.db",
      "DefaultUser": {
        "Username": "admin",
        "Password": "password123"
      }
    }
  }
}
```

**Important:** Change the default username and password before deploying to production!

#### OAuth Authentication

OAuth authentication supports Google and Microsoft as identity providers.

```json
{
  "Authentication": {
    "Mode": "OAuth",
    "OAuth": {
      "Google": {
        "ClientId": "your-google-client-id",
        "ClientSecret": "your-google-client-secret"
      },
      "Microsoft": {
        "ClientId": "your-microsoft-client-id",
        "ClientSecret": "your-microsoft-client-secret"
      }
    }
  }
}
```

**Setting up OAuth:**
- For Google OAuth setup instructions, see [CloudSetup.md](CloudSetup.md)
- For Microsoft OAuth, configure your application in [Azure Portal](https://portal.azure.com)

### Package Feed Directory

By default, packages are stored in the `PackageFeed` directory relative to the application root. This can be configured through the `IPackageFeedService` implementation.

## Running the Server

### Development Mode

Run the server in development mode with hot reload:

```bash
dotnet run
```

Or use one of the predefined launch profiles:

- **HTTP:** `http://localhost:5228`
- **HTTPS:** `https://localhost:7242`

### Access the API Documentation

When running in development mode, navigate to:
- **Scalar API Documentation:** `https://localhost:7242/scalar/v1`

## Authentication

### Basic Authentication Flow

1. Navigate to `/api/v1/PackageFeed/LoginPage` to access the login page
2. Enter your username and password
3. Upon successful authentication, a cookie will be set for subsequent requests

### OAuth Authentication Flow

1. Get the authentication URL: `GET /api/v1/PackageFeed/GetAuthUrl?provider=google`
2. Navigate to the returned URL in a browser
3. Complete the OAuth flow with your chosen provider
4. Authentication cookie will be set automatically

### Managing Users (Basic Auth)

Create additional users by calling:

```http
POST /api/v1/PackageFeed/CreateUser
Content-Type: application/json

{
  "username": "newuser",
  "password": "securepassword"
}
```

**Note:** You must be authenticated to create new users.

## API Endpoints

All endpoints require authentication unless specified as `[AllowAnonymous]`.

### Authentication Endpoints

- `GET /api/v1/PackageFeed/GetAuthUrl` - Get authentication URL
- `GET /api/v1/PackageFeed/Login` - Initiate OAuth login
- `GET /api/v1/PackageFeed/LoginCallback` - OAuth callback
- `GET /api/v1/PackageFeed/LoginPage` - Basic auth login page
- `POST /api/v1/PackageFeed/BasicLogin` - Basic authentication login
- `POST /api/v1/PackageFeed/CreateUser` - Create new user (Basic auth only)
- `GET /api/v1/PackageFeed/CheckAuthorisation` - Check if authenticated

### Package Management Endpoints

- `GET /api/v1/PackageFeed/GetAll` - Get all packages and versions
- `GET /api/v1/PackageFeed/GetVersions?name={packageName}` - Get all versions of a package
- `GET /api/v1/PackageFeed/Get?name={packageName}&version={version}&resource={resource}` - Get package or resource
- `GET /api/v1/PackageFeed/GetResourceUri?name={packageName}&version={version}&resource={resource}` - Get resource URL
- `POST /api/v1/PackageFeed/Upload` - Upload a new package

### Example Requests

See `PackageFeedServer.http` for example API requests that can be executed directly in Visual Studio or Visual Studio Code with the REST Client extension.

## Contributing

We are currently not accepting contributions at this time.

All queries about this repository should be directed to Emulate3DSupport@rockwellautomation.com.

## License

Permission to modify and redistribute is granted under the terms of the MIT License.
See the LICENSE file for the full license.