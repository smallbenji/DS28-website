# Offentlig hjemmeside

## Status

Under opbygning. Hjemmesiden på distriktssommerlejr.dk flyttes fra WordPress
til HQ (DS-162). Arbejdet sker i epicen DS-161 med DS-163 til DS-170.
Opdelingen efter værtsnavn, layoutet, en statisk forside og 404-siden er
bygget (DS-163). Resten af planen er ikke bygget.
Mockups af siderne ligger uden for repositoryet i designprojektet
`ds-design/hjemmeside`.

## Nuværende adfærd

- distriktssommerlejr.dk og www.distriktssommerlejr.dk kører på WordPress
  uden for dette repository. DNS peger endnu ikke på HQ.
- WordPress logger ind via HQ som OpenIddict-klient. Adgang kræver
  `WordPressEditor` eller `WordPressAdmin`, se [security.md](../security.md).
  Klienter uden `ds28:required_app_roles` kræver de samme roller.
- HQ har en flise til WordPress-login, se
  [admin-exports.md](admin-exports.md).
- Website svarer på to sæt værtsnavne fra konfigurationen `Hosts:Hq` og
  `Hosts:Site`. Produktion: `hq.distriktssommerlejr.dk` for HQ og
  `distriktssommerlejr.dk`, `www.distriktssommerlejr.dk` og
  `ny.distriktssommerlejr.dk` for hjemmesiden. Lokalt: `hq.localhost` og
  `localhost` for HQ og `ds28.localhost` for hjemmesiden. Opstarten fejler,
  hvis en af listerne er tom, eller et navn står i begge.
- `HostRoutingConvention` giver alle controllers i området `Site` hjemmesidens
  værtsnavne og alle andre controllers HQ's. Hangfire-dashboardet, SignalR-hubben,
  `/mcp`, MCP-metadata, `/beta`-redirecten og SPA-fallbacken er begrænset til
  HQ's værtsnavne. OpenIddicts stier under `/connect` og `/.well-known`
  håndteres af middleware før routingen og giver derfor 404 på hjemmesidens
  værtsnavne via et særskilt tjek i `Program.cs`. Statiske filer i `wwwroot`
  serveres på alle værtsnavne. Et ukendt værtsnavn får 404.
- Traefik sender kun `ny.distriktssommerlejr.dk` til Website ud over HQ. Apex
  og www kommer med ved DNS-skiftet (DS-169).
- Hjemmesiden er området `Areas/Site` med `SiteController`: en statisk forside
  på `/` og en catch-all, der viser 404-siden med status 404. Layoutet har
  header med logo, menu (kun Forside indtil videre) og knap til HQ samt en
  bund. Linket til HQ er `DS:PublicBaseUrl`.
- Styling ligger i `wwwroot/site/css/site.css` uden build-trin og er taget fra
  mockuppen. Rye og Roboto Slab (latin, fra Fontsource) ligger i
  `wwwroot/site/fonts` med licenser, og billederne i `wwwroot/site/img`. Siden
  henter intet fra andre domæner og sætter ingen cookies.

## Beslutninger

- Oprindeligt udkast: hjemmesiden bygges i et CMS, eksempelvis WordPress, med
  rollebaseret adgang, så PR, IT og eventuelt andre kan redigere indhold uden
  hjælp fra IT.
- 2026-12-08, DS-162: WordPress erstattes af en hjemmeside, der kører fra HQ.
  Mange sider skal alligevel vise data fra HQ, og WordPress giver for lidt
  kontrol. Afløser udkastets WordPress.
- 2026-12-08, DS-162: HQ bliver på hq.distriktssommerlejr.dk. De offentlige
  værtsnavne serveres af samme Website-container og adskilles i routingen
  efter værtsnavn. API, `/mcp`, `/hangfire` og SPA-fallbacken svarer kun på
  hq-værtsnavnet. Værtsnavnene står i konfigurationen.
- 2026-12-08, DS-162: Siden renderes på serveren med Razor (MVC-controllers og
  views) i et område `Areas/Site` i `DS.Backend`, ikke i et separat projekt.
  Den bruger ikke Vue. Om enkelte Vue-komponenter eller HTMX tages i brug
  senere, er ikke besluttet.
- 2026-12-08, DS-162: Styling tages fra mockuppen som almindelig CSS uden
  build-trin. Skrifttyper hostes selv, og siden sætter ingen cookies.
- 2026-12-08, DS-162: Indhold redigeres i HQ med Nuxt UI's editor (`UEditor`,
  TipTap). Brødteksten gemmes som HTML og renses på serveren mod en
  tilladelsesliste, når den gemmes.
- 2026-12-08, DS-162: Specialsider som tilmelding og aktivitetskatalog er
  kodede Razor-sider, der læser direkte fra HQ's services. De har forrang for
  CMS-siderne.
- 2026-12-08, DS-162: Redirect mellem www og apex håndteres i nginx, ikke i
  appen. Gamle WordPress-stier sendes videre med 301 fra appen.
- 2026-12-08, DS-162: Før DNS-skiftet vises siden på et midlertidigt
  værtsnavn, ny.distriktssommerlejr.dk.
- 2026-12-08, DS-162: Redigeringsadgang bygger på `WordPressEditor` og
  `WordPressAdmin`. Rollerne omdøbes til `SiteEditor` og `SiteAdmin`, når
  WordPress er lukket, med expand/contract.
- 2026-12-08, DS-163: Værtsnavnene står i `Hosts:Hq` og `Hosts:Site` og
  håndhæves med host-metadata på endpoints (`RequireHost` og en
  MVC-konvention), ikke med en separat pipeline.
- 2026-12-08, DS-163: OpenIddicts stier lukkes på hjemmesidens værtsnavne.
  Ellers ville discovery-dokumentet angive hjemmesiden som issuer.
- 2026-12-08, DS-163: Traefik får kun forhåndsvisningsnavnet nu. Regler for
  apex og www venter til DNS-skiftet, så Let's Encrypt ikke forsøger at udstede
  certifikater til navne, der stadig peger på WordPress.
- 2026-12-08, DS-163: Lokalt dækker udviklercertifikatet kun `localhost`, så
  hjemmesiden ses over HTTP på `http://ds28.localhost:<port>`.

## Plan

DS-163 er bygget. Resten er ikke bygget. Hvert punkt er ét kort og én pull
request.

| Kort | Indhold |
| --- | --- |
| DS-163 | Opdeling efter værtsnavn, Traefik-labels, layout, CSS, skrifttyper, statisk forside og 404 |
| DS-164 | `site_page` og `site_redirect`, services, HTML-rensning, catch-all-route og OutputCache |
| DS-165 | Redigering i HQ: liste, editor, forhåndsvisning, udgivelse, billeder og menu |
| DS-166 | Nyt fra lejren: liste, enkelt indlæg og nyheder på forsiden |
| DS-167 | Specialsider: tilmeldingsstatus, aktivitetskatalog, priser og transport |
| DS-168 | `sitemap.xml`, `robots.txt`, meta- og OG-tags, canonical-URL og WordPress-redirects |
| DS-169 | Flytning af indhold fra WordPress og DNS-skift |
| DS-170 | Fjernelse af WordPress-klienten og -flisen og omdøbning af rollerne |

Foreslået datamodel, ikke vedtaget i detaljer: `site_page` med slug (unik),
type (side eller nyhed), titel, resumé, HTML-brødtekst, hovedbillede, status
(kladde eller udgivet), udgivelsestidspunkt, menuplacering og
SEO-beskrivelse, og `site_redirect` med gammel og ny sti. Billeder genbruger
den eksisterende fillagring.

Nye afhængigheder: HtmlSanitizer (NuGet) til rensning af brødteksten.

## Åbne spørgsmål

- Om apex eller www er det kanoniske værtsnavn.
- Hvem der ud over `WordPressEditor` og `WordPressAdmin` skal kunne redigere,
  fx PR.
- "Mød staben": samtykke til at vise navne og billeder, og om data hentes fra
  stillingerne i HQ.
- Om der skal være statistik (i så fald uden cookies) eller en kontaktformular
  (antiforgery, rate limit og spambeskyttelse).
- Om de eksisterende `AllowAnonymous`-API'er stadig skal være åbne, når
  specialsiderne læser data på serveren.
- Hvad der sker med fallback-kravet for OpenIddict-klienter uden
  `ds28:required_app_roles`, når WordPress-rollerne omdøbes.

## Kodehenvisninger

- `src/DS.Backend/Program.cs`
- `src/DS.Backend/Routing/HostSettings.cs`
- `src/DS.Backend/Routing/HostRoutingConvention.cs`
- `src/DS.Backend/Areas/Site`
- `src/DS.Backend/wwwroot/site`
- `src/DS.Backend/appsettings.Production.json`
- `src/DS.Backend/Controllers/AnonymousController.cs`
- `src/DS.Backend/Controllers/ApiControllers/RegistrationSettingsApiController.cs`
- `src/DS.Domain/Roles.cs`
- `docker-compose.yaml`
