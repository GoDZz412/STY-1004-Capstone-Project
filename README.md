# STY-1004-Capstone-Project
STY-1004-Software Development / Capstone Project

## Run with Docker

Needs Docker Desktop (running). From the repo root:

```bash
docker compose up --build
```

- API + Swagger: http://localhost:8080/swagger (health check: http://localhost:8080/health)
- On first start the API creates the SQL Server database and loads the sample data (8 devices). The data is kept between restarts.
- Stop: `Ctrl+C` or `docker compose down`. Start over with an empty database: `docker compose down -v`.
- The SQL Server password in `docker-compose.yml` is a dev-only default. To use your own, set `MSSQL_SA_PASSWORD`
  (in your shell or in a `.env` file next to `docker-compose.yml`, which git ignores).
