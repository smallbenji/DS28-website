# Offentlig hjemmeside

## Status

Under opbygning. Hjemmesiden på distriktssommerlejr.dk flyttes fra WordPress
til HQ (DS-162). Arbejdet sker i epicen DS-161 med DS-163 til DS-170, DS-175
til DS-178 og DS-9.
Opdelingen efter værtsnavn, layoutet, en statisk forside og 404-siden er
bygget (DS-163). Indholdssider med API, HTML-rensning og cache er bygget
(DS-164), og sider og nyheder redigeres i HQ (DS-165). Hjemmesiden følger
version 2 af designet (DS-196 til DS-210): forsiden, nyheder, Praktisk info,
Mød staben, tilmelding, aktivitetskatalog, priser, transport, kontakt,
sikkerhed, program, HQ FAQ (DS-178) og almindelige sider. Udvalgene til Mød
staben kan markeres i organisationsdiagrammet (DS-176), og stabslisten styres
i HQ (DS-177). Metadata, flytning fra WordPress og DNS-skift mangler (DS-168
til DS-170). Mockups af siderne ligger uden for repositoryet i designprojektet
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
- `/robots.txt` på hjemmesidens værtsnavne beder alle crawlere om at holde sig
  væk fra hele siden. HQ's værtsnavne er ikke berørt.
- Hjemmesiden er området `Areas/Site` med `SiteController`: en statisk forside
  på `/` og en catch-all, der viser en udgivet side af typen `Page` med samme
  slug og ellers 404-siden med status 404. Kodede sider har forrang, fordi
  catch-all har lavest prioritet. Nyheder vises ikke af catch-all.
- En almindelig side har landskabet øverst med titel og resumé, "Senest
  opdateret", forsidebilledet og brødteksten. Har den mindst to overskrifter
  (h2), vises boksen "På denne side" med links til dem. Overskrifternes id'er
  og tabellernes kolonnenavne på mobil sættes ved visning
  (`SitePageOutline`) og gemmes ikke i databasen.
- Alle sider bruger `_StreetLayout` med logo, menu, knap til HQ og bund.
  Menuen er Forside, Tilmelding, Program, Praktisk info, Nyt fra lejren, Mød
  staben og Kontakt os efterfulgt af udgivne sider med en menuplacering,
  sorteret efter placering og titel (`SiteStreetMenuViewComponent`). Sider med
  adressen på et fast menupunkt eller under Praktisk info gentages ikke. På
  smalle skærme er menuen en knap, der også virker uden JavaScript. Linket
  til HQ er `DS:PublicBaseUrl`.
- Hver side vælger sit hus eller landskab øverst med en `SiteScene`. Husene er
  SVG-partials i `Views/Shared/Scene`, og ikonerne hentes fra
  `wwwroot/site/img/ikoner.svg` med `<site-icon>`.
- Bunden linker til DS28 HQ, Praktisk info, Tilmelding, HQ FAQ og Kontakt os
  og til Privatlivspolitik (`privatlivspolitik`) og Cookiepolitik (`cookiepolitik`), når der findes en
  udgivet CMS-side med den adresse (`SiteFooterLinksViewComponent`).
- Udvalgene til Mød staben er stillinger i organisationsdiagrammet, der er
  markeret i `site_staff_area` med offentligt navn, rækkefølge, logo og
  eventuelt antal ledige pladser. De sættes i fanen Hjemmeside i stillingens
  skuffe på `/org` og gennem `SiteStaffAreaApiController` på
  `api/v1/site/staff-areas` (liste, sæt og fjern). Begge kræver
  `SiteStaffManage`, som kun ligger på gruppen `SysAdmin`. Logoet uploades
  som `SiteImage`.
- Stabslisten ligger i `site_staff_member` og styres på `/site/stabsliste`
  i HQ og gennem `SiteStaffApiController` på `api/v1/site/staff` (liste,
  sæt og fjern), som kræver `SiteStaffManage`. Listen viser alle brugere, der
  beklæder en stilling, som hverken er systemstillingen eller en personlig
  assistent, med profilbillede, stilling og udvalg. En person på listen har
  hele navnet, en titel, et distrikt og en rækkefølge. Titlen er stillingens
  titel og distriktet spejdergruppens, medmindre de er rettet på listen. Har en person flere stillinger, bruges den, hvis udvalg står
  først, og stillinger uden udvalg sidst.
- Kortene, menuen og bunden er defineret i `SiteNavigation`. Adresserne på
  sider, der endnu ikke findes, er de adresser, editoren foreslår ud fra
  titlen.
- Styling ligger i `wwwroot/site/css` uden build-trin og er taget fra
  mockuppen. `gade.css` er fælles, og hver sidetype har sin egen fil.
  Rye og Roboto Slab (latin, fra Fontsource) ligger i `wwwroot/site/fonts` med licenser, og billederne i `wwwroot/site/img`. Siden
  henter intet fra andre domæner og sætter ingen cookies. Et hovedbillede
  hentes fra HQ's offentlige fil-URL.
- Sider og nyheder ligger i `site_page`, se [database.md](../database.md).
  `SitePageApiController` på `api/v1/site/pages` kræver `WordPressEditor`
  eller `WordPressAdmin` og har liste, hent, opret, ret, udgiv, afpublicér og
  slet (soft delete). Ændringer gemmes som kladde eller ændrer den udgivne
  side direkte. Der er ingen separat kladdeversion af en udgivet side.
- Nyt fra lejren: `/nyt` viser udgivne nyheder som avisen "Tydal Tidende",
  nyeste først og stort på side 1, 9 pr. side med `?side=` og sidetal.
  `/nyt/{slug}` viser en nyhed med dato, titel, resumé som ingress,
  hovedbillede og brødtekst, tre andre seneste nyheder ved siden af og links
  til den ældre og nyere nyhed. En nyhed uden hovedbillede får en tegning af
  lejren i oversigten. "Kopiér link" kræver JavaScript (`site.js`) og er
  skjult uden. Forsiden viser de to nyeste
  nyheder og skjuler avisen, når der ingen er. Datoer vises på dansk i
  dansk tid. En nyhed vises kun, når den er udgivet og udgivelsestidspunktet
  er nået.
- Specialsider er kodede sider, der læser fra HQ. Hver viser en udgivet
  CMS-side med samme adresse som tekst (resumé og brødtekst), så redaktørerne
  kan skrive indholdet. Uden CMS-side vises en kort standardtekst. En
  CMS-side med en specialsides adresse vises kun gennem specialsiden.
  Specialsiderne har stien "Forside · Praktisk info · ...".
  - `/praktisk-info`: samler alt for grupperne. Øverst er et togspor med de
    fire faser, betaling og ankomst, skiftedage og afrejse. Datoerne kommer
    fra lejrindstillingerne og lejrdagene, og en manglende dato står som
    "Ikke fastsat". Den åbne fase er grøn, og ellers er den næste gul.
    Derefter CMS-teksten og tre tavler: "Før lejren", "Under lejren" og
    "Kontakt og nyt". Et kort til en CMS-side, der ikke er udgivet, vises med
    "Kommer snart".
  - `/tilmelding`: trinene langs et togspor: de fire faser med "Åben nu"
    eller "Ikke åben", åbnings- og lukkedato fra lejrindstillingerne, hvad
    man gør, og en knap til HQ på åbne trin. Derefter betaling med frist og
    ankomst og afrejse. Teksterne til faserne ligger i `SiteTimeline`.
  - `/aktivitetskatalog`: aktiviteter, der er godkendt og markeret til
    kataloget, med katalognavn, resumé, beskrivelse, billede, kategorier og
    starttidspunkter. Filtrering på kategori (`?kategori=`) og søgning
    (`?q=`) sker på serveren. Status for ønskerunden eller, når den er åben,
    aktivitetstilmeldingen står øverst. Et kort åbner en dialog med
    beskrivelse og tidspunkter via `popover`, så det virker uden JavaScript.
  - `/priser-og-betaling`: deltagerpriserne for hel og halv uge fra
    `participant_price`, eller "Ikke fastsat", lejrens periode og de to
    halvdele fra lejrdagene, tre trin til betaling og betalingsfristen.
    Prisberegneren er en GET-formular (`?hel=`, `?halv=`, højst 10.000 af
    hver) og åbner først, når begge priser er sat. Prisen for enkelte dage
    vises ikke.
  - `/transport-og-bus`: lejrens adresse med link til Google Maps og
    ankomst, skiftedage og afrejse fra lejrdagene. Busplan, parkering og
    togforbindelse skrives i CMS-teksten. Uden den står der, at oplysningerne
    følger.
  - `/mod-staben`: stabslisten som en plakatvæg grupperet efter udvalg i
    udvalgenes rækkefølge. En plakat viser profilbilledet skåret til 4:5
    eller initialerne, udvalgets logo i hjørnet, hele navnet, titlen og
    distriktet, sorteret efter rækkefølgen på stabslisten og navn. Mail og
    telefonnummer vises ikke. Kun personer på stabslisten, der stadig
    beklæder en stilling, som kan stå på listen, vises. Personer, hvis
    stilling ikke ligger under et udvalg, står sidst under "Øvrige". Et udvalg
    med ledige pladser får en wanted-plakat med antallet. Et udvalg uden
    personer og uden ledige pladser vises ikke. Filterknapperne er links med
    `?omraade=` og en adresse dannet af udvalgets navn som i editoren. En
    ukendt værdi viser alle. "Er dette dig?" og boksen "Vi søger frivillige"
    linker til `kontakt-os#frivillig`. Siden har stien "Forside" og står i
    menuen.
  - `/hq-faq`: de udgivne spørgsmål fra `site_faq_item` som
    sammenklappelige `<details>` i den valgte rækkefølge, hvert med et anker
    `#faq-<id>`. Uden spørgsmål står der, at de lægges ind snart. Ved siden af
    er en boks med knapper til Kontakt os og HQ.
  - `/program`: de udgivne dage som faner, og den valgte dag delt i Morgen
    (05-10), Dag (10-18), Aften (18-22) og Nat. Punkter kun for ledere har
    mærkatet "Ledere". `?dag=2028-07-18` vælger en dag. Ellers vises dagen i
    dag eller den første. "Udskriv alle dage" giver én side pr. dag og vises
    kun med JavaScript. Uden udgivne dage står der, at programmet er på vej.
  - `/sikkerhed-og-forstehjaelp`: 112 med adresse og sætninger på tysk,
    politi, lægevagt og giftlinje, fire korte vejledninger og råd om
    forberedelse, bål og telte. Siden giver 404, og kortet på Praktisk info
    står som "Kommer snart", indtil CMS-siden med samme adresse er udgivet.
    CMS-teksten vises lige under numrene og skal have lejrens vagtnummer,
    mødested, førstehjælpens sted og åbningstid og nærmeste skadestue.
  - `/kontakt-os`: natscenen med lejrbålet, lejrens mail som et postkort og
    kort om HQ, frivillige (`#frivillig`) og sletning af data. Linket til
    privatlivspolitikken vises, når den er udgivet.
- Forsiden har hovedgaden som menu, hvor hvert hus fører til sin side. På
  mobil står husene to og to. "Det skal I gøre nu" viser den åbne fase med
  nærmeste frist, ellers den næste, der åbner, ud fra flagene og
  tilmeldingens datoer. Derefter kommer nedtælling til ankomsten, et togspor
  med datoerne, "Tydal Tidende" med de to nyeste nyheder og natscenen med
  kontakt. `SiteTimeline` samler flag, datoer og lejrdage, og nedtællingen
  skjules, når der ingen lejrdage er. Alt beregnes på serveren uden
  JavaScript.
- Sæsontema: siden skifter selv udseende efter datoen i dansk tid, jul
  1.-27. december og nytår 28. december-2. januar (`SiteSeason`). Layoutet
  sætter `data-tema` på `<html>` og henter `sæson.css` og `sæson.js`, som ikke
  hentes resten af året. Skiftet ved midnat kan være op til fem minutter
  forsinket på grund af cachen.
  - Pynten er SVG-partials i `Views/Shared/Season` med samme navne og
    koordinater som husene i `Shared/Scene`. Flyttes et hus, skal pynten
    følge med. Husene øverst på siderne, på forsiden og i "Videre ned ad
    gaden" får pynt. Landskabet har en udgave til hvert tema
    (`landskab-jul.svg` og `landskab-nytår.svg`), som skal rettes, når
    `landskab-rolig.svg` ændres.
  - Farver og pynt virker uden JavaScript. `sæson.js` tegner sne eller
    fyrværkeri på et canvas og laver pauseknappen ved logoet. Et klik på
    himlen sender en raket op i nytårstemaet. Ved reduceret bevægelse står alt
    stille, og knappen vises ikke.
  - Pauseknappens valg gemmes i `sessionStorage` (`ds28-stop`), først når den
    besøgende trykker på den. Det skal stå i cookiepolitikken.
  - `?tema=jul`, `?tema=nytår` og `?tema=ingen` viser et tema uden for
    sæsonen. Valget følger ikke med til næste side.
- Ændringer af tilmeldingsflag, lejrdage, deltagerpriser, aktiviteters
  godkendelse og katalogvisning rydder hjemmesidens cache, så de vises med
  det samme. Det gør ændringer af udvalg, stabslisten, stillinger og
  stillingernes personer i organisationsdiagrammet også, og når en bruger
  rettes eller slettes eller får nyt profilbillede. Et nyt profilbillede
  vises først, når det er konverteret til WebP. Indtil da vises
  initialerne.
- I HQ står "Hjemmeside" i sidebaren for brugere med `WordPressEditor` eller
  `WordPressAdmin`. `/site` viser sider og nyheder hver for sig med status,
  menuplacering og seneste ændring. `/site/:id` (og `/site/new`) er editoren:
  titel, resumé, brødtekst, type, adresse, menuplacering,
  udgivelsestidspunkt, hovedbillede og SEO-beskrivelse. Adressen foreslås ud
  fra titlen, indtil den rettes. Typen kan ikke ændres efter oprettelse.
  Knapperne er Gem, Udgiv (gemmer først), Afpublicér og Slet. Editoren
  advarer, før man forlader den med ændringer, der ikke er gemt.
- Fanen "HQ FAQ" på `/site` viser spørgsmålene i den rækkefølge, de står
  på hjemmesiden, med status og seneste ændring. Pilene flytter et spørgsmål
  op eller ned. "Nyt spørgsmål" og et klik på et spørgsmål åbner en dialog med
  spørgsmål, svar (samme editor som sider) og "Udgivet". Dialogen kan også
  slette spørgsmålet. `SiteFaqApiController` på `api/v1/site/faq` har liste,
  opret, ret, sæt rækkefølge (`PUT order` med alle id'er) og slet og kræver
  `WordPressEditor` eller `WordPressAdmin`. Hver ændring rydder hjemmesidens
  cache.
- Fanen "Program" på `/site` viser lejrdagene med overskrift, antal punkter og
  status. Et klik åbner en dialog med dagens overskrift, beskrivelse, punkter
  (tidspunkt, titel, beskrivelse, ikon, kun for ledere) og "Udgivet".
  `SiteProgramApiController` på `api/v1/site/program` henter alle dage og
  gemmer én dag samlet (`PUT {campDayId}`) og kræver `WordPressEditor` eller
  `WordPressAdmin`.
- Brødteksten skrives i `SiteRichTextEditor.vue` (Nuxt UI's `UEditor`) med
  overskrifter på niveau 2 til 4, fed, kursiv, understregning, links,
  lister, citat og billeder. Links skal starte med `https://`, `http://`,
  `mailto:`, `tel:` eller `/`. Billeder uploades som `SiteImage`, er
  offentlige og indsættes med HQ's absolutte fil-URL, fordi `/api` ikke
  svarer på hjemmesidens værtsnavne. Billeder får tom alt-tekst og kan ikke
  beskæres eller skaleres i editoren.
- Forhåndsvisningen viser formularens indhold i en iframe med hjemmesidens
  CSS (`gade.css` og `indhold.css`), uden top og bund. Den ligner en
  almindelig side, også når siden er en nyhed eller tekst til en specialside.
  Iframen har `sandbox="allow-same-origin"` uden `allow-scripts`, så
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
- 2026-12-08, DS-175: Menuen og Praktisk info følger mockuppen i
  `ds-design/hjemmeside`. Specialsiderne ligger under Praktisk info og står
  ikke i topmenuen. Afløser DS-167's beslutning om, at en CMS-side med en
  specialsides adresse kan stå i menuen.
- 2026-12-08, DS-175: Tilmeldingens datoer skrives ikke i koden, fordi de
  ikke er besluttet. Tidslinjen viser "Ikke fastsat", og datoerne kan stå i
  CMS-teksten på Praktisk info. Lejrens datoer kommer fra lejrdagene.
- 2026-12-08, DS-175: Kort, genveje og links i bunden til sider, der endnu
  ikke findes, vises først, når redaktørerne har udgivet en CMS-side med
  adressen. Så linker siden aldrig til en 404.
- 2026-12-08, DS-176: Mød staben bygger på brugerne i HQ. Udvalgene er
  markerede stillinger i organisationsdiagrammet, og en persons udvalg er den
  nærmeste markerede stilling over eller på personens egen stilling. Afløser
  udkastet i DS-9 med billeder og mails skrevet ind på siden.
- 2026-12-08, DS-176: Kun systemadministratorer må markere udvalg og styre
  stabslisten. Det sker gennem den nye rettighed `SiteStaffManage`, som
  ligger på gruppen `SysAdmin`, så den senere kan gives til andre grupper.
- 2026-12-08, DS-177: Stabslisten viser hele navnet. Personlige assistenter
  kommer ikke på listen for nu.
- 2026-12-08, DS-177: Samtykke til navn og billede er givet mundtligt, så der
  bygges ikke et samtykkeflow nu.
- 2026-12-11, DS-178: HQ FAQ får sin egen datamodel (`site_faq_item`) med
  spørgsmål, svar, rækkefølge og udgivet, og `/hq-faq` bliver en kodet
  specialside under Praktisk info (brugerens valg frem for en
  "Spørgsmål og svar"-blok i editoren). Teksten over spørgsmålene kommer fra
  CMS-siden `hq-faq`. Afløser, at HQ FAQ var en almindelig CMS-side, og at
  kortet, genvejen og linket i bunden først vistes, når den var udgivet.
- 2026-12-11, DS-178: Spørgsmålene slettes helt, ikke med soft delete. De
  indeholder ikke persondata, og der er intet at gendanne til.
- 2026-12-08, DS-163: Lokalt dækker udviklercertifikatet kun `localhost`, så
  hjemmesiden ses over HTTP på `http://ds28.localhost:<port>`.
- 2026-12-11, DS-9: Mød staben er en kodet specialside og ikke en CMS-side.
  Kortet på Praktisk info og forsidens genvej vises derfor altid. Afløser,
  at de kun blev vist, når CMS-siden `mod-staben` var udgivet. CMS-siden
  bruges stadig til teksten øverst, og stabsbilledet fra mockuppen kan stå
  i den som billede.
- 2026-12-11, DS-9: Profilbilleder vises gennem et endpoint på hjemmesidens
  værtsnavn, der kun svarer for personer på Mød staben. De gøres ikke
  offentlige i HQ.
- 2026-12-11, DS-9: Personer på stabslisten, hvis stilling ikke ligger under
  et udvalg, vises sidst under "Øvrige" i stedet for at blive skjult.
- 2026-12-11, DS-9: Filtrene bruger en adresse dannet af udvalgets navn
  (`?omraade=mad-drikke-kiosk`), ikke stillingens id.
- 2026-12-11, DS-9: Mød staben kommer i menuen ved at give CMS-siden
  `mod-staben` en menuplacering, som mockuppens menu viser. Der bygges ikke
  en særskilt menuplads til den.
- 2026-12-11, DS-9: Udvalgenes logoer uploades som PNG, fordi
  billedbehandlingen ikke kan læse SVG. De runde logoer fra designprojektet
  eksporteres derfor til PNG, før de uploades.
- 2026-12-26, DS-195: Hjemmesiden må ikke crawles endnu. Spærringen gælder alle
  hjemmesidens værtsnavne, også apex og www, og skal derfor erstattes af den
  endelige `robots.txt` i DS-168, før DNS skiftes i DS-169.
- 2026-12-26, DS-195: `robots.txt` har både `Disallow: /` og `Disallow: /*`.
  Cloudflare sætter sin egen blok med `User-agent: *` og `Allow: /` ind i
  `robots.txt` på domænet, og ved lige lange regler vinder `Allow`. Den længere
  regel vinder over Cloudflares.
- 2026-12-26, DS-196: Hjemmesiden følger version 2 af mockuppen. Hver side har
  en scene øverst med et hus fra hovedgaden, og alle sider slutter med
  "Videre ned ad gaden". Husene er Razor-partials i `Shared/Scene`, så teksten
  på skiltene kan bruge Rye. Ikonerne er kopieret fra `ds-design/ikoner` til
  `wwwroot/site/img/ikoner.svg` og vises med tag helperen `site-icon`.
- 2026-12-26, DS-196: Menuen er fast og ligger i `SiteNavigation.MenuItems`.
  CMS-sider med en menuplacering kommer efter de faste punkter. Afløser
  DS-165's menu, der kun blev bygget af sidernes menuplacering.
- 2026-12-26, DS-197: Tilmeldingens datoer hentes fra lejrindstillingerne i HQ.
  Afløser DS-175's beslutning om, at datoerne kun kan stå i CMS-teksten.
- 2026-12-26, DS-198: Forsiden beregnes på serveren, også nedtællingen og "Det
  skal I gøre nu". Cachen på 5 minutter er kort nok til, at dagen skifter
  rigtigt. Afløser forsidens genveje fra DS-175.
- 2026-12-26, DS-201: Mockuppets kategorifiltre på nyhederne er ikke bygget,
  fordi nyheder ikke har kategorier. Det står stadig som åbent spørgsmål.
- 2026-12-26, DS-202: Stabsbilledet fra mockuppet har ikke sit eget felt. Det
  kan stå i CMS-teksten til Mød staben, som vises over plakaterne.
- 2026-12-26, DS-203: Aktiviteternes varighed fra mockuppet vises ikke, fordi
  det ikke er besluttet, om den skal være offentlig, se
  [activities.md](activities.md).
- 2026-12-26, DS-204: Siden viser hverken en dagspris eller en forklaring på,
  at den mangler. Dagsprisen findes stadig i HQ. Afløser DS-167's tre priser
  og feltet for deltagerdage i beregneren.
- 2026-12-26, DS-204: Oplysninger, der ikke er besluttet, fx hvad der er med i
  prisen, priser for ledere og regler for afbud, står ikke i koden. De
  skrives i sidens CMS-tekst, når de er besluttet.
- 2026-12-26, DS-205: Mockuppets køreplan, tre måder at komme frem på og regler
  for grej er ikke kodet, fordi transporten ikke er planlagt.
- 2026-12-26, DS-206: Kontakt os er en kodet specialside og et fast punkt i
  menuen. Links til den vises derfor altid. Afløser, at den var en CMS-side.
  CMS-siden `kontakt-os` bruges stadig til tekst på siden.
- 2026-12-26, DS-207: Indholdsfortegnelsen bygges af sidens overskrifter med
  AngleSharp, som følger med HtmlSanitizer. Redaktørerne skal ikke vedligeholde
  den. Mockuppets gule "Kort fortalt" er ikke bygget, fordi editoren ikke har
  en boks til det. Resuméet øverst bruges i stedet.
- 2026-12-26, DS-208: Sikkerhedssiden vises først, når dens CMS-side er
  udgivet. Udgivelsen er stabens godkendelse af rådene, og lejrens egne numre
  og steder skrives i teksten. Førstehjælp vises aldrig med rødt kors.
- 2026-12-26, DS-209: Programmet er data i HQ, knyttet til lejrdagene, og ikke
  en CMS-side. Retter lejrchefen en dato, følger programmet med. Fanen Program
  er et fast punkt i menuen. Under lejren peger "Det skal I gøre nu" på
  programmet, når der er udgivet dage.
- 2026-12-26, DS-209: Mockuppets eksempelprogram er ikke lagt ind, og dagene har
  ikke deres eget billede. Aktiviteternes tidspunkter hentes ikke
  automatisk ind i programmet.
- 2026-12-26, DS-210: Det første design (`_SiteLayout` og `site.css`) er fjernet.
  Afløser udseendet fra DS-163 og DS-175.
- 2026-12-31, DS-211: Hjemmesiden får jule- og nytårstema efter den godkendte
  mockup. Temaet vælges og pynten tegnes på serveren, så det virker uden
  JavaScript. Mockuppens temavælger er ikke bygget, kun `?tema=`.
- 2027-01-01, DS-211: Snefladen bag husene er lavere end i mockuppen på brede
  skærme, og sneen på Kontakt os ligger foran natbilledet, så teksten kan
  læses, og sneen kan ses.

## Plan

DS-168 til DS-170 er ikke bygget. Resten er bygget. Hvert punkt er ét kort og
én pull request.

| Kort | Indhold |
| --- | --- |
| DS-163 | Opdeling efter værtsnavn, Traefik-labels, layout, CSS, skrifttyper, statisk forside og 404 |
| DS-164 | `site_page` og `site_redirect`, services, HTML-rensning, catch-all-route og OutputCache |
| DS-165 | Redigering i HQ: liste, editor, forhåndsvisning, udgivelse, billeder og menu |
| DS-166 | Nyt fra lejren: liste, enkelt indlæg og nyheder på forsiden |
| DS-167 | Specialsider: tilmeldingsstatus, aktivitetskatalog, priser og transport |
| DS-175 | Praktisk info, menu og sti som i mockuppen, links i bunden og forsidens genveje |
| DS-176 | Udvalg i organisationsdiagrammet og rettigheden `SiteStaffManage` |
| DS-177 | Stabslisten: hvem der vises, med navn, titel, distrikt og rækkefølge |
| DS-178 | HQ FAQ: spørgsmål i HQ og sammenklappelige svar på `/hq-faq` |
| DS-9 | Mød staben på hjemmesiden med plakatvæg, filtre pr. udvalg og profilbilleder |
| DS-196 | Fælles layout, scener, menu og bund efter version 2 |
| DS-197 | Tilmeldingens datoer i HQ |
| DS-198 til DS-209 | Siderne efter version 2, se beslutningerne |
| DS-210 | Det gamle design fjernet |
| DS-211 | Jule- og nytårstema, der skifter efter datoen |
| DS-195 | Midlertidig `robots.txt`, der holder crawlere væk, indtil DS-168 |
| DS-168 | `sitemap.xml`, endelig `robots.txt`, meta- og OG-tags, canonical-URL og WordPress-redirects |
| DS-169 | Flytning af indhold fra WordPress og DNS-skift |
| DS-170 | Fjernelse af WordPress-klienten og -flisen og omdøbning af rollerne |

Datamodellen er bygget i DS-164, se [database.md](../database.md). Billeder
genbruger den eksisterende fillagring. HtmlSanitizer (NuGet) er tilføjet til
`DS.Application`.

## Åbne spørgsmål

- Om apex eller www er det kanoniske værtsnavn.
- Hvem der ud over `WordPressEditor` og `WordPressAdmin` skal kunne redigere,
  fx PR.
- Sikkerhed: staben skal godkende rådene på siden og fastlægge vagtnummer,
  mødested, førstehjælp og kontaktperson.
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

- `src/DS.Backend/Areas/Site/SiteScene.cs`
- `src/DS.Backend/Areas/Site/SiteSeason.cs`
- `src/DS.Backend/Areas/Site/Views/Shared/Season`
- `src/DS.Backend/wwwroot/site/css/sæson.css`
- `src/DS.Backend/wwwroot/site/js/sæson.js`
- `src/DS.Backend/Areas/Site/Views/Shared/_StreetLayout.cshtml`
- `src/DS.Backend/Areas/Site/Views/Shared/Scene`
- `src/DS.Backend/Areas/Site/TagHelpers/SiteIconTagHelper.cs`
- `src/DS.Backend/wwwroot/site/css/gade.css`
- `src/DS.Backend/Program.cs`
- `src/DS.Backend/Routing/HostSettings.cs`
- `src/DS.Backend/Routing/HostRoutingConvention.cs`
- `src/DS.Backend/Areas/Site`
- `src/DS.Application/Services/Site/SiteStaffAreaService.cs`
- `src/DS.Application/Services/Site/SiteStaffService.cs`
- `src/DS.Backend/Controllers/ApiControllers/SiteStaffApiController.cs`
- `src/DS.Domain/Migrations/046_site_staff_member.sql`
- `src/DS.Frontend/src/Views/SiteStaff.vue`
- `src/DS.Backend/Controllers/ApiControllers/SiteStaffAreaApiController.cs`
- `src/DS.Domain/Migrations/045_site_staff_area.sql`
- `src/DS.Backend/Areas/Site/SiteNavigation.cs`
- `src/DS.Backend/Areas/Site/Views/Site/Faq.cshtml`
- `src/DS.Application/Services/Site/SiteFaqService.cs`
- `src/DS.Backend/Controllers/ApiControllers/SiteFaqApiController.cs`
- `src/DS.Domain/Migrations/053_site_faq_item.sql`
- `src/DS.Backend/Areas/Site/Views/Site/Program.cshtml`
- `src/DS.Application/Services/Site/SiteProgramService.cs`
- `src/DS.Backend/Controllers/ApiControllers/SiteProgramApiController.cs`
- `src/DS.Domain/Migrations/054_site_program.sql`
- `src/DS.Frontend/src/Components/Site/SiteProgramDays.vue`
- `src/DS.Frontend/src/Components/Site/SiteFaqItems.vue`
- `src/DS.Backend/Areas/Site/Views/Site/PracticalInfo.cshtml`
- `src/DS.Backend/Areas/Site/Components/SiteFooterLinksViewComponent.cs`
- `src/DS.Backend/wwwroot/site/img/info`
- `src/DS.Backend/Areas/Site/Views/Site/News.cshtml`
- `src/DS.Backend/Areas/Site/Views/Site/Registration.cshtml`
- `src/DS.Backend/Areas/Site/Views/Site/Catalog.cshtml`
- `src/DS.Backend/Areas/Site/Views/Site/Prices.cshtml`
- `src/DS.Backend/Areas/Site/Views/Site/Transport.cshtml`
- `src/DS.Backend/Areas/Site/Views/Site/Staff.cshtml`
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
