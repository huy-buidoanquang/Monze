CREATE TABLE IF NOT EXISTS outbox_observed_message (
  clan_id BIGINT NOT NULL,
  channel_id BIGINT NOT NULL,
  message_id BIGINT NOT NULL,
  canonical_content TEXT NOT NULL,
  created_at_unix BIGINT NOT NULL,
  observed_at TIMESTAMPTZ NOT NULL DEFAULT now(),
  PRIMARY KEY (channel_id, message_id)
);

CREATE INDEX IF NOT EXISTS ix_outbox_observed_message_lookup
  ON outbox_observed_message(clan_id, channel_id, created_at_unix DESC);

CREATE INDEX IF NOT EXISTS ix_outbox_observed_message_observed_at
  ON outbox_observed_message(observed_at);
