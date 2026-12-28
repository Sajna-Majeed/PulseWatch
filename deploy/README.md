# Deployment files

- `api.Dockerfile` publishes PulseWatch.API
- `worker.Dockerfile` publishes PulseWatch.Worker
- `web.Dockerfile` builds the Angular app and serves it with nginx
- `nginx.conf` proxies `/api` to the API container
- `sql-init.sh` applies schema, migrations, and seed data
- `web-config.json` sets the production UI to same-origin `/api`

Use the repository-root `docker-compose.yml` and [docs/DEPLOYMENT.md](../docs/DEPLOYMENT.md).
