# Integration configuration - current release

Keep credentials in .NET User Secrets for local Development or private hosting environment variables for Production. User Secrets are local development storage, not an encrypted production vault. A colon in a .NET key becomes a double underscore in an environment variable. Never paste values into chat, Git or documentation. The following is a key inventory, not live credentials.

| Component | Configuration keys | Current use |
|---|---|---|
| SQL Server | `ConnectionStrings:SqlServer` | Local Windows Authentication; hosted SQL login configured privately |
| Demo bootstrap | `Demo:Seed`, `Demo:Password` | False by default; enable only for isolated controlled demo setup with a unique password |
| Stripe | `Stripe:SecretKey`, `Stripe:WebhookSecret`, `Stripe:FrontendUrl` | Sandbox test mode; hosted HTTPS origin |
| Media provider | `Media:Provider`, `Media:StoragePath` | B2 for current hosted uploads; local and Azure alternatives |
| B2 | `Media:B2:Endpoint`, `Media:B2:Region`, `Media:B2:Bucket`, `Media:B2:KeyId`, `Media:B2:ApplicationKey` | Private bucket; scoped credentials; HTTPS S3-compatible endpoint |
| Azure alternative | `Media:AzureConnectionString`, `Media:AzureContainer` | Not active |
| Video | `Media:FfmpegPath` | Configured locally; blank on hosted environment |
| Recovery | `Recovery:FrontendUrl`, `Recovery:DevelopmentPickup`, `Recovery:SmtpHost`, `Recovery:SmtpPort`, `Recovery:SmtpUsername`, `Recovery:SmtpPassword`, `Recovery:From` | Gmail SMTP configured; hosted pickup false |
| Certificate | `Certificate:FontPath` | Optional installed Unicode font path; PDF uses iTextSharp.LGPLv2.Core |

## Stripe sandbox

`PaymentsController` uses HTTP calls to Stripe Checkout, not an installed Stripe SDK. The server calculates prices, supports 1-20 distinct published courses, optionally applies an active coupon (1-90%), and prevents duplicate owned/pending course purchases. Payments use EGP minor units. Free-only carts enroll without Stripe. Paid sessions create pending payment records and fulfillment requires a valid signed webhook. Code handles `checkout.session.completed` with paid status, and `checkout.session.expired`; other event types are acknowledged without fulfillment. The configured dashboard may subscribe to additional events, but that does not mean the application handles them. Local listener (if needed):

```powershell
stripe listen --events checkout.session.completed,checkout.session.expired --forward-to http://localhost:5080/api/payments/webhook
```

Use the corresponding private local signing secret; hosted endpoint is `https://eduhub-depi.somee.com/api/payments/webhook`. Never use real card details for demo payments.

## Backblaze B2

`MediaStorage` routes new uploads by provider, storing `b2:` or `azure:` prefixes for cloud objects. `BackblazeStorage` uses AWS SDK for S3 with explicit B2 credentials, a private bucket and HTTPS. GET URLs expire after 20 minutes. `MediaController` checks access before generating lesson URLs. CORS must permit the applicable browser origin; the reported hosted origin is the HTTPS Somee domain. Local legacy media is not automatically copied to B2. The tracked `demo.mp4` remains a local fallback. Do not expose a bucket-wide key or public bucket.

## Gmail and video

Recovery uses `SmtpClient` with configured sender/credentials; Gmail configuration used port 587 and an app password. Recovery tokens expire after 30 minutes. A generic success message is not proof of actual email delivery. Development pickup optionally writes .eml files under the system temp directory. Production should use real SMTP only. FFmpeg is optional: with a path it transcodes to H.264/AAC MP4 and can generate a cover, otherwise the validated file is stored as supplied. Encoding is synchronous with a single concurrent slot and a five-minute process timeout.

`Configure-Integrations.ps1` is a historical helper for Stripe/Azure/email/video/certificate options; configure B2 keys separately. The tracked JSON examples contain placeholders only and must remain free of live secrets.
