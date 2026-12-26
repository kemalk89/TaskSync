# ADR 001: Custom Registration Endpoint with Email Verification

## Problem
This solution is using ASP.NET Core Identity for managing users. The module provides APIs like `/register` or `/login`.

Before users can register into this app they must confirm their email addresses via email verification code.

However, the `/register` endpoint of ASP.NET Core Identity doesn't offer an extension point to implement this check.

## Solution
The solution is to implement a custom register endpoint. Additionally, disconnect the `/register` endpoint provided by
ASP.NET Core Identity so the email verification step cannot be bypassed by calling it directly.
