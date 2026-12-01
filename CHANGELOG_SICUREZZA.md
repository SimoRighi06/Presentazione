# Modifiche di sicurezza e preparazione alla pubblicazione

Elenco puntuale di cosa è stato modificato, file per file.

## 1. Gitignore

- `.gitignore` (root): rimossa la riga `backend/` che escludeva l'intera cartella dal repository.
- Ora si escludono solo gli artefatti: `**/bin/`, `**/obj/`, `*.db`, `*.sqlite*`, `*.pdb`, `*.user`, `.vs/`.
- Esclusi i file di configurazione con segreti: `**/appsettings.json`, `**/appsettings.*.json`, `secrets.json`, `.env`, `.env.*`.
- Eccezione: `**/appsettings.example.json` è tracciato (senza segreti).
- Esclusa `**/Prove_QueryScripts/` (script con dati di clienti).

## 2. Backend (`backend/Presentazione.Api`)

**`Program.cs`**
- Il segreto JWT non ha più un valore di fallback nel codice. Se manca o è più corto di 32 caratteri, l'app non parte.
- Password dell'admin iniziale: rimossa `Presentazione26!` hardcoded. L'admin viene creato solo se è impostata `Admin:InitialPassword`.
- Origini CORS lette da `Cors:AllowedOrigins` (con i valori precedenti come default). Metodi e header ristretti a quelli usati.
- Rimosso l'endpoint demo `/weatherforecast`.

**`Controllers/AuthController.cs`**
- Rimosso il fallback del segreto JWT. Se manca, il login risponde 500 invece di firmare con una chiave nota.

**`Controllers/PresentationsController.cs`**
- `GET api/presentations/clients`: da anonimo a richiede autenticazione (espone l'elenco clienti).
- `POST api/presentations`: da anonimo a richiede autenticazione.
- `PUT api/presentations/{slug}`: da anonimo a richiede autenticazione.
- `GET api/presentations/{slug}` resta pubblico: la vista cliente lo usa senza login.

**`Controllers/DevModeController.cs`**
- Attivato `[Authorize]` sull'endpoint `api/devmode/analyze`, che chiama un servizio AI a pagamento.

**`appsettings.json`**
- `Jwt:Secret` svuotato. Aggiunti `Cors:AllowedOrigins`.

**`appsettings.Development.json`**
- Rimossi il segreto JWT e la chiave Gemini. Il file era anche JSON non valido (virgolette escapate). Ora è valido e con chiave vuota.

**`appsettings.example.json`** (nuovo)
- Modello con tutte le chiavi da impostare, senza valori reali.

## 3. Frontend (`src/`)

**`components/Login/AdminLoginGate.tsx`**
- URL di login da `VITE_API_URL` invece di `http://localhost:5087` fisso. Se la variabile manca, mostra un errore.

**`components/DevMode/hooks/useAIAnalysis.ts`**
- Base URL da `VITE_API_URL`, senza fallback su localhost.
- Token letto solo da `sessionStorage.admin_token`. Rimosso il log che stampava parte del token.

**`components/ConfigPan/ConfigPanel.tsx`**
- Le chiamate verso `api/presentations` (lista clienti e salvataggio) inviano `Authorization: Bearer <token>` preso da `admin_token`.
- Rimossa la lettura di `VITE_API_KEY` dal frontend: una chiave nel bundle è pubblica.
- Se non c'è un token, il salvataggio si ferma e chiede di rifare il login.

**`vite.config.ts`** (proxy di sviluppo `/bozze-proxy`)
- Accetta solo nomi di sito formati da lettere, numeri e trattini (max 63 caratteri).
- Blocca i segmenti `..` e `.` nel percorso.

## 4. Azioni manuali (da fare tu)

1. **Revoca i segreti esposti.** La chiave JWT e la chiave Gemini stavano in file di configurazione che potrebbero essere già finiti in git o su altri dispositivi. Generane di nuove e revoca le vecchie (console Google AI Studio per Gemini).
2. **Cambia la password admin.** La password `Presentazione26!` era nel codice e il database locale ha ancora quell'hash. Elimina la riga `admin` da `presentationhub.db` (o ricrea il DB) e rigenera l'admin con `Admin:InitialPassword` impostata.
3. **Imposta i segreti fuori dal repo** (in locale, dentro `backend/Presentazione.Api`):
   ```
   dotnet user-secrets init
   dotnet user-secrets set "Jwt:Secret" "<segreto-nuovo-di-almeno-32-caratteri>"
   dotnet user-secrets set "Admin:InitialPassword" "<password-nuova>"
   dotnet user-secrets set "Gemini:ApiKey" "<nuova-chiave>"
   ```
   In produzione usa le variabili d'ambiente `Jwt__Secret`, `Admin__InitialPassword`, `Gemini__ApiKey`.
4. **Controlla cosa è già tracciato da git.** Se `appsettings.json`, `*.db` o `bin/`/`obj/` risultano già nel repo, vanno rimossi dall'indice senza cancellarli dal disco:
   ```
   git rm -r --cached backend/Presentazione.Api/bin backend/Presentazione.Api/obj
   git rm --cached backend/Presentazione.Api/appsettings.json backend/Presentazione.Api/appsettings.Development.json
   git rm --cached backend/Presentazione.Api/*.db
   ```
   Se i segreti sono già nella cronologia di git, la rimozione dal file non basta: vanno ruotati (punto 1).
5. **Variabili frontend.** Imposta `VITE_API_URL` nel `.env` locale e nelle variabili di Vercel. Non impostare `VITE_API_KEY`.
6. **Ruota anche la password admin** se la stessa password è usata altrove.

## 5. Da decidere (non modificato)

- **Rewrite Vercel `/bozze-proxy/:site/:path*`** in `vercel.json`: il segnaposto è scritto `site` invece di `:site` e la destinazione è `http`. Inoltre accetta qualsiasi sottodominio. Serve una decisione su come limitare il proxy in produzione.
- **Rate limit sul login** lato backend: oggi il blocco dopo 4 tentativi è solo nel browser.
- **Scadenza del token** (2 ore): valutare se accorciarla o aggiungere refresh.
- **Hosting del backend**: dove ospitarlo (Azure App Service, IIS, altro). Influisce su `Cors:AllowedOrigins` e `VITE_API_URL`.
