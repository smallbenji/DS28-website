# Database

PostgreSQL. Alle applikationstabeller ligger i schema `ds28`; Hangfire har sit
eget schema `hangfire`. Skemaet oprettes af DbUp-scripts i
`src/DS.Domain/Migrations/*.sql`, som `src/DS.Backend/Program.cs` kører ved
opstart. EF Core-modellen (`src/DS.Infrastructure/Data/DataDbContext.cs` og
`src/DS.Infrastructure/Data/Configurations/*.cs`) mapper til det skema, scripts
opretter; EF opretter eller ændrer ikke selv tabeller. Dokumentet beskriver det
resulterende skema efter alle scripts.

Overgangen fra den gamle v0.1.6-database er beskrevet i
[arkivet](archive/deploy-v016-database.md).

## DbUp og scriptnavne

DbUp-journalen ligger i `ds28.schemaversions` og registrerer hvert udført
script ved dets indlejrede resource-navn. `DS.Domain.csproj` giver scripts det
faste logiske navn `DS.Migrations.<filnavn>.sql`, uafhængigt af assemblyets
navn. Navnene er migrations-id'er: omdøbes eller flyttes en fil, så navnet
ændres, opfattes et allerede udført script som nyt og køres igen. Ændringer
tilføjes derfor altid som nye scripts.

`000_legacy_v016.sql` og `006_copy_v016.sql` skal blive liggende: de er no-op
på databaser uden `public."__EFMigrationsHistory"`, og `000_legacy_v016.sql`
opretter schema `ds28`.

## Konventioner

- **Navne**: tabeller og kolonner er snake_case. EF bruger
  `UseSnakeCaseNamingConvention()`.
- **Primærnøgler**: de fleste tabeller har `id INTEGER GENERATED ALWAYS AS
  IDENTITY`. Undtagelser er nævnt ved tabellen: `scout_group.id` er et
  almindeligt heltal, Identity og OpenIddict bruger tekstnøgler, og
  koblingstabeller har sammensatte primærnøgler.
- **Tidsstempler**: `created_at` og `updated_at` er `TIMESTAMPTZ NOT NULL
  DEFAULT NOW()`. For entiteter med `IAuditableEntity` sætter
  `AuditSaveChangesInterceptor` begge ved insert og `updated_at` ved
  opdatering.
- **Soft delete**: tabeller med `deleted_at TIMESTAMPTZ` (nullable) og en
  entitet med `ISoftDeleteable` slettes ikke fysisk. `DataDbContext` ændrer en
  sletning til en opdatering, der sætter `deleted_at`, og lægger et globalt
  query-filter `deleted_at IS NULL` på entiteten. Slettede rækker kan hentes med
  `IgnoreQueryFilters()`. Det gælder `scout_group`, `scout`, `activity_team`,
  `activity`, `activity_file`, `material`, `material_purchase`,
  `material_request`, `stored_file`,
  `user_invitation`, `org_position`, `board`, `board_column`, `board_card`,
  `work_item` og `site_page`. Da rækken bliver liggende, udløser en soft delete
  ikke databasens `ON DELETE`-regler.
- **Indeks og constraints**: almindelige indeks hedder `idx_<tabel>_...` eller
  `ix_<tabel>_...` (begge præfikser findes). Unikke indeks og constraints med
  eksplicit navn hedder `uq_`, unikke udtryksindeks `ux_`, alternative nøgler
  `ak_` og navngivne CHECK-constraints `ck_`. Constraints uden eksplicit navn
  har PostgreSQLs autogenererede navne: `<tabel>_pkey`,
  `<tabel>_<kolonner>_key` for UNIQUE, `<tabel>_<kolonne>_fkey` og
  `<tabel>_<kolonne>_check`. Navnene på CHECK-constraints i EF-konfigurationen
  (`HasCheckConstraint`) bruges ikke af databasen.
- **Kolonnetabeller**: "Null" angiver, om kolonnen tillader `NULL`. FK-regler
  er skrevet som `ON DELETE`-handlingen; uden angivelse er den `NO ACTION`.

## Grupper og spejdere

```mermaid
erDiagram
    scout_group {
        int id PK
        text district
    }
    scout {
        int id PK
        int group_id FK
    }
    patrol {
        int id PK
        int group_id FK
    }
    patrol_membership {
        int id PK
        int scout_id FK
        int patrol_id FK
    }
    group_pre_signup {
        int id PK
        int group_id FK, UK
        text signed_up_by_user_id FK
    }
    camp_day {
        int id PK
        date date UK
    }
    scout_camp_day {
        int scout_id PK, FK
        int camp_day_id PK, FK
    }
    scout_signup {
        int id PK
        int scout_id FK
        date day
    }

    scout_group ||--o{ scout : "RESTRICT"
    scout_group ||--o{ patrol : "CASCADE"
    scout_group ||--o| group_pre_signup : "CASCADE"
    asp_net_users |o--o{ group_pre_signup : "signed_up_by, SET NULL"
    scout ||--o{ patrol_membership : "CASCADE"
    patrol ||--o{ patrol_membership : "CASCADE"
    scout ||--o{ scout_camp_day : "CASCADE"
    camp_day ||--o{ scout_camp_day : "RESTRICT"
    scout ||--o{ scout_signup : "CASCADE"
```

Andre områder refererer til `scout_group`: `asp_net_users.group_id`,
`user_invitation.group_id`, `historic_presignup` og `historic_signup`.

### `scout_group`

En spejdergruppe.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` | nej | | PK, ikke identity |
| `name` | `TEXT` | ja | | |
| `district` | `TEXT` | nej | CHECK `DANEHOF`, `FIONIA` | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `scout_group_pkey` (`id`).

**Regler i koden:** `id` genereres ikke af databasen, men angives ved
oprettelse.

**Soft delete:** ja.

### `scout`

En spejder i en gruppe.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `name` | `TEXT` | ja | | |
| `birthday` | `DATE` | nej | | |
| `gender` | `TEXT` | nej | CHECK `MALE`, `FEMALE` | |
| `group_id` | `INTEGER` | nej | | FK `scout_group.id`, RESTRICT |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `scout_pkey` (`id`); `idx_scout_group_id` (`group_id`).

**Soft delete:** ja.

### `patrol`

En patrulje i en gruppe.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `name` | `TEXT` | ja | | |
| `group_id` | `INTEGER` | nej | | FK `scout_group.id`, CASCADE |

**Nøgler og indeks:** `patrol_pkey` (`id`); `idx_patrol_group_id` (`group_id`).

**Soft delete:** nej.

### `patrol_membership`

En spejders medlemskab af en patrulje.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `scout_id` | `INTEGER` | nej | | FK `scout.id`, CASCADE |
| `patrol_id` | `INTEGER` | nej | | FK `patrol.id`, CASCADE |
| `joined_date` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `is_patrol_leader` | `BOOLEAN` | nej | `FALSE` | |

**Nøgler og indeks:** `patrol_membership_pkey` (`id`); unik
`patrol_membership_scout_id_patrol_id_key` (`scout_id, patrol_id`);
`idx_patrol_membership_patrol_id` (`patrol_id`).

**Soft delete:** nej.

### `group_pre_signup`

Gruppens forhåndstilmelding: forventet antal pr. gren.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `group_id` | `INTEGER` | nej | | FK `scout_group.id`, CASCADE; unik |
| `beaver` | `INTEGER` | nej | `0`, CHECK `>= 0` | |
| `wolf` | `INTEGER` | nej | `0`, CHECK `>= 0` | |
| `junior` | `INTEGER` | nej | `0`, CHECK `>= 0` | |
| `trop` | `INTEGER` | nej | `0`, CHECK `>= 0` | |
| `senior` | `INTEGER` | nej | `0`, CHECK `>= 0` | |
| `rover` | `INTEGER` | nej | `0`, CHECK `>= 0` | |
| `leader` | `INTEGER` | nej | `0`, CHECK `>= 0` | |
| `signed_up_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |

**Nøgler og indeks:** `group_pre_signup_pkey` (`id`); unik
`group_pre_signup_group_id_key` (`group_id`), så en gruppe har højst én
forhåndstilmelding; `idx_group_pre_signup_signed_up_by_user_id`
(`signed_up_by_user_id`).

**Regler:** `signed_up_by_user_id` er brugeren, der blev oprettet gennem det
offentlige flow. Den er `NULL`, når tallene er gemt i HQ af et gruppemedlem.

**Soft delete:** nej.

### `camp_day`

Lejrens dage, som lejrchefen redigerer i lejrindstillingerne.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `date` | `DATE` | nej | | unik |
| `half` | `VARCHAR(16)` | nej | `ck_camp_day_half`: `First`, `Second`, `Both` | |

**Nøgler og indeks:** `camp_day_pkey` (`id`); unik `uq_camp_day_date`
(`date`), så en dato kun kan være én lejrdag.

**Regler:** `Both` markerer en skiftedag, der hører til begge halvdele.

**Soft delete:** nej.

### `participant_price`

Deltagerprisen pr. pristype. En pristype uden række er ikke fastsat.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `kind` | `VARCHAR(16)` | nej | `ck_participant_price_kind`: `FullWeek`, `HalfWeek`, `Day` | unik |
| `amount_dkk` | `INTEGER` | nej | `ck_participant_price_amount`: `>= 0` | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |

**Nøgler og indeks:** `participant_price_pkey` (`id`); unik
`uq_participant_price_kind` (`kind`).

**Regler i koden:** beløbet er i hele kroner, højst 100.000. `Day` er prisen
pr. deltager pr. dag.

**Soft delete:** nej.

### `scout_camp_day`

De lejrdage, en spejder deltager.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `scout_id` | `INTEGER` | nej | | PK; FK `scout.id`, CASCADE |
| `camp_day_id` | `INTEGER` | nej | | PK; FK `camp_day.id`, RESTRICT |

**Nøgler og indeks:** `scout_camp_day_pkey` (`scout_id, camp_day_id`), så en
dag kun kan registreres én gang pr. spejder; `ix_scout_camp_day_camp_day_id`
(`camp_day_id`) til opslag pr. dag.

**Regler i koden:** da `scout` soft-slettes, udløses `ON DELETE CASCADE` ikke;
koden fjerner spejderens rækker ved sletning. `RESTRICT` på `camp_day_id`
forhindrer sletning af en lejrdag med tilmeldte spejdere. En spejder uden
rækker mangler at få udfyldt dage; der findes ingen tilstand for "0 dage".

**Soft delete:** nej.

### `scout_signup`

Tilmelding af en spejder til en fri dato. Tabellen er ubrugt og afløst af
`scout_camp_day`; den fjernes i en senere release (expand/contract).

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `day` | `DATE` | nej | | |
| `scout_id` | `INTEGER` | nej | | FK `scout.id`, CASCADE |

**Nøgler og indeks:** `scout_signup_pkey` (`id`); unik
`scout_signup_scout_id_day_key` (`scout_id, day`).

**Soft delete:** nej.

## Aktiviteter

```mermaid
erDiagram
    activity_team {
        int id PK
    }
    activity_team_membership {
        int id PK
        text user_id FK
        int activity_team_id FK
    }
    activity {
        int id PK
        int activity_team_id FK
        text reviewed_by_user_id FK
    }
    activity_budget {
        int id PK
        int activity_id FK, UK
    }
    catalog_data {
        int id PK
        int activity_id FK, UK
        int image_file_id FK
    }
    activity_category {
        int id PK
        text name UK
    }
    catalog_data_category {
        int catalog_data_id PK, FK
        int activity_category_id PK, FK
    }
    activity_timeslots {
        int id PK
        int activity_id FK
    }
    scout_activity_timeslot {
        int activity_timeslot_id PK, FK
        int scout_id PK, FK
    }

    activity_team ||--o{ activity : "RESTRICT"
    activity_team ||--o{ activity_team_membership : "CASCADE"
    asp_net_users |o--o{ activity_team_membership : "CASCADE"
    asp_net_users |o--o{ activity : "reviewed_by, SET NULL"
    activity ||--o| activity_budget : "CASCADE"
    activity ||--o| catalog_data : "CASCADE"
    stored_file |o--o{ catalog_data : "SET NULL"
    catalog_data ||--o{ catalog_data_category : "CASCADE"
    activity_category ||--o{ catalog_data_category : "CASCADE"
    activity ||--o{ activity_timeslots : "RESTRICT"
    activity_timeslots ||--o{ scout_activity_timeslot : "CASCADE"
    scout ||--o{ scout_activity_timeslot : "CASCADE"
```

Aktivitetens filer og Google-mappe er beskrevet under
[Filer og Google](#filer-og-google), materialeønsker under
[Materialer](#materialer).

### `activity_team`

Et aktivitetshold, der arrangerer aktiviteter.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `name` | `TEXT` | ja | | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `activity_team_pkey` (`id`).

**Soft delete:** ja.

### `activity_team_membership`

En brugers medlemskab af et aktivitetshold.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `user_id` | `TEXT` | ja | | FK `asp_net_users.id`, CASCADE |
| `activity_team_id` | `INTEGER` | nej | | FK `activity_team.id`, CASCADE |
| `is_admin` | `BOOLEAN` | nej | `FALSE` | |

**Nøgler og indeks:** `activity_team_membership_pkey` (`id`); unik
`activity_team_membership_user_id_activity_team_id_key`
(`user_id, activity_team_id`).

**Soft delete:** nej.

### `activity`

En aktivitet med sin godkendelsesstatus. Der er ingen separat historiktabel for
godkendelser; tabellen gemmer seneste vurdering, ikke et fuldt revisionsspor.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `name` | `TEXT` | ja | | |
| `activity_team_id` | `INTEGER` | nej | | FK `activity_team.id`, RESTRICT |
| `review_status` | `VARCHAR(32)` | nej | `'Draft'`; `ck_activity_review_status`: `Draft`, `Submitted`, `ChangesRequested`, `Approved` | |
| `review_version` | `INTEGER` | nej | `0` | |
| `submitted_at` | `TIMESTAMPTZ` | ja | | |
| `reviewed_at` | `TIMESTAMPTZ` | ja | | |
| `reviewed_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `review_feedback` | `VARCHAR(4000)` | ja | | |
| `is_catalog_published` | `BOOLEAN` | nej | `FALSE` | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `activity_pkey` (`id`); `idx_activity_activity_team_id`
(`activity_team_id`); `idx_activity_review_status_submitted_at`
(`review_status, submitted_at`); `idx_activity_reviewed_by_user_id`
(`reviewed_by_user_id`).

**Regler i koden:** `is_catalog_published` kan kun sættes til `TRUE` for en
godkendt aktivitet, og hjemmesidens katalog viser kun aktiviteter, der både er
`Approved` og markeret. `review_version` er EF-concurrency-token ved redigering og
godkendelseshandlinger. `review_feedback` indeholder seneste
tilbagesendelsesbegrundelse; den bevares under rettelser og genindsendelse og
ryddes ved en ny godkendelse. At der kræves en begrundelse ved
tilbagesendelse, håndhæves i applikationen.

**Soft delete:** ja.

### `activity_budget`

Aktivitetens budget.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `budget` | `INTEGER` | nej | `0`, CHECK `>= 0` | |
| `activity_id` | `INTEGER` | nej | | FK `activity.id`, CASCADE; unik |

**Nøgler og indeks:** `activity_budget_pkey` (`id`); unik
`activity_budget_activity_id_key` (`activity_id`).

**Soft delete:** nej.

### `catalog_data`

Aktivitetens katalogtekst og billede.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `name` | `TEXT` | ja | | |
| `summary` | `TEXT` | ja | | |
| `description` | `TEXT` | ja | | |
| `activity_id` | `INTEGER` | nej | | FK `activity.id`, CASCADE; unik |
| `image_file_id` | `INTEGER` | ja | | FK `stored_file.id`, SET NULL |

**Nøgler og indeks:** `catalog_data_pkey` (`id`); unik
`catalog_data_activity_id_key` (`activity_id`).

**Regler:** `SET NULL` på `image_file_id` gør, at en slettet `stored_file`
frigør referencen uden at slette kataloget.

**Soft delete:** nej.

### `activity_category`

En kategori, som katalogdata kan mærkes med.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `name` | `TEXT` | ja | | unik |

**Nøgler og indeks:** `activity_category_pkey` (`id`); unik
`activity_category_name_key` (`name`).

**Soft delete:** nej.

### `catalog_data_category`

Mange-til-mange mellem `catalog_data` og `activity_category`. EF mapper den som
en koblingstabel uden egen entitetsklasse.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `catalog_data_id` | `INTEGER` | nej | | PK; FK `catalog_data.id`, CASCADE |
| `activity_category_id` | `INTEGER` | nej | | PK; FK `activity_category.id`, CASCADE |

**Nøgler og indeks:** `catalog_data_category_pkey`
(`catalog_data_id, activity_category_id`).

**Soft delete:** nej.

### `activity_timeslots`

Et tidspunkt, hvor en aktivitet afholdes.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `activity_id` | `INTEGER` | nej | | FK `activity.id`, RESTRICT |
| `start_time` | `TIMESTAMPTZ` | nej | | |
| `duration` | `INTEGER` | nej | CHECK `>= 1` | |

**Nøgler og indeks:** `activity_timeslots_pkey` (`id`);
`idx_activity_timeslot_activity_id` (`activity_id`).

**Soft delete:** nej.

### `scout_activity_timeslot`

En spejders tilmelding til et aktivitetstidspunkt. Tabellen findes i
databasen, men har ingen tilsvarende entitet i `DataDbContext`.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `activity_timeslot_id` | `INTEGER` | nej | | PK; FK `activity_timeslots.id`, CASCADE |
| `scout_id` | `INTEGER` | nej | | PK; FK `scout.id`, CASCADE |

**Nøgler og indeks:** `scout_activity_timeslot_pkey`
(`activity_timeslot_id, scout_id`); `idx_scout_activity_timeslot_scout_id`
(`scout_id`).

**Soft delete:** nej.

## Økonomitræ

- `finance_category`: identitetsnøgle, `kind` (1 = Indtægter, 2 = Udgifter),
  navn på 1–160 tegn, valgfri `parent_id` og versionsnummer, der starter på 1.
  Kategorier uden forælder ligger direkte under deres type. En indekseret
  reference på `(parent_id, kind)` peger på en kategori af samme type.
- `finance_entry`: identitetsnøgle, påkrævet `category_id`, valgfri
  `activity_id`, navn på 1–160 tegn, `budget_dkk` og `actual_dkk` som
  nullable `numeric(14, 2)`, samt versionsnummer fra 1. Kategori- og
  aktivitetsreferencer er indekserede. Endelig sletning af en aktivitet
  nulstiller referencen; kategorier med børn eller poster er beskyttede mod
  sletning. Der gemmes ingen summer; `NULL` er forskelligt fra nul.
  `is_participant_payment` er en påkrævet bool med standardværdien `FALSE`,
  som markerer posten med deltagerbetaling. Et unikt partielt indeks
  (`uq_finance_entry_participant_payment`, `WHERE is_participant_payment`)
  tillader højst én markeret post, og check-constrainten
  `ck_finance_entry_participant_payment_actual` kræver, at `actual_dkk` er
  `NULL` på den. Den beregnede indtægt er forventet og gemmes ikke, og
  modtaget betaling har endnu ingen kilde.
- `billing_basis`: et uforanderligt fakturagrundlag for en gruppe med
  identitetsnøgle, påkrævet `group_id` (FK `scout_group.id`, RESTRICT),
  `full_week_count`, `half_week_count`, `single_day_scout_count` og
  `single_day_count` (påkrævede, `>= 0`), priserne `full_week_price_dkk`,
  `half_week_price_dkk` og `day_price_dkk` i hele kroner (nullable),
  `total_amount_dkk` som `BIGINT`, `created_by_user_id` (FK
  `asp_net_users.id`, SET NULL) og `created_at`. Check-constraints kræver en
  pris for hver prisgruppe med deltagere (`ck_billing_basis_prices`) og at
  totalen passer med antal og priser (`ck_billing_basis_total`). Indekseret på
  `(group_id, id)` og `created_by_user_id`. Rækker rettes og slettes ikke af
  koden, og deltagernavne gemmes ikke. Højeste `id` er det seneste grundlag.

## Materialer

```mermaid
erDiagram
    material {
        int id PK
        text fully_purchased_by_user_id FK
        text buyer_user_id FK
    }
    material_purchase {
        int id PK
        int material_id FK
        text purchased_by_user_id FK
    }
    material_request {
        int id PK
        int activity_id FK
        int material_id FK
        int finance_entry_id FK
    }
    material_request_camp_day {
        int material_request_id PK, FK
        int camp_day_id PK, FK
    }
    material_order {
        int id PK
        int activity_id FK
        int material_id FK
    }

    material ||--o{ material_purchase : "RESTRICT"
    material |o--o{ material_request : "RESTRICT"
    activity ||--o{ material_request : "RESTRICT"
    finance_entry |o--o{ material_request : "RESTRICT"
    material_request ||--o{ material_request_camp_day : "CASCADE"
    camp_day ||--o{ material_request_camp_day : "RESTRICT"
    asp_net_users |o--o{ material : "fully_purchased_by, buyer, SET NULL"
    asp_net_users |o--o{ material_purchase : "purchased_by, SET NULL"
    asp_net_users |o--o{ material_request : "created_by, reviewed_by, question_asked_by, answered_by, status_changed_by, SET NULL"
    material |o--o{ material_order : "RESTRICT"
    activity |o--o{ material_order : "RESTRICT"
```

Beløb er kroner (DKK) med to decimaler. Aktivitetens pris for en godkendt
linje er antal gange budgetprisen (`material.price`) og antal gange varens
reelle pris ved kilden Køb, og 0 ved Lager og Lån. Den reelle pris pr. enhed
beregnes som summen af `material_purchase.total_price_dkk` divideret med
summen af `quantity` for varens ikke-slettede indkøb og gemmes ikke. Den er
foreløbig, indtil `fully_purchased_at` er sat. Overskud belaster ikke
aktiviteterne.

### `material`

En katalogvare, som materialeansvarlige vedligeholder, og som aktiviteter kan
ønske.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `name` | `TEXT` | ja | | |
| `description` | `TEXT` | ja | | |
| `price` | `NUMERIC(10, 2)` | nej | `0`, CHECK `>= 0` | |
| `url` | `TEXT` | ja | | |
| `unit` | `TEXT` | nej | `'stk.'`, CHECK ikke tom | |
| `kind` | `INTEGER` | nej | `1`, CHECK `IN (1, 2)` | |
| `supplier` | `TEXT` | ja | | |
| `fully_purchased_at` | `TIMESTAMPTZ` | ja | | |
| `fully_purchased_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `buyer_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `material_pkey` (`id`);
`idx_material_fully_purchased_by_user_id` (`fully_purchased_by_user_id`);
`idx_material_buyer_user_id` (`buyer_user_id`). CHECK
`ck_material_fully_purchased_by`: `fully_purchased_by_user_id` kræver
`fully_purchased_at`.

**Regler i koden:** `name` er varens titel og `price` budgetprisen pr. enhed
(`decimal`). `unit` er den mindste meningsfulde enhed, fx "rulle" eller
"stk.". `kind` er `MaterialKind`: 1 Forbrug, 2 Udstyr. `fully_purchased_at`
markerer varen som færdigkøbt, og `buyer_user_id` er den, der har sagt "Jeg
køber den". Varen har ingen reel pris; den beregnes af indkøbene.

**Soft delete:** ja.

### `material_purchase`

Et indkøb af en katalogvare. Flere indkøb af samme vare er hver sin række.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `material_id` | `INTEGER` | nej | | FK `material.id`, RESTRICT |
| `quantity` | `INTEGER` | nej | CHECK `> 0` | |
| `total_price_dkk` | `NUMERIC(12, 2)` | nej | CHECK `>= 0` | |
| `purchased_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `purchased_on` | `DATE` | nej | | |
| `supplier` | `TEXT` | ja | | |
| `note` | `TEXT` | ja | | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `material_purchase_pkey` (`id`);
`idx_material_purchase_material_id` (`material_id`);
`idx_material_purchase_purchased_by_user_id` (`purchased_by_user_id`).

**Regler i koden:** `quantity` er antal enheder af varens `unit`, og
`total_price_dkk` er den samlede pris for indkøbet.
`purchased_by_user_id` er kun tom, hvis brugeren er slettet.

**Soft delete:** ja.

### `material_request`

En aktivitets ønske om et materiale, fra kataloget eller med egen titel og
URL.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `activity_id` | `INTEGER` | nej | | FK `activity.id`, RESTRICT |
| `title` | `TEXT` | nej | CHECK ikke tom | |
| `url` | `TEXT` | ja | | |
| `quantity` | `INTEGER` | nej | CHECK `> 0` | |
| `note` | `TEXT` | ja | | |
| `suggested_price_dkk` | `NUMERIC(10, 2)` | ja | CHECK `>= 0` | |
| `status` | `INTEGER` | nej | `1`, CHECK `IN (1, 2, 3, 4)` | |
| `rejection_reason` | `TEXT` | ja | | |
| `question` | `TEXT` | ja | | |
| `answer` | `TEXT` | ja | | |
| `material_id` | `INTEGER` | ja | | FK `material.id`, RESTRICT |
| `source` | `INTEGER` | ja | CHECK `IN (1, 2, 3)` | |
| `line_status` | `INTEGER` | ja | CHECK `IN (1, 2, 3)` | |
| `finance_entry_id` | `INTEGER` | ja | | FK `finance_entry.id`, RESTRICT |
| `created_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `reviewed_at` | `TIMESTAMPTZ` | ja | | |
| `reviewed_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `question_asked_at` | `TIMESTAMPTZ` | ja | | |
| `question_asked_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `answered_at` | `TIMESTAMPTZ` | ja | | |
| `answered_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `status_changed_at` | `TIMESTAMPTZ` | ja | | |
| `status_changed_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `material_request_pkey` (`id`);
`idx_material_request_activity_id` (`activity_id`);
`idx_material_request_material_id` (`material_id`);
`idx_material_request_finance_entry_id` (`finance_entry_id`);
`idx_material_request_status` (`status`); et indeks pr. brugerkolonne
(`idx_material_request_<kolonne>`).

**CHECK-constraints:** `ck_material_request_rejected` (afvist kræver
`rejection_reason`), `ck_material_request_question` (Spørgsmål kræver
`question`), `ck_material_request_approved` (godkendt kræver `material_id`,
`source` og `line_status`) og `ck_material_request_line_status_approved`
(`line_status` kun ved godkendt).

**Regler i koden:** `status` er `MaterialRequestStatus`: 1 Afventer,
2 Spørgsmål, 3 Godkendt, 4 Afvist. `source` er `MaterialSource`: 1 Køb,
2 Lager, 3 Lån. `line_status` er `MaterialLineStatus`: 1 Godkendt, 2 Skaffet
(vist som Indkøbt, Hentet eller Lånt efter kilden), 3 Pakket. Hvem og hvornår
for oprettelse, vurdering, spørgsmål, svar og sidste skift af status eller
linjestatus gemmes på rækken, så varesidens tidslinje kan bygges uden en
logtabel. Kun det seneste spørgsmål og svar gemmes.

**Soft delete:** ja.

### `material_request_camp_day`

De lejrdage, et materialeønske skal bruges.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `material_request_id` | `INTEGER` | nej | | PK, FK `material_request.id`, CASCADE |
| `camp_day_id` | `INTEGER` | nej | | PK, FK `camp_day.id`, RESTRICT |

**Nøgler og indeks:** `material_request_camp_day_pkey`
(`material_request_id`, `camp_day_id`);
`ix_material_request_camp_day_camp_day_id` (`camp_day_id`).

**Soft delete:** nej.

### `material_order`

En bestilling af et materiale til en aktivitet. Afløst af `material_request`
og ikke længere en del af EF-modellen. Tabellen fjernes i en senere udgivelse
(expand/contract).

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `activity_id` | `INTEGER` | ja | | FK `activity.id`, RESTRICT |
| `material_id` | `INTEGER` | ja | | FK `material.id`, RESTRICT |
| `quantity` | `INTEGER` | nej | `1`, CHECK `> 0` | |
| `use_date` | `TIMESTAMPTZ` | nej | | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `material_order_pkey` (`id`);
`idx_material_order_activity_id` (`activity_id`);
`idx_material_order_material_id` (`material_id`).

## Filer og Google

```mermaid
erDiagram
    stored_file {
        int id PK
        uuid public_id UK
        text uploaded_by_user_id FK
    }
    activity_file {
        int id PK
        int activity_id FK
        text created_by_user_id FK
    }
    activity_drive_folder {
        int activity_id PK, FK
    }
    google_connection {
        int id PK
        text connected_by_user_id FK
    }

    asp_net_users |o--o{ stored_file : "uploader, SET NULL"
    stored_file |o--o{ catalog_data : "billede, SET NULL"
    stored_file |o--o{ asp_net_users : "profilbillede, SET NULL"
    activity ||--o{ activity_file : "CASCADE"
    asp_net_users |o--o{ activity_file : "SET NULL"
    activity ||--o| activity_drive_folder : "CASCADE"
    asp_net_users |o--o{ google_connection : "SET NULL"
```

### `stored_file`

En uploadet fil, som systemet selv opbevarer: katalogbilleder,
profilbilleder og billeder til hjemmesiden.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `public_id` | `UUID` | nej | | unik |
| `original_name` | `TEXT` | ja | | |
| `content_type` | `VARCHAR(128)` | nej | | |
| `size_bytes` | `BIGINT` | ja | | |
| `sha256` | `VARCHAR(64)` | ja | | |
| `width` | `INTEGER` | ja | | |
| `height` | `INTEGER` | ja | | |
| `storage_key` | `TEXT` | ja | | |
| `status` | `VARCHAR(16)` | nej | `'Pending'`; CHECK `Pending`, `Processing`, `Ready`, `Failed` | |
| `error` | `TEXT` | ja | | |
| `purpose` | `VARCHAR(32)` | nej | `stored_file_purpose_check`: `CatalogImage`, `ProfilePicture`, `SiteImage` | |
| `is_public` | `BOOLEAN` | nej | `FALSE` | |
| `uploaded_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `stored_file_pkey` (`id`); unik
`stored_file_public_id_key` (`public_id`); `idx_stored_file_status`
(`status`); `idx_stored_file_uploaded_by_user_id` (`uploaded_by_user_id`).

**Regler i koden:** `status` styres af konverteringsjobbet: `Pending` ved
upload, `Processing` under konvertering, `Ready` når WebP-filen er skrevet, og
`Failed` med fejltekst i `error`, hvis konverteringen fejler. `storage_key` er
først sat, når rækken er `Ready`; den midlertidige fil ligger under en
`pending/`-nøgle og slettes efter konvertering. `public_id` er det ugættelige
id, som offentlige katalogbilleder betjenes på. `catalog_data.image_file_id`,
`asp_net_users.profile_picture_file_id` og `site_page.hero_image_file_id` peger
på tabellen med `SET NULL`.

**Soft delete:** ja.

### `activity_file`

De filer og mapper, systemet har oprettet i Google Drive for en aktivitet.
Bruges til at vise "Oprettet af" i fillisten.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `activity_id` | `INTEGER` | nej | | FK `activity.id`, CASCADE |
| `drive_file_id` | `TEXT` | nej | | |
| `title` | `TEXT` | nej | | |
| `created_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `activity_file_pkey` (`id`);
`idx_activity_file_activity_id` (`activity_id`).

**Regler i koden:** `drive_file_id` er Drive-filens id, og `title` er titlen
ved oprettelsen. Den viste titel og filtype kommer fra Drive, ikke fra
tabellen. En soft delete sletter eller flytter ikke filen i Drive; kolonnen
findes, men ingen kode sætter den endnu.

**Soft delete:** ja.

### `activity_drive_folder`

Id'et på den Google Drive-mappe, HQ har oprettet for en aktivitet, så mappen
kan flyttes frit i Drive, uden at forbindelsen brydes.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `activity_id` | `INTEGER` | nej | | PK; FK `activity.id`, CASCADE |
| `drive_folder_id` | `TEXT` | nej | | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |

**Nøgler og indeks:** `activity_drive_folder_pkey` (`activity_id`), så der
højst er én mappe pr. aktivitet.

**Regler i koden:** rækken oprettes første gang mappen slås op eller dannes, og
slettes igen, hvis mappen ikke findes i Drive, så der kan dannes en ny.

**Soft delete:** nej.

### `google_connection`

Den Google-konto, HQ bruger til at oprette Google-filer.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `account_email` | `TEXT` | nej | | |
| `refresh_token` | `TEXT` | nej | | |
| `connected_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |

**Nøgler og indeks:** `google_connection_pkey` (`id`).

**Regler i koden:** `refresh_token` er OAuth-refresh-tokenet krypteret med
ASP.NET Core Data Protection, så værdien kun kan læses af en app-instans med
den rigtige nøglering. Der holdes højst én række ad gangen: ved en ny
forbindelse slettes den gamle. `SET NULL` på `connected_by_user_id` gør, at en
slettet bruger ikke fjerner forbindelsen.

**Soft delete:** nej.

## Brugere og adgang

```mermaid
erDiagram
    asp_net_users {
        text id PK
        int group_id FK
        int profile_picture_file_id FK
    }
    asp_net_roles {
        text id PK
        varchar normalized_name UK
    }
    asp_net_user_roles {
        text user_id PK, FK
        text role_id PK, FK
    }
    asp_net_user_claims {
        int id PK
        text user_id FK
    }
    asp_net_role_claims {
        int id PK
        text role_id FK
    }
    asp_net_user_logins {
        varchar login_provider PK
        varchar provider_key PK
        text user_id FK
    }
    asp_net_user_tokens {
        text user_id PK, FK
        varchar login_provider PK
        varchar name PK
    }
    asp_net_user_passkeys {
        bytea credential_id PK
        text user_id FK
    }
    user_notification_preference {
        text user_id PK, FK
        varchar notification_type PK
    }
    user_access_token {
        int id PK
        text user_id FK
        char token_hash UK
    }

    scout_group |o--o{ asp_net_users : "RESTRICT"
    stored_file |o--o{ asp_net_users : "SET NULL"
    asp_net_users ||--o{ asp_net_user_roles : "CASCADE"
    asp_net_roles ||--o{ asp_net_user_roles : "CASCADE"
    asp_net_users ||--o{ asp_net_user_claims : "CASCADE"
    asp_net_roles ||--o{ asp_net_role_claims : "CASCADE"
    asp_net_users ||--o{ asp_net_user_logins : "CASCADE"
    asp_net_users ||--o{ asp_net_user_tokens : "CASCADE"
    asp_net_users ||--o{ asp_net_user_passkeys : "CASCADE"
    asp_net_users ||--o{ user_notification_preference : "CASCADE"
    asp_net_users ||--o{ user_access_token : "CASCADE"
```

Tabellerne `asp_net_*` er ASP.NET Core Identitys standardtabeller med
DS28-tilføjelser på `asp_net_users`.

### `asp_net_users`

En bruger.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `TEXT` | nej | | PK |
| `user_name` | `VARCHAR(256)` | ja | | |
| `normalized_user_name` | `VARCHAR(256)` | ja | | unikt indeks |
| `email` | `VARCHAR(256)` | ja | | |
| `normalized_email` | `VARCHAR(256)` | ja | | |
| `email_confirmed` | `BOOLEAN` | nej | | |
| `password_hash` | `TEXT` | ja | | |
| `security_stamp` | `TEXT` | ja | | |
| `concurrency_stamp` | `TEXT` | ja | | |
| `phone_number` | `VARCHAR(256)` | ja | | |
| `phone_number_confirmed` | `BOOLEAN` | nej | | |
| `two_factor_enabled` | `BOOLEAN` | nej | | |
| `lockout_end` | `TIMESTAMPTZ` | ja | | |
| `lockout_enabled` | `BOOLEAN` | nej | | |
| `access_failed_count` | `INTEGER` | nej | | |
| `first_name` | `TEXT` | ja | | |
| `last_name` | `TEXT` | ja | | |
| `group_id` | `INTEGER` | ja | | FK `scout_group.id`, RESTRICT |
| `has_enabled_authenticator` | `BOOLEAN` | nej | `FALSE` | |
| `profile_picture_file_id` | `INTEGER` | ja | | FK `stored_file.id`, SET NULL |
| `last_login_at` | `TIMESTAMPTZ` | ja | | |
| `last_active_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `asp_net_users_pkey` (`id`); unik
`idx_asp_net_users_normalized_user_name` (`normalized_user_name`);
`idx_asp_net_users_normalized_email` (`normalized_email`);
`idx_asp_net_users_group_id` (`group_id`).

**Regler i koden:** `group_id` er brugerens spejdergruppe. `last_login_at` er
tidspunktet for seneste vellykkede login; `NULL` betyder, at der ikke er
registreret et login. Der gemmes ingen loginhistorik. `last_active_at` er
tidspunktet for seneste godkendte request med en præcision på op til fem
minutter; `NULL` betyder, at der ikke er registreret aktivitet. Der gemmes
ingen aktivitetslog.

**Soft delete:** nej.

### `asp_net_roles`

En Identity-rolle.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `TEXT` | nej | | PK |
| `name` | `VARCHAR(256)` | ja | | |
| `normalized_name` | `VARCHAR(256)` | ja | | unikt indeks |
| `concurrency_stamp` | `TEXT` | ja | | |

**Nøgler og indeks:** `asp_net_roles_pkey` (`id`); unik
`idx_asp_net_roles_normalized_name` (`normalized_name`).

**Regler i koden:** `RoleSeeder` opretter ved opstart en rolle for hver
`AppGroups`-værdi, herunder `McpUser`. Remote MCP kræver, at `McpUser` er
tildelt direkte via `asp_net_user_roles`; administratorroller og
organisationsstillinger giver ikke automatisk adgang.

**Soft delete:** nej.

### `asp_net_user_roles`

Kobling mellem bruger og rolle.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `user_id` | `TEXT` | nej | | PK; FK `asp_net_users.id`, CASCADE |
| `role_id` | `TEXT` | nej | | PK; FK `asp_net_roles.id`, CASCADE |

**Nøgler og indeks:** `asp_net_user_roles_pkey` (`user_id, role_id`);
`idx_asp_net_user_roles_role_id` (`role_id`).

**Soft delete:** nej.

### `asp_net_user_claims`

Claims på en bruger.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity by default | nej | | PK |
| `user_id` | `TEXT` | nej | | FK `asp_net_users.id`, CASCADE |
| `claim_type` | `TEXT` | ja | | |
| `claim_value` | `TEXT` | ja | | |

**Nøgler og indeks:** `asp_net_user_claims_pkey` (`id`);
`idx_asp_net_user_claims_user_id` (`user_id`).

**Soft delete:** nej.

### `asp_net_role_claims`

Claims på en rolle.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity by default | nej | | PK |
| `role_id` | `TEXT` | nej | | FK `asp_net_roles.id`, CASCADE |
| `claim_type` | `TEXT` | ja | | |
| `claim_value` | `TEXT` | ja | | |

**Nøgler og indeks:** `asp_net_role_claims_pkey` (`id`);
`idx_asp_net_role_claims_role_id` (`role_id`).

**Soft delete:** nej.

### `asp_net_user_logins`

Eksterne logins knyttet til en bruger.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `login_provider` | `VARCHAR(128)` | nej | | PK |
| `provider_key` | `VARCHAR(128)` | nej | | PK |
| `provider_display_name` | `TEXT` | ja | | |
| `user_id` | `TEXT` | nej | | FK `asp_net_users.id`, CASCADE |

**Nøgler og indeks:** `asp_net_user_logins_pkey`
(`login_provider, provider_key`); `idx_asp_net_user_logins_user_id`
(`user_id`).

**Soft delete:** nej.

### `asp_net_user_tokens`

Identitys tokens pr. bruger, for eksempel authenticator-nøgler.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `user_id` | `TEXT` | nej | | PK; FK `asp_net_users.id`, CASCADE |
| `login_provider` | `VARCHAR(128)` | nej | | PK |
| `name` | `VARCHAR(128)` | nej | | PK |
| `value` | `TEXT` | ja | | |

**Nøgler og indeks:** `asp_net_user_tokens_pkey`
(`user_id, login_provider, name`).

**Soft delete:** nej.

### `asp_net_user_passkeys`

En brugers passkeys.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `credential_id` | `BYTEA` | nej | | PK |
| `user_id` | `TEXT` | nej | | FK `asp_net_users.id`, CASCADE |
| `data` | `JSONB` | nej | | |

**Nøgler og indeks:** `asp_net_user_passkeys_pkey` (`credential_id`);
`idx_asp_net_user_passkeys_user_id` (`user_id`).

**Regler i koden:** `data` er Identitys passkey-data, mappet som en ejet
entitet i JSON.

**Soft delete:** nej.

### `user_notification_preference`

De notifikationstyper, en bruger abonnerer på.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `user_id` | `TEXT` | nej | | PK; FK `asp_net_users.id`, CASCADE |
| `notification_type` | `VARCHAR(64)` | nej | | PK |

**Nøgler og indeks:** `user_notification_preference_pkey`
(`user_id, notification_type`).

**Regler i koden:** `notification_type` er navnet på en
`NotificationType`-værdi (`NewUser`, `BoardCreated`); databasen har ingen
CHECK.

**Soft delete:** nej.

### `user_access_token`

Personlige adgangstokens til værktøjer og scripts.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `user_id` | `TEXT` | nej | | FK `asp_net_users.id`, CASCADE |
| `name` | `VARCHAR(64)` | nej | CHECK `length(btrim(name)) > 0` | |
| `token_hash` | `CHAR(64)` | nej | | unik |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `expires_at` | `TIMESTAMPTZ` | ja | | |
| `revoked_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `user_access_token_pkey` (`id`); unik
`user_access_token_token_hash_key` (`token_hash`);
`ix_user_access_token_user_id` (`user_id`).

**Regler i koden:** kun SHA-256-hashen i `token_hash` gemmes, så den rå token
ikke kan gendannes fra databasen og kun vises én gang ved oprettelse.
`revoked_at` markerer et tilbagekaldt token, som bliver liggende; tokens
slettes sammen med brugeren.

**Soft delete:** nej.

## Invitationer og indstillinger

```mermaid
erDiagram
    user_invitation {
        int id PK
        uuid invitation_id UK
        int activity_team_id FK
        int group_id FK
        int org_position_id FK
    }
    registration_settings {
        int id PK
    }

    activity_team |o--o{ user_invitation : "RESTRICT"
    scout_group |o--o{ user_invitation : "RESTRICT"
    org_position |o--o{ user_invitation : "RESTRICT"
```

### `user_invitation`

En invitation til at oprette en bruger, eventuelt med roller, gruppe,
aktivitetshold eller organisationsstilling.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `invitation_id` | `UUID` | nej | | unik |
| `email` | `TEXT` | ja | | |
| `roles` | `TEXT[]` | ja | `'{}'` | |
| `used` | `BOOLEAN` | nej | `FALSE` | |
| `activity_team_id` | `INTEGER` | ja | | FK `activity_team.id`, RESTRICT |
| `is_admin` | `BOOLEAN` | nej | `FALSE` | |
| `group_id` | `INTEGER` | ja | | FK `scout_group.id`, RESTRICT |
| `org_position_id` | `INTEGER` | ja | | FK `org_position.id`, RESTRICT |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `user_invitation_pkey` (`id`); unik
`user_invitation_invitation_id_key` (`invitation_id`).

**Regler i koden:** `org_position_id` er den stilling, invitationen gælder.

**Soft delete:** ja.

### `registration_settings`

Lejrens tilmeldingsflag og de datoer, hjemmesiden viser. Tabellen har altid præcis én række.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` | nej | `1`, CHECK `id = 1` | PK |
| `is_pre_signup_open` | `BOOLEAN` | nej | `FALSE` | |
| `is_signup_open` | `BOOLEAN` | nej | `FALSE` | |
| `is_activity_wish_round_open` | `BOOLEAN` | nej | `FALSE` | |
| `is_activity_signup_open` | `BOOLEAN` | nej | `FALSE` | |
| `pre_signup_opens_on` | `DATE` | ja | | |
| `pre_signup_closes_on` | `DATE` | ja | CHECK `pre_signup_closes_on >= pre_signup_opens_on` | |
| `signup_opens_on` | `DATE` | ja | | |
| `signup_closes_on` | `DATE` | ja | CHECK `signup_closes_on >= signup_opens_on` | |
| `activity_wish_round_opens_on` | `DATE` | ja | | |
| `activity_wish_round_closes_on` | `DATE` | ja | CHECK `activity_wish_round_closes_on >= activity_wish_round_opens_on` | |
| `activity_signup_opens_on` | `DATE` | ja | | |
| `activity_signup_closes_on` | `DATE` | ja | CHECK `activity_signup_closes_on >= activity_signup_opens_on` | |
| `payment_due_on` | `DATE` | ja | | |

**Nøgler og indeks:** `registration_settings_pkey` (`id`).

**Regler i koden:** scripts opretter rækken med `id = 1`. Flagene ændres
manuelt i lejrindstillingerne. De to aktivitetsflag styrer endnu ingen adgang,
fordi ønske- og tilmeldingsflowet ikke er bygget. Datoerne er kun oplysninger
til hjemmesiden og styrer ingen adgang. `NULL` betyder ikke fastsat.

**Soft delete:** nej.

## Organisation

```mermaid
erDiagram
    org_position {
        int id PK
        int parent_position_id FK
        int pa_for_position_id FK
    }
    org_position_group {
        int position_id PK, FK
        varchar group_name PK
    }
    org_position_holder {
        int position_id PK, FK
        text user_id PK, FK
    }

    org_position |o--o{ org_position : "parent, RESTRICT"
    org_position |o--o| org_position : "pa_for, CASCADE"
    org_position ||--o{ org_position_group : "CASCADE"
    org_position ||--o{ org_position_holder : "CASCADE"
    asp_net_users ||--o{ org_position_holder : "CASCADE"
```

`org_position` refereres desuden af `user_invitation.org_position_id` og
`site_staff_area.position_id`.

### `org_position`

En stilling i organisationsdiagrammet. Stillingerne danner et træ via
`parent_position_id`.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `title` | `VARCHAR(256)` | nej | | |
| `parent_position_id` | `INTEGER` | ja | | FK `org_position.id`, RESTRICT |
| `is_system` | `BOOLEAN` | nej | `FALSE` | |
| `pa_for_position_id` | `INTEGER` | ja | | FK `org_position.id`, CASCADE |
| `color` | `VARCHAR(16)` | ja | | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `org_position_pkey` (`id`);
`ix_org_position_parent_position_id` (`parent_position_id`); partielt unikt
`uq_org_position_pa_for_position_id` (`pa_for_position_id`
`WHERE deleted_at IS NULL`), som sikrer højst én aktiv personlig assistent pr.
stilling; partielt `ix_org_position_deleted_at` (`deleted_at`
`WHERE deleted_at IS NULL`), som understøtter listen over aktive stillinger.

**Regler i koden:**

- `011_org_positions.sql` opretter systemstillingen "Systemadministrator"
  (`is_system = TRUE`) med gruppen `SysAdmin`; den er beskyttet i koden.
- `pa_for_position_id` knytter en "Personlig assistent"-stilling til dens
  ejerstilling. En sådan stilling har ingen understillinger og kan ikke ændres
  eller flyttes. Den oprettes med gruppen `PersonalAssistant` og arver desuden
  ejerstillingens grupper i den effektive adgang.
- Effektiv adgang opløses dynamisk som Identity-roller plus stillingernes
  grupper; stillingernes grupper kopieres ikke til `asp_net_user_roles`.
- Når en stilling soft-slettes, soft-slettes dens personlige assistent sammen
  med den i `OrgService`.
- `color` er en hex-værdi fra en fast palette, som vises som en lys
  baggrundstone på kortet i organisationsdiagrammet. Paletten håndhæves i
  `OrgService`, ikke i databasen.

**Soft delete:** ja.

### `org_position_group`

De `AppGroups`, en stilling giver adgang til.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `position_id` | `INTEGER` | nej | | PK; FK `org_position.id`, CASCADE |
| `group_name` | `VARCHAR(64)` | nej | | PK |

**Nøgler og indeks:** `org_position_group_pkey` (`position_id, group_name`).

**Regler i koden:** `McpUser` kan ikke gives via en stilling, kun ved direkte
rolletildeling.

**Soft delete:** nej. Rækkerne bliver liggende, når stillingen soft-slettes.

### `org_position_holder`

Kobling mellem brugere og de stillinger, de beklæder (mange-til-mange).

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `position_id` | `INTEGER` | nej | | PK; FK `org_position.id`, CASCADE |
| `user_id` | `TEXT` | nej | | PK; FK `asp_net_users.id`, CASCADE |

**Nøgler og indeks:** `org_position_holder_pkey` (`position_id, user_id`);
`ix_org_position_holder_user_id` (`user_id`).

**Soft delete:** nej.

## Hjemmeside

Indholdet på den offentlige hjemmeside, se
[website.md](features/website.md).

```mermaid
erDiagram
    site_page {
        int id PK
        varchar slug UK
        int hero_image_file_id FK
    }
    site_redirect {
        int id PK
        varchar from_path UK
    }
    site_staff_area {
        int position_id PK, FK
        int logo_file_id FK
    }
    site_staff_member {
        text user_id PK, FK
    }
    site_faq_item {
        int id PK
    }
    site_program_day {
        int camp_day_id PK, FK
    }
    site_program_item {
        int id PK
        int camp_day_id FK
    }

    stored_file |o--o{ site_page : "hovedbillede, SET NULL"
    org_position ||--o| site_staff_area : "CASCADE"
    stored_file |o--o{ site_staff_area : "logo, SET NULL"
    asp_net_users ||--o| site_staff_member : "CASCADE"
    camp_day ||--o| site_program_day : "RESTRICT"
    site_program_day ||--o{ site_program_item : "CASCADE"
```

### `site_page`

En side eller en nyhed på hjemmesiden.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `slug` | `VARCHAR(200)` | nej | | unik blandt ikke-slettede |
| `type` | `VARCHAR(16)` | nej | `ck_site_page_type`: `Page`, `News` | |
| `title` | `VARCHAR(200)` | nej | | |
| `summary` | `TEXT` | ja | | |
| `body_html` | `TEXT` | nej | `''` | |
| `hero_image_file_id` | `INTEGER` | ja | | FK `stored_file.id`, SET NULL |
| `status` | `VARCHAR(16)` | nej | `'Draft'`; `ck_site_page_status`: `Draft`, `Published` | |
| `published_at` | `TIMESTAMPTZ` | ja | | |
| `menu_order` | `INTEGER` | ja | | |
| `seo_description` | `VARCHAR(300)` | ja | | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `site_page_pkey` (`id`); unik partiel
`uq_site_page_slug` (`slug`) `WHERE deleted_at IS NULL`, så en slettet sides
adresse kan genbruges; `ix_site_page_hero_image_file_id`
(`hero_image_file_id`).

**Regler i koden:** `hero_image_file_id` skal pege på en offentlig fil.
`slug` er stien uden skråstreg foran og bagved, med små
bogstaver a-z, tal og bindestreger, eventuelt delt med skråstreg. Første led må
ikke være `site`, `api`, `connect`, `hangfire`, `mcp` eller `nyt`. `body_html` er
renset mod en tilladelsesliste, før den gemmes. En side vises kun, når `status`
er `Published` og `published_at` er nået. `published_at` sættes ved første
udgivelse, hvis den ikke er sat. `menu_order` er `NULL` for sider, der ikke
står i menuen.

**Soft delete:** ja.

### `site_redirect`

Gamle stier, der sendes videre til nye. Bruges endnu ikke af appen (DS-168).

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `from_path` | `VARCHAR(500)` | nej | | unik |
| `to_path` | `VARCHAR(500)` | nej | | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |

**Nøgler og indeks:** `site_redirect_pkey` (`id`); unik
`uq_site_redirect_from_path` (`from_path`).

**Soft delete:** nej.

### `site_staff_area`

En stilling i organisationsdiagrammet, der er et udvalg på hjemmesidens Mød
staben. Højst én række pr. stilling.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `position_id` | `INTEGER` | nej | | PK; FK `org_position.id`, CASCADE |
| `public_name` | `VARCHAR(200)` | nej | | |
| `sort_order` | `INTEGER` | nej | `0` | |
| `logo_file_id` | `INTEGER` | ja | | FK `stored_file.id`, SET NULL |
| `open_spots` | `INTEGER` | ja | `ck_site_staff_area_open_spots`: `NULL` eller større end 0 | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |

**Nøgler og indeks:** `site_staff_area_pkey` (`position_id`);
`ix_site_staff_area_logo_file_id` (`logo_file_id`).

**Regler i koden:** Systemstillingen og personlige assistenter kan ikke være
udvalg. `logo_file_id` skal pege på en offentlig fil af typen `SiteImage`.
`open_spots` er højst 99. Rækken bliver liggende, når stillingen
soft-slettes, men udvalg på slettede stillinger vises ikke.

**Soft delete:** nej.

### `site_staff_member`

En bruger på stabslisten til hjemmesidens Mød staben. Højst én række pr.
bruger.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `user_id` | `TEXT` | nej | | PK; FK `asp_net_users.id`, CASCADE |
| `title` | `VARCHAR(200)` | ja | | |
| `district` | `VARCHAR(16)` | ja | `ck_site_staff_member_district`: `DANEHOF`, `FIONIA` | |
| `sort_order` | `INTEGER` | nej | `0` | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |

**Nøgler og indeks:** `site_staff_member_pkey` (`user_id`).

**Regler i koden:** Brugeren skal beklæde mindst én stilling, der hverken er
systemstillingen eller en personlig assistent. `title` og `district` er
`NULL`, når stillingens titel og spejdergruppens distrikt bruges.

**Soft delete:** nej.

### `site_faq_item`

Et spørgsmål med svar på hjemmesidens HQ FAQ.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `question` | `VARCHAR(300)` | nej | | |
| `answer_html` | `TEXT` | nej | `''` | |
| `sort_order` | `INTEGER` | nej | `0` | |
| `is_published` | `BOOLEAN` | nej | `FALSE` | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |

**Nøgler og indeks:** `site_faq_item_pkey` (`id`);
`ix_site_faq_item_sort_order` (`sort_order`).

**Regler i koden:** `answer_html` renses mod samme tilladelsesliste som
`site_page.body_html`, før den gemmes. Et spørgsmål kan kun udgives med et svar.
Nye spørgsmål lægges sidst. Hjemmesiden viser udgivne spørgsmål sorteret efter
`sort_order` og derefter `id`.

**Soft delete:** nej.

### `site_program_day`

En lejrdags program på hjemmesiden. Højst én række pr. lejrdag.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `camp_day_id` | `INTEGER` | nej | | PK; FK `camp_day.id`, RESTRICT |
| `title` | `VARCHAR(100)` | nej | `''` | |
| `description` | `VARCHAR(300)` | nej | `''` | |
| `is_published` | `BOOLEAN` | nej | `FALSE` | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |

**Nøgler og indeks:** `site_program_day_pkey` (`camp_day_id`).

**Regler i koden:** En dag kan kun udgives med en overskrift og mindst ét punkt.
En lejrdag med programpunkter kan ikke slettes. Er der ingen punkter, slettes
rækken sammen med lejrdagen.

**Soft delete:** nej.

### `site_program_item`

Et punkt i en dags program.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `camp_day_id` | `INTEGER` | nej | | FK `site_program_day.camp_day_id`, CASCADE |
| `start_time` | `TIME` | nej | | dansk tid |
| `title` | `VARCHAR(120)` | nej | | |
| `description` | `VARCHAR(500)` | nej | `''` | |
| `icon` | `VARCHAR(40)` | ja | | |
| `is_leaders_only` | `BOOLEAN` | nej | `FALSE` | |

**Nøgler og indeks:** `site_program_item_pkey` (`id`);
`ix_site_program_item_camp_day_id` (`camp_day_id`).

**Regler i koden:** Punkterne erstattes samlet, når dagen gemmes, så id'erne er
ikke faste. Højst 60 pr. dag. `icon` er navnet på et af de tilladte ikoner i
`ikoner.svg`. Et tidspunkt før 05.00 hører til natten efter dagen og sorteres
sidst.

**Soft delete:** nej.

## Projektstyring

```mermaid
erDiagram
    board {
        int id PK
        varchar key UK
        text created_by_user_id FK
    }
    board_member {
        int board_id PK, FK
        text user_id PK, FK
    }
    board_color {
        int id PK
        int board_id FK
    }
    board_column {
        int id PK
        int board_id FK
        int position
    }
    board_tag {
        int id PK
        int board_id FK
    }
    work_item {
        int id PK
        text created_by_user_id FK
    }
    work_item_assignee {
        int work_item_id PK, FK
        text user_id PK, FK
    }
    work_item_link {
        int id PK
        int work_item_id FK
    }
    work_item_dependency {
        int work_item_id PK, FK
        int depends_on_work_item_id PK, FK
    }
    board_card {
        int id PK
        int board_id FK
        int column_id FK
        int work_item_id FK
        int epic_board_card_id FK
    }
    board_card_tag {
        int board_id FK
        int board_card_id PK, FK
        int board_tag_id PK, FK
    }
    board_card_pull_request {
        int board_card_id PK, FK
        varchar url PK
    }

    board ||--o{ board_member : "CASCADE"
    asp_net_users ||--o{ board_member : "CASCADE"
    board ||--o{ board_color : "CASCADE"
    board ||--o{ board_column : "CASCADE"
    board ||--o{ board_tag : "CASCADE"
    board ||--o{ board_card : "CASCADE"
    board_column ||--o{ board_card : "RESTRICT"
    work_item ||--o{ board_card : "CASCADE"
    board_card |o--o{ board_card : "epic, SET NULL"
    board_card ||--o{ board_card_tag : "CASCADE"
    board_tag ||--o{ board_card_tag : "CASCADE"
    board_card ||--o{ board_card_pull_request : "CASCADE"
    work_item ||--o{ work_item_assignee : "CASCADE"
    asp_net_users ||--o{ work_item_assignee : "CASCADE"
    work_item ||--o{ work_item_link : "CASCADE"
    work_item ||--o{ work_item_dependency : "venter på, CASCADE"
    work_item ||--o{ work_item_dependency : "blokerer, CASCADE"
    org_position |o--o{ work_item : "SET NULL"
```

Et `work_item` er selve kortet. `board_card` er en placering af kortet på en
tavle; et kort kan ligge på flere tavler med én placering pr. tavle. Kortets
status er placeringsbestemt og er lig placeringens kolonne. Der findes ikke et
globalt færdig-flag på `work_item`.

### `board`

En tavle.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `key` | `VARCHAR(64)` | nej | | unik |
| `title` | `VARCHAR(256)` | nej | | |
| `description` | `TEXT` | ja | | |
| `icon` | `VARCHAR(64)` | ja | | |
| `color` | `VARCHAR(16)` | ja | | |
| `is_archived` | `BOOLEAN` | nej | `FALSE` | |
| `is_developer_board` | `BOOLEAN` | nej | `FALSE` | |
| `created_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `board_pkey` (`id`); unik `board_key_key` (`key`).

**Regler i koden:** tavler har ingen rollekrav i databasen. Medlemmer kan læse,
redigere og invitere eksisterende brugere; SysAdmin og CampAdmin har samme
adgang til alle ikke-slettede tavler uden medlemskab. En soft delete af en
tavle sætter kun `deleted_at`; `board_color`, `board_member`, `board_column`,
`board_card` og `work_item_link` bevares. Kolonner og placeringer soft-slettes,
når de fjernes enkeltvis. Farver, medlemskaber og links slettes hårdt enkeltvis,
og alle slettes via `ON DELETE CASCADE` fra en hårdt slettet tavle eller et
hårdt slettet kort.

**Soft delete:** ja.

### `board_member`

Medlemsadgang til en tavle.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `board_id` | `INTEGER` | nej | | PK; FK `board.id`, CASCADE |
| `user_id` | `TEXT` | nej | | PK; FK `asp_net_users.id`, CASCADE |

**Nøgler og indeks:** `board_member_pkey` (`board_id, user_id`), som
forhindrer dobbelt medlemskab; `ix_board_member_user_id` (`user_id`) til opslag
af brugerens tavler.

**Regler i koden:** der er ingen medlemsroller.

**Soft delete:** nej.

### `board_color`

Tavlens navngivne farvepalette.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `board_id` | `INTEGER` | nej | | FK `board.id`, CASCADE |
| `name` | `VARCHAR(64)` | nej | CHECK `length(btrim(name)) > 0` | |
| `color` | `VARCHAR(7)` | nej | CHECK `color ~ '^#[0-9a-f]{6}$'` | |

**Nøgler og indeks:** `board_color_pkey` (`id`); `ix_board_color_board_id`
(`board_id`).

**Regler:** der er ingen unikhedskrav på navn eller farve, ingen fast grænse
på antallet af rækker og ingen relation til kort. En paletteændring ændrer
ikke eksisterende kort.

**Soft delete:** nej.

### `board_column`

En kolonne på en tavle.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `board_id` | `INTEGER` | nej | | FK `board.id`, CASCADE |
| `title` | `VARCHAR(256)` | nej | | |
| `position` | `INTEGER` | nej | | |
| `wip_limit` | `INTEGER` | ja | CHECK `>= 1` | |
| `is_done_column` | `BOOLEAN` | nej | `FALSE` | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `board_column_pkey` (`id`); unikt partielt indeks
`uq_board_column_board_id_position` (`board_id, position`) `WHERE deleted_at IS
NULL`.

**Regler i koden:** `is_done_column` markerer de kolonner, der tæller som
færdige, så "færdig" gælder pr. tavle. En kolonne kan kun slettes, når ingen
aktive placeringer bruger den.

**Soft delete:** ja, så slettede placeringer beholder deres kolonne.

### `board_tag`

Tavlens tags.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `board_id` | `INTEGER` | nej | | FK `board.id`, CASCADE |
| `name` | `VARCHAR(64)` | nej | CHECK `length(btrim(name)) > 0` | |
| `color` | `VARCHAR(7)` | ja | CHECK `color ~ '^#[0-9a-f]{6}$'` | |

**Nøgler og indeks:** `board_tag_pkey` (`id`); alternativ nøgle
`ak_board_tag_board_id_id` (`board_id, id`) til tavleafgrænsede referencer fra
`board_card_tag`; unikt udtryksindeks `ux_board_tag_board_name`
(`board_id, lower(name)`), så navnet er entydigt inden for tavlen uden forskel
på store og små bogstaver.

**Regler:** `NULL` i `color` betyder ingen farve.

**Soft delete:** nej.

### `work_item`

Et kort med indhold, der deles af alle kortets tavleplaceringer.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `title` | `VARCHAR(256)` | nej | | |
| `description` | `TEXT` | ja | | |
| `due_date` | `DATE` | ja | | |
| `priority` | `INTEGER` | nej | `0` | |
| `created_by_user_id` | `TEXT` | ja | | FK `asp_net_users.id`, SET NULL |
| `color` | `VARCHAR(7)` | ja | `work_item_color_check`: `color ~ '^#[0-9a-f]{6}$'` | |
| `created_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `updated_at` | `TIMESTAMPTZ` | nej | `NOW()` | |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `work_item_pkey` (`id`).

**Regler:** `color` har ingen standardværdi; `NULL` betyder ingen farve.
Farven tilhører kortet, ikke dets tavleplacering, og refererer ikke til
`board_color`. Når et kort soft-slettes, bevares dets rækker i
`work_item_assignee`, `work_item_link` og `work_item_dependency`.

**Soft delete:** ja.

### `work_item_assignee`

Kortets ansvarlige brugere.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `work_item_id` | `INTEGER` | nej | | PK; FK `work_item.id`, CASCADE |
| `user_id` | `TEXT` | nej | | PK; FK `asp_net_users.id`, CASCADE |
| `completed_at` | `TIMESTAMPTZ` | ja | | |
| `sort_order` | `INTEGER` | ja | | |

**Nøgler og indeks:** `work_item_assignee_pkey` (`work_item_id, user_id`), som
forhindrer dubletter; `ix_work_item_assignees_user_id` (`user_id`) til opslag
af brugerens opgaver.

**Regler i koden:** tildelinger er fælles for kortets tavleplaceringer og
giver ikke tavleadgang. `completed_at` er tidspunktet, hvor den ansvarlige
klarmeldte sin del af kortet; `NULL` betyder ikke klarmeldt. Klarmeldingen
hører til tildelingen og forsvinder, når den ansvarlige fjernes fra kortet.
`sort_order` er kortets plads i den ansvarliges egen rækkefølge på »Mine
kort« (0 først); `NULL` betyder, at kortet ikke er sorteret endnu og står
sidst. Den forsvinder ligeledes med tildelingen.

**Soft delete:** nej.

### `work_item_link`

Polymorf kobling fra et kort til et domæneobjekt, for eksempel en `Activity`.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `work_item_id` | `INTEGER` | nej | | FK `work_item.id`, CASCADE |
| `entity_type` | `VARCHAR(64)` | nej | | |
| `entity_id` | `INTEGER` | nej | | |

**Nøgler og indeks:** `work_item_link_pkey` (`id`); unik
`work_item_link_work_item_id_entity_type_entity_id_key`
(`work_item_id, entity_type, entity_id`), som forhindrer dobbelte links;
`ix_work_item_link_entity` (`entity_type, entity_id`) til opslag fra
domænesiden.

**Regler i koden:** `entity_id` har ingen fremmednøgle, da koblingen er
polymorf; døde links ryddes i koden.

**Soft delete:** nej.

### `work_item_dependency`

At kortet `work_item_id` venter på kortet `depends_on_work_item_id`.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `work_item_id` | `INTEGER` | nej | `ck_work_item_dependency_not_self`: `work_item_id <> depends_on_work_item_id` | PK; FK `work_item.id`, CASCADE |
| `depends_on_work_item_id` | `INTEGER` | nej | | PK; FK `work_item.id`, CASCADE |

**Nøgler og indeks:** `work_item_dependency_pkey`
(`work_item_id, depends_on_work_item_id`), som forhindrer dubletter;
`ix_work_item_dependency_depends_on_work_item_id` (`depends_on_work_item_id`)
til opslag af de kort, et kort blokerer.

**Regler i koden:** ringe på tværs af flere rækker afvises i koden, ikke i
databasen. Relationen tilhører kortet, ikke en tavleplacering. Rækker til og
fra soft-slettede kort bevares, men vises ikke og indgår ikke i ringtjekket.

**Soft delete:** nej.

### `board_card`

En placering af et `work_item` på en tavle.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `INTEGER` identity | nej | | PK |
| `board_id` | `INTEGER` | nej | | FK `board.id`, CASCADE |
| `column_id` | `INTEGER` | nej | | FK `board_column.id`, RESTRICT |
| `work_item_id` | `INTEGER` | nej | | FK `work_item.id`, CASCADE |
| `position` | `INTEGER` | nej | | |
| `is_epic` | `BOOLEAN` | nej | `FALSE` | |
| `epic_board_card_id` | `INTEGER` | ja | `ck_board_card_epic_not_self`: `epic_board_card_id <> id` | FK `board_card.id`, SET NULL |
| `deleted_at` | `TIMESTAMPTZ` | ja | | |

**Nøgler og indeks:** `board_card_pkey` (`id`); unikt partielt indeks
`uq_board_card_work_item_id_board_id` (`work_item_id, board_id`) `WHERE
deleted_at IS NULL`, så et kort højst har én aktiv placering pr. tavle;
alternativ nøgle `ak_board_card_board_id_id`
(`board_id, id`) til `board_card_tag`; `ix_board_card_board_id` (`board_id`);
`ix_board_card_column_id` (`column_id`); `ix_board_card_epic_board_card_id`
(`epic_board_card_id`) til opslag af en epics kort.

**Regler i koden:**

- At `column_id` tilhører samme tavle som placeringen, håndhæves i koden.
- `is_epic` markerer placeringen som epic, og `epic_board_card_id` peger på
  den epic, placeringen hører til. Når epic'ens placering soft-slettes,
  sætter koden feltet til `NULL` på de aktive kort under den. At epic og kort ligger på samme tavle, at målet er
  markeret som epic, og at der kun er ét niveau, håndhæves i koden. Begge
  kolonner bruges kun på udviklertavler; deaktivering af udviklerfunktionen
  bevarer værdierne.

**Soft delete:** ja. Tags og PR-links på placeringen bevares.

### `board_card_tag`

Tags på en bestemt tavleplacering.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `board_id` | `INTEGER` | nej | | del af begge sammensatte FK |
| `board_card_id` | `INTEGER` | nej | | PK; FK (`board_id, board_card_id`) til `board_card(board_id, id)`, CASCADE |
| `board_tag_id` | `INTEGER` | nej | | PK; FK (`board_id, board_tag_id`) til `board_tag(board_id, id)`, CASCADE |

**Nøgler og indeks:** `board_card_tag_pkey` (`board_card_id, board_tag_id`),
som forhindrer dobbelt tildeling; `ix_board_card_tag_board_id_board_card_id`
(`board_id, board_card_id`); `ix_board_card_tag_board_id_board_tag_id`
(`board_id, board_tag_id`).

**Regler:** de sammensatte fremmednøgler gør, at databasen afviser tildeling
af et tag fra en anden tavle. Sletning af en tagdefinition fjerner dens
tildelinger, også på soft-slettede placeringer.

**Soft delete:** nej.

### `board_card_pull_request`

GitHub-pull-request-links på en tavleplacering.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `board_card_id` | `INTEGER` | nej | | PK; FK `board_card.id`, CASCADE |
| `url` | `VARCHAR(512)` | nej | | PK |

**Nøgler og indeks:** `board_card_pull_request_pkey` (`board_card_id, url`),
så et link er entydigt inden for placeringen.

**Regler i koden:** bruges på udviklertavler; deaktivering af
udviklerfunktionen bevarer rækkerne.

**Soft delete:** nej.

## Historiske tilmeldinger

```mermaid
erDiagram
    historic_presignup {
        int group_id PK, FK
        int camp_year PK
        varchar category PK
    }
    historic_signup {
        int group_id PK, FK
        int camp_year PK
        varchar category PK
        int day_index PK
    }

    scout_group ||--o{ historic_presignup : "RESTRICT"
    scout_group ||--o{ historic_signup : "RESTRICT"
```

Historikken ligger separat fra aktive tilmeldinger og bruger eksisterende
`scout_group.id`. `RESTRICT` gør, at grupper med historik ikke kan
hard-slettes. Ingen historiske personer eller brugere oprettes, og tabellerne
har ingen persondatafelter. Deltagerantal er aggregerede tilmeldinger, ikke et
verificeret antal unikke personer. Importeren erstatter kun det angivne
lejrårs historik i én transaktion.

### `historic_presignup`

Historisk forhåndstilmelding: én række pr. gruppe, lejrår og gren.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `group_id` | `INTEGER` | nej | | PK; FK `scout_group.id`, RESTRICT |
| `camp_year` | `INTEGER` | nej | CHECK `BETWEEN 1900 AND 9999` | PK |
| `category` | `VARCHAR(16)` | nej | CHECK `family`, `beaver`, `wolf`, `junior`, `trop`, `senior`, `rover`, `leader` | PK |
| `participant_count` | `INTEGER` | nej | CHECK `>= 0` | |
| `guest_count` | `INTEGER` | nej | CHECK `>= 0` | |
| `source_document_id` | `TEXT` | nej | | |
| `source_sha256` | `VARCHAR(64)` | nej | CHECK `~ '^[0-9a-f]{64}$'` | |
| `imported_at` | `TIMESTAMPTZ` | nej | | |

**Nøgler og indeks:** `historic_presignup_pkey`
(`group_id, camp_year, category`); unik
`historic_presignup_camp_year_source_document_id_category_key`
(`camp_year, source_document_id, category`), så samme kildegren ikke kobles
til flere grupper.

**Regler:** `participant_count` er gruppens antal for grenen. `guest_count` er
venskabsgruppens antal for grenen, særskilt fra værtsgruppens antal.
`source_document_id` er Firestore-dokument-id'et i den tilhørende samling, og
`source_sha256` er kontrolsummen af normaliserede Firebase-data, kildeprojekt
og lejrår. `imported_at` er seneste importtidspunkt.

**Soft delete:** nej.

### `historic_signup`

Historisk tilmelding pr. gruppe, lejrår, gren og dag.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `group_id` | `INTEGER` | nej | | PK; FK `scout_group.id`, RESTRICT |
| `camp_year` | `INTEGER` | nej | CHECK `BETWEEN 1900 AND 9999` | PK |
| `category` | `VARCHAR(16)` | nej | CHECK `family`, `beaver`, `wolf`, `junior`, `trop`, `senior`, `rover`, `leader` | PK |
| `participant_count` | `INTEGER` | nej | CHECK `>= 0` | |
| `day_index` | `INTEGER` | nej | CHECK `BETWEEN 0 AND 8` | PK |
| `source_document_id` | `TEXT` | nej | | |
| `source_sha256` | `VARCHAR(64)` | nej | CHECK `~ '^[0-9a-f]{64}$'` | |
| `imported_at` | `TIMESTAMPTZ` | nej | | |

**Nøgler og indeks:** `historic_signup_pkey`
(`group_id, camp_year, category, day_index`); unik constraint med
autogenereret, forkortet navn på
(`camp_year, source_document_id, category, day_index`), så hver kilde er unik
pr. dag.

**Regler:** dag 0 indeholder patruljesummer for grenen, ikke summen af dag
1-8. Dag 1-8 svarer for 2024 til lørdag start til lørdag slut. Særskilte
ledertal uden fremmødedage har kun dag 0. En manglende dagsrække betyder ukendt
fremmøde; en eksisterende række med nul betyder registreret nul.

**Soft delete:** nej.

## OpenIddict

```mermaid
erDiagram
    open_iddict_applications {
        text id PK
        varchar client_id UK
    }
    open_iddict_scopes {
        text id PK
        varchar name UK
    }
    open_iddict_authorizations {
        text id PK
        text application_id FK
    }
    open_iddict_tokens {
        text id PK
        text application_id FK
        text authorization_id FK
        varchar reference_id UK
    }

    open_iddict_applications |o--o{ open_iddict_authorizations : "NO ACTION"
    open_iddict_applications |o--o{ open_iddict_tokens : "NO ACTION"
    open_iddict_authorizations |o--o{ open_iddict_tokens : "NO ACTION"
```

OpenIddicts standardentiteter, mappet til snake_case-tabeller. Alle kolonner
undtagen `id` er nullable. Fremmednøglerne har ingen `ON DELETE`-handling.

Refresh-tokens og deres status og udløb gemmes i `open_iddict_tokens` og
`open_iddict_authorizations`; der er ingen særskilt tabel til MCP-login.
Recurring-jobbet `prune-openiddict` kører dagligt kl. 03:00 UTC og kalder
OpenIddicts `PruneAsync`, som sletter ugyldige eller udløbne tokens og
autorisationer, der er mindst syv dage gamle.

### `open_iddict_applications`

OAuth/OIDC-klienter.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `TEXT` | nej | | PK |
| `application_type` | `VARCHAR(50)` | ja | | |
| `client_id` | `VARCHAR(100)` | ja | | unikt indeks |
| `client_secret` | `TEXT` | ja | | |
| `client_type` | `VARCHAR(50)` | ja | | |
| `concurrency_token` | `VARCHAR(50)` | ja | | |
| `consent_type` | `VARCHAR(50)` | ja | | |
| `display_name` | `TEXT` | ja | | |
| `display_names` | `TEXT` | ja | | |
| `json_web_key_set` | `TEXT` | ja | | |
| `permissions` | `TEXT` | ja | | |
| `post_logout_redirect_uris` | `TEXT` | ja | | |
| `properties` | `TEXT` | ja | | |
| `redirect_uris` | `TEXT` | ja | | |
| `requirements` | `TEXT` | ja | | |
| `settings` | `TEXT` | ja | | |

**Nøgler og indeks:** `open_iddict_applications_pkey` (`id`); unik
`ix_open_iddict_applications_client_id` (`client_id`).

**Regler i koden:**

- `permissions` indeholder OpenIddicts JSON-array af klientrettigheder som
  tekst. Authorization-code-klienter har både `gt:authorization_code` og
  `gt:refresh_token`.
- `properties` er OpenIddicts JSON-propertybag. Nøglen
  `ds28:required_app_roles` indeholder et JSON-array af `AppRoles`-navne, og
  mindst én af dem kræves for klientens login. Klientadministrationen kræver
  et ikke-tomt, gyldigt valg og bevarer øvrige properties. Mangler nøglen,
  gælder `WordPressEditor` eller `WordPressAdmin` som standard; en
  tilstedeværende, men tom eller ugyldig værdi afviser login. Der findes ingen
  særskilt tabel eller kolonne til loginrettigheder.

**Soft delete:** nej.

### `open_iddict_scopes`

OAuth-scopes.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `TEXT` | nej | | PK |
| `concurrency_token` | `VARCHAR(50)` | ja | | |
| `description` | `TEXT` | ja | | |
| `descriptions` | `TEXT` | ja | | |
| `display_name` | `TEXT` | ja | | |
| `display_names` | `TEXT` | ja | | |
| `name` | `VARCHAR(200)` | ja | | unikt indeks |
| `properties` | `TEXT` | ja | | |
| `resources` | `TEXT` | ja | | |

**Nøgler og indeks:** `open_iddict_scopes_pkey` (`id`); unik
`ix_open_iddict_scopes_name` (`name`).

**Soft delete:** nej.

### `open_iddict_authorizations`

Autorisationer, som en bruger har givet en klient.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `TEXT` | nej | | PK |
| `application_id` | `TEXT` | ja | | FK `open_iddict_applications.id` |
| `concurrency_token` | `VARCHAR(50)` | ja | | |
| `creation_date` | `TIMESTAMPTZ` | ja | | |
| `properties` | `TEXT` | ja | | |
| `scopes` | `TEXT` | ja | | |
| `status` | `VARCHAR(50)` | ja | | |
| `subject` | `VARCHAR(400)` | ja | | |
| `type` | `VARCHAR(50)` | ja | | |

**Nøgler og indeks:** `open_iddict_authorizations_pkey` (`id`);
`ix_open_iddict_authorizations_application_id_status_subject_ty`
(`application_id, status, subject, type`).

**Soft delete:** nej.

### `open_iddict_tokens`

Udstedte tokens, herunder refresh-tokens.

| Kolonne | Type | Null | Default/CHECK | Nøgle/FK |
| --- | --- | --- | --- | --- |
| `id` | `TEXT` | nej | | PK |
| `application_id` | `TEXT` | ja | | FK `open_iddict_applications.id` |
| `authorization_id` | `TEXT` | ja | | FK `open_iddict_authorizations.id` |
| `concurrency_token` | `VARCHAR(50)` | ja | | |
| `creation_date` | `TIMESTAMPTZ` | ja | | |
| `expiration_date` | `TIMESTAMPTZ` | ja | | |
| `payload` | `TEXT` | ja | | |
| `properties` | `TEXT` | ja | | |
| `redemption_date` | `TIMESTAMPTZ` | ja | | |
| `reference_id` | `VARCHAR(100)` | ja | | unikt indeks |
| `status` | `VARCHAR(50)` | ja | | |
| `subject` | `VARCHAR(400)` | ja | | |
| `type` | `VARCHAR(150)` | ja | | |

**Nøgler og indeks:** `open_iddict_tokens_pkey` (`id`);
`ix_open_iddict_tokens_application_id_status_subject_type`
(`application_id, status, subject, type`);
`ix_open_iddict_tokens_authorization_id` (`authorization_id`); unik
`ix_open_iddict_tokens_reference_id` (`reference_id`).

**Soft delete:** nej.

## Hangfire

```mermaid
erDiagram
    job {
        bigint id PK
        bigint stateid
    }
    state {
        bigint id PK
        bigint jobid FK
    }
    jobparameter {
        bigint id PK
        bigint jobid FK
    }
    jobqueue {
        bigint id PK
        bigint jobid
    }

    job ||--o{ state : "CASCADE"
    job ||--o{ jobparameter : "CASCADE"
```

Skemaet `hangfire` ejes af DbUp, ikke af Hangfire. `007_hangfire.sql`
vendorer Hangfire.PostgreSql-installationsscripts `Install.v3` til
`Install.v23` (version 1.21.1) med de versionsopdateringer, som Hangfires
installer ellers udfører mellem scripts. `PrepareSchemaIfNecessary = false` i
`DS.Infrastructure/ConfigureInfrastructure.cs` forhindrer Hangfire i selv at
ændre skemaet. Kolonner, typer og indeks fremgår af `007_hangfire.sql`.

| Tabel | Indhold |
| --- | --- |
| `schema` | Én række med installationsversionen (`23`) |
| `job` | Jobs med `invocationdata` og `arguments` som JSONB |
| `state` | Jobbets tilstandshistorik; FK `jobid` til `job.id` med `ON DELETE CASCADE` og `ON UPDATE CASCADE` |
| `jobparameter` | Jobparametre; FK `jobid` til `job.id` med `ON DELETE CASCADE` og `ON UPDATE CASCADE` |
| `jobqueue` | Køposter; `jobid` har ingen fremmednøgle |
| `server` | Aktive Hangfire-servere med heartbeat |
| `lock` | Distribuerede låse, unik på `resource` |
| `set`, `hash`, `list` | Hangfires nøgle-/værdilagring, blandt andet recurring jobs |
| `counter`, `aggregatedcounter` | Tællere til dashboardets statistik |

Mails sendes som Hangfire-jobs uden outbox-tabel: hver mail enqueues direkte
med modtager, emne og tekst som job-argumenter i `hangfire.job.arguments`.
Fejlede mails ligger som Failed-jobs i dashboardet med exception og kan
genkøes manuelt. `DS.Worker` udfører jobs og registrerer recurring jobs;
Website lægger kun jobs i kø.

### Vedligehold

`hangfire.schema.version` skal svare til de installerede scripts; hæves den
ikke korrekt, springer Hangfires egne install-scripts (`version >= N`) over
eller fejler. Ved opgradering af Hangfire.PostgreSql tilføjes et nyt
migrationsscript med de nye install-scripts og den tilhørende
versionsopdatering.
