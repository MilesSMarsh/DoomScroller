-- Per-fight extras the server stores with the record so a replay returns the same numbers (boss HP before/after, gate opened).
ALTER TABLE fight_records ADD COLUMN IF NOT EXISTS extra jsonb
