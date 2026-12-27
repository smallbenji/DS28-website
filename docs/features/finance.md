# Økonomi

## Status

Økonomitræets database, API og læsevisning er implementeret (DS-74, DS-76).
Deltagerpriserne redigeres under Økonomi (DS-79), faktureringsoversigten
pr. gruppe er bygget (DS-81), og deltagerbetaling kan stå som en beregnet
indtægt i træet (DS-80). Fakturagrundlag, ændringer siden grundlaget og
reservationer fra materialebestillinger er bygget (DS-182, DS-184, DS-186,
DS-187). Redigering af træet i HQ (DS-77) er ikke bygget endnu, og resten af
DS-82 afventer materialesystemet.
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
  endnu ingen redigering af økonomitræet.
- Økonomi i HQ's navigation er en gruppe for brugere med `FinanceView`.
  Overblikket viser budget, realiserede beløb, kategorisummer og resultat.
  Indtægter har kolonnerne Budget, Forventet og Modtaget. Udgifter har
  Budget, Reserveret, Realiseret og Disponibelt.
  Summer omfatter udfyldte beløb; nul vises som nul og tomme beløb forbliver
  tomme. Resultatet vises, når der er beløb på begge sider for den kolonne.
- API'et `GET /api/v1/finance/tree` kræver `FinanceView` og returnerer
  kategorier og poster med deres relationer, uden summer. Indtægter og
  Udgifter er to faste typer, men kategorierne oprettes af brugerne.
  Forventet på posten med deltagerbetaling udfyldes ved læsning, se
  nedenfor.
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
- Økonomi i navigationen har to undersider: Overblik (`/finance`) og
  Fakturering (`/finance/billing`). Faktureringsoversigten viser én linje pr.
  gruppe med antal deltagere på hel uge, halv uge og enkelte dage (antal
  spejdere og antal dage), beløbet for hver pristype og gruppens total, samt
  summer for hele lejren. Kassereren fakturerer grupperne i sit eget system.
- `GET /api/v1/finance/billing` kræver `FinanceView` og returnerer kun antal
  og beløb pr. gruppe (gruppenummer, navn og distrikt), aldrig spejdernes
  navne eller andre persondata. Beregningen ligger i
  `ParticipantBillingService.GetBilling`, som også giver deltagerbetalingen i
  økonomitræet (DS-80).
- Hver spejder med mindst én deltagelsesdag får en pristype ud fra sine dage
  sammenlignet med lejrdagene, i denne rækkefølge: præcis alle lejrdage er
  hel uge, præcis dagene i 1. halvdel (1. halvdel og skiftedag) eller præcis
  dagene i 2. halvdel (2. halvdel og skiftedag) er halv uge, og alt andet er
  enkelte dage. Enkelte dage koster antal dage gange dagsprisen, og
  skiftedagen tæller som én dag. Reglen er den samme som periodevalget i den
  endelige tilmelding (`periodOf` i `campDays.ts`).
- Spejdere uden dage tæller ikke med i antal eller beløb, men vises pr. gruppe
  og samlet som "N spejdere mangler dage". Systemet gætter ikke på en periode.
  Ledere og hjælpere tælles ikke med.
- Hvis en pris ikke er fastsat, vises antallet, men beløbet for den pristype
  vises som "Ikke fastsat" og regnes ikke med. Totalen markeres som
  ufuldstændig. En pristype uden deltagere giver 0 kr.
- Brugere med `FinanceManage` kan gemme et fakturagrundlag pr. gruppe på
  `/finance/billing` (`billing_basis`): antal og pris pr. prisgruppe, total,
  tidspunkt og hvem der gemte det. Deltagernavne gemmes ikke. Et grundlag kan
  hverken rettes eller slettes; et nyt grundlag lægges oven på de gamle, og
  alle kan ses under gruppen. Et gemt grundlag betyder ikke, at HQ har sendt
  en faktura eller modtaget en betaling.
- `POST /api/v1/finance/billing/{groupId}/bases` genbruger beregningen i
  `ParticipantBillingService`. Klienten sender de viste tal med, og kaldet
  afvises med 409, hvis tilmeldingen eller priserne er ændret imens. Mangler
  gruppen dage eller en pris, den bruger, afvises kaldet med 400. `GET` på
  samme sti giver historikken og kræver `FinanceView`.
- Faktureringsoversigten sammenligner det seneste grundlag med den aktuelle
  beregning: gemt beløb, aktuelt beløb, forskel i kroner med fortegn og
  ændring i antal pr. prisgruppe. Ændrede grupper fremhæves, og grupper uden
  grundlag vises med "Intet gemt grundlag". En gruppe er også ændret, når en
  pris, den bruger, er ændret, eller når spejdere mangler dage. Mangler en
  pris, vises forskellen som "Kan ikke beregnes". Et grundlag uden ændringer
  kan ikke gemmes igen. HQ laver hverken faktura eller kreditnota.
- Grupper med mindst én spejder eller et gemt grundlag vises, så en gruppe,
  der har meldt alle fra eller er slettet, ikke forsvinder for kassereren.
  Soft-slettede spejdere tæller ikke med, og en slettet gruppe regnes som
  0 deltagere. Excel-udtræk og selve faktureringen er ude af scope.
- Højst én post i træet er markeret som deltagerbetaling
  (`finance_entry.is_participant_payment`). Den skal ligge i en kategori under
  Indtægter. Forventet (`expectedDkk`) på posten er `TotalAmountDkk` fra
  `ParticipantBillingService.GetBilling`, altså samme beløb som totalen på
  `/finance/billing`. Beløbet beregnes, hver gang træet læses, og gemmes ikke;
  `actual_dkk` er altid `NULL` for posten, og modtaget betaling vises derfor
  som "Ukendt", ikke som 0 eller som det forventede beløb. Nye tilmeldinger,
  ændrede dage og afmeldinger slår igennem på forventet, næste gang træet
  læses. Så længe deltagerbetalingen er ukendt, vises det realiserede resultat
  også som "Ukendt", og summen af modtagne indtægter er mærket "Uden
  deltagerbetaling".
- Budgettet på posten tastes som på andre poster af brugere med
  `FinanceManage`. `POST` og `PUT` på `entries` afviser posten med 400, hvis
  realiseret sendes med en værdi, og databasen har en check-constraint, der
  sikrer, at `actual_dkk` er tom. En post nummer to med deltagerbetaling
  afvises med 409.
- `POST api/v1/finance/tree/entries` opretter posten med
  `isParticipantPayment: true`. Markeringen kan ikke ændres med `PUT`, og
  posten kan ikke flyttes eller slettes i HQ endnu (DS-77). På `/finance` ser
  brugere med `FinanceManage` et kort "Deltagerbetaling", hvor de vælger en
  kategori under Indtægter og tilføjer posten, når den ikke findes. Kortet
  vises kun, når der er mindst én kategori under Indtægter.
- I træet har posten feltet `participantPayment` med `isMissingPrice` og
  `scoutsWithoutDays`. Overblikket viser kilden "Beregnet ud fra
  tilmeldingen" med link til `/finance/billing`, "N spejdere mangler dage" og
  "Ufuldstændig, ikke alle priser er fastsat" ved posten, og en advarsel
  under summerne om, at deltagerbetalingen ikke er endelig. Når en pris ikke
  er fastsat, vises det kendte beløb. Overblikket henter træet igen, når
  deltagerpriserne gemmes.
- En materialebestilling er en række i `material_request` med en valgfri
  budgetpost under Udgifter (`finance_entry_id`). På `/material/orders` kan
  brugere med `MaterialManage` oprette en kladde, rette antal og budgetpost,
  afgive og annullere. Brugere med `MaterialView` eller `FinanceView` kan se
  bestillingerne.
  - Kladde er status Afventer eller Spørgsmål og påvirker ikke budgettet.
  - Afgivet er status Godkendt med kilden Køb og kræver en budgetpost.
    Beløbet er antal gange varens budgetpris og reserveres på posten.
  - Annulleret er status Afvist med begrundelse og frigiver beløbet. Når varen
    er skaffet eller pakket, kan bestillingen ikke længere rettes eller
    annulleres her.
- Reservationer beregnes ved læsning i `MaterialReservationService` og gemmes
  ikke, så ændret antal, budgetpost eller katalogpris slår igennem med det
  samme. En bestilling har højst én budgetpost og kan derfor ikke tælle på to.
- Disponibelt er budget minus reserveret og realiseret og er tomt, når
  budgettet ikke er udfyldt. En overskridelse vises, men blokerer ikke.
  Posten på overblikket linker til sine bestillinger, hvor beløb, status, hvem
  og hvornår fremgår. En vare til 0 kr. mærkes som en vare uden pris.
- Brugere med `MaterialManage` ser navn og disponibelt beløb for budgetposterne
  under Udgifter, når de bestiller, men ikke resten af økonomien.
- Der er endnu ingen side til at oprette katalogvarer (DS-132) eller
  budgetposter (DS-77), så begge dele skal findes i databasen, før der kan
  bestilles.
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
- 2026-12-20, DS-81: Reglen fra deltagelsesdage til pristype følger
  tilmeldingens perioder: præcis alle lejrdage er hel uge, præcis dagene i 1.
  eller 2. halvdel (hver inklusive skiftedagen) er halv uge, og alt andet er
  enkelte dage til antal dage gange dagsprisen, hvor skiftedagen tæller som én
  dag (besluttet af Benjamin Falch). Ledere og hjælpere tælles ikke med, før
  DS-97 er afklaret. En pris, der ikke er fastsat, giver "Ikke fastsat" og en
  ufuldstændig total i stedet for et gættet beløb. Afløser det åbne spørgsmål
  om reglen, som var placeret i DS-80. Faktureringsoversigten og DS-80 bruger
  den samme beregning.
- 2026-12-20, DS-80: Deltagerbetaling er en almindelig post i træet, der
  er markeret med `is_participant_payment`, og hvis realiserede beløb
  beregnes ved læsning med `ParticipantBillingService.GetBilling` og ikke
  gemmes. Budgettet tastes manuelt. Spejdere uden dage tæller ikke med og
  vises som "N spejdere mangler dage", og en manglende pris giver det kendte
  beløb markeret som ufuldstændigt (bekræftet i kortet og DS-81). Bekræftet
  af Benjamin Falch 2026-12-20: markeringen ligger på
  posten frem for en særlig kategori eller en virtuel linje; migreringen
  opretter ingen kategori eller post, fordi kategorier ikke hardkodes
  (DS-17), så `FinanceManage` tilføjer posten under en valgfri kategori
  under Indtægter fra overblikket; højst én post må være markeret, og
  markeringen kan ikke fjernes eller flyttes, før DS-77 giver redigering af
  træet. Uddyber punktet i DS-17 om, at deltagerbetaling beregnes som
  indtægt.
- 2026-11-23, DS-72: Spejdere uden deltagelsesdage tæller ikke med i
  deltagerbetaling og faktureringsoversigt, men vises som "N spejdere mangler
  dage" pr. gruppe (DS-80, DS-81).

- 2026-12-11, DS-188: Systemadministrator får også `FinanceView` og
  `FinanceManage`. De øvrige gruppers rettigheder ændres ikke.

- 2026-12-11, DS-74: Økonomitræet gemmes som kategorier og poster. Beløb i
  DKK har højst to decimaler; tomme felter gemmes som `NULL`.

- 2026-12-27, DS-187: Fakturagrundlaget gemmes som en uforanderlig række pr.
  gemning uden deltagernavne. Et ufuldstændigt grundlag kan ikke gemmes.
- 2026-12-27, DS-186: Sammenligningen beregnes ved læsning mod det seneste
  grundlag og gemmes ikke. Korrektion af en sendt faktura sker uden for HQ.
- 2026-12-27, DS-182: Den beregnede deltagerbetaling er forventet indtægt og
  vises adskilt fra budget og modtaget betaling. Afløser DS-80's valg om at
  vise beløbet som realiseret. Modtaget står som ukendt, indtil kilden til
  betalingsbekræftelser er aftalt (DS-185).
- 2026-12-27, DS-184: En bestilling er det eksisterende materialeønske med en
  budgetpost, ikke en ny ordretabel, så materialesystemet (DS-129) og
  økonomien deler samme række. Afgivelse svarer til godkendelse med kilden Køb
  og kræver `MaterialManage`. Budgetposten vælges på bestillingen i stedet for
  at blive udledt af aktiviteten, fordi en aktivitet kan have flere poster.
- 2026-12-27, DS-184: Kun materialeansvarlige og systemadministratorer må
  afgive, rette og annullere bestillinger. Kassereren og lejrchefen kan se dem,
  men ikke ændre dem.

## Åbne spørgsmål

- Hvor kommer faktisk forbrug og modtagne betalinger fra (DS-185)? Skal
  aftales med kassereren, og der bygges ingen integration før da. Udlæg bliver
  i Medlemsservice og bogføring i det eksisterende system.
  1. Hvilket bogføringssystem bruges, og kan det eksportere bilag med beløb,
     dato og reference? Kan Medlemsservice eksportere udlæg?
  2. Hvor ses det, at en gruppe har betalt, og kan betalingen kendes på
     gruppenummeret?
  3. Hvem afstemmer, og hvor ofte?
  4. Hvad er referencen mellem en udgift og en bestilling, fx
     bestillingsnummeret?
  5. Hvordan behandles et delvist indkøb: bliver resten stående som
     reservation, eller lukkes bestillingen?
  6. Hvad sker der med en udgift uden bestilling og en bestilling uden
     udgift?

  Forslag til mødet, ikke vedtaget: kassereren bekræfter udgiften på
  bestillingen i HQ med beløb og dato. Den bekræftede del erstatter
  reservationen, så den ikke tæller to gange, og resten bliver stående, til
  bestillingen lukkes. En udgift uden bestilling føres direkte på
  budgetposten. En betaling bekræftes pr. gruppe med beløb og dato. En import
  kan senere udfylde de samme felter. Indtil det er afklaret, erstatter HQ
  ikke en reservation automatisk, så en udgift, der tastes som realiseret på
  en post, mens bestillingen stadig er afgivet, tæller dobbelt i disponibelt.
- Skal de materialeansvarlige kunne se disponibelt beløb pr. budgetpost
  (DS-184)? Det kan de i dag.
- Registreres og betaler ledere og hjælpere (DS-97)?
- Særlige priser for ledere eller aldersgrupper? I dag findes kun de tre
  pristyper.
- Kassererens øvrige behov (DS-4).
- Skal markeringen af deltagerbetaling kunne fjernes eller flyttes, når
  træet kan redigeres (DS-77)?

## Kodehenvisninger

- `src/DS.Domain/Migrations/003_activity.sql`
- `src/DS.Domain/Migrations/038_scout_camp_days.sql`
- `src/DS.Domain/Migrations/047_finance_tree.sql`
- `src/DS.Domain/Migrations/051_finance_entry_participant_payment.sql`
- `src/DS.Domain/Migrations/055_billing_basis.sql`
- `src/DS.Domain/Migrations/056_material_request_finance_entry.sql`
- `src/DS.Application/Services/Materials/MaterialOrderService.cs`
- `src/DS.Application/Services/Materials/MaterialReservationService.cs`
- `src/DS.Backend/Controllers/ApiControllers/MaterialOrderApiController.cs`
- `src/DS.Frontend/src/Views/MaterialOrders.vue`
- `src/DS.Frontend/src/Components/Finance/MaterialOrderModal.vue`
- `src/DS.Domain/Models/FinanceTree.cs`
- `src/DS.Domain/Models/BillingBasis.cs`
- `src/DS.Application/Services/Finance/BillingBasisService.cs`
- `src/DS.Frontend/src/Components/Finance/BillingBasisModal.vue`
- `src/DS.Domain/DTOs/FinanceTreeDtos.cs`
- `src/DS.Infrastructure/Data/Configurations/FinanceTreeConfiguration.cs`
- `src/DS.Application/Services/Finance/FinanceTreeService.cs`
- `src/DS.Backend/Controllers/ApiControllers/FinanceTreeApiController.cs`
- `src/DS.Domain/Roles.cs`
- `src/DS.Application/Services/Activities/ActivityService.cs`
- `src/DS.Application/Services/Registration/ParticipantPriceService.cs`
- `src/DS.Application/Services/Finance/ParticipantBillingService.cs`
- `src/DS.Domain/DTOs/ParticipantBillingDtos.cs`
- `src/DS.Backend/Controllers/ApiControllers/ParticipantBillingApiController.cs`
- `src/DS.Backend/Controllers/ApiControllers/ParticipantPriceApiController.cs`
- `src/DS.Frontend/src/Components/ParticipantPrices.vue`
- `src/DS.Frontend/src/Views/FinanceOverview.vue`
- `src/DS.Frontend/src/lib/financeOverview.ts`
- `src/DS.Frontend/src/Services/FinanceTreeService.ts`
- `src/DS.Frontend/src/Views/FinanceBilling.vue`
- `src/DS.Frontend/src/lib/billingChange.ts`
- `src/DS.Frontend/src/lib/campDays.ts`
