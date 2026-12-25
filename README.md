# Mikser Audio

Mały program dla Windows, który łączy **głos z mikrofonu** z **muzyką z wybranego programu** (np. przeglądarki) i wysyła ten miks do rozmowy przez wirtualny kabel audio [VB-CABLE](https://vb-audio.com/Cable/). W słuchawkach słyszysz muzykę i rozmówców, a rozmówcy słyszą Ciebie i muzykę.

*English summary: a small Windows tool that mixes your microphone with audio from one chosen app and sends the mix to calls through VB-CABLE. Polish user interface only.*

Status: **aktualny** dla wydania **4.8.1** (2026-12-25, tag `v4.8.1`). Interfejs programu jest po polsku.

## 1. Do czego się przydaje

- Wspólne słuchanie muzyki podczas rozmowy w komunikatorze (Discord, Teams, Zoom, Skype i inne).
- Podkład muzyczny pod głos, np. przy prowadzeniu spotkania.
- Rozmowa z maszyny wirtualnej Hyper-V z muzyką z komputera głównego (tryb VM).

## 2. Co potrafi

- Osobne suwaki głośności głosu i muzyki. Muzyka pochodzi tylko z jednego wybranego programu, a nie z całego systemu.
- Działa z dowolnym mikrofonem: mono lub stereo, 16-96 kHz, 16/24/32 bity.
- Na czas pracy przełącza dźwięk Windows na słuchawki i opcjonalnie wycisza wybrane głośniki, żeby uniknąć echa.
- Po Stop, zamknięciu okna, a nawet po awarii programu przywraca poprzednie urządzenia, wyciszenie i głośność programu.
- Pamięta wybrane urządzenia w pliku `ustawienia.txt` obok programu.
- Pomaga przy instalacji VB-CABLE: zapamiętuje Twoje głośniki i mikrofon przed instalacją, a po niej przywraca je jednym kliknięciem (punkt 4).
- Jeden plik EXE: nic nie instaluje i nie zmienia rejestru.

## 3. Wymagania

- **Windows 11 x64.** Na Windows 10 (od wersji 2004) mikrofon i rozmowa działają, ale pobieranie dźwięku z jednego programu Microsoft oficjalnie obsługuje dopiero w Windows 11. Na Windows 10 nie było to testowane.
- **.NET Framework 4.7.2 lub nowszy.** Jest wbudowany w Windows 10 i 11.
- **Sterownik VB-CABLE** firmy VB-Audio, instalowany osobno (punkt 4).
- Mikrofon i słuchawki. Głośniki nie są wymagane.

### 3.1. Dlaczego VB-CABLE, a nie „Miks stereo”

„Miks stereo” z Windows nagrywa wszystko, co karta dźwiękowa wysyła do głośników. Do rozmowy się nie nadaje:

- **Echo u rozmówców.** Ich głosy też przechodzą przez Twoją kartę, więc Miks stereo odsyła je z powrotem razem z muzyką, a do tego dźwięki systemu i powiadomienia.
- **Brak Twojego głosu.** Mikrofonu w nim nie ma. Dodanie go przez „Nasłuchuj tego urządzenia” daje opóźniony odsłuch siebie w słuchawkach i ryzyko sprzężenia.
- **Brak osobnych głośności** dla głosu i muzyki.
- **Często go nie ma.** Dają go tylko niektóre sterowniki (zwykle Realtek), często jest wyłączony i obejmuje tylko jedną kartę, więc nie słyszy np. słuchawek USB ani Bluetooth.

VB-CABLE to wirtualny kabel: to, co mikser wyśle na **CABLE Input**, wychodzi z **CABLE Output**, który komunikator widzi jak zwykły mikrofon. Mikser wysyła tam tylko Twój głos i muzykę z wybranego programu, każde z własną głośnością, bez głosów rozmówców i dźwięków systemu. Windows nie pozwala zwykłemu programowi utworzyć własnego mikrofonu, dlatego potrzebny jest osobny sterownik.

## 4. Instalacja

**Najpierw mikser, potem VB-CABLE.** Instalacja VB-CABLE zwykle przestawia w Windows domyślne wyjście dźwięku na **CABLE Input**, a domyślny mikrofon na **CABLE Output**. Słychać wtedy ciszę w głośnikach i słuchawkach, a rozmówcy nie słyszą Twojego głosu. Mikser otwarty przed instalacją zapamiętuje Twoje urządzenia i po instalacji je przywraca.

1. Pobierz `MikserLatwy46.exe` ze strony [Releases](../../releases) i zapisz go w osobnym folderze, w którym możesz zapisywać pliki, np. `Dokumenty\Mikser`.
2. Uruchom program. Plik nie ma podpisu cyfrowego, więc Windows SmartScreen może pokazać ostrzeżenie „System Windows ochronił Twój komputer”. Kliknij wtedy **Więcej informacji**, a potem **Uruchom mimo to**. Pobieraj program tylko z tej strony.

   Bez VB-CABLE mikser pokaże „Brak VB-CABLE” i zapisze obecne domyślne wyjście i mikrofon Windows w pliku `przed-vbcable.txt` obok EXE. Zamknij go.
3. Zainstaluj sterownik VB-CABLE ze strony producenta: https://vb-audio.com/Cable/. Rozpakuj ZIP, uruchom `VBCABLE_Setup_x64.exe` jako administrator, kliknij **Install Driver** i uruchom komputer ponownie.
4. Otwórz mikser z tego samego folderu. Jeśli instalacja przestawiła urządzenia, mikser zapyta, czy przywrócić te sprzed instalacji, i pokaże ich nazwy. Sprawdź nazwy i kliknij **Tak**. Mikser zmienia tylko te ustawienia, które przejął VB-CABLE, i pyta tylko raz. Jeśli pytania nie ma, urządzenia zostały bez zmian i możesz przejść do punktu 5. Gdy mimo to widzisz ostrzeżenie o VB-CABLE (np. zapisanego urządzenia już nie ma), użyj przycisku **Napraw** albo wybierz urządzenia ręcznie.

**Masz już VB-CABLE?** Pomiń kroki 3 i 4. Jeśli VB-CABLE jest domyślnym wyjściem lub mikrofonem Windows, mikser ostrzega o tym w oknie i pokazuje przycisk **Napraw**. Przycisk ustawia jako wyjście głośniki z pola „Wycisz przy Start” (a gdy tam nic nie wybrano, słuchawki), a jako mikrofon urządzenie z pola „Mikrofon”. Przed zmianą pokazuje nazwy urządzeń i pyta o zgodę. Możesz też zmienić urządzenia ręcznie: **Ustawienia > System > Dźwięk**. Zrób to przed pierwszym **Start**, bo mikser po **Stop** przywraca urządzenia sprzed **Start**.

Szczegółowa instrukcja krok po kroku, z rozwiązywaniem problemów, jest w pliku [`App/README.txt`](App/README.txt).

## 5. Pierwsze uruchomienie

1. Wybierz **mikrofon**, **słuchawki** i w polu **„Wycisz przy Start”** głośniki albo „(nic nie wyciszaj)”.
2. Kliknij **Test mikrofonu** i sprawdź, czy pasek rośnie, gdy mówisz.
3. Włącz muzykę w odtwarzaczu lub przeglądarce, kliknij **Odśwież** i wybierz ten program w polu **„Muzyka z”**. Lista pokazuje tylko programy, które w tej chwili grają. Kliknij **Start**.
4. W komunikatorze ustaw jako mikrofon **CABLE Output (VB-Audio Virtual Cable)**.
5. Po rozmowie kliknij **Stop**.

**Start przełącza na słuchawki domyślne wyjście Windows.** Programy grające na wyjście domyślne ucichną w głośnikach także przy „(nic nie wyciszaj)”. Program, który ma na stałe wybrane inne wyjście (np. komunikator ustawiony na głośniki), nadal będzie w nich słyszalny. Wtedy wybierz te głośniki w „Wycisz przy Start” albo zmień wyjście w ustawieniach tego programu.

**Tryb VM** zaznacz tylko wtedy, gdy rozmawiasz z maszyny wirtualnej Hyper-V. W połączeniu z maszyną wybierz wtedy zdalne audio.

## 6. Bezpieczeństwo ustawień

Na czas pracy mikser zmienia domyślne urządzenia dźwięku i głośność wybranego programu. Stan sprzed zmian zapisuje w plikach obok EXE. Jeśli program zostanie przerwany (awaria, wyłączenie komputera), przy następnym uruchomieniu sam przywróci ustawienia. Gdy poprzedniego urządzenia już nie ma, przywraca resztę i informuje, co trzeba wybrać ręcznie. Jeśli przed Start domyślnym wyjściem był VB-CABLE i zgodzisz się na to w oknie pytania, po Stop zostaną słuchawki.

Poza pracą mikser zmienia domyślne urządzenia tylko po Twoim potwierdzeniu: przy przywracaniu urządzeń sprzed instalacji VB-CABLE i po kliknięciu **Napraw**. Zmienia wtedy wyłącznie te ustawienia, w których jest VB-CABLE, a Stop tej zmiany nie cofa.

## 7. Ograniczenia

- Brak podpisu cyfrowego (ostrzeżenie SmartScreen).
- Tylko Windows x64, tylko jeden program jako źródło muzyki naraz.
- Przy VB-CABLE ustawionym na format inny niż 48 kHz program nie był testowany.

## 8. Budowanie ze źródeł

Wystarczy Windows z .NET Framework 4.x (kompilator `csc.exe` jest w systemie), bez Visual Studio:

```powershell
.\BudujLatwy46.ps1   # tworzy App\MikserLatwy46.exe z wbudowanym NAudio
.\Test46.ps1         # tworzy App\MikserTest46.exe (test)
```

Uwaga: `MikserTest46.exe` przełącza prawdziwe urządzenia audio na kilka sekund. Nie uruchamiaj go w trakcie rozmowy.

## 9. Licencje i podziękowania

- **Mikser Audio**: licencja MIT, [`LICENSE`](LICENSE). Copyright (c) 2026 Voodoo_DWA.
- **NAudio 2.2.1** (Mark Heath i współtwórcy), wbudowane w EXE: licencja MIT, [`App/NAudio-license.txt`](App/NAudio-license.txt).
- **VB-CABLE** to osobny produkt firmy VB-Audio Software (https://vb-audio.com/Cable/). Jest rozpowszechniany jako donationware: bezpłatny do użytku prywatnego, a do użytku zawodowego lub w firmie wymaga licencji producenta. Mikser Audio nie jest produktem VB-Audio, nie zawiera sterownika VB-CABLE i nie jest z tą firmą powiązany.

## 10. Jak powstał

Autor wymyślił program, określił wymagania, podejmował decyzje i testował go na własnym sprzęcie. Kod pisano z pomocą narzędzi AI (asystentów programowania), a każdą zmianę sprawdzał drugi, niezależny asystent.

Program jest udostępniony „tak jak jest”, bez gwarancji (patrz `LICENSE`).
