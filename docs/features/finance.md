# Økonomi

## Status

Økonomitræets database, API og læsevisning er implementeret (DS-74, DS-76).
Deltagerpriserne redigeres under Økonomi (DS-79). Redigering af træet,
automatisk beregnede poster og faktureringsoversigten er ikke bygget endnu
(DS-17).
Deltagelsesdage (DS-72) er beskrevet i
[groups-registration.md](groups-registration.md). Aktiviteternes budget ligger
fortsat i `activity_budget` og er skrivebeskyttet i HQ.

## Nuværende adfærd

- Hver aktivitet kan have ét budget i `activity_budget`, som vises
  skrivebeskyttet på aktivitetsdashboardet. Der er ingen brugerflade til at
  tildele budgetter.
- Spejdernes deltagelsesdage registreres i den endelige tilmelding.
- Systemadministrator, lejrchef og kasserer har `FinanceView` og
  `FinanceManage`. Kasserer har
  også `ActivityView` og `ExportsView`, men ikke `ActivityAdmin`. Der er
  endnu ingen redigering af økonomitræet eller faktureringsoversigt.
- Økonomi i HQ's navigation åbner `/finance` for brugere med `FinanceView`.
  Overblikket viser budget, realiserede beløb, kategorisummer og resultat.
  Summer omfatter udfyldte beløb; nul vises som nul og tomme beløb forbliver
  tomme. Resultatet vises, når der er beløb på begge sider for den kolonne.
- API'et `GET /api/v1/finance/tree` kræver `FinanceView` og returnerer
  kategorier og poster med deres relationer, uden summer. Indtægter og
  Udgifter er to faste typer, men kategorierne oprettes af brugerne.
  `POST`/`PUT` på `categories` og `entries` kræver også
  `FinanceManage`. En ændring kræver den senest læste version og afvises
  med en konflikt ved samtidige ændringer. Flytning og sortering er ikke
  del af API'et endnu (DS-77).
- Deltagerpriserne for hel uge, halv uge og enkelte dage ligger i
  `participant_price` i hele kroner. En pris, der ikke er sat, findes ikke som
  række og vises som "Ikke fastsat". De vises i "Deltagerpriser" nederst på
  `/finance`, hvor brugere med `FinanceManage` kan rette dem. Brugere med kun
  `FinanceView` ser dem uden at kunne rette. `GET api/v1/participant-prices`
  kræver `FinanceView` og `PUT` kræver også `FinanceManage`. Priserne vises
  på hjemmesiden med en prisberegner, se [website.md](website.md).
- `Material.Price` er katalogvarens budgetpris pr. enhed som `decimal` og
  gemmes som `numeric(10, 2)`. Indkøb og materialeønskers priser er også
  `decimal`, se Materialer i [database.md](../database.md).

## Beslutninger

- Oprindeligt udkast: tildel aktiviteter budgetter, eksportér forbrug og
  deltagerantal pr. dag og gruppe, og undersøg fakturering til grupper.
- 2026-11-21, DS-17: Økonomimodulet skal afløse lejrchefens manuelle regneark
  til budget og regnskab med struktureret data, ikke et regneark i HQ. Afløser
  afgrænsningen til aktivitetsbudgetter og udtræk af forbrug. Arbejdet er delt i
  DS-72 til DS-82.
  - Data er et træ med Indtægter og Udgifter øverst og brugeroprettede
    kategorier og underkategorier i flere niveauer. Kategorier hardkodes ikke.
  - Hver post har budget og realiseret som `decimal` i DKK. Tomt er ikke 0.
    Summer beregnes op gennem træet og gemmes ikke. En post kan kobles til en
    aktivitet.
  - `activity_budget` flyttes ind i træet, så aktivitetens budget har én
    kilde. Budgetændringer må ikke påvirke aktivitetens godkendelse.
  - Ingen import af regnearket. Lejrchefen flytter tallene manuelt, så
    redigering skal være hurtig (inline, tastatur, flytning og sortering).
  - Nye roller `FinanceView` og `FinanceManage` til lejrchef og kasserer.
    Kassereren får også `ActivityView` og `ExportsView`, ikke `ActivityAdmin`.
  - Deltagerpriser for hel uge, halv uge og dag. Deltagerbetaling beregnes som
    indtægt ud fra tilmeldte deltagere og priser.
  - Kassereren skal se, hvad hver gruppe skal faktureres for: antal pr.
    pristype og beløb pr. gruppe uden spejdernes navne. Excel-udtræk og selve
    faktureringen er ude af scope foreløbig. Afløser punktet om at undersøge
    fakturering.
  - Materialesystemet skal senere fodre forventet forbrug ind i økonomien
    (DS-82). `Material.Price` er skiftet til `decimal` i DS-131.
  - Ude af scope: bogføring, bilag, moms, bankafstemning, betalinger, udlæg,
    refusion og fakturering.
- 2026-12-08, DS-167: Deltagerpriserne gemmes nu, før resten af
  økonomimodulet, så hjemmesiden kan vise dem. Redigering kræver foreløbig
  `AdminAccess`. Overgangen til `FinanceManage` hører til deltagerprisflowet
  (DS-79).
- 2026-12-20, DS-79: Deltagerpriserne flyttes fra lejrindstillingerne til
  Økonomi og kræver `FinanceView` for at se og `FinanceManage` for at rette,
  så kassereren kan rette dem. Afløser `AdminAccess` fra DS-167. Priserne
  forbliver i hele kroner som besluttet i DS-167, ikke `decimal` som i det
  oprindelige kort. Reglen fra deltagelsesdage til pristype er ikke en del af
  DS-79 og afklares i DS-80.
- 2026-11-23, DS-72: Spejdere uden deltagelsesdage tæller ikke med i
  deltagerbetaling og faktureringsoversigt, men vises som "N spejdere mangler
  dage" pr. gruppe (DS-80, DS-81).

- 2026-12-11, DS-188: Systemadministrator får også `FinanceView` og
  `FinanceManage`. De øvrige gruppers rettigheder ændres ikke.

- 2026-12-11, DS-74: Økonomitræet gemmes som kategorier og poster. Beløb i
  DKK har højst to decimaler; tomme felter gemmes som `NULL`.

## Åbne spørgsmål

- Reglen fra deltagelsesdage til pris: hvornår tæller en spejder som hel
  uge, halv uge eller dage, og hvordan regnes skiftedagen (DS-80).
- Registreres og betaler ledere og hjælpere (DS-97)?
- Særlige priser for ledere eller aldersgrupper? I dag findes kun de tre
  pristyper.
- Kassererens øvrige behov (DS-4).

## Kodehenvisninger

- `src/DS.Domain/Migrations/003_activity.sql`
- `src/DS.Domain/Migrations/038_scout_camp_days.sql`
- `src/DS.Domain/Roles.cs`
- `src/DS.Application/Services/Activities/ActivityService.cs`
- `src/DS.Application/Services/Registration/ParticipantPriceService.cs`
- `src/DS.Backend/Controllers/ApiControllers/ParticipantPriceApiController.cs`
- `src/DS.Frontend/src/Components/ParticipantPrices.vue`
- `src/DS.Frontend/src/Views/FinanceOverview.vue`
