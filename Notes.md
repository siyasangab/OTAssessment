# Notes

## Overview

I kept the solution focused and practical.

- `OT.Assessment.App` is the API.
- `OT.Assessment.Consumer` reads messages from RabbitMQ and writes to SQL Server.
- `OT.Assessment.Common` holds the shared contract used between projects.
- `OT.Assessment.Data` holds shared data access and shared RabbitMQ setup.

I split the solution like this so each project has one clear responsibility. The API handles HTTP and publishing, the Consumer handles message processing and persistence, Common holds shared contracts, and Data holds shared infrastructure.

## Main design choices

### 1. API publishes, Consumer persists

The POST endpoint does not write directly to the database. It accepts the request, maps it to the shared contract, and publishes it to RabbitMQ.

This keeps the API responsive and keeps database write work in the background service, which is a better fit for this flow.

### 2. Shared contract

I used a shared contract in `OT.Assessment.Common` so the API and Consumer use the same message shape. The contract matches the tester payload exactly, including the JSON property names.

I moved the contract out of `OT.Assessment.Consumer` and into `OT.Assessment.Common` because the message does not belong to the Consumer only. It is the contract between multiple parts of the system.

The API uses it when receiving and publishing the message, the Consumer uses it when reading and processing the message, and the shared data layer uses it when persisting the message.

Keeping it in Common makes that boundary explicit, keeps the message flow consistent across the solution, and removes duplication between projects.

### 3. Shared infrastructure in `OT.Assessment.Data`

I placed shared infrastructure in `OT.Assessment.Data`, especially the SQL connection factory, repositories, RabbitMQ options, and RabbitMQ connection factory.

This keeps the API and Consumer composition roots small and avoids repeating the same setup in multiple places.

### 4. Dapper for data access

I used Dapper because the database needs are small and query driven.

It lets me keep the data access explicit and write the exact SQL needed for the two read endpoints and the insert flow.

### 5. Simple read side

For reads I used one repository for the required queries:

- latest wagers for one player
- top spenders

I kept the read side small on purpose. It is easy to follow, easy to test, and easy to extend if more queries are added later.

## Database choices

I stored the data needed for the required API behavior and reporting queries.

- `Players` stores player level information like `AccountId` and `Username`.
- `CasinoWagers` stores the wager data linked to a player.

I added:

- primary keys
- foreign key from `CasinoWagers` to `Players`
- unique constraint on `TransactionId`
- index for player wager history
- index for top spender query

The schema is designed to support the two GET endpoints efficiently while keeping the insert path lean.

`DatabaseGenerate.sql` is the main database script for recreating the schema.

I also added a runtime database initializer for local convenience. This makes local startup smoother, while `DatabaseGenerate.sql` remains the main schema artifact.

For the SQL connection string, I used the README version as the base and added `TrustServerCertificate=True`.

I added that because in a local setup SQL Server often uses a certificate that is not trusted by default. This keeps local connections simple and avoids certificate trust issues during development. It is a local environment choice, not something I would carry into production unchanged.

## RabbitMQ choices

I used topic exchange settings instead of hard coding queue-only logic.

Even with one consumer, exchange plus routing key keeps the messaging setup clean and gives a better extension point if more subscribers are added later.

I also used the options pattern so host, port, exchange name, routing key, queue name, and credentials are configured in one place.

## Performance

The implementation is tuned around the tester workload. The main points are:

- exchange declaration is not done on every publish
- per-message logging is kept low in the hot path
- RabbitMQ transport objects are reused instead of recreated for every request

This keeps the POST path lightweight and helps the API stay responsive during load.

## Final implementation

The final flow is:

- the API receives casino wager events
- the API publishes the event to RabbitMQ
- the Consumer reads the message and stores the required data in SQL Server
- the API reads from SQL Server for the player history and top spenders endpoints

The final implementation also keeps shared concerns in shared projects:

- contracts are in `OT.Assessment.Common`
- SQL and RabbitMQ shared infrastructure are in `OT.Assessment.Data`

This gives a clean separation between transport, persistence, and API concerns without making the solution too heavy.

## What I would improve for production

- Add proper automated tests for API, Consumer, and repository behavior.
- Add retry and backoff policies around RabbitMQ and SQL operations.
- Add better observability: structured logs, metrics, tracing, health checks.
- Add dead-letter handling and clearer poison message strategy.
- Review security settings for secrets and connection strings.
- Use a proper migration/versioning approach for database changes.
- Add authentication and authorization if this was a real public API.
- Review whether the runtime DB initializer should stay or only use migrations/scripts.

## Final thoughts

My main goal was to keep the solution clean, readable, and practical.

I avoided over-engineering, but I still separated responsibilities properly:

- API receives and publishes
- Consumer processes and stores
- Common shares contracts
- Data shares infrastructure and SQL access

I also treated load handling as part of the implementation, not as an afterthought. The solution is built to process the tester workload and still support the required GET endpoints.
