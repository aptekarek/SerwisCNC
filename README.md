![Serwis maszyn CNC](grafiki/baner.png)

Program dla Windows 10 do pilnowania serwisów maszyn: pił panelowych, okleiniarek, centrów obróbczych i innych.

## Funkcje

- Kalendarz serwisów z kolorami: wykonane, zaplanowane, po terminie
- Przypomnienia w okienku o wybranej godzinie i przycisk **ZROBIONE**
- Własne maszyny i rodzaje serwisu
- Historia z filtrem po maszynie
- Raporty miesięczne i historia w PDF
- Kopia zapasowa do pliku
- Ciemne i jasne tło
- Praca w tle przy zegarze i start razem z Windows
- Aktualizacje z GitHuba, opcjonalnie wersje beta

Program działa bez internetu. Internet jest potrzebny tylko do aktualizacji.

## Zrzuty ekranu

Dane na zrzutach są przykładowe.

| Menu główne | Kalendarz |
|---|---|
| ![Menu](grafiki/menu.png) | ![Kalendarz](grafiki/kalendarz.png) |

| Historia | Raport PDF |
|---|---|
| ![Historia](grafiki/historia.png) | ![Raport](grafiki/raport.png) |

## Instalacja

1. Pobierz `SerwisCNC.exe` z zakładki **Releases**.
2. Zapisz go w stałym folderze, np. `C:\SerwisCNC`.
3. Uruchom. Jeśli Windows ostrzeże: **Więcej informacji → Uruchom mimo to**.

Zamknięcie okna (X) chowa program przy zegarze. Całkowicie zamyka go **Wyjście**.

## Wymagania

- Windows 10 (także Enterprise LTSC)
- .NET Framework 4.5 lub nowszy (jest w Windows 10)
- Dowolny program do otwierania PDF

## Twoje dane

Wpisy są zapisywane na komputerze w `%APPDATA%\SerwisCNC`. Program nie wysyła ich do internetu.

## Licencja

MIT, pełna treść w pliku [LICENSE](LICENSE).
