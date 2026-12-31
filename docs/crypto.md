# Cryptography

This page lists each use of cryptography in Lidget, its algorithm, and who controls it.
Use it to plan an algorithm change, for example to post-quantum key exchange.

Lidget has no cryptographic keys of its own.
It does not set TLS versions, cipher suites, or key-exchange groups. The operating system selects them.

## Uses

| Use | Algorithm | Source | Who controls it |
| --- | --- | --- | --- |
| HTTPS to `api.anthropic.com` and `platform.claude.com` | TLS, from the operating system | `LidgetHttp`, `ClaudeEndpoints` | The operating system and Anthropic |
| HTTPS to GitHub for updates | TLS, from the operating system | `UpdateService` in `Lidget.App` and `Lidget.Daemon`, through Velopack | The operating system and GitHub |
| Check of a downloaded update package | SHA-256, from the release feed | Velopack | The Lidget release and Velopack |
| Check for a change of the Claude login file during a token refresh | SHA-256 | `ClaudeCredentialStore` | Lidget. The value stays in memory. |
| Fingerprint of a session log in the cost cache | SHA-256 | `IncrementalLogScanner` | Lidget |

Lidget sends the Claude access token as it is, and does not decode it.
The Codex CLI makes its own connections. Lidget exchanges only local messages with it.

## TLS key exchange

A hybrid group, such as `X25519MLKEM768`, combines a classical and a post-quantum key exchange.
Lidget needs no change to use one. The operating system and the server must both support it.

| Platform | TLS library | Hybrid key exchange |
| --- | --- | --- |
| Windows | Schannel | See [the TLS groups of Windows 11](https://learn.microsoft.com/en-us/windows/win32/secauthn/tls-supported-groups-in-windows-11-24h2-and-later) for the versions and the settings. |
| Linux | The OpenSSL of the distribution. The AppImage does not contain a copy. | OpenSSL 3.5 and later offer `X25519MLKEM768` by default. |

To see the OpenSSL version on Linux, run `openssl version`.

Do not set `SslProtocols`, cipher suites, or a certificate callback in Lidget.
A fixed value stops Lidget from using the newer defaults of the operating system.

## Change a key or an algorithm

- **Claude login:** Sign in again in Claude Code. Lidget reads the new login at the next refresh.
- **TLS:** Update the operating system. On Linux, start the service again, so that it loads the new OpenSSL.
- **Update packages:** Velopack writes the hashes when `scripts/pack.ps1` or `scripts/pack-linux.sh` makes a release.
  A change of the algorithm needs a new version of the `Velopack` package and of `vpk` in `dotnet-tools.json`.
- **Local hashes:** Change the class in the table. Lidget can calculate each value again from the local files.
