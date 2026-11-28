# Mezon.Net handoff

Monze now targets `Mezon.Net.Sdk`, `Mezon.Net.Sdk.Caching.Redis`, and
`Mezon.Net.Sdk.Caching.Sqlite` at `1.12.0` (built and verified from local
`Mezon.Net` branch `feat/monze-sdk-enablers` pending NuGet publication).

## What `Mezon.Net 1.12.0` delivers for Monze

1. **`CAND-31` — Independent per-channel message cache cap (`MezonClientOptions.MessageCacheCapacity`):**
   - `Channel.Messages` now uses `MessageCacheCapacity` (defaulting to `CacheCapacity` when unset) instead of sharing `CacheCapacity` with clan/channel/role/user caches.
   - Monze sets `Mezon:MessageCacheCapacity = 16` while keeping `CacheCapacity` large enough for 1,000+ clans.
2. **F-122 Bot API allowlist enablers (replacing blocked `ListChannelMessagesAsync` and `ListClanUsersAsync`):**
   - `Message` exposes `References`, `SenderAvatar`, `SenderUsername`, and `SenderDisplayName` so reply lookups (`*avatar`, `*ai`) read reference metadata directly without fetching channel history.
   - `MezonClient.UserClanRemoved` exposes `UserClanRemovedData` so Monze removes departing members from its PostgreSQL `clan_member_roster` in real time.
   - `SqliteMessageStore` provides `GetMessagesInRangeAsync` and `GetMessageByIdAsync` for local reply-window history (`*ai`) without `ListChannelMessagesAsync`.
3. **`DEF-08` — `AgentSseManager` idle detection and `Last-Event-ID` resume:**
   - Adds optional keepalive-derived idle timeout (`IdleTimeout`) and `Last-Event-ID` header on reconnect.
   - Monze currently retains `Infrastructure/Agent/AgentEventStream.cs` (which also persists the cursor to disk across restarts) until the published `1.12.0` package is validated against the live Agent server.
4. **`CAND-20` — Documented 1/RTT per-channel FIFO ceiling:**
   - `ChannelSendQueue` documents its intentional `SemaphoreSlim(1)` single-message-in-flight per-channel ordering guarantee (at most 1 send/update/reply per ack RTT per channel).

## Remaining upstream items

The following older items from the `1.6.2` handoff still require separate upstream verification or work before claiming end-to-end zero allocation or complete 1,000-clan recovery:

1. Preserve protobuf frame length; do not trim valid trailing 0x00 bytes.
2. Bound realtime dispatch and outbound send queues while preserving required ordering.
3. Fix pooled buffer ownership and disposal on reconnect and cancellation.
4. Remove fixed response buffer allocations and redundant outbound protobuf copies.
5. Cancel correlation timeout timers after successful completion.
6. Fix ChannelSendQueue prune/dispose races.
7. Verify SQLite write pump backpressure under sustained load (pump continuation after failed batch was fixed in `1.7.0`, `CAND-18`).
8. Repeat Agent SSE reconnect soak against the published `1.12.0` package and live Agent server.
9. Avoid eager nested message decoding when the consumer does not need it.
10. Add benchmarks for frame decode, event bursts, cache hits, reconnect soak and idle memory.
11. Expose a clan-wide voice occupancy snapshot, or a bounded equivalent, so meeting selection does not need one API request per voice channel after reconnect.

Historical builder work completed before `1.6.2`:

- `MessageContentBuilder` and `MessageContentCodec` cover the typed message roots used by the current Mezon UI: text and markers, embeds, action rows, poll metadata, canvas metadata, call logs, message flags and upload metadata.
- Embed fields preserve `shape`, field buttons and unknown field extensions. Component builders accept typed components and `UnknownMessageComponent` for forward-compatible payloads.
- SDK tests cover canonical poll answer objects, call-log metadata, canvas values, legacy marker roots, typed embed inputs, radio `extraData`, embed controls, unknown components, awaited Agent SSE disposal and interaction actor provenance. `MessagePollBuilder` and `MessageCallLogBuilder` now provide typed construction for the remaining root codecs, while `MessageEmbedBuilder.AddInputField` covers the radio/select/input embed-field path used by Mezube. The current focused Release verification is **81 SDK tests** and **61 client tests** passed. The SDK test project still reports existing xUnit analyzer warnings for `ConfigureAwait(false)` usage; they do not fail the test run.

Builder extensions now reject names already owned by typed root, embed, field or markdown properties. The serializer also rejects duplicate typed properties from direct model construction. This prevents duplicate JSON keys while retaining forward compatibility for unknown names. Regression tests cover the builder and direct-model rejection paths.
- Unknown future root properties remain available through the raw extension path. This is intentional so the 1.5.1 builder does not silently discard server fields that were not present in the reviewed UI contract.

The current package gate is satisfied at restore/build level: all Monze package
references and lock files resolve to `1.12.0` (verified locally; publish `Mezon.Net`
`1.12.0` to NuGet before CI restore from public feeds). Live canary and full-stack
performance remain separate gates.

## Interaction actor boundary (`CAND-19`)

In mezon-api `bcc6e172` (and `origin/develop` before the `CAND-19` fix),
`MessageButtonClick` forwards the client's `user_id` unchanged; only
`DropdownBoxSelected` replaces it with the authenticated request-context user
(`server/api_interactive_message.go:10-45`). Mezon.Net `v1.7.0+` (including `1.12.0`)
marks button actors as client-supplied. Monze accepts a private click only on the
exact ephemeral message it sent to that user. A `mezon-api` fix branch
(`fix/button-click-actor-id`) overwrites `in.UserId` from session context; once
deployed and a follow-up SDK release restores `ServerAuthenticated` trust, Monze
can re-enable strict server-authenticated checks for private buttons
(`docs/campaign-upstream-handoff.md`, CAND-19).

Any future backend or SDK change to actor provenance must retain a test that a
forged `user_id` is replaced before the Monze handler is invoked
(`tests/Monze.Tests.E2E/Areas/ForgedActorTests.cs`).

Monze measures only the callback-to-enqueue segment. SDK allocations and the complete
browser to backend to socket path must still be measured separately against the
published package.

## Clan roster bot identity boundary (`CAND-23` / `F-122` — Closed locally in Monze)

The bot API allowlist (`mezon-api` `F-122`) blocks `ListClanUsers` for bot tokens,
and `ClanUserList` previously lacked an authoritative `is_bot` flag. Monze no longer
calls `ListClanUsersAsync`:

- Migration `029_clan_member_roster.sql` persists observed clan members (seeded from
  realtime `ClanUserAdded`, `MessageReceived`, `VoiceJoined`, and `UserClanRemoved`).
- Realtime `ClanUserAdded` carries `UserProfileRedis.IsBot`; observed bot flags are
  persisted in `clan_member_roster` and checked by periodic role-tenure evaluation so
  known bot accounts are skipped while eligible humans are evaluated.
- `UserClanRemovedData` (SDK `1.12.0`) removes departed members from the local roster
  so tenure scans do not evaluate users who have left the clan.
- `Monze.Simulator` enforces `EnforceBotApiAllowlist = true` by default to prevent
  regressions back to `ListChannelMessagesAsync` or `ListClanUsersAsync`.
