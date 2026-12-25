MIKSER STEREO 4.8.1  |  Instrukcja dla Windows 10 i 11 x64
====================================================

Mikser łączy głos z mikrofonu i muzykę z wybranego programu. W słuchawkach
słyszysz muzykę i rozmówców. Do rozmowy wysyłasz głos i muzykę przez VB-CABLE.

1. Pobierz mikser
-----------------
Pobierz MikserLatwy46.exe ze strony Releases repozytorium MikserAudio
na GitHubie. Program niczego nie instaluje.

Utwórz osobny folder, w którym możesz zapisywać pliki, np. Dokumenty\Mikser,
i zapisz w nim EXE. Do działania wystarczy sam MikserLatwy46.exe;
obok siebie zapisuje swoje ustawienia (ustawienia.txt) i stan pracy.

2. Otwórz mikser przed instalacją VB-CABLE
------------------------------------------
Jeśli masz już VB-CABLE (w ustawieniach dźwięku Windows widzisz CABLE
Input i CABLE Output), pomiń punkty 2 i 3 i przejdź do punktu 4.

Otwórz MikserLatwy46.exe i zamknij go. Mikser pokaże „Brak VB-CABLE”
i zapisze obecne domyślne wyjście i mikrofon Windows (plik
przed-vbcable.txt obok EXE). Po instalacji VB-CABLE przywrócisz je
jednym kliknięciem.

3. Zainstaluj sterownik VB-CABLE (jednorazowo)
-----------------------------------------------
Sterownik pobierz osobno.

a) Otwórz stronę producenta https://vb-audio.com/Cable/
b) W sekcji VB-CABLE Virtual Audio Device wybierz pakiet dla Windows
   (np. VBCABLE_Driver_Pack46.zip). Potrzebujesz zwykłego VB-CABLE.
c) Kliknij pobrany ZIP prawym przyciskiem i wybierz „Wyodrębnij wszystkie”.
d) W rozpakowanym folderze kliknij VBCABLE_Setup_x64.exe prawym przyciskiem
   i wybierz „Uruchom jako administrator”. Potwierdź komunikat Windows.
e) Kliknij „Install Driver”. Jeśli widzisz „Remove Driver”, zamknij okno,
   aby nie usuwać zainstalowanego sterownika.
f) Zapisz swoją pracę i uruchom komputer ponownie.

4. Po restarcie otwórz mikser i przywróć urządzenia
---------------------------------------------------
UWAGA: po instalacji VB-CABLE Windows często ustawia CABLE Input jako
domyślne wyjście, a CABLE Output jako domyślny mikrofon. Objawy: cisza
w głośnikach i słuchawkach, a rozmówcy nie słyszą Twojego głosu.

Otwórz mikser z tego samego folderu co w punkcie 2. Jeśli instalacja
przestawiła urządzenia, mikser zapyta, czy przywrócić te sprzed
instalacji. Sprawdź nazwy i kliknij „Tak”. Mikser zmienia tylko te
ustawienia, w których jest VB-CABLE, i pyta tylko raz. Jeśli pytania
nie ma, urządzenia zostały bez zmian – przejdź do punktu 5.

Gdy mikser nie zapisał urządzeń (np. VB-CABLE był zainstalowany
wcześniej) albo zapisanego urządzenia już nie ma, a VB-CABLE jest
domyślnym wyjściem lub mikrofonem, mikser ostrzega w oknie i pokazuje
przycisk „Napraw”. Ustawia on wyjście
z pola „Wycisz przy Start” (a gdy tam nic – słuchawki) i mikrofon
z pola „Mikrofon”; przed zmianą pokazuje nazwy urządzeń. Możesz też
zmienić urządzenia ręcznie: Ustawienia > System > Dźwięk.
Zrób to przed pierwszym Start: mikser zapamiętuje urządzenia sprzed
Start i po Stop przywraca je. Gdy przy Start domyślnym wyjściem jest
nadal VB-CABLE, mikser pyta, czy po Stop zostawić dźwięk na słuchawkach.
Ustaw niską głośność na początek. Podłącz słuchawki i włącz mikrofon.

Mikser działa z dowolnym mikrofonem (także mono, 16 lub 44,1 kHz)
i dowolnymi słuchawkami, na polskim i angielskim Windows 11. Głośniki
nie są wymagane. Na Windows 10 (od wersji 2004) mikrofon i rozmowa
działają, ale pobieranie muzyki z wybranego programu Microsoft oficjalnie
obsługuje dopiero w Windows 11; jeśli Windows odmówi, mikser to pokaże.

5. Uruchom i przetestuj
-----------------------
a) Otwórz MikserLatwy46.exe. Mikser nie wymaga osobnego instalatora.
b) Wybierz mikrofon i słuchawki. W polu „Wycisz przy Start” wybierz
   głośniki, które mają milczeć podczas rozmowy (np. żeby nie było echa),
   albo „(nic nie wyciszaj)”. Mikser zapamięta wybór.
   Start przełącza na słuchawki domyślne wyjście Windows. Programy, które
   grają na wyjście domyślne, ucichną w głośnikach także przy „(nic nie
   wyciszaj)”. Program z wybranym na stałe innym wyjściem (np. komunikator
   ustawiony na głośniki) nadal będzie w nich słyszalny – wtedy wybierz
   te głośniki w „Wycisz przy Start” albo zmień wyjście w tym programie.
   Kliknij „Test mikrofonu”, powiedz kilka słów, sprawdź pasek
   i kliknij „Zakończ test”.
c) Otwórz odtwarzacz lub przeglądarkę i włącz muzykę. Kliknij „Odśwież”
   i wybierz program w polu „Muzyka z” (lista pokazuje tylko programy,
   które grają). W mikserze głośności Windows ustaw dla tej aplikacji
   wyjście „Domyślne”. Udostępniany może być dźwięk wszystkich kart tej
   przeglądarki. Rozmowę prowadź w innym programie.
d) Zacznij od 30% głosu i 8% muzyki. Wybierz jeden z trybów poniżej.

ZWYKŁA ROZMOWA (np. Discord)
Zostaw odznaczony „Tryb VM” (tak jest na początku). Kliknij Start.
W ustawieniach komunikatora wybierz mikrofon „CABLE Output
(VB-Audio Virtual Cable)” oraz słuchawki jako wyjście.
Mikser sam wysyła dźwięk do CABLE Input. „Miks stereo” w Windows jest zbędny.

MASZYNA WIRTUALNA HYPER-V
Zaznacz „Tryb VM”. Kliknij Start na głównym komputerze.
Ten tryb ustawia CABLE Output jako domyślny mikrofon Windows. Inne aplikacje
korzystające z domyślnego wejścia również mogą otrzymać głos i muzykę.
W VMConnect w trybie sesji rozszerzonej wybierz Pokaż opcje > Zasoby lokalne
> Zdalne audio > Ustawienia > Nagrywaj z tego komputera.
W maszynie wybierz „Zdalne audio”. Jeśli brak sygnału, połącz się ponownie
po kliknięciu Start. Nie musisz wyłączać maszyny wirtualnej.

6. Podczas rozmowy i po niej
-----------------------------
• Start przełącza dźwięk na słuchawki i wycisza głośniki wybrane w polu
  „Wycisz przy Start”.
• Suwak muzyki i „Wycisz muzykę” działają w słuchawkach oraz w rozmowie.
• „Wycisz mikrofon” wyłącza głos w miksie. Przy obu suwakach na zero
  mikser przestaje wysyłać dźwięk do VB-CABLE.
• Stop lub zamknięcie okna przywraca wcześniejsze ustawienia dźwięku.
  Głośniki wyciszone już przed Start pozostaną wyciszone. Jeśli przy
  Start zgodziłeś się zostawić słuchawki zamiast VB-CABLE, zostaną
  słuchawki.
• Jeśli pojawi się narastające buczenie, kliknij Stop. Sprawdź, czy
  nasłuch mikrofonu i CABLE Output jest wyłączony w Windows.
• Gdy brakuje głosu, sprawdź fizyczny przycisk wyciszenia mikrofonu,
  dostęp aplikacji klasycznych do mikrofonu i wskaźnik CABLE Output.
• Jeśli po Stop nie ma dźwięku, sprawdź domyślne wyjście i wyciszenie
  głośników w Windows. Po awarii otwórz mikser ponownie z tego samego
  folderu, aby mógł odczytać zapisane ustawienia.
• Jeśli po awarii program z muzyką jest za cichy lub wyciszony, otwórz
  mikser ponownie – przywróci głośność, gdy program zacznie grać.
  Bez miksera: Ustawienia > System > Dźwięk > Mikser głośności
  i przycisk resetowania ustawień na dole strony.
• Gdy poprzedniego urządzenia (np. słuchawek Bluetooth) już nie ma,
  Stop przywraca resztę ustawień i podaje, co trzeba wybrać ręcznie.

Aplikacja nie ma podpisu cyfrowego. Windows może zablokować uruchomienie.
Pobieraj program tylko ze strony Releases repozytorium MikserAudio.
Nie wyłączaj zabezpieczeń systemu.

Mikser Audio – Copyright (c) 2026 Voodoo_DWA, licencja MIT.
Biblioteki NAudio 2.2.1 (Mark Heath, licencja MIT) są wbudowane w EXE;
licencja w NAudio-license.txt.
VB-CABLE to osobny sterownik firmy VB-Audio Software (www.vb-cable.com),
rozpowszechniany jako donationware: bezpłatny do użytku prywatnego,
do użytku zawodowego lub w firmie wymaga licencji producenta.
Mikser nie jest produktem VB-Audio i nie zawiera sterownika VB-CABLE.

