# Upstream handoff from the test campaign

The test campaign (`scripts/run-test-campaign.ps1`, registry
`tests/traceability/expected-gaps.json`) found defects that Monze cannot close
on its own. Each entry names the upstream source, the evidence, the Monze test
that reproduces it, what Monze does in the meantime and when the Monze side can
change. Original sources were read at Mezon.Net `v1.6.2` / `v1.7.0`, mezon-api
`bcc6e172` and the mezon-proto-server working tree of 2026-10-09; status notes
below reflect the `Mezon.Net 1.12.0` + upstream `mezon-api` fix branches prepared
on 2026-11-29.

## 1. Button click actor is client-supplied (CAND-19, P0, mezon-api)

- **Status:** `mezon-api` fix branch `fix/button-click-actor-id` prepared and verified
  with Go unit test `TestMessageButtonClickOverwritesForgedUserIDFromSession`; awaiting
  upstream PR merge, server deployment, and follow-up SDK actor-trust flip.
- **Source:** `mezon-api/server/api_interactive_message.go:10-23`.
  `MessageButtonClick` forwards the client's `MessageButtonClicked` unchanged,
  `user_id` included. `DropdownBoxSelected` (lines 25-45) replaces `user_id`
  with the session user.
- **Impact:** any member can click as another user. Monze accepts a private
  click only on the exact ephemeral message it sent to that user (block 1).
  The remaining hole needs the owner's ephemeral message id: a forged owner id
  on the owner's own card.
- **Reproduction:**
  - `tests/Monze.Tests.E2E/Areas/ForgedActorTests.cs`
  - `PrivateInteractionDecisionTableTests` (G32, row "R2 message binding, owner id forged")
- **Upstream fix:** set `UserId` from `ctx.UserValue(ctxUserIDKey{})` as the
  dropdown handler does (implemented on `fix/button-click-actor-id`).
- **Mezon.Net side:** `v1.7.0`–`v1.12.0` mark button actors as client-supplied, so
  `RequireServerAuthenticatedActor()` rejects them. Once the server fix is deployed,
  a follow-up SDK release can mark them server-authenticated again.
- **Monze on `1.7.0`–`1.12.0`:** by the user's decision, private buttons no
  longer require a server-authenticated actor. The message binding above is the
  only check, as it effectively was on `1.6.2`.
- **Monze change after the server fix is deployed and a release restores trust:**
  require a server-authenticated actor for every state-changing click, and flip
  the CAND-19 expectation in G32.

## 2. Clan discovery returns at most 100 clans (DEF-06, mezon-api)

- **Status:** `mezon-api` keyset pagination fix branch `fix/list-clan-descs-pagination`
  prepared (honors `limit`, `ORDER BY id ASC`, integer-ID `cursor`, no proto/cache
  schema changes) and verified with 3 Go unit tests; Monze `RefreshClansAsync` now
  paginates across pages using the last clan ID as cursor (`SupportsClanPagination`
  E2E test passes). Remains `open` in `expected-gaps.json` until `mezon-api` merges
  and deploys the pagination fix.
- **Source:**
  - `mezon-api/server/core_clan_desc.go:48-67`: `ClanDescsList` ignores
    `limit` and `cursor` from `ListClanDescRequest`, and appends `LIMIT 100`
    without `ORDER BY`, so the subset is not deterministic.
  - `server/api_clan_desc.go:38-55`: the result is cached per user regardless
    of the request (fixed on `fix/list-clan-descs-pagination` by skipping the single-page
    user cache when a non-empty `cursor` or non-default `limit` is passed).
  - `ClanDescList` has no next-cursor field (keyset pagination uses the last returned
    clan ID as the next request's `cursor`, avoiding a `mezon-protocol` change).
- **Impact:** against an unpatched server, a bot in more than 100 clans never
  discovers the rest. Monze registers every clan returned, loops until a partial or
  non-advancing page is returned, and logs a warning if the server repeats page 1.
  Clans already registered are rejoined at start-up whatever discovery returns.
- **Reproduction:**
  - `tests/Monze.Tests.E2E/Workflows/ScaleDefectWorkflowTests.cs` (`A_bot_in_150_clans_registers_the_100_listed_and_never_sees_50_DEF_06` for unpatched server; `A_bot_in_150_clans_discovers_all_clans_when_server_paginates` for patched server)
  - capacity `BP-8-DEF06`

## 3. Bot send rate versus the documented workload (DEF-13, platform)

- **Source:**
  - `mezon-proto-server/include/ratelimit.h:22-62`: a fixed 1 s window and a
    fixed 60 s window per connection, counting channel and ephemeral message
    sends.
  - `src/config.c:19-20`: the defaults are 60/s and 200/min (keys
    `rate_limit.per_second` and `rate_limit.per_minute`, where 0 disables a
    window). `dev-config.yml` sets 100/s and 500/min.
  - Over the limit, the send is answered with error 429 on the same cid
    (`src/pipeline_channel.c:184-188`).
  - No production value is in the repository.
- **Impact:** the documented workload needs about 240 requests per second
  (200 outbox messages, 20 commands, about 16 reads). The campaign measured
  this in load stage `L-V3-S10`, metrics `requests.*PerSecond`. One bot
  connection may send 200 to 500 messages per minute.
- **Monze behaviour:**
  - Monze paces its 500/min budget evenly; `Mezon:RateLimit:RequestsPerSecond`
    defaults to a sixtieth of it.
  - Bulk outbox delivery uses at most half of the budget.
  - Commands are shed beyond 64 in flight.
  - A 429 on an outbox send is retried with backoff.
- **Needed:**
  - The production `rate_limit` for bot connections. Set
    `Mezon:RateLimit:RequestsPerMinute` no higher than it.
  - Either a higher limit for bot connections, or a decision to shard the
    workload over several bot connections.
- **Until then:** no capacity claim against the documented workload (load
  stages V1 stay KNOWN_GAP DEF-13).

## 4. Agent SSE: no idle detection, no Last-Event-ID (DEF-08, Mezon.Net)

- **Status:** implemented in `Mezon.Net 1.12.0` (`AgentSseManager` now supports
  keepalive-derived `IdleTimeout` and `Last-Event-ID` on reconnect). Monze still
  retains `Infrastructure/Agent/AgentEventStream.cs` because Monze also persists
  the cursor across process restarts; migrating back to `ConnectAgentSseAsync` is
  optional once `1.12.0` is verified against the live Agent server.
- **Source (historical `1.6.2`):** `src/Mezon.Net.Sdk/Agent/AgentSseManager.cs`.
  - `ReadOnceAsync` read on an `HttpClient` with `Timeout.InfiniteTimeSpan`
    and no idle timeout.
  - The request never carried `Last-Event-ID`.
  - `MezonClient.ConnectAgentSseAsync` gave no way to supply an HttpClient.
- **Impact:** a half-open stream loses every Agent event until a restart.
- **Monze behaviour:** Monze runs its own `AgentSseManager` on its own
  `HttpClient` (`Infrastructure/Agent/AgentEventStream.cs`).
  - After two keepalives, a stream silent for three keepalive gaps (at least
    `Mezon:AgentSse:IdleTimeoutSeconds`, default 45) is ended.
  - Reconnects send the id of the last dispatched event. The id is also
    saved next to the message store once every event handed over was
    processed, so the first connect after a restart resumes after it.
  - A server that sends no keepalives is never timed out.
  - Regression: `AgentSseWorkflowTests` `A_half_open_stream_is_replaced_and_resumed_after_the_last_event`, `An_event_published_while_the_bot_is_down_is_replayed_after_a_restart`, `AgentSseResumeTests`.
- **Still unverified on the live Agent server:**
  - its keepalive interval;
  - whether it writes `id:` fields and resumes after `Last-Event-ID`.
  The 2026-10-01 probe saw `connected` and then `disconnect`.

## 5. SQLite write pump stops after one failed batch (CAND-18, Mezon.Net)

- **Status:** fixed in Mezon.Net 1.7.0 (commit `d4d58ce`) and retained in `1.12.0`. A
  failed batch is rolled back, the pump keeps running and the next `FlushAsync`
  reports the failure once. `SqliteMessageStoreFaultTests` now asserts that, and
  `MonzeBot.CloseMessageStoreAsync` logs the reported failure and still closes
  the store. The rest of this section describes 1.6.2.
- **Source:** `src/Mezon.Net.Sdk.Caching.Sqlite/Internal/BatchWritePump.cs`.
  - `DrainQueueAsync` rolls back a failed batch and rethrows (line 132).
  - `RunAsync` (lines 64-79) catches only cancellation, so the pump ends.
  - Later writes queue without bound and are never stored.
  - `FlushAsync` never completes, and `DisposeAsync` waits for it.
- **Reproduction:** `Monze.Tests/SqliteMessageStoreFaultTests.cs` (xfail
  CAND-18).
- **Monze behaviour:** Monze only writes message history.
  - Shutdown bounds flush and close to 5 s each and logs the loss
    (`MonzeBot.CloseMessageStoreAsync`).
  - Regression: `MessageStoreCloseTests`.
- **Upstream fix:** catch per batch, complete or fail that batch's flush
  targets, log, and keep the loop running.

## 6. One message in flight per channel (CAND-20, Mezon.Net)

- **Status:** documented by design in `Mezon.Net 1.12.0` (`ChannelSendQueue` XML docs)
  and in `docs/capacity-gate.md`. Strict per-channel FIFO ordering caps single-channel
  throughput at 1 message per ack RTT; remains `open` as a documented ceiling in
  `LoadStage` (`KNOWN_GAP CAND-20`).
- **Source:** `src/Mezon.Net.Sdk/Caching/ChannelSendQueue.cs`. A
  `SemaphoreSlim(1)` per channel wraps every send, update and reply from
  `Entities/Channel.cs` and `Entities/Message.cs`, so one channel carries at
  most one message per ack round trip.
- **Evidence:** load stage `L-V3L-S10`, 10 outbox channels, ack p50 30 ms.
  - Outbox concurrency 32 gave 155/s (each attempt 151 ms).
  - Concurrency 128 gave 174/s (each attempt 492 ms).
  - The socket receive loop was busy 0.5 % of the time, and the thread pool
    was not queued.
- **Monze:** nothing to change. The outbox is already a pipeline; throughput scales
  linearly with the number of distinct target channels.

## 7. Per-channel message cache grows with the number of channels (CAND-31, Mezon.Net)

- **Status:** **FIXED** in `Mezon.Net 1.12.0` (`MezonClientOptions.MessageCacheCapacity`)
  and wired in Monze via `Mezon:MessageCacheCapacity` (default `16`).
- **Source (historical `1.6.2`–`1.7.0`):** `src/Mezon.Net.Sdk/Entities/Channel.cs` created
  `Messages = new EntityCache<Message>(Options.CacheCapacity)` for every
  channel. `CacheCapacity` (default 512) also sized the clan, channel, role
  and user caches, and nothing bounded the total.
- **Impact before fix:** retained memory grew towards active channels × 512 messages
  (about 0.4 KB each with the protobuf). The 120-minute soak (1,000 clans,
  V3L) gained 84.5 MiB/h of heap in the baseline.
- **Fix:** `Channel.Messages` now uses `MezonClientOptions.MessageCacheCapacity`
  (falling back to `CacheCapacity` when unset). Monze defaults
  `Mezon:MessageCacheCapacity = 16` while preserving a large `CacheCapacity` for
  1,000+ clans, bounding per-channel in-memory messages without shrinking clan or
  channel caches. Verified by the 120-minute soak heap-slope gate (`<= 2 MiB/h`).
