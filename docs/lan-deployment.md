# LAN Deployment
Development binds to `http://localhost:5000`. For a controlled LAN deployment, copy the LAN template and review firewall rules before binding to `http://0.0.0.0:5000`. Do not hard-code private IP addresses in source.

## Phase 2 database deployment

Run PostgreSQL on the trusted LAN server or same machine as the KantinPOS server. WPF clients require only the server base URL. Database credentials remain on the server and are supplied by environment variables, user secrets, or local untracked configuration.
