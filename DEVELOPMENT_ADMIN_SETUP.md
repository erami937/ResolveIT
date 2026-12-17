# Development-only temporary administrator setup

The application seeds the `Admin`, `Technician`, and `Employee` roles in every
environment. It creates the temporary administrator account only when
`ASPNETCORE_ENVIRONMENT=Development`.

The temporary administrator credentials are read from configuration. They
must never be committed to source control.

## Configure credentials with User Secrets

From the project directory, run:

```bash
dotnet user-secrets set "DevelopmentAdmin:Email" "dev-admin@example.com"
dotnet user-secrets set "DevelopmentAdmin:Password" "ReplaceWithAUniqueStrongPassword1!"
```

The password must satisfy the application's Identity password policy: at least
8 characters with an uppercase letter, lowercase letter, and digit.

Then start the application with the Development environment:

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run
```

The startup seeder creates the Admin role if necessary, creates the temporary
administrator account if it does not exist, and assigns the Admin role. If the
configured email already exists, the existing account is assigned the Admin
role; its password is not changed.

The optional User Secrets keys `DevelopmentAdmin:FirstName` and
`DevelopmentAdmin:LastName` can be used for a newly created account.

## Configure credentials with environment variables

Alternatively, set:

```bash
export DevelopmentAdmin__Email='dev-admin@example.com'
export DevelopmentAdmin__Password='ReplaceWithAUniqueStrongPassword1!'
export ASPNETCORE_ENVIRONMENT=Development
dotnet run
```

Both `DevelopmentAdmin:Email` and `DevelopmentAdmin:Password` must be
configured. If only one is configured, startup fails with a configuration
error.

## Create a permanent administrator account

The temporary administrator is only a bootstrap account:

1. Start the application with the temporary credentials.
2. Register the permanent account through `/Account/Register`.
3. Sign in with the temporary administrator account.
4. Open `/RoleManagement`.
5. Assign the `Admin` role to the permanent account.
6. Sign out, sign in with the permanent account, and verify Admin access.

The permanent account should be registered as an Employee first and promoted
only through the server-side Admin role-management action.

## Remove the temporary setup

1. Remove the Development-only block from `Program.cs`:

   ```csharp
   if (app.Environment.IsDevelopment())
   {
       await IdentitySeeder.SeedDevelopmentAdminAsync(
           app.Configuration,
           userManager,
           roleAssignmentService,
           logger);
   }
   ```

2. Remove `SeedDevelopmentAdminAsync` from `Data/IdentitySeeder.cs` if it is no
   longer needed.

3. Remove the temporary credentials from User Secrets:

   ```bash
   dotnet user-secrets remove "DevelopmentAdmin:Email"
   dotnet user-secrets remove "DevelopmentAdmin:Password"
   dotnet user-secrets remove "DevelopmentAdmin:FirstName"
   dotnet user-secrets remove "DevelopmentAdmin:LastName"
   ```

4. Remove the temporary account from the SQLite database only after verifying
   that the permanent administrator can sign in. Replace the email below with
   the temporary account email:

   ```bash
   sqlite3 HelpDesk.db \
     "DELETE FROM AspNetUsers
      WHERE NormalizedEmail = upper('dev-admin@example.com');"
   ```

   `AspNetUserRoles` uses a cascading foreign key, so its role-link rows are
   removed when the temporary user is deleted. If the temporary email was
   already an existing account, do not delete it; remove only the Admin role
   assignment and restore its previous role.

The temporary setup is not executed when `ASPNETCORE_ENVIRONMENT` is
`Production`.
