# Termini • Online Appointment Booking System
Besjana Kurtaj · UBT · Stilet e Arkitekturës dhe Mostrat e Dizajnit · Dr. Sc. Ramadan Dervishi

## Nisja
Në dosjen ku ndodhet Termini.sln, me .NET SDK 9 dhe internet për rikthimin fillestar të paketave, ekzekuto:

```sh
dotnet run --project Web --no-launch-profile --urls http://localhost:5188
```

Hap http://localhost:5188. Në Windows mund të klikosh dy herë Start.cmd. Për ta ndalur përdor Ctrl+C. Në Visual Studio hap Termini.sln dhe zgjidh Web si projekt nisës.

Krijo një llogari fiktive pacienti me emër të thjeshtë dhe fjalëkalim prej të paktën 8 karakteresh. Për stafin përdor **klinika** dhe **Demo!2026**. Kjo llogari publike është vetëm për demonstrim lokal. Mos përdor të dhëna reale dhe mos e ekspozo aplikacionin në internet.

## Testet
Nga rrënja e projektit:

```sh
dotnet build
dotnet run --project Tests --no-build
```

Tests është program verifikimi me klientë HTTP, server në port të lirë dhe bazë të përkohshme. Gabimi ndal ekzekutimin. Baza e aplikacionit Web/termini.db krijohet automatikisht. Në çdo nisje shtohen oraret e mungura për 14 ditët e ardhshme, nga e hëna deri të premten. Rinis aplikacionin për të zgjatur kalendarin. Sesionet humbin pas rinisjes, rezervimet ruhen.

## Demonstrimi në 3 minuta
1. Hap një dritare normale dhe një private. Regjistro dy pacientë me emra të ndryshëm. Hap të njëjtin mjek dhe datë në të dyja.
2. Rezervo orën 09:00 në të parën. Pa rifreskuar të dytën, kërko po atë orë. Shfaqet konflikti dhe lista përditësohet.
3. Në dritaren e parë kliko Ndrysho dhe zgjidh orën 10:00. Konfirmo dhe më pas anulo. Me llogarinë e stafit mbyll një orar të lirë dhe hape përsëri.

Shih [Arkitektura.md](Arkitektura.md) për diagramet, vendimet dhe rezultatet. Për dorëzim ngarko projektin dhe slajdet në Moodle, kryej vlerësimin e kolegëve dhe publiko versionin v1.0 në depon e kursit.
