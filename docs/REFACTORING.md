# Refactorings

| Code smell                                       | Technique                                   | Where                                                      | Commit                                   |
| ------------------------------------------------ | ------------------------------------------- | ---------------------------------------------------------- | ---------------------------------------- |
| Same caller object built 6 times                 | Extract Method                              | backend/Controllers/IssueController.cs, UsersController.cs | 9b25662ff49d63189a940e86648c680f6d778ff4 |
| Login and Register repeat the refresh token code | Extract Method                              | backend/Services/Auth/AuthService.cs                       | 99ecaa76d62232724fbb5cc345478c2c4769edd6 |
| UserResponse built by hand in several places     | Extract Method                              | backend/Services/Users/UserService.cs                      |                                          |
| Repeated numbers (work factor 12, 7 days)        | Replace Magic Number with Symbolic Constant | backend/Services/                                          |                                          |
| Services query the database directly             | Introduce Repository (DAO)                  | backend/Services/                                          |                                          |
| Permission checks written in different ways      | Extract Class (access policy)               | backend/Services/Users, Issues                             |                                          |
