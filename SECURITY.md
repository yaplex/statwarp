# Security Policy

## Reporting a vulnerability

Please do not open a public issue for security problems. Report them privately through
[GitHub private vulnerability reporting](https://github.com/yaplex/statwarp/security/advisories/new).

Include what you found, the steps to reproduce it, and the StatWarp version. I'll reply as soon as I can.

## Scope

StatWarp reads and writes another program's memory by design, so that is not a vulnerability.
In scope: problems in StatWarp itself, such as unsafe handling of input, or a release
file that doesn't match the source.

## Supported versions

Only the [latest release](https://github.com/yaplex/statwarp/releases/latest) is supported.
