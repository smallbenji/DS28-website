# Budgetdemo til lejr- og distriktschefer

Demoen bruger kun opdigtede data og en lokal database. Kør den aldrig mod
produktion. `tools/budget_demo/seed.sql` stopper, hvis databasen allerede har
grupper, budgetkategorier eller bestillinger.

## Klargøring

1. Start en tom database:

   ```sh
   docker run -d --name ds28-budget-demo -e POSTGRES_PASSWORD=demo -e POSTGRES_DB=ds28 -p 127.0.0.1:55432:5432 postgres:17-alpine
   ```

2. Byg frontenden og start Website over HTTPS mod demodatabasen. Miljøvariabler
   går forud for andre indstillinger, og migreringerne kører ved opstart:

   ```sh
   npm run build --prefix src/DS.Frontend
   ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=https://localhost:5090 DS__ConnectionString="Host=127.0.0.1;Port=55432;Database=ds28;Username=postgres;Password=demo" DS__FileStoragePath=/tmp/ds28-demo DS__NotificationsEnabled=false dotnet run --project src/DS.Backend/DS.Backend.csproj --no-launch-profile
   ```

3. Opret demobrugeren `demo@example.com` på `https://localhost:5090/register`,
   og log ud igen.
4. Læg demodata ind, genstart Website, og log ind:

   ```sh
   docker exec -i ds28-budget-demo psql -U postgres ds28 -v demo_email=demo@example.com < tools/budget_demo/seed.sql
   ```

Brugeren får rollerne Lejrchef og Materialeansvarlig og bliver medlem af
Demogruppen (9999). Gruppen forventede 30 spejdere og har 25 tilmeldte i fire
patruljer, alle hel uge. Priserne og budgetterne er opdigtede.

Start forfra ved at slette containeren med `docker rm -f ds28-budget-demo`.

## Manuskript

| Trin | Vis | Forventet resultat |
| --- | --- | --- |
| 1 | Økonomi, Overblik | Deltagerbetaling: budget 42.000 kr., forventet 35.000 kr., modtaget "Ukendt" |
| 2 | `/group/final-signup`: tilmeld spejder nr. 26, og vælg hel uge | Forventet stiger til 36.400 kr. Følg "Beregnet ud fra tilmeldingen" til gruppen |
| 3 | Materialer, Bestillinger: opret en kladde på 20 rafter til pionerarbejde | Overblikket er uændret: disponibelt 5.000 kr. |
| 4 | Afgiv bestillingen | Reserveret 900 kr. og disponibelt 4.100 kr. Følg "1 bestilling" til ordren |
| 5 | Ret antallet til 30, og annullér derefter | Reserveret 1.350 kr., derefter 0 kr. |
| 6 | Økonomi, Fakturering: gem fakturagrundlaget for Demogruppen | 26 deltagere og 36.400 kr. er gemt med navn og tidspunkt |
| 7 | `/group/final-signup`: afmeld to spejdere | Fakturering viser 24 deltagere, 36.400 kr. mod 33.600 kr. og forskellen -2.800 kr. Gruppen er fremhævet |

Sig tydeligt: forventet er ikke modtaget, reserveret er ikke bogført, og et
gemt grundlag er ikke en sendt faktura. Faktura og korrektion sker uden for HQ.
Prognoser, notifikationer og integrationer er ikke med.

Hjemmesiden, ønskerunden og aktivitetstilmeldingen fra den samlede
demo-checkliste i DS-181 er ikke dækket af dette datasæt.

## Beslutninger på mødet

- Bruges HQ til hele tilmeldingen, og hvad skal distriktet have i
  Medlemsservice?
- Hvem må se reserverede og disponible beløb? Det er besluttet, at kun
  materialeansvarlige og systemadministratorer afgiver bestillinger.
- Hvor kommer bekræftet forbrug og betaling fra, og hvem afstemmer? Se
  spørgsmålene under DS-185 i [finance.md](features/finance.md).
- Er manuel bekræftelse i HQ nok, eller skal der undersøges en integration?
