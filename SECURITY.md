# Security Policy

Enigma Draw is a desktop diagram editor that opens files other people made and pastes what other
applications put on the clipboard, so a defect in how it reads them can reach your machine through a
diagram you were sent. Vulnerability reports are taken seriously and handled with priority.

## Supported versions

Security fixes are provided for the latest released version. Enigma Draw follows
[Semantic Versioning](https://semver.org/), and users are encouraged to stay current with the newest
release.

| Version | Supported          |
|---------|--------------------|
| 1.2.x   | :white_check_mark: |

## Reporting a vulnerability

**Please do not report security vulnerabilities through public GitHub issues, discussions, or pull
requests.** Public disclosure before a fix is available puts every user at risk.

Instead, use **GitHub's private vulnerability reporting**:

1. Go to the repository's **Security** tab.
2. Select **Report a vulnerability** to open a private advisory.
3. Include as much detail as you can — the affected version, the component involved, a description of
   the issue, and, where possible, a minimal reproduction (a `.edraw` file, for instance) and its
   impact.

This keeps the report private between you and the maintainers while it is triaged and fixed.

## What to expect

- Your report will be acknowledged and triaged as promptly as possible.
- The issue will be investigated and, once confirmed, a fix prepared and released.
- Coordinated disclosure is preferred: please allow a reasonable period for a fix to ship before any
  public discussion of the vulnerability.
- Your contribution will be credited in the resulting advisory unless you ask to remain anonymous.

## Scope

Reports concerning the way Enigma Draw reads `.edraw` files and clipboard content, writes diagrams and
PNG or SVG exports, and keeps its settings and log are in scope, as are the installers built from
`packaging/`. What a reader does with an untrusted file is documented in
[docs/file-format.md](docs/file-format.md). Because Enigma Draw is built on
[Avalonia](https://avaloniaui.net/) and draws with SkiaSharp, issues rooted in those libraries should
also be reported to their projects.
