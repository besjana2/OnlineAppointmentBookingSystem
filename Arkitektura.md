# Arkitektura e sistemit për rezervimin e termineve
**Besjana Kurtaj • UBT • Master**

## Problemi dhe kufijtë
Dy pacientë mund të shohin të njëjtën orë të lirë para se njëri të konfirmojë vizitën. Klinika ka nevojë për një orar të përbashkët që pranon vetëm një rezervim për mjek dhe orë. Pacienti kontrollon vizitat e veta. Stafi sheh emrin e llogarisë që ka rezervuar dhe hap ose mbyll oraret e lira. Sistemi shfaq konfirmime brenda faqes. Pagesat, kartelat klinike dhe SMS janë jashtë prototipit.

## C4 • Niveli 1, konteksti
```mermaid
flowchart LR
 P[Pacienti] -->|Rezervon, ndryshon, anulon| T[Sistemi Termini]
 K[Stafi i klinikës] -->|Hap dhe mbyll orare| T
 T -->|Kthen konfirmimin ose konfliktin| P
 T -->|Tregon listën e vizitave| K
```

## C4 • Niveli 2, kontejnerët
```mermaid
flowchart LR
 P[Pacienti ose stafi] -->|Përdor faqen| UI
 subgraph Termini
 UI[Shfletuesi • HTML, CSS, JavaScript] -->|HTTP POST me JSON dhe cookie| API[ASP.NET Core 9 • Minimal API]
 API -->|SQL me parametra dhe transaksione| DB[(SQLite • termini.db)]
 end
```

Web/wwwroot/index.html paraqet oraret. Web/Program.cs kontrollon hyrjen dhe rolet. Web/Schedule.cs zbaton rregullat e rezervimeve përmes SQL. Identiteti zotëron llogaritë dhe sesionet. Orari zotëron gjendjen e vizitave. Pacienti identifikohet nga sesioni, jo nga emri i dërguar gjatë rezervimit.

## Modeli dhe kontrata
users(name PK, hash) lidhet 1 me shumë me slots(id PK, doctor, start, patient FK, blocked). Një rresht është i lirë, i mbyllur ose i rezervuar. Çifti (doctor,start) është unik. Indeksi one_visit ndalon dy vizita të një pacienti në të njëjtën orë. Anulimi liron rreshtin pa ruajtur historinë.

Çdo kërkesë POST /api/{op} përdor JSON dhe X-Termini me vlerë 1. register dhe login marrin name e pass. list dhe logout marrin {}. book, cancel dhe toggle marrin id. move merr from dhe id. Përgjigjet përfshijnë 200 për sukses, 401 për mungesë sesioni, 403 për rol të palejuar, 409 për konflikt dhe 503 për gabim SQLite gjatë kërkesës.

## Skenarët e cilësisë
| Atributi | Stimuli dhe objektivi | Rezultati lokal |
|---|---|---|
| Integriteti | 20 kërkesa paralele për një orar të lirë. Saktësisht një sukses. | 1 sukses, 19 konflikte |
| Privatësia | Pacienti i dytë lexon listën dhe tenton anulimin e vizitës së tjetrit. Asnjë emër i zbuluar dhe asnjë anulim. | Fusha patient ishte null dhe anulimi mori 409 |
| Performanca | 50 lexime radhazi pas ngrohjes. Synimi p95 nën 200 ms. | 3,28 ms në ekzekutimin fillestar lokal |

Koha përfshin kërkesën HTTP dhe leximin e JSON. Matja përdor vlerën e 48-të në rend rritës. Nuk parashikon performancën në internet. Programi Tests/Program.cs kaloi 10 kontrolle, përfshirë rikthimin e transaksionit. Regjistrat e ASP.NET Core tregojnë kodin HTTP dhe kohën. Aplikacioni regjistron veprimin dhe ID-në e terminit pas suksesit.

## Vendimet arkitekturore të pranuara
### ADR 01 • Monolit me shtresa
Një klinikë ka një proces rezervimi. Një aplikacion i vetëm lejon nisjen me një komandë dhe transaksionin lokal të ndryshimit. Mikroshërbimet do të kërkonin koordinim për të njëjtën garanci integriteti. Shtresat publikohen bashkë. Rishiko ndarjen nëse ngarkesa e leximeve kalon objektivin p95.

### ADR 02 • SQLite dhe Repository
Schedule shërben si Repository dhe përqendron SQL në një vend. Alternativa me SQL brenda secilit endpoint do të përsëriste kushtet e pronësisë. SQLite e bën demonstrimin të riprodhueshëm pa server të veçantë. Shkrimet serializohen. Nëse rriten pritjet e shkrimit, krahaso me PostgreSQL me të njëjtin test konkurrence.

### ADR 03 • Rezervim me përditësim të kushtëzuar
Leximi i lirë mund të jetë i vjetruar para konfirmimit. UPDATE pranon vetëm një rresht të lirë dhe të hapur. Kontrolli vetëm në shfletues do të lejonte konflikt. Kërkesat që humbin marrin 409 dhe duhet të zgjedhin orë tjetër. Testi me 20 kërkesa verifikon rregullin.

### ADR 04 • Unit of Work për ndryshimin
Lirimi dhe rezervimi kryhen në një transaksion SQLite. Dy thirrje të pavarura mund ta linin pacientin pa vizitë. Nëse destinacioni është zënë, transaksioni mbyllet pa commit dhe rikthen orarin e vjetër. Ky model zgjat bllokimin gjatë dy shkrimeve. Testi rollback kërkon që vizita origjinale të mbetet e pacientit.

### ADR 05 • Sesione në server dhe autorizim për çdo veprim
Një token i rastësishëm në cookie HttpOnly lidhet me llogarinë për dy orë. Përkundrejt një JWT autonome, dalja mund ta zhvlerësojë menjëherë sesionin. Rinisja kërkon kyçje të re. Testet verifikojnë 401 pas daljes dhe 403 kur pacienti provon të mbyllë orarin.

## Dështimet dhe reflektimi
Nëse baza dështon gjatë një kërkese, API kthen 503. Pas një përgjigjeje të humbur përdoruesi duhet të rifreskojë listën para riprovimit. Pamja e një shfletuesi tjetër mbetet e vjetruar deri në rifreskim. Nuk përdoret broker. Prototipi nuk kërkon shërbim cloud me pagesë. Kostoja e prodhimit nuk është matur.

Për përdorim real do të zëvendësoja së pari llogarinë e përbashkët të stafit me role individuale dhe auditim. Do të kërkoheshin HTTPS, kufizim tentativash, pastrim i sesioneve të skaduara, kopje rezervë dhe teste rikuperimi. Për disa instanca do të rishikoja ADR 05 me ruajtje të përbashkët të sesioneve.
