# Offentlig hjemmeside

## Status

Under opbygning. Hjemmesiden på distriktssommerlejr.dk flyttes fra WordPress
til HQ (DS-162). Arbejdet sker i epicen DS-161 med DS-163 til DS-170.
Opdelingen efter værtsnavn, layoutet, en statisk forside og 404-siden er
bygget (DS-163). Indholdssider med API, HTML-rensning og cache er bygget
(DS-164), sider og nyheder redigeres i HQ (DS-165), nyhederne vises på
hjemmesiden (DS-166), og specialsiderne for tilmelding, aktivitetskatalog,
priser og transport er bygget (DS-167). Resten af planen er ikke bygget.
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
  på `/` og en catch-all, der viser en udgivet side af typen `Page` med samme
  slug og ellers 404-siden med status 404. Kodede sider har forrang, fordi
  catch-all har lavest prioritet. Nyheder vises ikke af catch-all.
  Layoutet har
  header med logo, menu og knap til HQ samt en bund. Menuen er Forside og
  Nyt fra lejren efterfulgt af udgivne sider med en menuplacering, sorteret efter
  placering og titel (`SiteMenuViewComponent`). Linket til HQ er `DS:PublicBaseUrl`.
- Styling ligger i `wwwroot/site/css/site.css` uden build-trin og er taget fra
  mockuppen. Rye og Roboto Slab (latin, fra Fontsource) ligger i
  `wwwroot/site/fonts` med licenser, og billederne i `wwwroot/site/img`. Siden
  henter intet fra andre domæner og sætter ingen cookies. Et hovedbillede
  hentes fra HQ's offentlige fil-URL.
- Sider og nyheder ligger i `site_page`, se [database.md](../database.md).
  `SitePageApiController` på `api/v1/site/pages` kræver `WordPressEditor`
  eller `WordPressAdmin` og har liste, hent, opret, ret, udgiv, afpublicér og
  slet (soft delete). Ændringer gemmes som kladde eller ændrer den udgivne
  side direkte. Der er ingen separat kladdeversion af en udgivet side.
- Nyt fra lejren: `/nyt` viser udgivne nyheder som opslag på en
  opslagstavle, nyeste først, 9 pr. side med `?side=` og sidetal.
  `/nyt/{slug}` viser en nyhed som et ark med dato, titel, resumé som
  ingress, hovedbillede og brødtekst, efterfulgt af links til den ældre og
  nyere nyhed og tre andre seneste opslag. Forsiden viser de tre seneste
  nyheder og skjuler afsnittet, når der ingen er. Datoer vises på dansk i
  dansk tid. En nyhed vises kun, når den er udgivet og udgivelsestidspunktet
  er nået.
- Specialsider er kodede sider, der læser fra HQ. Hver viser en udgivet
  CMS-side med samme adresse som tekst (resumé og brødtekst), så redaktørerne
  kan skrive indholdet. Uden CMS-side vises en kort standardtekst. En
  CMS-side med en specialsides adresse vises kun gennem specialsiden, og den
  kan stå i menuen.
  - `/tilmelding`: trinene forhåndstilmelding, endelig tilmelding,
    ønskerunde og aktivitetstilmelding med "Åben nu" eller "Ikke åben" fra
    tilmeldingsflagene og en knap til HQ på åbne trin, derefter betaling og
    ankomst og afrejse fra lejrdagene. Der vises ingen frister, fordi datoerne
    ikke er besluttet.
  - `/aktivitetskatalog`: aktiviteter, der er godkendt og markeret til
    kataloget, med katalognavn, resumé, beskrivelse, billede, kategorier og
    starttidspunkter. Filtrering på kategori (`?kategori=`) og søgning
    (`?q=`) sker på serveren. Status for ønskerunden står øverst.
  - `/priser-og-betaling`: deltagerpriserne for halv uge, hel uge og enkelte
    dage fra `participant_price`, eller "Ikke fastsat". Prisberegneren er en
    GET-formular (`?hel=`, `?halv=`, `?dage=`, højst 10.000 af hver) og åbner
    først, når alle tre priser er sat.
  - `/transport-og-bus`: lejrens adresse med link til Google Maps og
    ankomst, skiftedage og afrejse fra lejrdagene.
- Forsiden viser en status for tilmeldingen ud fra de fire flag med link til
  `/tilmelding`.
- Ændringer af tilmeldingsflag, lejrdage, deltagerpriser, aktiviteters
  godkendelse og katalogvisning rydder hjemmesidens cache, så de vises med
  det samme.
- I HQ står "Hjemmeside" i sidebaren for brugere med `WordPressEditor` eller
  `WordPressAdmin`. `/site` viser sider og nyheder hver for sig med status,
  menuplacering og seneste ændring. `/site/:id` (og `/site/new`) er editoren:
  titel, resumé, brødtekst, type, adresse, menuplacering,
  udgivelsestidspunkt, hovedbillede og SEO-beskrivelse. Adressen foreslås ud
  fra titlen, indtil den rettes. Typen kan ikke ændres efter oprettelse.
  Knapperne er Gem, Udgiv (gemmer først), Afpublicér og Slet. Editoren
  advarer, før man forlader den med ændringer, der ikke er gemt.
- Brødteksten skrives i `SiteRichTextEditor.vue` (Nuxt UI's `UEditor`) med
  overskrifter på niveau 2 til 4, fed, kursiv, understregning, links,
  lister, citat og billeder. Links skal starte med `https://`, `http://`,
  `mailto:`, `tel:` eller `/`. Billeder uploades som `SiteImage`, er
  offentlige og indsættes med HQ's absolutte fil-URL, fordi `/api` ikke
  svarer på hjemmesidens værtsnavne. Billeder får tom alt-tekst og kan ikke
  beskæres eller skaleres i editoren.
- Forhåndsvisningen viser formularens indhold i en iframe med hjemmesidens
  CSS. Iframen har `sandbox="allow-same-origin"` uden `allow-scripts`, så
  scripts og formularer i indholdet ikke kører.
- Razor skriver alle Unicode-tegn direkte (`WebEncoderOptions`), så fx "ø"
  ikke bliver til `&#xF8;`.
- Brødteksten renses med HtmlSanitizer, hver gang den gemmes
  (`SiteHtmlSanitizer`). Tilladt er `p`, `br`, `h2` til `h4`, `strong`, `b`,
  `em`, `i`, `u`, `s`, `a`, lister, `blockquote`, `code`, `pre`, `hr`, `img`,
  `figure`, `figcaption` og tabeller, med attributterne `href`, `src`, `alt`,
  `title`, `width`, `height`, `colspan` og `rowspan`, og kun skemaerne `http`,
  `https`, `mailto` og `tel`. Andre elementer fjernes med indhold, også `h1`,
  fordi sidens titel er overskriften.
- Siderne caches med OutputCache i fem minutter pr. værtsnavn og sti. Kun svar
  med status 200 til anonyme forespørgsler caches. Cachen ryddes, når en side
  rettes, udgives, afpubliceres eller slettes. Et fremtidigt
  udgivelsestidspunkt bliver derfor synligt inden for fem minutter.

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
- 2026-12-08, DS-164: API'et til sider bygges sammen med datamodellen, så
  rensning og cache har en indgang. DS-165 bygger kun redigeringsfladen.
- 2026-12-08, DS-164: Brødteksten renses ved gem, ikke ved visning, og
  elementer uden for tilladelseslisten fjernes med indhold. Editoren i DS-165
  skal derfor begrænse overskrifter til niveau 2 til 4.
- 2026-12-08, DS-164: Slugs er a-z, tal og bindestreger, gerne i flere led
  delt med skråstreg. Æ, ø og å er ikke tilladt i adresser.
- 2026-12-08, DS-165: Billeder til hjemmesiden er en ny filtype `SiteImage`,
  som er offentlig og kun kan uploades af redaktører. Afløser, at
  hovedbilledet kunne være en hvilken som helst fil.
- 2026-12-08, DS-165: Menuen bygges af sidernes menuplacering. Der er ingen
  særskilt menuredigering. En ny menuplacering starter på 1.
- 2026-12-08, DS-165: Adresseforslaget translittererer som WordPress:
  æ bliver til ae, ø til o og å til a. Andre bogstaver med accent mister
  accenten.
- 2026-12-08, DS-165: Forhåndsvisningen sker i HQ og viser det, der står i
  formularen, ikke den gemte side. Der er ingen forhåndsvisning på
  hjemmesidens værtsnavn, fordi HQ's login-cookie ikke sendes dertil.
- 2026-12-08, DS-167: Specialsiderne bygges nu, også dem uden data i HQ, og
  gøres klar til data (brugerens beslutning). Teksten kommer fra CMS-sider
  med samme adresse. Tal og datoer opfindes ikke: mangler de, står der, at de
  ikke er fastsat endnu.
- 2026-12-08, DS-167: Prisberegneren og katalogets filtre virker uden
  JavaScript som GET-formularer og links. Siden sætter stadig ingen cookies.
- 2026-12-08, DS-167: Katalogets tidspunkter viser kun starttidspunktet,
  fordi enheden for `activity_timeslots.duration` ikke er dokumenteret.
- 2026-12-08, DS-166: Nyheder ligger under `/nyt/{slug}`, og `nyt` er
  reserveret som første led i adresser. Kategorier, fastgjorte opslag, tags,
  forfatterlinje og "Kopiér link" fra mockuppen er ikke bygget, fordi
  datamodellen ikke har felterne og siden ikke har JavaScript.
- 2026-12-08, DS-164: `site_redirect` oprettes nu, men bruges først af
  redirects i DS-168. Hovedbilledet er en reference til `stored_file`. Upload
  af billeder kommer i DS-165.
- 2026-12-08, DS-163: Lokalt dækker udviklercertifikatet kun `localhost`, så
  hjemmesiden ses over HTTP på `http://ds28.localhost:<port>`.

## Plan

DS-163 til DS-167 er bygget. Resten er ikke bygget. Hvert punkt er ét kort og én pull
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

Datamodellen er bygget i DS-164, se [database.md](../database.md). Billeder
genbruger den eksisterende fillagring. HtmlSanitizer (NuGet) er tilføjet til
`DS.Application`.

## Åbne spørgsmål

- Om apex eller www er det kanoniske værtsnavn.
- Hvem der ud over `WordPressEditor` og `WordPressAdmin` skal kunne redigere,
  fx PR.
- "Mød staben": samtykke til at vise navne og billeder, og om data hentes fra
  stillingerne i HQ. Siden er ikke bygget.
- Transport: om der kommer fælles bus, køreplan og stoppesteder, og om de
  skal ligge som data i HQ eller som tekst på CMS-siden.
- Om nyhederne skal have kategorier, fastgjorte opslag eller tags som i
  mockuppen.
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
- `src/DS.Backend/Areas/Site/Views/Site/News.cshtml`
- `src/DS.Backend/Areas/Site/Views/Site/Registration.cshtml`
- `src/DS.Backend/Areas/Site/Views/Site/Catalog.cshtml`
- `src/DS.Backend/Areas/Site/Views/Site/Prices.cshtml`
- `src/DS.Backend/Areas/Site/Views/Site/Transport.cshtml`
- `src/DS.Application/Services/Site/PublicCatalogService.cs`
- `src/DS.Backend/Areas/Site/Views/Site/NewsPost.cshtml`
- `src/DS.Backend/Controllers/ApiControllers/SitePageApiController.cs`
- `src/DS.Application/Services/Site`
- `src/DS.Domain/Models/SitePage.cs`
- `src/DS.Domain/Migrations/042_site_pages.sql`
- `src/DS.Domain/Migrations/043_site_image_purpose.sql`
- `src/DS.Frontend/src/Views/SitePages.vue`
- `src/DS.Frontend/src/Views/SitePageEdit.vue`
- `src/DS.Frontend/src/Components/Site/SiteRichTextEditor.vue`
- `src/DS.Frontend/src/Services/SitePageService.ts`
- `src/DS.Frontend/src/lib/site.ts`
- `src/DS.Backend/wwwroot/site`
- `src/DS.Backend/appsettings.Production.json`
- `src/DS.Backend/Controllers/AnonymousController.cs`
- `src/DS.Backend/Controllers/ApiControllers/RegistrationSettingsApiController.cs`
- `src/DS.Domain/Roles.cs`
- `docker-compose.yaml`
