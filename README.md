# Termini • Online Appointment Booking System
Besjana Kurtaj · UBT · Stilet e Arkitekturës dhe Mostrat e Dizajnit · Dr. Sc. Ramadan Dervishi

## Clean Architecture

Hap `Termini.sln` për të parë katër projektet e aplikacionit dhe projektin Tests. Nis vetëm Web. Domain mban rregullat e roleve dhe kalendarit, Application koordinon veprimet përmes kontratave Repository, Infrastructure punon me SQLite dhe Web shërben faqen e API-në. [Diagrami dhe ADR 10](Arkitektura.md) shpjegojnë varësitë dhe kompromiset.

## Komponentët e ndërfaqes

Në `Web/wwwroot`, skedari `index.html` ngarkon `portal.css` dhe modulin `app.js`. Ky i fundit bashkon komponentët, mban gjendjen e përbashkët dhe rifreskon të dhënat pas veprimeve. Nuk kërkohet instalim i paketave JavaScript.

| Skedari te `components/` | Pjesa e portalit |
|---|---|
| Header.js | Emri i përdoruesit dhe dalja |
| Auth.js | Kyçja, regjistrimi dhe shfaqja e fjalëkalimit |
| Schedule.js | Përzgjedhja e mjekut, data dhe oraret |
| MyVisits.js | Vizitat personale, ndryshimi dhe anulimi |
| Decision.js | Dialogu i konfirmimit |
| Summary.js | Statistikat dhe kërkesat që shqyrton mjeku |
| History.js | Historiku i veprimeve |
| DoctorDirectory.js | Lista e mjekëve dhe gjendja e tyre |
| DoctorForm.js | Krijimi dhe përditësimi i profilit të mjekut |
| SlotForm.js | Formulari për shtimin e një orari |

Modulet në `shared/` përmbajnë kërkesat HTTP (`api.js`), veprimet që ndryshojnë rezervimet dhe oraret (`appointments.js`) dhe funksionet e përbashkëta të paraqitjes (`dom.js`). Kur shton një komponent, eksporto pamjen statike dhe funksionin e tij nga moduli, pastaj lidhe në `app.js`. Për të dhënat e përdoruesve përdor `textContent`.

## Nisja
Në dosjen ku ndodhet Termini.sln, me .NET SDK 9 dhe internet për rikthimin fillestar të paketave, ekzekuto:

```sh
dotnet run --project Web --no-launch-profile --urls http://localhost:5188
```

Hap http://localhost:5188. Në Windows mund të klikosh dy herë Start.cmd. Për ta ndalur përdor Ctrl+C. Në Visual Studio hap Termini.sln dhe zgjidh Web si projekt nisës.

Krijo një llogari fiktive pacienti me emër të thjeshtë dhe fjalëkalim prej të paktën 8 karakteresh. Për stafin përdor **klinika** dhe **Demo!2026**. Kjo llogari publike është vetëm për demonstrim lokal. Mos përdor të dhëna reale dhe mos e ekspozo aplikacionin në internet.

## Rolet dhe konfirmimi i vizitës

| Roli | Llogaria lokale | Çfarë mund të bëjë |
|---|---|---|
| Pacienti | Regjistro një emër të ri | Kërkon vizitë, ndryshon ose anulon terminin dhe kontrollon historikun personal |
| Mjekja | @arta | Shqyrton kërkesat për Dr. Arta Berisha |
| Mjeku | @luan | Shqyrton kërkesat për Dr. Luan Gashi |
| Stafi | klinika | Menaxhon disponueshmërinë dhe sheh statistikat e klinikës |

Fjalëkalimi fillestar i llogarive të demonstrimit është `Demo!2026`. Për mjekët mund të caktosh TERM_DOCTOR_PASSWORD para krijimit të llogarive. Ndryshimi i variablës nuk rivendos fjalëkalimet ekzistuese.

Rezervimi bllokon menjëherë orën dhe merr statusin **Në pritje**. Në një dritare private hyr si @arta për vizitat e mjekes Arta Berisha. Zgjidh Konfirmo ose Refuzo. Pacienti klikon Rifresko për të parë vendimin. Refuzimi e liron orën. Ndryshimi i vizitës kërkon konfirmim të ri. Historiku tregon deri në 50 veprime të fundit.

Versioni v1.0 dhe materialet Word e PowerPoint i përkasin demonstrimit fillestar. Për ndryshimet pas tij shih Arkitektura.md. Para hapjes së një baze të vjetër, ruaj një kopje rezervë. Aplikacioni shton tabelën events dhe i trajton vizitat ekzistuese si kërkesa në pritje. Mos përdor dy versione të aplikacionit mbi të njëjtën bazë.

## Si shtohet një mjek

1. Hyr si `klinika`. Te **Mjekët e klinikës** zgjidh **+ Shto mjek**.
2. Plotëso emrin dhe mbiemrin, specializimin, emrin e përdoruesit dhe një fjalëkalim prej 8–128 karakteresh. Për shembull, `elira` ruhet si `@elira`.
3. Zgjidh **Krijo llogarinë**. Në një dritare private hyr me `@elira` dhe fjalëkalimin që caktove. Pacienti duhet ta rifreskojë listën për të parë mjekun e ri.
4. Me **Ndrysho** mund të përditësosh specializimin dhe të çaktivizosh ose aktivizosh **Pranon rezervime të reja**. Pezullimi nuk e bllokon hyrjen e mjekut dhe ruan vizitat ekzistuese.

Emri i plotë dhe emri i përdoruesit duhet të jenë unikë. Për dy mjekë me emër të njëjtë, shto edhe emrin e mesëm. Emrat mbeten të pandryshueshëm sepse oraret lidhen me emrin e mjekut.

## Shtimi dhe kontrolli i orareve

- Si administrator, te **Menaxho orarin** kliko **+ Shto orar**. Zgjidh një mjek aktiv, datën dhe orën sipas kohës lokale të klinikës. Mund të shtosh një orar edhe në fundjavë ose përtej 14 ditëve. Orari i ri hapet menjëherë për rezervime.
- Si mjek, te **Orari im** kliko një orë të lirë dhe konfirmo mbylljen. Kliko orën e mbyllur për ta rihapur. Mjeku sheh vetëm oraret e veta. Kur klinika pezullon rezervimet për një mjek, ai nuk mund t'i rihapë oraret deri në riaktivizim.
- Një vizitë e rezervuar nuk mund të mbyllet. Për të parë ndryshimet nga një llogari tjetër, përdor **Rifresko**. Datat shfaqen sipas mjekut të zgjedhur.

## Testet
Nga rrënja e projektit:

```sh
dotnet build
dotnet run --project Tests --no-build
```

Komanda e mësipërme ekzekuton 51 kontrolle. Për të ekzekutuar vetëm 10 kontrollet e arkitekturës dhe logjikës pa server ose SQLite, përdor `dotnet run --project Tests --no-build -- --core`. Për testet e plota përdor të njëjtin konfigurim për build dhe run.

Kontrollo gatishmërinë e databazës me GET /health. Përgjigjja 200 tregon se tabela slots mund të lexohet.

Tests është program verifikimi me klientë HTTP, server në port të lirë dhe bazë të përkohshme. Gabimi ndal ekzekutimin. Baza e aplikacionit Web/termini.db krijohet automatikisht. Në çdo nisje shtohen oraret e mungura për 14 ditët e ardhshme, nga e hëna deri të premten. Rinis aplikacionin për të zgjatur kalendarin. Sesionet humbin pas rinisjes, rezervimet ruhen.

## Demonstrimi në 3 minuta
1. Hap një dritare normale dhe një private. Regjistro dy pacientë me emra të ndryshëm. Hap të njëjtin mjek dhe datë në të dyja.
2. Rezervo orën 09:00 në të parën. Pa rifreskuar të dytën, kërko po atë orë. Shfaqet konflikti dhe lista përditësohet.
3. Në dritaren e parë kliko Ndrysho dhe zgjidh orën 10:00. Dërgo kërkesën, kontrollo vendimin e mjekut dhe më pas anulo. Me llogarinë e stafit mbyll një orar të lirë dhe hape përsëri.

Shih [Arkitektura.md](Arkitektura.md) për diagramet, vendimet dhe rezultatet. Për dorëzim ngarko projektin dhe slajdet në Moodle, kryej vlerësimin e kolegëve dhe verifiko që versioni i dorëzuar përfshin ndryshimet e fundit. Etiketa ekzistuese v1.0 i përket versionit fillestar.
