# Forma Studio

Demonstracyjna aplikacja Blazor do prowadzenia grafiku zajęć na siłowni. Pozwala zarządzać zajęciami, instruktorami i klientami oraz zapisywać klientów na zajęcia. Gdy zabraknie miejsc, klient trafia na listę oczekujących; anulowanie zapisu zwalnia miejsce i awansuje pierwszą osobę z kolejki.

## Uruchomienie

W katalogu `GymManager` wykonaj:

```bash
dotnet run
```

Przykładowy grafik i dane klientów są tworzone przy pierwszym uruchomieniu. Dane są przechowywane w `App_Data/gymmanager.db`.

To prototyp w trybie demonstracyjnym: nie ma logowania ani integracji płatności i nie powinien być używany do przechowywania rzeczywistych danych klientów.
