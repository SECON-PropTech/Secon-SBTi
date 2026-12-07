# Säkerhetskopiering och återställning

Denna rutin hör till #63 och IF-DB.01 (Must): lagrade rapporterade uppgifter ska kunna säkerhetskopieras och återställas. Kravet finns i både [kravspecifikationen](https://docs.google.com/document/d/1AXVG5r5j5HdoRU1fMBv_InjZY0_xNKCYKj3Ok0MfB-Q) och [MVP:n](https://docs.google.com/document/d/1PwUQhkdBcfnU_u9WAXU24AJeIDINpMWfJZSGzR7vEz0).

## Omfattning

Skripten säkerhetskopierar hela PostgreSQL-databasens schema och data. Det omfattar rapporterade uppgifter för alla scopes samt användare, kategorier, fördelningar, importmetadata och relationer.

PostgreSQLs serverkonton och serverinställningar ingår inte. Applikationens konfiguration och eventuella bilagefiler på disk ingår inte heller; tabellen `attachment` innehåller metadata och en sökväg till filen. Om sådana filer används behöver deras lagringsplats ingå i Secons filbackup.

## Förutsättningar

- PowerShell 7.
- PostgreSQL-verktygen `pg_dump`, `pg_restore` och `createdb` finns i PATH.
- Använd samma huvudversion av verktygen som databasservern och återställ till samma PostgreSQL-huvudversion.
- Backupkontot kan läsa alla databasens tabeller. Återställningskontot kan skapa databaser och databasobjekt.
- Backupkatalogen ligger utanför projektet och har begränsad åtkomst. Kopior ska även finnas på lagring som kan användas om databasservern eller dess disk slutar fungera.

Kontrollera verktygsversionerna med `pg_dump --version` och `pg_restore --version`. Databasserverns version kan läsas med `SELECT version();` i pgAdmin.

Om verktygen inte hittas i Windows, lägg den installerade PostgreSQL-versionens `bin`-katalog i terminalens PATH.

PostgreSQL efterfrågar lösenord när det behövs. Använd databasens konto, inte applikationens inloggning. Lägg inte lösenord i skripten, kommandona, loggar eller versionshanteringen. Backupfilerna innehåller applikationsdata och ska hanteras som databasen.

## Säkerhetskopiera

Öppna PowerShell i projektets rotmapp. Exemplet nedan gäller en lokal databas. Anpassa server, port, konto och backupkatalog till den överenskomna driftmiljön.

```powershell
$backupFile = & .\infrastructure\scripts\backup-database.ps1 `
    -Server localhost `
    -Port 5432 `
    -DatabaseUser postgres `
    -Database secon_sbti `
    -BackupDirectory 'C:\SeconBackups'

$backupFile
```

Skriptet skriver ut sökvägen till en unik `.dump`-fil när kommandot lyckats och arkivets innehållsförteckning kan läsas. En pågående fil har ändelsen `.partial` och tas bort om körningen misslyckas. En läsbar innehållsförteckning ersätter inte en verifierad återställning.

Registrera körningen som lyckad först när skriptet avslutats utan fel och den färdiga filen finns på den överenskomna backupplatsen.

## Återställ i separat testmiljö

Välj ett nytt databasnamn på testservern. Måldatabasen får inte redan finnas. Kör inga migrationer mot måldatabasen före återställning; backupen innehåller schemat.

```powershell
& .\infrastructure\scripts\restore-database.ps1 `
    -Server localhost `
    -Port 5432 `
    -DatabaseUser postgres `
    -TargetDatabase secon_restore_test `
    -BackupFile $backupFile
```

Om du öppnat en ny terminal anger du sökvägen till den befintliga backupfilen som `-BackupFile` i stället för variabeln `$backupFile`.

Skriptet kontrollerar arkivet och skapar en ny tom databas. Om namnet redan används avbryts körningen utan återställning. Återställningen körs i en transaktion; om den misslyckas rullas ändringarna tillbaka och den nya tomma databasen finns kvar för felsökning.

Återställda objekt ägs av återställningskontot. PostgreSQL-konton och databasbehörigheter behöver konfigureras för applikationens driftkonto innan applikationen ansluts.

Anslut en separat testinstans av backend till den återställda databasen med den kodversion som hör till backupen. Ändra inte den ordinarie instansens databasanslutning.

## Kontrollera återställningen

Kontrollera att sparade uppgifter och rapporter kan läsas. Jämför poster, datum, enheter, kategorier och summeringar med det dokumenterade underlaget från säkerhetskopieringstillfället. SEK och styck ska kontrolleras var för sig.

Vid en lokal verifiering med oförändrad testdata kan alla publika tabellers innehåll jämföras genom att köra följande i `psql` mot käll- och måldatabasen. Jämför resultaten, med tabeller och rader sorterade.

```sql
SELECT format(
    'SELECT %L AS table_name,
        coalesce(jsonb_agg(row_data ORDER BY row_data::text), ''[]''::jsonb)::text AS contents
     FROM (SELECT to_jsonb(row_value) AS row_data FROM public.%I row_value) rows;',
    tablename, tablename)
FROM pg_tables
WHERE schemaname = 'public'
ORDER BY tablename
\gexec
```

Källdata får inte ändras mellan jämförelsen och backupen i denna verifiering. Resultatet innehåller databasuppgifter och ska förvaras med samma åtkomstbegränsning som backupen.

Det befintliga automatiserade `BackupRestoreTests` kontrollerar en användarpost. Det ersätter inte kontrollen av rapportdata ovan.

## Återställningsprotokoll

Dokumentera varje genomförd verifiering:

- Datum och ansvarig:
- Kodversion:
- PostgreSQL- och verktygsversion:
- Källdatabas och backupfil:
- Separat testserver och måldatabas:
- Kontrollerade uppgifter och rapporter:
- Resultat av jämförelsen:
- Eventuella avvikelser:

### Lokal verifiering för #63

Verifierat 2026-12-07 av Codex på JosefZakarias uppdrag. Utgångspunkt: `develop` vid `d7381b5` och de lokala #63-skripten.

- Miljö: separat tillfällig Docker-container, PostgreSQL 15.20; Windows-klient `pg_dump 15.13`.
- Källa: `issue63_source`, skapad med projektets V1- och V2-migrationer och påhittad rapportdata.
- Mål: ny separat databas `issue63_restored` i testcontainern.
- Backupfil: `issue63_source-20261207T175607746Z-05469c98faf74889aa57f3c29fbfb1cd.dump`.
- Arkivets SHA-256: `648EBD05CD07629947DBD1F2E948FA94E05E54CE30B7EE9BC1EE1E1E80FAE2B3`.
- Resultat: innehållet i samtliga 29 publika tabeller var identiskt efter återställning.
- Läsbara rapportvärden: varor 1 250,50 SEK och 3 styck, tjänster 2 400,75 SEK, försäljningsantal 4, energi 5 000 kWh, fordonsförbrukning 50 liter, avfall 25 kg, 1 flygresa och markresa 100 km.
- Befintlig måldatabas nekades och dess innehåll förblev oförändrat.
- Misslyckad backup från en saknad databas lämnade ingen `.partial`-fil.
- En relativ backupkatalog följde PowerShells aktuella katalog även när processens startkatalog var en annan.
- Ogiltig arkivfil nekades innan någon måldatabas skapades.
- Ett läsbart men avsiktligt ofullständigt arkiv nekades vid återställning; transaktionen rullades tillbaka och inga tabeller lämnades kvar i måldatabasen.
- Testcontainern togs bort efter verifieringen. Inga befintliga databaser eller verkliga rapportuppgifter användes.

Detta verifierar databasverktygen och skripten lokalt. Läsning genom en separat applikationsinstans i Secons överenskomna driftmiljö är ännu inte verifierad.

## Inför överlämning till Secon

Stäm av följande med Secon och driftmiljöarbetet i #14:

- Databasserver, PostgreSQL-version och driftkonton.
- Ansvarig för backup, körningsintervall, lagringsplats och hur länge kopior ska sparas.
- Separat testmiljö för återställning och eventuell lagringsplats för bilagefiler.

Uppdatera kommandona med de överenskomna uppgifterna och dokumentera en verifierad återställning. Driftrutinen behöver bekräftas för Secons miljö innan #63 stängs.

## PostgreSQL-dokumentation

- [pg_dump](https://www.postgresql.org/docs/16/app-pgdump.html)
- [pg_restore](https://www.postgresql.org/docs/16/app-pgrestore.html)
- [createdb](https://www.postgresql.org/docs/16/app-createdb.html)
