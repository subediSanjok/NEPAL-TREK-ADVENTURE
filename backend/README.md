# Backend (`backend/`) — Single Authoritative Server Folder

All backend code, configuration, database migrations, and tests for **Nepal Trek Adventure** operate exclusively from this folder.

## Planned Stack
- **Runtime:** Node.js 22+ / 24 LTS
- **Language:** TypeScript (strict mode)
- **API:** Express / Fastify REST APIs + Zod request validation
- **Auth:** Argon2id password hashing + short-lived JWT access tokens + rotated refresh tokens
- **Database:** PostgreSQL (`pg` / Prisma) — players, progression, inventory, friends, achievements, economy audit log

## Folder Layout
```
backend/
├── .env.example          # Environment variable template (NEVER commit real .env)
├── sql/                  # PostgreSQL migrations & schema
├── src/
│   ├── config/           # Env parsing & app constants
│   ├── db/               # PostgreSQL pool & repositories
│   ├── middleware/       # JWT auth, rate limiting, error handling
│   ├── routes/           # REST route definitions (/api/v1/...)
│   ├── controllers/      # HTTP request/response handlers
│   ├── services/         # Authoritative game logic (economy, XP, quests, friends)
│   ├── validation/       # Strict input schemas (never trust client values)
│   └── types/            # Shared TypeScript DTOs
└── tests/                # Unit & API integration tests
```
