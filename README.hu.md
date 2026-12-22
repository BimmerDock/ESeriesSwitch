<p align="center">
  <img src="Assets/icon_256.png" width="112" alt="ESeriesSwitch ikon">
</p>

<h1 align="center">E-Series ⇄ ISTA+ Switch</h1>

<p align="center">
  <b>Egy kattintással válthatsz ugyanazon a Windowsos gépen a régi BMW E-szériás kódoló toolok és a gyári BMW ISTA+ között.</b>
</p>

<p align="center">
  Készítette: <a href="https://bimmerdock.com"><b>BimmerDock</b></a> · <a href="https://bimmerdock.com">bimmerdock.com</a>
</p>

<p align="center">
  🇬🇧 <a href="README.md">English README</a>
</p>

<p align="center">
  <img src="docs/banner.png" alt="E-Series ⇄ ISTA+ Switch: egy kattintással a régi BMW E-szériás kódoló toolok és a gyári ISTA+ között">
</p>

---

## A probléma

Sok BMW-szerelő és hobbista ugyanazon a laptopon használja mindkét diagnosztikai rendszert:

| | Régi „Standard Tools” | Gyári ISTA+ |
|---|---|---|
| **Programok** | EDIABAS, INPA, WinKFP, NCS Expert, Tool32 | ISTA+ (ISTA-D), a BMW AOS-ból (Aftersales Online System) letöltve |
| **Mire való** | **E-szériás** BMW-k diagnosztikája, kódolása és programozása (nagyjából a '90-es évek végétől a 2010-es évek közepéig, pl. E39, E46, E60/E61, E65, E70, E81–E88, E90–E93), valamint az ugyanebből a korszakból származó **R-szériás MINI-k** | A BMW hivatalos szervizdiagnosztikája E, F, G és újabb szériákhoz |
| **Mit igényel** | EDIABAS a **rendszer környezeti változóiban**: az `EDIABAS_CONFIG_DIR` változó és az EDIABAS `BIN` mappa a `PATH`-ban | **Ne** legyen rendszerszintű EDIABAS a környezeti változókban. Az ISTA+ saját EDIABAS-t hoz magával, és a globális zavarja |

A régi toolok tehát csak **a környezeti változókkal** működnek, az ISTA+ pedig csak **nélkülük** működik megbízhatóan. Eddig ezért minden autócserénél kézzel kellett átírni a rendszerváltozókat, vagy le kellett futtatni egy `.bat` szkriptet.

Az **ESeriesSwitch** ezt egy kattintással, biztonságosan elvégzi, és egy pillantással látod, melyik mód aktív.

> A régi toolok pontos típuslefedettsége az adatfájlok (SP-Daten) verziójától függ. F, G, I és U szériás autókhoz általában E-Sys vagy ISTA+ kell, így erre a programra csak akkor van szükséged, ha a régi toolokat is használod.

## Funkciók

<p align="center">
  <img src="docs/screenshot-hu.png" width="760" alt="ESeriesSwitch főablak magyarul">
</p>

- **Egyértelmű állapotjelzés**: 🟠 *E-szériás mód*, 🟢 *Gyári ISTA+ mód* vagy 🔴 *Részleges állapot* (a két beállításból csak az egyik van meg).
- **Váltás egy kattintással**, mindkét irányba.
- **Automatikus mentés** az előző értékekről minden módosítás előtt.
- **Biztonságos PATH-kezelés**: csak az EDIABAS-bejegyzést adja hozzá vagy veszi ki. A `PATH` többi része és a registry-típusa (`REG_EXPAND_SZ`) érintetlen marad, így a `%SystemRoot%\system32`-höz hasonló bejegyzések továbbra is működnek.
- **EDIABAS interfész kiválasztása** (ICOM, ENET, K+DCAN vagy Offline), az ICOM IP-címe, az ENET cím és a K+DCAN COM port az appban szerkeszthető.
- **Együttműködik az [ESeries Linkkel](https://github.com/BimmerDock/ESeriesLink)** (ingyenes ICOM-kereső és -foglaló): az interfészkártyán látszanak az általa látott ICOM-ok, a Linkben lefoglalt ICOM címe egy kattintással beírható, és ISTA+-ra váltáskor figyelmeztet, ha a Link még foglal ICOM-ot ([részletek lent](#az-eseries-linkkel)).
- **WinKFP / NFS**: az `NFS.INI` automatikusan ugyanazt az interfészt használja, mint az EDIABAS, így az NFS OPPS nélkül is elindul ([részletek lent](#winkfp--nfs)). Az Offline megelőzi a `NET-0009: TIMEOUT` hibát, ha nincs ICOM csatlakoztatva ([részletek lent](#ediabas-interfész-icom--enet--kdcan--offline)).
- **Futó program mellett nem vált**: ha nyitva van az ISTA+ vagy egy E-szériás tool (INPA, Tool32, NCS Expert, WinKFP…), az app kiírja, melyik az, és addig nem vált, amíg be nem zárod.
- **Két ISTA+ egy gépen**: ha az AOS-es és a Standalone verzió is telepítve van, az app bármelyik meghajtón megtalálja őket, kiírja a verziójukat, és vált köztük ([részletek lent](#két-ista-verzió)). Egy ISTA+ mellett semmi nem változik.
- **Újraindítás felajánlása** váltás után.
- **Asztali parancsikonok** (opcionális): ISTA+ módban az E-szériás, E-szériás módban az F/G szériás (ISTA+, E-Sys) parancsikonok tűnnek el, így ránézésre látod, melyik mód aktív ([részletek lent](#asztali-parancsikonok-opcionális)).
- **Gyorsváltás** az ablak megnyitása nélkül: a tálcaikon jobb klikkes menüjéből, vagy asztali parancsikonnal és Ctrl+Alt+S gyorsbillentyűvel ([részletek lent](#gyorsváltás)).
- **Széles, kétoszlopos elrendezés**, ami kis képernyőn egyoszlopossá vált. Lista lenyitásakor az ablak mérete nem változik, és kézzel átméretezhető.
- **Figyelmeztetés**, ha hiányzik az EDIABAS mappa, vagy ha felhasználói szintű változók felülírhatják a rendszerszintűeket.
- **Angol és magyar** felület, bármikor átváltható.
- **Értesítés új verzióról**: indításkor az app megnézi a GitHubon, van-e újabb kiadás, és ha van, *Letöltés* gombot mutat.
- **Egyetlen hordozható `.exe`**. Nem kell telepíteni, és .NET sem kell hozzá.

## Követelmények

- Windows 10 vagy 11 (64 bites)
- Rendszergazdai jog. Az app rendszerszintű környezeti változókat módosít, ezért indításkor a Windows engedélyt kér (UAC).
- Meglévő EDIABAS-telepítés a régi toolokhoz, a `C:\EC-APPS\EDIABAS\BIN` vagy a `C:\EDIABAS\BIN` mappában

Tesztelve: Windows 11, EDIABAS 7.6.0, BMW AOS-ból letöltött ISTA+ és ICOM Next.

## Letöltés és használat

1. Töltsd le az `ESeriesSwitch.exe`-t a [**Releases**](https://github.com/BimmerDock/ESeriesSwitch/releases) oldalról.
2. Tedd bárhova (Asztal, tools mappa vagy pendrive), és indítsd el. Hagyd jóvá a UAC-kérést.
3. Az állapotkártyán látod, melyik mód aktív.
4. Kattints a **Váltás E-szériás toolokra** vagy a **Váltás gyári ISTA+ -ra** gombra.
5. Ha az app felajánlja, indítsd újra a gépet. Az újonnan indított programok általában azonnal látják a változást, de az újraindítás biztosítja, hogy minden program és háttérszolgáltatás (főleg az ISTA+) átvegye.

> **Windows SmartScreen:** az első indításnál figyelmeztethet, mert az exe nincs digitálisan aláírva. Kattints a *További információ* → *Futtatás mindenképp* lehetőségre.

## Hogyan működik?

Az app a rendszer környezeti változóit módosítja a registryben:
`HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Environment`

| Mód | `EDIABAS_CONFIG_DIR` | `PATH` |
|---|---|---|
| **E-szériás toolok** | az EDIABAS `BIN` mappára állítja | az EDIABAS `BIN` mappát a végére fűzi |
| **Gyári ISTA+** | törli | minden ismert EDIABAS `BIN` bejegyzést kivesz |

**Melyik EDIABAS mappát használja:**
1. A meglévő `EDIABAS_CONFIG_DIR` változóban lévő mappát, ha az létezik
2. Különben a `c:\ec-apps\ediabas\bin` mappát, ha létezik
3. Különben a `C:\EDIABAS\BIN` mappát

**Minden váltásnál:**
1. JSON-fájlba menti a jelenlegi `PATH`-t (a registry-típusával együtt) és az `EDIABAS_CONFIG_DIR` értékét.
2. Csak a fenti két értéket módosítja.
3. Kiküld egy `WM_SETTINGCHANGE` („Environment”) értesítést, hogy az Explorer és az újonnan indított programok megkapják az új értékeket.
4. Felajánlja az újraindítást.

A Windowsban a környezeti változók nevei és az útvonalak nem kis- és nagybetűérzékenyek. A változót `ediabas_config_dir` néven írja az app, ez ugyanaz a változó, mint az `EDIABAS_CONFIG_DIR`.

## EDIABAS interfész (ICOM / ENET / K+DCAN / Offline)

Az `EDIABAS.INI` `Interface` sora határozza meg, milyen diagnosztikai interfészt használjon az EDIABAS. ICOM-hoz ez `RPLUS:ICOM_P`. Ilyenkor **az INPA és a Tool32 már indításkor az ICOM-ot keresi**. Ha nincs ICOM csatlakoztatva, kb. 20 másodperc után ezt a hibát kapod:

```
ApiInit: Error #159
NET-0009: TIMEOUT
API initialization error
```

Az *EDIABAS interfész* kártya mutatja a jelenlegi beállítást (mindig frissen, közvetlenül az INI-fájlokból olvasva), és egy kattintással átváltja:

| Gomb | `Interface` | `LoadWin64` | Mikor használd |
|---|---|---|---|
| **ICOM** | `RPLUS:ICOM_P` | `1` | E-szériás autókhoz ICOM-mal (INPA, Tool32, NCS Expert). Előbb foglald le az ICOM-ot az **ESeries Linkben** |
| **ENET** | `ENET` | `1` | F/G szériás autókhoz (pl. INPA64 / Tool64), ENET kábellel vagy ICOM Next-tel |
| **K+DCAN** | `STD:OBD` | `0` | E-szériás autókhoz K+DCAN USB kábellel. Az Eszközkezelőben állítsd a port késleltetését (latency) **1 ms**-ra |
| **Offline** | `NUL` | nem változik | Nincs interfész csatlakoztatva. Az INPA / Tool32 hibaüzenet nélkül indul, de nem kommunikál az autóval |

A `LoadWin64` (`EDIABAS.INI` → `[Configuration]`) választja ki a 64 bites (`1`) vagy a 32 bites (`0`) EDIABAS-t. Az app az interfésszel együtt ezt is beállítja, az EDIABAS 7.7 konfigurációs leírása szerint. Ha nem illik a kiválasztott interfészhez (például kézi módosítás után), a kártya figyelmeztet, és az aktív interfész gombjára újra kattintva javítható.

**ENET kapcsolat:** ENET módban azt is kiválaszthatod, hogyan csatlakozol az autóhoz. Ez az `EDIABAS.INI` → `[XEthernet]` portjait állítja:

| Választás | `ControlPort` | `DiagnosticPort` |
|---|---|---|
| **ENET kábel** | `6811` | `6801` |
| **ICOM Next** | `50161` | `50160` |

**Kapcsolati beállítások:** ICOM, ENET és K+DCAN módban a gombok alatt megjelenik egy mező. Írd be az új értéket, és kattints a **Mentés** gombra (vagy nyomj Entert):

| Mód | Mező | Hol tárolódik | Megengedett értékek |
|---|---|---|---|
| ICOM | ICOM IP-cím | `Rplus.ini` → `[ICOM_P]` → `RemoteHost` | IPv4-cím, pl. `169.254.92.38` (az ESeries Linkben látod). A `0.0.0.0` azt jelenti, hogy *nincs beállítva* |
| ENET | Autó / ICOM IP | `EDIABAS.INI` → `[XEthernet]` → `RemoteHost` | `Autodetect` (alapértelmezett), vagy IPv4-cím, pl. ICOM Next esetén az ICOM IP-címe |
| K+DCAN | COM port | `obd.ini` → `[OBD]` → `Port` | `COM1` … `COM256`, pl. `Com3` formában írva |

Mindhárom fájl az EDIABAS `BIN` mappájában van.

### Az ESeries Linkkel

Ha az [ESeries Link](https://github.com/BimmerDock/ESeriesLink) is fent van, az interfészkártyán megjelenik az **ICOM az ESeries Linkben** panel: a Link által látott ICOM-ok, hogy ki foglalja őket (*te foglaltad*, vagy a program, amelyik fogja, pl. az ISTA), és az autó akkufeszültsége. Élőben követi a Linket; ha a Link nem fut, szürkén az utoljára látott állapotot mutatja, az időponttal. A Switch ezt a `C:\ProgramData\BimmerDock\link-state.json` fájlból olvassa, maga nem keres a hálózaton.

- Ha az EDIABAS ICOM-on van, de más címmel, mint a Linkben lefoglalt ICOM, a **&lt;cím&gt; beírása** gomb beírja a `Rplus.ini`-be (a Link foglaláskor ezt magától is meg tudja csinálni, lásd a beállításait).
- ESeries Link 0.4-től a **Foglalás** / **Felszabadítás** gombbal a Link lefoglalja az első szabad ICOM-ot, vagy felszabadítja azt, amit foglal. A Link naplózza, ki kérte.
- Ha ISTA+-ra váltasz, miközben a Link még foglal egy ICOM-ot, előbb rákérdez: az ISTA+ addig nem tudja használni az ICOM-ot, amíg a Linkben fel nem szabadítod. Link 0.4-től az **Igen** felszabadítja a Linkben, aztán vált.

ESeries Link nélkül semmi nem változik: a panel rejtve marad.

> A WinKFP-hez ICOM-B-vel használt MOST interfészt (`RPLUS:MOST_ASYNC`) az app nem kezeli. Ha ez van beállítva, a kártya *Egyéb interfész*-t mutat.

- Az INI-fájlokat az app **csak** akkor módosítja, ha egy interfészgombra vagy a **Mentés** gombra kattintasz. A módváltás soha nem nyúl hozzájuk.
- Csak az adott sor értékét cseréli le. A fájl többi része bájtra pontosan változatlan marad, sort nem ad hozzá és nem töröl.
- Minden módosítás előtt másolatot ment a fájlról a mentések mappájába.
- A változás az INPA vagy a Tool32 következő indításakor lép életbe, újraindítás nem kell hozzá.

## WinKFP / NFS

Az NFS-nek (`C:\EC-APPS\NFS\BIN\nfs.exe`, a WinKFP flash rendszere) **saját** interfészbeállítása van az `NFS.INI` → `[INSTANZ]` részben. Gyárilag egy BMW-s OPPS interfészre mutat:

```ini
[INSTANZ]
Interface= remote:OBD_ab625
MEHRKANAL= JA
Interface_1= remote:OBD_ab625
Interface_2= remote:MOST_CTRL_ab625
Interface_3= remote:MOST_ASYNC_ab625
```

OPPS nélkül így az NFS nem indul el. Az NFS súgója szerint egy példányos használatnál az NFS-nek ugyanazt a csatornát kell használnia, mint az EDIABAS-nak, ezért az app a kettőt szinkronban tartja:

- **Interfész választásakor** az `NFS.INI` → `[INSTANZ]` → `Interface` ugyanarra az értékre áll (pl. `STD:OBD`, `RPLUS:ICOM_P`), a WinKFP csatornái (`Interface_1` … `Interface_3`) pedig kiürülnek. A `MEHRKANAL` és a fájl többi része nem változik.
- Az *EDIABAS interfész* kártya mutatja, hogy az NFS egyezik-e az EDIABAS-szal. Ha nem (például kézi módosítás vagy friss telepítés után), kattints a **Szinkron** gombra.
- Az `NFS.INI`-t az app az EDIABAS melletti `…\EC-APPS\NFS\BIN` mappában, majd a `C:\NFS\BIN`-ben keresi. Ha nem találja, a kártyán ez a rész nem jelenik meg.

K+DCAN-nél az eredmény pontosan a megszokott kézi javítás:

```ini
[INSTANZ]
Interface= STD:OBD
MEHRKANAL= JA
Interface_1=
Interface_2=
Interface_3=
```

## Asztali parancsikonok (opcionális)

Hogy egy pillantással lásd, melyik mód aktív, az app el tudja rejteni azoknak a tooloknak a parancsikonjait, amelyek az adott módban nem működnek. Így nem tudod véletlenül elindítani az ISTA+-t E-szériás módban, vagy az INPA-t ISTA+ módban. Két lista van, mindegyiknek saját kapcsolója, és **alapból mindkettő ki van kapcsolva**:

| Lista | Mikor rejtődik el | Mit jelöl be előre bekapcsoláskor |
|---|---|---|
| **E-szériás parancsikonok** | ISTA+ módban | Ami az `EC-APPS` alá van telepítve, vagy az `INPA`, `NCSEXPER`, `NFS`, `EDIABAS` mappába mutat, vagy a nevében INPA, Tool32, NCS, WinKFP, NFS, EDIABAS szerepel |
| **F/G szériás parancsikonok** | E-szériás módban | ISTA+ / Rheingold, BMW Group ISTA AOS Launcher, E-Sys, ESysUltra, BimmerUtility |

- Mindkét lista felsorolja a **saját** és a **nyilvános asztalon** lévő összes parancsikont (`.lnk`, `.url`), jelölőnégyzettel. Ha beállítottad, a listát becsukhatod, és az app ezt megjegyzi.
- **Egy parancsikon csak az egyik listában lehet.** A másik listában szürkén jelenik meg, *a másik listában* felirattal.
- **Az ITool Radart és az ESeries Linket soha nem jelöli be**, mert mindkét módban kellenek. Az app saját gyorsváltó parancsikonja egyik listában sem szerepel. A **Javasoltak kijelölése** gomb bármikor hozzáadja a javasoltakat a listához.
- Az elrejtett parancsikonok **ugyanoda kerülnek vissza az asztalon**, ahol voltak: az app elrejtéskor megjegyzi minden ikon helyét (a Windows magától az első szabad helyre tenné vissza őket). Ha egy parancsikonról leveszed a jelölést, vagy kikapcsolod a listát, azonnal visszakerül.
- **Semmi nem törlődik.** Az elrejtett parancsikonok átkerülnek ide: `C:\ProgramData\ESeriesSwitch\HiddenShortcuts`, és pontosan oda kerülnek vissza, ahonnan elvittük (minden áthelyezést a mappában lévő `manifest.json` rögzít).
- Ha közben újra van ugyanilyen nevű parancsikon az asztalon, az app soha nem írja felül: megtartja az elrejtett példányt, és szól.
- *Részleges* állapotban nem változik semmi.

## Két ISTA+ verzió

Az AOS-ből letöltött ISTA+ (online, AOS-fiókkal és licenccel) és az ISTA+ Standalone (offline) külön mappában egy gépre is telepíthető. A beállításaikat ugyanazokban a registry-kulcsokban tartják, és ezek felülírják a saját beállításfájljukat, ezért csak az a verzió működik rendesen, amelyiknek a beállításai éppen a registryben vannak.

Ha az app mindkettőt megtalálja, megjelenik az **ISTA+ verziók** kártya, verziónként egy gombbal, és a verziószámmal, ha az kiolvasható. ISTA+ módban kattints arra, amelyiket használni szeretnéd; az aktív ki van emelve. A gépet nem kell újraindítani. E-szériás módban a kártya csak azt írja ki, melyik verzió lesz aktív.

- **Asztali parancsikonok**: az asztalon csak az aktív verzió parancsikonjai maradnak; a másikéi (a program, a vele települt eszközök és a protokollmappája) eltűnnek, és váltáskor visszajönnek. Az app arról ismeri fel őket, hogy hová mutatnak. A kártyán kikapcsolható.
- Az app a telepített programok és a parancsikonok között, valamint minden belső meghajtón keresi őket.
- Saját ISTA+ beállítást nem tartalmaz: azt menti el az aktív verzió beállításaként, ami a registryben van. AOS-frissítés után így az új verzió beállításai maguktól bekerülnek.
- Ha az egyik verziót a másik beállításaira telepítették rá, az app szétválasztja őket, feltéve, hogy a telepítés előtt, amikor még csak az első verzió volt fent, már meg volt nyitva. Mentett beállítás nélkül nem találgat: szól, és nem vált.
- **AOS-frissítés előtt nyisd meg egyszer az appot.** Az AOS eltávolítója a Standalone közös beállításait is törli, és az app csak akkor tudja visszatenni őket, ha előtte elmentette.
- Nem vált, amíg fut az ISTA+, annak valamelyik háttérprogramja vagy az AOS telepítője.
- Az app nem telepít, nem tölt le és nem licencel ISTA+-t.

## Gyorsváltás

Ha minden be van állítva, az ablak megnyitása nélkül is válthatsz:

- **Tálca:** tűzd ki az appot a tálcára (vagy a Startba), majd jobb klikk az ikonján → **Váltás E-szériás toolokra** vagy **Váltás gyári ISTA+-ra**.
- **Asztali parancsikon:** a *Gyorsváltás* kártyán kattints a **Parancsikon létrehozása** gombra. Az asztalon megjelenő `E-Series - ISTA+ Switch` parancsikon dupla kattintással vált a két mód között, és a **Ctrl+Alt+S** gyorsbillentyűvel is. Ha áthelyezed az exe-t, kattints a **Parancsikon frissítése** gombra.
- **Parancssor:** `ESeriesSwitch.exe --eseries`, `--ista` vagy `--toggle`.

A gyorsváltás ugyanazt csinálja, mint az ablak: átvált, elrejti vagy visszateszi az asztali parancsikonokat, majd felajánlja az újraindítást. *Részleges* állapotból a váltás helyett az ablak nyílik meg, hogy te dönthess. A Windows minden alkalommal rendszergazdai engedélyt kér (UAC), mert a rendszer környezeti változói módosulnak.

## Mit módosít az app, és mihez nem nyúl

**Módosítja:**
- az `EDIABAS_CONFIG_DIR` rendszerváltozót
- az EDIABAS `BIN` bejegyzést a rendszer `PATH`-ban
- az `EDIABAS.INI` `Interface` és `LoadWin64` sorát, de **csak** interfészgombra kattintva
- az ENET portokat az `EDIABAS.INI`-ben (`[XEthernet] ControlPort` / `DiagnosticPort`), de **csak** az *ENET kábel* / *ICOM Next* választásakor
- az `NFS.INI` `Interface` és `Interface_1` … `Interface_3` sorát (`[INSTANZ]`), de **csak** interfész választásakor vagy a *Szinkron* gombra kattintva
- a kijelölt asztali parancsikonok helyét, de **csak** ha bekapcsoltál egy *Asztali parancsikonok* listát; két ISTA+ esetén a nem aktív verzió parancsikonjaiét is, hacsak ezt ki nem kapcsolod (áthelyezés a `C:\ProgramData\ESeriesSwitch\HiddenShortcuts` mappába és vissza)
- az ICOM címét az `Rplus.ini`-ben (`[ICOM_P] RemoteHost`), az ENET címét az `EDIABAS.INI`-ben (`[XEthernet] RemoteHost`) vagy a K+DCAN COM portját az `obd.ini`-ben (`[OBD] Port`), de **csak** a *Mentés* gombra kattintva

- **két telepített ISTA+** esetén a `Rheingold` és az `ISTA` registry-kulcsot a `SOFTWARE\BMWGroup\ISPI` alatt (a `HKLM`-ben és a bejelentkezett felhasználó `HKCU`-jában), de **csak** ha az *ISTA+ verziók* kártyán egy verzióra kattintasz

**Létrehozza:**
- a mentésfájlokat, az ISTA+ mentett beállításait (`IstaProfiles`), a `settings.json`-t (nyelv és a parancsikonok kijelölése) és a `HiddenShortcuts` mappát itt: `C:\ProgramData\ESeriesSwitch\`
- az `E-Series - ISTA+ Switch` parancsikont az asztalodon, de **csak** a *Parancsikon létrehozása* gombra kattintva
- a tálcaikon jobb klikkes menüjének két bejegyzését (Windows jump list)

**Soha nem nyúl hozzá:**
- a felhasználói szintű környezeti változókhoz (ezeket csak olvassa, és figyelmeztet)
- az ISTA+, az INPA, a WinKFP és az NCS Expert fájljaihoz
- az `EDIABAS.INI`, az `Rplus.ini`, az `obd.ini` és az `NFS.INI` többi részéhez, valamint a `C:\EC-APPS` többi fájljához
- a hálózati beállításokhoz, az ICOM-hoz és a Windows-szolgáltatásokhoz

**Hálózat:** az app egyetlen hálózati kapcsolata a frissítésellenőrzés. Indításkor egyszer lekérdezi az `api.github.com`-ról a legújabb kiadás verziószámát. Rólad és a gépedről semmilyen adatot nem küld, és semmit nem tölt le magától. Ha a gép offline, az ellenőrzés csendben kimarad.

## Mentések és visszaállítás

A mentések helye: `C:\ProgramData\ESeriesSwitch\Backups\`. A **Mentések mappája** gombbal nyithatod meg. A 30 napnál régebbi mentések az app indulásakor törlődnek, de fájlonként az 5 legújabb mindig megmarad.

Az app naplója: `C:\ProgramData\ESeriesSwitch\Logs\` (**Naplófájlok** gomb): naponta egy fájl a váltásokkal, minden EDIABAS-változással (azokkal is, amiket más program, pl. az ESeries Link csinált), és az ESeries Linknek küldött parancsokkal. A 30 napnál régebbi naplók az app indulásakor törlődnek.

- `backup_ÉÉÉÉHHNN_ÓÓPPMM.json`: a környezeti változók állapota **a váltás előtt**: `Path`, `PathKind`, `EdiabasConfigDir`.
- `EDIABAS_…`, `Rplus_…`, `obd_…` és `NFS_ÉÉÉÉHHNN_ÓÓPPMM.INI`: a fájl másolata **az interfész vagy egy kapcsolati beállítás módosítása előtt**.
- `ista_registry_…json`: a közös ISTA+ beállítások **a két ISTA+ közti váltás előtt**; `ista_Standalone_…` és `ista_Aos_…json`: egy verzió korábbi mentett beállításai.

**A környezeti változók kézi visszaállítása:**
1. Nyisd meg a *Rendszer tulajdonságai* → *Környezeti változók…* ablakot (vagy futtasd rendszergazdaként a `rundll32 sysdm.cpl,EditEnvironmentVariables` parancsot).
2. A *Rendszerváltozók* között szerkeszd a `Path` értékét: kattints a *Szöveg szerkesztése…* gombra, és illeszd be a mentésfájl `Path` értékét.
3. Állítsd be vagy töröld az `EDIABAS_CONFIG_DIR` változót a mentésben lévő `EdiabasConfigDir` szerint.

**Az `EDIABAS.INI` / `Rplus.ini` / `obd.ini` / `NFS.INI` kézi visszaállítása:** másold vissza a mentett fájlt a helyére (EDIABAS `BIN`, az `NFS.INI`-t pedig az `NFS\BIN` mappába), és nevezd át az eredeti nevére.

## Hibaelhárítás

| Tünet | Ok és megoldás |
|---|---|
| `NET-0009: TIMEOUT` az INPA / Tool32 indításakor | Az EDIABAS ICOM-ra van állítva, de nincs ICOM csatlakoztatva, vagy az ISTA+ még lefoglalva tartja. Csatlakoztasd az ICOM-ot (gyújtás ráadva), és ellenőrizd, hogy az **ICOM IP-cím** egyezik-e az ESeries Linkben látottal (ha fut a Link, a **&lt;cím&gt; beírása** gomb javítja), vagy kattints az **Offline** gombra. Ha előtte ISTA+-t használtál, oldd fel az ICOM foglalását az ESeries Linkben, vagy húzd ki kb. 10 másodpercre. |
| Az ISTA+ hibásan működik az ISTA+ módra váltás után | Indítsd újra a gépet, hogy minden folyamat és szolgáltatás a tiszta környezettel induljon. |
| `IFH-0009`, `IFH-0018` vagy más IFH-hiba, egy tool csatlakozáskor lefagy | Beragadtak az EDIABAS háttérfolyamatai (`ebas32.exe`, `ifhsrv32.exe`…), jellemzően miután egy toolt kommunikáció közben lőttek ki. A gép újraindítása helyett kattints az interfészkártyán az **EDIABAS újraindítása** gombra; a következő INPA / Tool32 / NCS Expert / WinKFP indításkor újra elindulnak. |
| Egy tool még a régi beállítást látja | A már futó programok a régi környezetet tartják meg. Indítsd újra a programot vagy a gépet. |
| Figyelmeztetés a felhasználói változókról | Az `EDIABAS_CONFIG_DIR` vagy az EDIABAS mappa a **felhasználói** változók között is szerepel, és felülírhatja a rendszerszintűt. Töröld kézzel: *Környezeti változók* → *Felhasználói változók*. |

## Fordítás forráskódból

- Visual Studio 2026 („.NET desktop development” csomaggal) vagy .NET 10 SDK
- WPF, .NET 10, C#

```bash
git clone https://github.com/BimmerDock/ESeriesSwitch.git
cd ESeriesSwitch
dotnet build
```

Egyetlen, önálló exe készítése (a kimenet: `bin\publish\ESeriesSwitch.exe`):

```bash
dotnet publish -p:PublishProfile=FolderProfile
```

Visual Studióban: jobb klikk a projekten → **Publish…** → **FolderProfile** → **Publish**.
Az app rendszergazdai jogot igényel, ezért F5-tel debugoláshoz rendszergazdaként indítsd a Visual Studiót.

## Felelősségkizárás

> **A program használata kizárólag saját felelősségre történik.**
>
> A program „ahogy van” alapon, mindennemű kifejezett vagy hallgatólagos garancia nélkül érhető el. A BimmerDock és a közreműködők **semmilyen felelősséget nem vállalnak** a program használatából vagy helytelen használatából eredő közvetlen vagy közvetett károkért. Ide tartoznak többek között a járművekben, vezérlőegységekben (ECU), diagnosztikai interfészekben, számítógépekben, szoftvertelepítésekben vagy adatokban keletkező károk, valamint az adatvesztés és a kiesett munkaidő.
>
> A járműveken végzett diagnosztikai, kódolási és programozási műveletek hibás végrehajtás esetén véglegesen károsíthatják a vezérlőegységeket. Ez a program csak Windows-beállításokat módosít, de a te felelősséged tudni, mit csinálnak az utána futtatott diagnosztikai programok. Mindig készíts saját mentést.

## Védjegyek

Ez a projekt független, nem hivatalos program. **Nem kapcsolódik a BMW AG-hez** vagy leányvállalataihoz, és azok nem támogatják, nem szponzorálják és nem hagyják jóvá.
A BMW, MINI, ISTA, INPA, WinKFP, NCS Expert, EDIABAS, ICOM és AOS nevek a jogtulajdonosaik védjegyei vagy terméknevei. Itt kizárólag azonosítási célból szerepelnek.
A tároló **nem** tartalmaz BMW-szoftvert, adatfájlokat vagy más, jogvédett anyagot.

## Licenc

[MIT](LICENSE) © 2026 [BimmerDock](https://bimmerdock.com). A licenc hivatalos szövege angol nyelvű.

## Verziók

- **1.10.0**
  - **Két ISTA+ egy gépen**: ha az AOS-es és a Standalone verzió is telepítve van, az app bármelyik meghajtón megtalálja őket, kiírja a verziójukat, és ISTA+ módban vált köztük. Az asztalon csak az aktív verzió parancsikonjai látszanak (kikapcsolható). Egy ISTA+ mellett az ablak változatlan.
- **1.9.2**
  - Nem lehet váltani, amíg fut az ISTA+ vagy egy E-szériás tool (INPA, Tool32, NCS Expert, WinKFP / NFS, Best/2, NCS Dummy, BMW Coding Tool, ESeries Studio): az app kiírja, mit kell bezárni. Az ablakban és a gyorsváltásnál is így működik, mindkét irányban.
- **1.9.1**
  - Az ICOM-tippek már csak az ESeries Linkre hivatkoznak (az ITool Radar kikerült)
- **1.9.0**
  - **EDIABAS újraindítása** az interfészkártyán: a gép újraindítása helyett leállítja a beragadt EDIABAS-háttérfolyamatokat (IFH-hibák, pl. IFH-0009 / IFH-0018); előbb rákérdez, ha fut az INPA, a Tool32, az NCS Expert, a WinKFP, az ISTA+ vagy az ESeries Studio
- **1.8.1**
  - Javítva: az interfészkártya nem követte az ESeries Link (vagy más program) módosítását a *Frissítés* gombig, pl. amikor a Link kérdése után az EDIABAS ICOM-ra állt. A kártya most magukat az INI-fájlokat figyeli.
  - Naplófájlok (`C:\ProgramData\ESeriesSwitch\Logs`, **Naplófájlok** gomb), 30 napig maradnak meg
  - A 30 napnál régebbi mentések induláskor törlődnek (fájlonként az 5 legújabb mindig megmarad)
- **1.8.0** (az új gombokhoz ESeries Link 0.4 vagy újabb kell)
  - Foglalás / Felszabadítás gomb az *ICOM az ESeries Linkben* panelen: a Link foglalja le vagy szabadítja fel az ICOM-ot
  - ISTA+-ra váltáskor, ha a Link foglal ICOM-ot, felajánlja, hogy előbb felszabadítja (Igen: felszabadítás, aztán váltás; Nem: váltás így is; Mégse)
- **1.7.0**
  - Együttműködik az [ESeries Linkkel](https://github.com/BimmerDock/ESeriesLink): az interfészkártyán látszanak az általa látott ICOM-ok (te foglaltad / az ISTA foglalja, akku), és a Linkben lefoglalt ICOM címe egy kattintással beírható
  - ISTA+-ra váltáskor figyelmeztet, ha az ESeries Link még foglal egy ICOM-ot (az ISTA+ addig nem tudja használni)
  - Az Offline a `LoadWin64`-et visszaállítja 0-ra, az EDIABAS alapértékére (ICOM / ENET után eddig 1 maradt)
  - Az EDIABAS-kód közös a többi BimmerDock-appal ([BimmerDock.Common](https://github.com/BimmerDock/BimmerDock.Common)); módosítás közben az INI-fájlt kizárólagosan fogja, így két app soha nem írja felül egymást
  - Az ESeries Link parancsikonját soha nem javasolja elrejtésre (mindkét módban kell, mint az ITool Radar)
- **1.6.0**
  - Második parancsikonlista: E-szériás módban elrejti az F/G szériás parancsikonokat (ISTA+, E-Sys); egy parancsikon csak az egyik listában lehet
  - Gyorsváltás az ablak megnyitása nélkül: tálca jump list, asztali parancsikon Ctrl+Alt+S gyorsbillentyűvel, parancssori kapcsolók
  - Széles, kétoszlopos elrendezés egyoszlopos tartalékkal; lista lenyitásakor az ablak már nem nő meg és nem ugrik el, és átméretezhető
- **1.5.0**: opcionális *Asztali parancsikonok* funkció: ISTA+ módban elrejti a kijelölt E-szériás parancsikonokat az asztalról, E-szériás módban visszateszi őket az eredeti helyükre
- **1.4.1**: javítás: kis vagy nagyított laptopképernyőn az ablak nem lóg ki többé. Legfeljebb képernyőnyi magas, a címsora mindig látszik, a tartalma pedig görgethető
- **1.4.0**
  - WinKFP / NFS támogatás: az `NFS.INI` `[INSTANZ]` része automatikusan követi az EDIABAS interfészt, így az NFS OPPS nélkül is elindul
  - NFS állapot az interfész kártyán, *Szinkron* gombbal, ha nem egyezik
- **1.3.0**
  - Bővített interfészválasztás: ICOM, ENET, K+DCAN és Offline
  - Az ICOM IP-címe (`Rplus.ini`), az ENET cím (`EDIABAS.INI`) és a K+DCAN COM port (`obd.ini`) az appban szerkeszthető, mindig frissen az INI-fájlokból olvasva
  - A `LoadWin64` automatikusan az interfésszel együtt állítódik (ICOM / ENET: 1, K+DCAN: 0), eltérés esetén figyelmeztetéssel
  - ENET kapcsolat választása: ENET kábel (6811 / 6801-es portok) vagy ICOM Next (50161 / 50160-as portok)
  - Beállítási tippek minden interfészhez (ITool Radar foglalás, 1 ms latency a K+DCAN-hez)
  - Az INI-fájlok mentése mindig az eredeti állapotot őrzi meg, akkor is, ha egy művelet több sort módosít
  - Lekerekített választógombok a nyelvhez és az interfészhez
- **1.2.1**: átkerült a [BimmerDock](https://github.com/BimmerDock) organization alá, BimmerDock megjelenés és weboldal-link az appban
- **1.2.0**: értesítés, ha újabb kiadás érhető el a GitHubon
- **1.1.0**
  - Angol és magyar felület, nyelvváltóval
  - Az EDIABAS mappa automatikus felismerése (`c:\ec-apps\ediabas\bin` vagy `C:\EDIABAS\BIN`)
  - ISTA+-ra váltáskor minden ismert EDIABAS-bejegyzés kikerül a `PATH`-ból
  - Névjegy ablak a licenccel és a felelősségkizárással
- **1.0.1**: EDIABAS interfész (ICOM / Offline) kijelzése és váltása
- **1.0.0**: első verzió, váltás az E-szériás toolok és az ISTA+ között
