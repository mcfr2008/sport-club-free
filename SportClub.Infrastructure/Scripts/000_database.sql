-- The database of Sport Club (docs/ERD.md §0).
-- utf8mb4 for Thai text; _0900_ai_ci so usernames, codes and searches ignore case.
-- Every script is safe to run again: CI and db-migrate run the whole set on every start.

CREATE DATABASE IF NOT EXISTS sportclub_db
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_0900_ai_ci;
