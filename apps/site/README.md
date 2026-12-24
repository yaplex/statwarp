# StatWarp website

The public website for StatWarp: a static site built with [Astro](https://docs.astro.build) and
Tailwind CSS. It needs Node.js 22.23.4 or newer.

```powershell
cd apps/site
npm install
npm run dev       # http://localhost:4321/
npm run build     # type check, then build to dist/
npm run preview   # serve dist/
```

- `src/pages/` has one file per page. `src/config/site.ts` has the links and the site address.
- `src/assets/step-*.png` are the app screenshots. Retake them with `apps/desktop/TestTarget` when the UI changes.
- `public/staticwebapp.config.json` sets the 404 page, headers and caching on Azure.

## Deploy to Azure Static Web Apps

1. Merge the site to `main` first, because Azure starts a build as soon as the app is created.
2. In the Azure portal, create a Static Web App with **Source: GitHub**, this repo and branch `main`,
   and these build details:

   | Setting         | Value         |
   | --------------- | ------------- |
   | Build preset    | Custom        |
   | App location    | `./apps/site` |
   | API location    | leave empty   |
   | Output location | `dist`        |

3. Azure commits a workflow file, `.github/workflows/azure-static-web-apps-<name>.yml`, and adds its
   token as a repo secret. Don't rename the file. To deploy only when the site changes, add `paths`
   under both `push` and `pull_request`:

   ```yaml
   paths:
     - 'apps/site/**'
     - '.github/workflows/azure-static-web-apps-<name>.yml'
   ```

4. Set `siteUrl` in `src/config/site.ts` to the site's address (the custom domain, if there is one).
   This turns on canonical URLs, social card images and the sitemap.
5. Add the address to the main `README.md`.
