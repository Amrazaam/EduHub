> **Historical reference.** This file describes an earlier development stage. For the current source, deployment and verification status, see [FINAL-START-HERE.md](FINAL-START-HERE.md). Do not apply old patches or treat older limitations/test results as current.

# Arabic UI update — EduHub

The original Arabic user flows and SQL Server schema are retained. The UI patch includes only frontend/index.html, frontend/src/main.jsx, frontend/src/style.css, and frontend/public/eduhub-logo.webp. Stop the frontend, back up these files, copy the frontend folder contents into the existing frontend folder (merge, do not delete other files), and run npm run dev. Keep the backend and the original database/media. There are no new npm dependencies.

New: English logo on Arabic screens, Tajawal with system fallbacks, working search in hero, category tiles with live counts, teacher cards and name filter, free course filter, cart/wishlist counters, password visibility, certificate URL copy, success-message styling, RTL layout fixes, removal of the specified checkout explanatory copy and DEPI footer label. The payment integration remains test-only when configured; no fake successful payments. The reference EdNuva public content was reviewed, not private dashboard screens. No copying of its brand or private assets.

Checks here: parsed JSX using TypeScript, parsed CSS using PostCSS, verified logo file and ZIP. No actual .NET/SQL Server or Vite browser regression test here. Full package includes previously prepared Azure/Vercel deployment configuration; the full release requires rebuilding and retesting. The small frontend patch is preferable for the existing working installation.
