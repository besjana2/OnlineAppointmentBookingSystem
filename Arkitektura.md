# Arkitektura e sistemit për rezervimin e termineve
**Besjana Kurtaj • UBT • Master**

## Problemi dhe kufijtë
Dy pacientë mund të shohin të njëjtën orë të lirë para se njëri të konfirmojë vizitën. Klinika ka nevojë për një orar të përbashkët që pranon vetëm një rezervim për mjek dhe orë. Pacienti kontrollon vizitat e veta. Stafi sheh emrin e llogarisë që ka rezervuar dhe hap ose mbyll oraret e lira. Sistemi shfaq konfirmime brenda faqes. Pagesat, kartelat klinike dhe SMS janë jashtë prototipit.

## C4 • Niveli 1, konteksti
```mermaid
flowchart LR
 P[Pacienti] -->|Rezervon, ndryshon, anulon| T[Sistemi Termini]
 M[Mjeku] -->|Konfirmon ose refuzon kërkesat e veta| T
 K[Stafi i klinikës] -->|Hap dhe mbyll orare| T
 T -->|Kthen konfirmimin ose konfliktin| P
 T -->|Tregon listën e vizitave| K
```

## C4 • Niveli 2, kontejnerët
```mermaid
flowchart LR
 P[Pacienti, mjeku ose stafi] -->|Përdor faqen| UI
 subgraph Termini
 UI[Shfletuesi • HTML, CSS, JavaScript] -->|HTTP POST me JSON dhe cookie| API[ASP.NET Core 9 • Minimal API]
 API -->|SQL me parametra dhe transaksione| DB[(SQLite • termini.db)]
 end
```

## Clean Architecture dhe varësitë e kodit

Aplikacioni publikohet si një monolit ASP.NET Core. Katër projektet e prodhimit ndajnë përgjegjësitë brenda të njëjtit proces. Shigjetat në diagram tregojnë referencat mes projekteve gjatë përpilimit.

```mermaid
flowchart LR
 Web --> Application
 Web --> Infrastructure
 Infrastructure --> Application
 Application --> Domain
```

| Projekti | Përgjegjësia | Shembuj |
|---|---|---|
| Domain | Rregullat që nuk varen nga transporti ose ruajtja | Actor.Can, Role, ClinicCalendar |
| Application | Veprimet e përdoruesve dhe kontratat që kërkojnë këto veprime | AccountService, BookingService, ScheduleService, DoctorService, Contracts.cs |
| Infrastructure | SQL, transaksionet, leximet dhe inicializimi i databazës | SqliteClinic.cs, Doctors.cs |
| Web | Ndërfaqja, sesionet, fjalëkalimet, përkthimi i rezultateve në HTTP dhe konfigurimi i varësive | Program.cs, ClinicEndpoints.cs, SessionStore.cs, PasswordService.cs, wwwroot |

Web/Program.cs lidh ndërfaqet IUserRepository, IDoctorRepository, IScheduleRepository dhe IAppointmentRepository me të njëjtin objekt SqliteClinic. Ky objekt hap lidhje sipas veprimit. Një ndryshim termini përdor një lidhje dhe një transaksion për lirimin, rezervimin dhe historikun. IPasswordService lidhet me PasswordService në Web, ku përdoret ASP.NET Core Identity.

### Si përpunohet një rezervim

1. Shfletuesi dërgon POST /api/book me ID-në e orarit. SessionStore e identifikon pacientin nga cookie.
2. ClinicEndpoints ia kalon kërkesën BookingService. Actor.Can verifikon nëse roli e lejon rezervimin.
3. BookingService thërret IAppointmentRepository.Change. SqliteClinic kontrollon disponueshmërinë në çastin e shkrimit dhe regjistron ngjarjen në të njëjtin transaksion.
4. Në rast konflikti, shërbimi sinjalizon Failure.Conflict dhe Web kthen HTTP 409. Ndërfaqja rifreskon orarin.

## Modeli dhe kontrata
users(name PK, hash) lidhet 1 me shumë me slots(id PK, doctor, start, patient FK, blocked). Një rresht është i lirë, i mbyllur ose i rezervuar. Çifti (doctor,start) është unik. Indeksi one_visit ndalon dy vizita të një pacienti në të njëjtën orë. Anulimi liron rreshtin dhe shton një ngjarje në events.

Çdo kërkesë POST /api/{op} përdor JSON dhe X-Termini me vlerë 1. register dhe login marrin name e pass. list dhe logout marrin {}. book, cancel dhe toggle marrin id. move merr from dhe id. Përgjigjet përfshijnë 200 për sukses, 401 për mungesë sesioni, 403 për rol të palejuar, 409 për konflikt dhe 503 për gabim SQLite gjatë kërkesës.

## Skenarët e cilësisë
| Atributi | Stimuli dhe objektivi | Rezultati lokal |
|---|---|---|
| Integriteti | 20 kërkesa paralele për një orar të lirë. Saktësisht një sukses. | 1 sukses, 19 konflikte |
| Privatësia | Pacienti i dytë lexon listën dhe tenton anulimin e vizitës së tjetrit. Asnjë emër i zbuluar dhe asnjë anulim. | Fusha patient ishte null dhe anulimi mori 409 |
| Performanca | 50 lexime radhazi pas ngrohjes. Synimi p95 nën 200 ms. | 3,28 ms në ekzekutimin fillestar lokal |

Koha përfshin kërkesën HTTP dhe leximin e JSON. Matja përdor vlerën e 48-të në rend rritës. Nuk parashikon performancën në internet. Në versionin fillestar, programi Tests/Program.cs kaloi 10 kontrolle, përfshirë rikthimin e transaksionit. Regjistrat e ASP.NET Core tregojnë kodin HTTP dhe kohën. Aplikacioni regjistron veprimin dhe ID-në e terminit pas suksesit.

## Vendimet arkitekturore të pranuara
### ADR 01 • Monolit me shtresa
Një klinikë ka një proces rezervimi. Një aplikacion i vetëm lejon nisjen me një komandë dhe transaksionin lokal të ndryshimit. Mikroshërbimet do të kërkonin koordinim për të njëjtën garanci integriteti. Shtresat publikohen bashkë. Rishiko ndarjen nëse ngarkesa e leximeve kalon objektivin p95.

### ADR 02 • SQLite dhe Repository
SqliteClinic zbaton katër kontrata Repository dhe përqendron SQL në një vend. Alternativa me SQL brenda secilit endpoint do të përsëriste kushtet e pronësisë. SQLite e bën demonstrimin të riprodhueshëm pa server të veçantë. Shkrimet serializohen. Nëse rriten pritjet e shkrimit, krahaso me PostgreSQL me të njëjtin test konkurrence.

### ADR 03 • Rezervim me përditësim të kushtëzuar
Leximi i lirë mund të jetë i vjetruar para konfirmimit. UPDATE pranon vetëm një rresht të lirë dhe të hapur. Kontrolli vetëm në shfletues do të lejonte konflikt. Kërkesat që humbin marrin 409 dhe duhet të zgjedhin orë tjetër. Testi me 20 kërkesa verifikon rregullin.

### ADR 04 • Unit of Work për ndryshimin
Lirimi dhe rezervimi kryhen në një transaksion SQLite. Dy thirrje të pavarura mund ta linin pacientin pa vizitë. Nëse destinacioni është zënë, transaksioni mbyllet pa commit dhe rikthen orarin e vjetër. Ky model zgjat bllokimin gjatë dy shkrimeve. Testi rollback kërkon që vizita origjinale të mbetet e pacientit.

### ADR 05 • Sesione në server dhe autorizim për çdo veprim
Një token i rastësishëm në cookie HttpOnly lidhet me llogarinë për dy orë. Përkundrejt një JWT autonome, dalja mund ta zhvlerësojë menjëherë sesionin. Rinisja kërkon kyçje të re. Testet verifikojnë 401 pas daljes dhe 403 kur pacienti provon të mbyllë orarin.

## Dështimet dhe reflektimi
Nëse baza dështon gjatë një kërkese, API kthen 503. Pas një përgjigjeje të humbur përdoruesi duhet të rifreskojë listën para riprovimit. Pamja e një shfletuesi tjetër mbetet e vjetruar deri në rifreskim. Nuk përdoret broker. Prototipi nuk kërkon shërbim cloud me pagesë. Kostoja e prodhimit nuk është matur.

Për përdorim real do të zëvendësoja së pari llogarinë e përbashkët të stafit me role individuale dhe auditim. Do të kërkoheshin HTTPS, kufizim tentativash, pastrim i sesioneve të skaduara, kopje rezervë dhe teste rikuperimi. Për disa instanca do të rishikoja ADR 05 me ruajtje të përbashkët të sesioneve.

## Zgjerimet pas v1.0

### ADR 06. Historiku dhe vendimet e mjekut
Çdo shkrim i suksesshëm shton një ngjarje në events brenda të njëjtit transaksion. Rreshti përmban slot, patient, action, actor dhe at në UTC. Ndryshimi krijon dy ngjarje, një për lirimin e orës së vjetër dhe një për orën e re. Një dështim i kthen prapa të dyja. Alternativa e ruajtjes vetëm të statusit aktual do të humbte arsyen e lirimit të një orari. Kostoja e historikut është rritja e tabelës dhe leximi i ngjarjes së fundit për çdo vizitë.

| Gjendja | Veprimi | Rezultati |
|---|---|---|
| I lirë | Pacienti rezervon | Në pritje |
| Në pritje | Mjeku konfirmon | Konfirmuar |
| Në pritje | Mjeku refuzon | Orari lirohet dhe pacienti sheh refuzimin |
| Në pritje ose konfirmuar | Pacienti ndryshon vizitën | Orari i ri pret konfirmim |
| Në pritje ose konfirmuar | Pacienti anulon | Orari lirohet |

### ADR 07. Kontrolli i versionit para vendimit
POST /api/confirm dhe /api/reject marrin id dhe revision nga lista e mjekut. Identifikuesi i ngjarjes së fundit vepron si version. Serveri verifikon mjekun, pacientin, gjendjen dhe versionin brenda transaksionit. Një vendim i vjetruar merr 409. Vetëm kontrolli i ID-së së orarit do të lejonte që vendimi për një pacient të prekte një pacient tjetër. Mjeku duhet të rifreskojë listën pas konfliktit.

POST /api/history filtron në server sipas pacientit ose mjekut. Stafi sheh historikun e klinikës. GET /health kontrollon leximin e orarit. Prova e zgjeruar kaloi 21 kontrolle duke përfshirë izolimin e mjekëve, kërkesat e vjetruara dhe privatësinë e historikut. Historiku nuk ka politikë automatike fshirjeje.

### ADR 08. Regjistri i mjekëve dhe disponueshmëria
Infrastructure/Doctors.cs ruan llogaritë e reja në users, profilet në doctors dhe oraret në slots, brenda një transaksioni SQLite. Emri i përdoruesit mban parashtesën @, të ndaluar në regjistrimin publik. Vetëm klinika ka qasje te POST /api/doctors, /api/createDoctor dhe /api/updateDoctor. Fjalëkalimi ruhet si hash.

Në vend të një liste fikse në kod, databaza mban specializimin dhe lejen për rezervime të reja. Pezullimi kontrollohet edhe në komandën SQL të rezervimit, prandaj vlen edhe për një faqe të vjetruar. Nuk ndryshon vizitat ekzistuese ose bllokimet individuale. Lidhja e orareve përmes emrit unik ruan përputhshmërinë me të dhënat e mëparshme, por pengon riemërtimin. Një version i ardhshëm mund të përdorë ID numerike për mjekët.

Pas zgjerimit, programi i testeve përmban 31 kontrolle, përfshirë krijimin e një mjeku, izolimin e roleve, konfliktet gjatë regjistrimit dhe pezullimin e rezervimeve.

### ADR 09. Kontrolli i orareve individuale
Vetëm administratori krijon një orar me POST /api/addSlot duke dërguar doctor dhe start në formatin yyyy-MM-dd HH:mm. Sistemi verifikon datën lokale, disponueshmërinë e mjekut dhe unikësinë e çiftit mjek–orë. Çdo termin përfaqëson një orë fillimi pa kohëzgjatje të përcaktuar.

POST /api/close dhe POST /api/open marrin id. Kushti SQL kontrollon pronësinë përmes emrit të sesionit, gjendjen aktuale dhe mungesën e rezervimit. Komandat e veçanta shmangin rihapjen aksidentale kur dy përdorues kërkojnë mbylljen. Regjistrimi i ngjarjes dhe ndryshimi i orarit kryhen në të njëjtin transaksion. Për këto rrjedha ka 41 kontrolle integrimi.

### ADR 10. Clean Architecture me kontrata të veçanta

Në versionin e parë, shërbimet përdornin drejtpërdrejt klasën Schedule. Një test i rregullave të autorizimit kërkonte nisjen e serverit dhe SQLite. Ndarja e re vendos kontratat në Application dhe zbatimin në Infrastructure. Kjo lejon testimin e rezervimeve me një zëvendësues në memorie. Një repository i përgjithshëm me metoda CRUD do ta shpërndante përgjegjësinë e transaksionit mes disa thirrjeve. Kontratat aktuale ruajnë veprime të plota si ndryshimi i terminit dhe shqyrtimi i vizitës.

Kostoja është mirëmbajtja e projekteve, kontratave dhe modeleve të përgjigjeve. Kontrolli i fundit i konkurrencës dhe pronësisë mbetet në SQL, sepse gjendja mund të ndryshojë mes leximit dhe shkrimit. Tests/CoreChecks.cs kontrollon referencat e projekteve dhe rregullat pa databazë. Tests/Program.cs provon sjelljen e plotë me HTTP dhe SQLite. Gjithsej ka 10 kontrolle të izoluara dhe 41 kontrolle integrimi.
