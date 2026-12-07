-- Accounts: username + password login; registering creates the player. Existing players rows stay
-- as they are; install_id becomes nullable (account players have none). Old rows still load.
ALTER TABLE players ALTER COLUMN install_id DROP NOT NULL;
CREATE TABLE IF NOT EXISTS accounts (
    player_id uuid PRIMARY KEY REFERENCES players(id),
    username text NOT NULL,
    username_normalized text NOT NULL UNIQUE,
    password_hash text NOT NULL,
    created_utc timestamptz NOT NULL DEFAULT now()
);
