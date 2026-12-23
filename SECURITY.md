# Security Policy

## Supported Versions

We are actively trying to provide security updates for newer versions of the project.

## Reporting a Vulnerability

We take the security of Beskar.Validation seriously. If you discover a potential security vulnerability, please do not disclose it publicly via GitHub issues. Instead, follow this process:

1. **Private Report:** Submit a private vulnerability report via [GitHub Security Advisories](https://github.com/Beskar-Libraries/Beskar.Validation/security/advisories/new).
2. **Details to Include:**
    * A description of the issue.
    * Potential impact.
    * Steps to reproduce or a Proof of Concept (PoC).
3. **Response Time:** You can expect an acknowledgment of your report within 48-72 hours.

## Our Approach to Security Changes

As with all contributions to this project:
* The maintainer reserves the **exclusive right** to determine if a reported issue constitutes a security vulnerability.
* We reserve the right to accept, reject, or modify any proposed security patches or PRs.
* Any security-related PRs submitted without prior private discussion may be closed to prevent public disclosure of the exploit.

## Best Practices for Users

When using **Beskar.Validation** in your C# projects, we recommend:
* Running the source generator within a controlled build environment.
* Regularly updating to the latest version to receive the most recent security patches.
* Enabling `DisallowLocalhost = true` and `DisallowPrivateIp = true` on `[Url]` attributes accepting outbound webhook or callback URLs, and pairing input validation with DNS/egress controls at the HTTP client layer.
* Preferring `RegexOptions.NonBacktracking` on `[Pattern]` rules handling untrusted user input, or keeping tight `TimeoutMilliseconds` limits.
* Keeping `ValidationOptions.IncludeAttemptedValues = false` (default) in production APIs, and marking secrets, tokens, or payment fields with `[Sensitive]`.
* Keeping `AspNetValidationOptions.ExposeJsonExceptionDetails = false` and `AspNetValidationOptions.RejectNullBody = true` (both default) at HTTP edges.

## Code Integrity

To maintain the security of the codebase, please ensure all contributions follow our coding standard:
* **Indentation:** 3 spaces.
* **Language:** C# (English comments).

---
*Thank you for helping keep Beskar.Validation secure.*
