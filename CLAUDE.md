# CLAUDE.md

ModularReservations is a learning project: a cinema ticket reservation system in C# / .NET 10, built as a **modular monolith** with DDD, CQRS and message-based communication between modules. See `README.md` for the full domain description and roadmap.

## How to work with me (read first)

- **The owner writes the code.** Do not write production code, tests or fixes on your own initiative. When asked to review, evaluate only (DDD correctness, invariants, naming, boundaries). Give suggestions or implementations only when explicitly asked.
- Answer in **Polish**, concisely and factually. Code, identifiers and commit messages stay in English.
- If the owner is right, confirm it in one short sentence and move on. If the owner is wrong, say so directly, explain why and show the facts. Do not change your position without new evidence, and do not over-apologize.
- Answer only the question asked. No implementation steps, alternatives or notes about other code unless explicitly requested. If something outside the question looks important, mention it in at most one sentence without details.
- When asked for an example of one thing, show only that thing; describe any related changes in words, not code.
- When asked to check a specific file, review only that file, with no notes about other files.
- In reviews, do not report blank lines or whitespace formatting (double blank lines, missing or extra spaces).
- Commit messages have no `Co-Authored-By` line.
- Deferred work goes to the `Open items` section at the end of this file, not just into the chat.

## Commands

```bash
dotnet build ModularReservations.slnx
dotnet run --project src/Bootstrapper/ModularReservations.Bootstrapper
dotnet test ModularReservations.slnx
```

## Architecture

- Solution file: `ModularReservations.slnx`. Sources in `src/`, tests (xUnit) in `tests/`, mirroring `src/` (so far `Reservations.Domain.Tests`).
- `src/Bootstrapper`: the only Web API host. `Program.cs` registers `TimeProvider.System` (singleton), `IDispatcher` (scoped), controllers (with the module's Api assembly as an application part) and each module through its `Add<Module>(configuration)` extension. Connection strings live in user secrets of the Bootstrapper (`ConnectionStrings:<Module>`). `src/Modules/<Module>`: one module per bounded context, one `csproj` per layer: `Domain`, `Application`, `Infrastructure`, `Api`.
- `src/Shared` has two projects:
  - `Shared.Abstraction` (root namespace `ModularReservations.Shared`, no dependencies): `AggregateRoot`, `DomainException`, `AppException` (message, or message and `innerException` when wrapping another exception), `ICommand`/`ICommandHandler`, `IEvent`/`IEventHandler` (`HandleAsync(event, messageId, ct)`), `IDispatcher` (`PublishAsync(event, messageId, ct)`).
  - `Shared.Infrastructure` (→ `Shared.Abstraction`, EF Core SQL Server, `Microsoft.Extensions.DependencyInjection.Abstractions`, `Microsoft.Extensions.Hosting.Abstractions`):
    - `Dispatcher`: `SendAsync` resolves exactly one `ICommandHandler<T>`; `PublishAsync` resolves handlers by the event's runtime type (`@event.GetType()`) and awaits them sequentially.
    - Exceptions (`Exceptions`), both `sealed` `AppException`s: `ConcurrencyConflictException` (`EntityName`, `EntityId`, the EF exception as `innerException`) and `EventTypeNotFoundException` (`Key`).
    - `EventTypeOptions` (`Messaging`): maps one string key (`<sending module>.<snake_case_name>`) to a list of event types (one per module that handles it) and each type back to its one key; registered per module. `Register` rejects a type that is already registered; `GetTypes(key)` returns the types or throws `EventTypeNotFoundException`.
    - Outbox (`Messaging/Outbox`): `OutboxMessage` (`Type` = key, `Content` as JSON, `OccurredOn`, `ProcessedOn`, `Attempts`, `LimitAttempts` default 20, `ErrorMessage`, `ErrorDate`) and `OutboxProcessor<TDbContext>` (`BackgroundService`, every 2 s, takes up to 35 unprocessed messages without error ordered by `OccurredOn`; per message, in its own scope, deserializes the content into every type registered under the key and publishes each through `IDispatcher` with the outbox message `Id` as `messageId`). An `AppException`/`DomainException`/`JsonException` (except `ConcurrencyConflictException`) from one type is collected and the remaining types are still published; afterwards `ErrorMessage` gets `<assembly of the type>: <message>` entries joined with `;` (no retry), otherwise `ProcessedOn` is set. `EventTypeNotFoundException` sets `ErrorMessage` (no retry); `ConcurrencyConflictException` and other exceptions (including `OperationCanceledException` unless the host is stopping) increment `Attempts` and set `ErrorMessage` once `LimitAttempts` is reached (a retry publishes to every type again; the inbox skips handlers that already handled it).
    - Inbox (`Messaging/Inbox`, `Events`): `InboxMessage` (`Id` = `messageId`, `EventHandlerName`) and `EventHandlerDecorator<TEvent>`, which skips a message already handled by that handler, otherwise adds an `InboxMessage` to the module's `DbContext` and calls the handler (detaching the entry if the handler throws). The entry is saved by the handler's own `CommitAsync`, in the same transaction as its changes.
- Allowed references: Bootstrapper → Api, Infrastructure, Shared.Infrastructure; Api → Application; Application → Domain; Infrastructure → Application, Domain; Domain → Shared.Abstraction; Shared.Infrastructure → Shared.Abstraction. `Shared` references no module. Modules never reference each other; they communicate only through integration events.
- Modules: `Reservations` (implemented), `Payments` (`Payment`, planned), `Ticketing` (`Ticket`, planned).
- `Reservations` layers:
  - `Domain`: aggregates `Screening` (with `Seat` entity) and `Reservation`, domain events, exceptions, repository interfaces.
  - `Application` (→ `Microsoft.Extensions.Logging.Abstractions`): command handlers (`ReserveSeat`, `ConfirmReservation`, `ExpireReservation`, `CancelReservation`), domain event handlers (`SeatReserved`, `ReservationExpired`, `ReservationCancelled`), integration events (`IntegrationEvents`: `ReservationConfirmedIntegrationEvent`, `IntegrationEvents.ReservationCancelled.ReservationCancelledEvent`, and `PaymentCompleted/PaymentCompletedEvent` with `PaymentCompletedEventHandler`, which confirms the reservation), `AppException`s (`ReservationNotFound`, `ScreeningNotFound`), `IUnitOfWork`.
  - `Infrastructure`: `ReservationsDbContext` on SQL Server (schema `reservations`, own migrations history table, `OutboxMessages` and `InboxMessages` tables; namespace `DbContextReservations`, since a namespace named like a type breaks the code EF generates for migrations), entity configurations, migrations, repositories, `UnitOfWork` (the only place that calls `SaveChangesAsync`; turns the events of tracked aggregates into `OutboxMessage`s, clears them and saves everything in one `SaveChangesAsync`; translates `DbUpdateConcurrencyException` into `ConcurrencyConflictException`), `ExpireReservationJob` (`BackgroundService`, every minute, own DI scope per command; `AppException`/`DomainException` logged as warning and skipped), `OutboxProcessorReservationsJob` (`OutboxProcessor<ReservationsDbContext>`), registration in `Extensions.AddReservations` (every event handler wrapped in `EventHandlerDecorator`, own event types registered in `EventTypeOptions` as `reservations.<name>`, `PaymentCompletedEvent` as `payments.payment_completed`).
  - `Api`: `ReservationsController` (`POST api/reservations` reserves a seat and returns the generated `ReservationId`, `PUT api/reservations/cancel`).
- Event Storming board (source of truth for flows): https://miro.com/app/board/uXjVEQmpYLs=/ . Cyan stickies are out of scope.

## Domain conventions

- Aggregates are created only through static factory methods (`Create`) that validate every invariant. Constructors are private; setters are private; state changes only through domain methods.
- Aggregates reference each other by `Guid` id only. One transaction changes one aggregate; aggregates are coordinated by events (eventual consistency).
- The domain never reads the clock. Current time is passed in as `now`. All dates are `DateTime` with `Kind = Utc` (use `TimeProvider.GetUtcNow().UtcDateTime` in Application).
- Domain events are added with `AddEvent` after a successful state change, carry data taken from the aggregate's own state, and are saved to the outbox by `UnitOfWork.CommitAsync` in the same transaction as the aggregate; `OutboxProcessor` publishes them. Application code does not publish events itself.
- Every successful path of an event handler (including early `return`s) ends with `CommitAsync`, since that is what saves the inbox entry; otherwise the message is processed again.
- Errors are exceptions deriving from the abstract `DomainException` (in `Shared`). Each concrete exception is `sealed`, lives in `<Module>.Domain/Exceptions` (subfolders per aggregate; exceptions used by both aggregates stay in the root), builds its own message from its data and exposes that data as properties only where something reads them (tests, logging, API error mapping). Do not throw `ArgumentException` or `InvalidOperationException` from the domain.
- Repository interfaces live in `Domain`; implementations in `Infrastructure`.
- `ReservationStatus` starts at 1; default (0) is never valid.

## Decisions already made (do not reopen without a reason)

- Reservation state machine: `Pending → Confirmed` (payment completed), `Pending → Expired` (after `ExpirationDate`, 15 minutes after `ReservationDate`), `Confirmed → Cancelled` (user cancels after paying). Every method rejects a call from any other status with `InvalidReservationStatusException`.
- A declined payment does not cancel the reservation (the user can pay again until it expires). Cancelling releases the seat and refunds the payment.
- `Reservation.Create` rejects a reservation dated in the future or already expired. `Screening.ReserveSeat` validates its own rules (date set and UTC, before the screening starts, non-empty user id, seat exists).
- The background job runs every minute and loads only `Pending` reservations with `ExpirationDate` earlier than now.
- Optimistic concurrency uses the field each state change goes through as the token: `Reservation.Status` and `Seat.IsReserved` (`IsConcurrencyToken()`), no `rowversion`. This covers the race between the expiring job and a payment confirming the same reservation.
- When `Reservation.Create` fails in `SeatReservedEventHandler`, the handler releases the seat (compensation, logged as warning) and does not rethrow. If the screening is not found, it logs an error and commits without rethrowing, since a retry cannot help.
- Integration events between modules: each module keeps its own integration event classes (separate from domain events); the contract is the key and the JSON shape, never a shared type. The receiving module registers its own class under the sending module's key; the sending module's `OutboxProcessor` delivers it.
- Payment retry: the same `Payment` aggregate is retried. Only `Declined` allows another attempt, with a different payment method chosen by the user.
- Out of scope: catalog and screening scheduling, user registration, notifications, ticket scanning, ticket annulment after a cancelled reservation.

## Open items

- A payment that arrives after the reservation expired (`ConfirmReservation` throws, no path on the board).
- Not decided yet: the role of `ReservationConfirmedIntegrationEvent` and `IntegrationEvents.ReservationCancelled.ReservationCancelledEvent` in Reservations. The outbox stores domain events, so the JSON shape receivers see is that of `ReservationConfirmedEvent`/`ReservationCancelledEvent`, and these classes are not used yet.
- `Dispatcher.PublishAsync` awaits the handlers of one type sequentially, so an exception in one handler still blocks the remaining handlers of the same type.
- Not decided yet: whether `ConfirmReservation` takes `now` and rejects calls after `ExpirationDate`.
- Api: `UserId` comes from the request body for now (anyone can act on another user's reservation); take it from the token claims once auth exists.

## graphify

- **graphify** (`~/.claude/skills/graphify/SKILL.md`) - any input to knowledge graph. Trigger: `/graphify`
When the user types `/graphify`, invoke the Skill tool with `skill: "graphify"` before doing anything else.

This project has a knowledge graph at graphify-out/ with god nodes, community structure, and cross-file relationships.

Rules:
- For codebase questions, first run `graphify query "<question>"` when graphify-out/graph.json exists. Use `graphify path "<A>" "<B>"` for relationships and `graphify explain "<concept>"` for focused concepts. These return a scoped subgraph, usually much smaller than GRAPH_REPORT.md or raw grep output.
- If graphify-out/wiki/index.md exists, use it for broad navigation instead of raw source browsing.
- Read graphify-out/GRAPH_REPORT.md only for broad architecture review or when query/path/explain do not surface enough context.
- After modifying code, run `graphify update .` to keep the graph current (AST-only, no API cost).
