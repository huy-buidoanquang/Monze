ALTER TABLE clan_user_profile
  ADD COLUMN IF NOT EXISTS is_bot BOOLEAN NOT NULL DEFAULT FALSE,
  ADD COLUMN IF NOT EXISTS joined_at TIMESTAMPTZ NULL,
  ADD COLUMN IF NOT EXISTS left_at TIMESTAMPTZ NULL,
  ADD COLUMN IF NOT EXISTS first_seen_at TIMESTAMPTZ NOT NULL DEFAULT now();

CREATE INDEX IF NOT EXISTS ix_clan_user_profile_active_joined
  ON clan_user_profile(clan_id, joined_at, user_id)
  WHERE left_at IS NULL AND NOT is_bot AND joined_at IS NOT NULL;

CREATE INDEX IF NOT EXISTS ix_clan_user_profile_active_display_name
  ON clan_user_profile(clan_id, lower(display_name))
  WHERE left_at IS NULL AND display_name IS NOT NULL;

CREATE INDEX IF NOT EXISTS ix_clan_user_profile_active_clan_nick
  ON clan_user_profile(clan_id, lower(clan_nick))
  WHERE left_at IS NULL AND clan_nick IS NOT NULL;
