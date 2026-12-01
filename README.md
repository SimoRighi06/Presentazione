## Modifiche di sicurezza (sintesi)

Dettaglio completo, file per file, in [CHANGELOG_SICUREZZA.md](CHANGELOG_SICUREZZA.md).

- Backend: segreto JWT e password admin non più nel codice; endpoint di scrittura clienti e endpoint AI ora richiedono login.
- Backend: CORS configurabile da `Cors:AllowedOrigins`; rimosso `/weatherforecast`.
- Frontend: login e chiamate admin usano `VITE_API_URL`; rimossa la chiave API dal bundle; token admin solo in `sessionStorage`.
- Proxy di sviluppo (`vite.config.ts`): validazione del nome sito e blocco del path traversal.
- Gitignore: il backend è ora tracciabile; i segreti (`appsettings*.json`, `.env`) e gli artefatti restano esclusi.
- Da fare a mano: ruotare JWT e chiave Gemini, cambiare la password admin, impostare i segreti con user-secrets.

primo codice generato in devmode:

```
<section
  class="hero-section position-relative vh-100 d-flex align-items-center justify-content-center text-white"
>
  <img
    src="hero-torbole.jpg"
    fetchpriority="high"
    class="position-absolute top-0 start-0 w-100 h-100 object-fit-cover"
    alt="Torbole Aparthotel Hero"
  />
  <div
    class="overlay position-absolute top-0 start-0 w-100 h-100 bg-dark opacity-40"
  ></div>
  <div class="container position-relative z-1 text-center">
    <h1 class="display-1 fw-light text-uppercase tracking-wide">
      This must be the place.
    </h1>
  </div>
</section>

´´´
```
