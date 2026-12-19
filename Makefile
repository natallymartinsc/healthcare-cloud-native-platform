# Convenience targets (Linux, macOS, WSL, CI). On Windows without make, run the commands directly.
PROFILE ?= core
DOTNET_SERVICES := patient-service device-service api-gateway

.PHONY: env up down logs ps test test-dotnet test-web smoke

env: ## Create .env from the example if missing
	@test -f .env || (cp .env.example .env && echo "Created .env - replace the placeholder passwords.")

up: env ## Build and start the profile, waiting for health checks
	docker compose --profile $(PROFILE) up -d --build --wait

down: ## Stop containers (data volume is kept)
	docker compose --profile $(PROFILE) down

logs:
	docker compose --profile $(PROFILE) logs -f --tail=100

ps:
	docker compose --profile $(PROFILE) ps

test: test-dotnet test-web

test-dotnet:
	@for s in $(DOTNET_SERVICES); do (cd services/$$s && dotnet test) || exit 1; done

test-web:
	cd frontend/shell && npm ci && npx ng test --watch=false

smoke:
	scripts/smoke-test.sh
