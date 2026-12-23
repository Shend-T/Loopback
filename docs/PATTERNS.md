# Design patterns

| Pattern                 | Where                                                                                      | Why we use it                                                                             |
| ----------------------- | ------------------------------------------------------------------------------------------ | ----------------------------------------------------------------------------------------- |
| DTO                     | backend/DTOs/                                                                              | The API sends only the fields the client needs, not database models (no password hashes). |
| Dependency Injection    | backend/Program.cs, backend/Services/                                                      | Controllers depend on interfaces, so an implementation can be swapped or tested.          |
| Service Layer           | backend/Services/                                                                          | Business rules live in one place, and controllers stay small.                             |
| Facade                  | backend/Services/Auth/AuthService.cs                                                       | One simple interface hides the database, password hashing and token creation.             |
| Chain of Responsibility | backend/Program.cs, backend/Middleware/, frontend/src/app/interceptors/auth-interceptor.ts | Each request passes through a chain of handlers, and each does one job.                   |
| Builder                 | backend/Program.cs                                                                         | The app is configured step by step, then built (provided by ASP.NET).                     |
| Unit of Work            | backend/Data/AppDbContext.cs                                                               | All changes are saved together in one SaveChanges call (provided by EF Core).             |
| Observer                | frontend/src/app/services/                                                                 | Components subscribe to Observables and react when data arrives (provided by RxJS).       |
