CREATE INDEX IF NOT EXISTS ix_outbox_delivery_external_message
  ON outbox_delivery(external_message_id)
  WHERE external_message_id IS NOT NULL;
