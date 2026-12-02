# Materialer

## Status

Besluttet, ikke bygget. Modellen nedenfor er aftalt 2026-12-01 (DS-138) og
bygges i epicen DS-129 med DS-130 til DS-137. En klikbar mockup ligger i
[mockups/materialesystem.html](../mockups/materialesystem.html). Lager, genbrug
på tværs af aktiviteter og den natlige flytteliste (turnus) er udskudt til en
senere epic.

## Nuværende adfærd

- `material` har navn, pris og URL, og `material_order` kobler et materiale
  til en aktivitet med antal og én dato. Ingen kode opretter eller læser
  bestillinger, og der er ingen brugerflade.
- `GET /api/v1/material` returnerer alle materialer og kræver `MaterialView`.
- `MaterialView`, `MaterialCreate` og `MaterialDelete` findes, men kun
  `MaterialView` og `MaterialDelete` (to gange) er tildelt, og kun til
  SysAdmin. Der er ingen gruppe for materialeansvarlige.
- `Material.Price` er `double` i modellen og gemmes som `numeric(10, 2)`.
- HQ-appen "Materialesystem" er udkommenteret i `HomeApiController`.

## Beslutninger

- Oprindeligt udkast: materialeansvarlige redigerer materialelister og
  eksporterer pr. aktivitet og som samlet masterark. Ved oprettelse vises
  materialer, andre aktiviteter har bestilt. Materialer reserveres kun på dage
  med moduler, genbrug skal reducere indkøb, stationære materialer undtages
  fra turnus, og materialeansvarlige skal hver aften se, hvad der flyttes.
- 2026-12-01, DS-138: Materialesystemet bygges om fra bunden. Intet bruger det i dag,
  så den eksisterende model må ændres frit. Afløser `material_order`, som
  fjernes efter expand/contract.
- 2026-12-01, DS-138: Begreber:
  - **Katalogvare**: en vare, materialeansvarlige vedligeholder, med titel,
    beskrivelse, link, enhed (fx "pakke med 10 ruller"), budgetpris pr. enhed
    og reel indkøbspris pr. enhed.
  - **Materialeønske**: en aktivitets ønske om en vare, med titel, link,
    antal enheder, lejrdage (`camp_day`), note og evt. foreslået pris.
- 2026-12-01, DS-138: Aktiviteter kan browse kataloget og ønske en katalogvare, eller
  oprette et ønske med egen titel og URL, når varen ikke findes. Varerne købes
  ind, så ønsker har direkte betydning for budgettet.
- 2026-12-01, DS-138: Alle medlemmer af aktivitetsteamet må oprette og ændre
  materialeønsker. Det er bredere end redigering af aktiviteten, som kræver
  team-admin eller `ActivityAdmin`.
- 2026-12-01, DS-138: Materialeansvarlige godkender eller afviser ønsker. Ved
  godkendelse kobles ønsket til en eksisterende katalogvare, eller der oprettes
  en ny katalogvare ud fra ønsket. Afvisning kræver en begrundelse.
- 2026-12-01, DS-138: Materialeansvarlige kan lægge katalogvarer sammen, fx når to
  aktiviteter har ønsket gaffatape, og det er endt som to varer. Ønskerne
  flyttes til den vare, der beholdes, og den anden slettes (soft delete).
- 2026-12-01, DS-138: To priser. Budgetprisen sættes af den materialeansvarlige, evt.
  ud fra aktivitetens foreslåede pris. Den reelle pris registreres, når varen
  er købt ind. Begge er `decimal` i DKK, og tom reel pris betyder "ikke købt",
  ikke 0.
- 2026-12-01, DS-138: Hver aktivitet "køber" hele enheder. Aktivitetens forbrug er
  antal enheder gange budgetpris og gange reel pris. Deling af en enhed mellem
  flere aktiviteter er ønsket senere, men ikke en del af første epic.
- 2026-12-01, DS-138: Aktiviteten ser status, budgetpris, reel pris og summen af sine
  materialer mod sit budget. Systemet blokerer ikke ved overskridelse.
- 2026-12-01, DS-138: Ønsker angiver de lejrdage, materialet skal bruges. Lager,
  reservation pr. dag, genbrug og flytteliste (turnus) er udskudt til en
  senere epic.
- 2026-12-01, DS-138: Hver godkendt linje har en status: Godkendt, Indkøbt, Pakket.
  Materialeansvarlige får en pakkeliste pr. aktivitet og et samlet masterark
  som Excel-udtræk. Levering, retur og skader er ikke med i første epic.
- 2026-12-01, DS-138: En ny global gruppe `MaterialAdmin` (Materialeansvarlig) får
  `MaterialView` og `MaterialManage`. `MaterialCreate` og `MaterialDelete`
  afløses af `MaterialManage`. Teammedlemmers adgang til egne ønsker følger
  teammedlemskabet, ikke en global rolle.
- 2026-12-01, DS-138: Forventet og realiseret materialeforbrug føres ind i økonomien
  i DS-82, som venter på datamodellen i DS-131.

## Åbne spørgsmål

- Hvad sker der, når en aktivitet ændrer et godkendt ønske? Forslag: ændring
  af antal, dage eller titel sender ønsket tilbage til afventende, mens noten
  kan ændres frit.
- Skal ændringer i materialeønsker påvirke aktivitetens godkendelse? Forslag:
  nej, som ved filer i Google Drev.
- Hvilke katalogvarer kan aktiviteter se? Forslag: alle aktive varer, også
  dem der er oprettet ud fra andres ønsker.
- Er der en frist for ønsker, og skal den håndhæves i koden?
- Hvordan en enhed senere deles mellem aktiviteter (fx 10 ruller til 4
  aktiviteter), og hvordan prisen så fordeles.
- Turnus: hvordan lager, stationære materialer, genbrug og den natlige
  flytteliste skal fungere, og om aktiviteter skal have moduler pr. dag.
- Skal Økonomi (`FinanceView`) have læseadgang til materialer og priser?

## Kodehenvisninger

- `src/DS.Domain/Models/Material.cs`
- `src/DS.Domain/DTOs/MaterialDtos.cs`
- `src/DS.Domain/Migrations/004_materials.sql`
- `src/DS.Domain/Roles.cs`
- `src/DS.Application/Services/Materials/MaterialService.cs`
- `src/DS.Backend/Controllers/ApiControllers/MaterialApiController.cs`
- `src/DS.Frontend/src/Services/MaterialService.ts`
- `src/DS.Frontend/src/Stores/MaterialStore.ts`
