# Changelog

## 0.9.0
- First release.
- The `PhoneNumber` converters and model convention, extracted from ZhEaIsNsAaBn.EFCore into their own opt-in package so the core package carries no libphonenumber dependency.
- The default region for national-format numbers is configurable (`ConfigurePhoneNumberProperties( "SA" )`, converter constructor parameter) and defaults to none: stored text must be in international format. The nullable converter no longer falls back to Saudi (`SA`) numbers on its own.
