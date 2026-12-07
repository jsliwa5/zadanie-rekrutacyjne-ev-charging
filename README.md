# Green Energy Chargers — EV Charging Planner & Reservations

Aplikacja webowa do analizy miksu energetycznego Wielkiej Brytanii (Carbon Intensity API), wyszukiwania najczystszych okien ładowania oraz zarządzania rezerwacjami ładowarek EV.

## Wdrożenie online

- **Frontend (Vercel):** https://zadanie-rekrutacyjne-ev-charging.vercel.app
- **Backend API & Scalar OpenAPI (Render):** https://zadanie-rekrutacyjne-ev-charging.onrender.com/scalar/v1
- **Baza danych:** PostgreSQL hostowany na **Neon**

> Backend działa na darmowym planie Render — pierwsze żądanie po okresie bezczynności może potrwać ok. 30–50 s (cold start).

## Stack technologiczny

- **Backend:** .NET 10 (Minimal API), EF Core + Npgsql, FluentValidation, Polly (`Microsoft.Extensions.Http.Resilience`), Scalar OpenAPI
- **Frontend:** React 19, TypeScript, Vite, Tailwind CSS, Axios, TanStack Query, Recharts, Leaflet (OpenStreetMap)
- **Baza danych:** PostgreSQL
- **Testy:** xUnit, NSubstitute, Testcontainers PostgreSQL, `WebApplicationFactory` (BE); Vitest, React Testing Library (FE)

---

## Uruchomienie lokalne

### Opcja 1: Cały stack w Dockerze (najprostsza)

Opcjonalnie skopiuj `.env.example` do `.env` (plik `compose.local.yml` zawiera też domyślne wartości), a następnie uruchom:

```bash
docker compose -f compose.local.yml up --build
```

Migracje i seedowanie 6 domyślnych ładowarek wykonają się automatycznie przy starcie kontenera.
- Frontend: `http://localhost:5173`
- Backend / Scalar: `http://localhost:5017/scalar/v1`

### Opcja 2: Ręcznie (dev)

1. Uruchom lokalnego PostgreSQL:
   ```bash
   docker compose -f compose.local.yml up -d postgres
   ```
2. Zaaplikuj migracje i uruchom backend (seed ładowarek wykona się automatycznie przy starcie):
   ```bash
   dotnet ef database update --project backend/src/EvCharging.Api --startup-project backend/src/EvCharging.Api
   dotnet run --project backend/src/EvCharging.Api
   ```
3. Uruchom frontend:
   ```bash
   cd frontend
   npm install
   npm run dev
   ```

### Uruchomienie testów

```bash
# Backend (wymaga działającego Dockera dla 3 testów integracyjnych na Testcontainers)
dotnet test backend/EvCharging.slnx

# Frontend
cd frontend && npm run test
```

*(W katalogu `postman/ev-charging-api.postman_collection.json` znajduje się gotowa kolekcja Postman do szybkiego przetestowania API.)*

---

## Najważniejsze decyzje projektowe

- **Architektura modułowa (BE ↔ FE):** Backend podzielony na dwa niezależne moduły (`EnergyMix` i `Reservations` komunikujące się przez kontrakt `IEnergyMixQueryService`), a frontend odwzorowuje ten sam podział w `features/energy-mix` i `features/reservations`.
- **Cache prognozy w PostgreSQL wyrównany do 30-minutowych slotów:** Dane z Carbon Intensity API zmieniają się co pół godziny (`:00` / `:30`), więc cache wygasa dokładnie na granicy kolejnego 30-minutowego interwału, ograniczając liczbę zapytań do zewnętrznego API przy wielu odwiedzających.
- **Odporność na awarie i niepełne dane zewnętrznego API:** Przy błędzie API zwracamy ostatni zapisany snapshot z flagą `isStale: true` oraz stosujemy 2-minutowy `FailureCooldown`. Agregacja dzienna obsługuje dni niepełne i puste (z metadanymi `slotsCount / expectedSlotsCount`) oraz zmianę czasu w strefie `Europe/London` (46 / 48 / 50 slotów).
- **Kroczące 48h dla wyszukiwania okien:** Empirycznie Carbon Intensity API zwraca prognozę na ~48h do przodu, dlatego oba endpointy okien ładują przedział `[nowUtc, nowUtc + 48h]`, z pominięciem luk czasowych i zaokrągleniem średniej dopiero na wyjściu.
- **Brak nakładania rezerwacji pod współbieżnością (`SELECT ... FOR UPDATE`):** Zapis rezerwacji odbywa się w transakcji blokującej wiersz docelowej ładowarki (`SELECT id FROM chargers WHERE id = @id FOR UPDATE`), po czym sprawdzana jest kolizja i wykonywany `INSERT` — równoległe rezerwacje na różnych ładowarkach się nie blokują, a wyścig na tej samej zwraca `409 Conflict`.
- **Brak encji użytkownika/kierowcy:** Aplikacja nie wymaga autentykacji, więc model ograniczono do `Charger` i `Reservation`. W wariancie produkcyjnym własność anulowania można zrealizować bez kont np. przez niepubliczny token anulowania zwracany wyłącznie przy tworzeniu rezerwacji.
- **Reguły rezerwacji i spójne błędy:** Wprowadzono rozsądny górny limit wyprzedzenia (14 dni), soft-cancel przez `DELETE /api/reservations/{id}` (z blokadą anulowania po rozpoczęciu rezerwacji) oraz ujednolicony format błędów RFC 9457 `ProblemDetails` z polem `errorCode`.

---

## Strategia testów

Skupiłem się na testach realnej logiki biznesowej, przypadków brzegowych z wymagań oraz współbieżności — bez testowania samych bibliotek zewnętrznych (np. renderowania kafelków mapy czy SVG wykresów).

### Backend — testy jednostkowe (`69` testów)
- Wyliczanie udziału czystej energii oraz parsowanie odpowiedzi z Carbon Intensity API.
- Wyszukiwanie optymalnego okna ładowania (1–6 h, przejście przez północ, pomijanie luk czasowych, horyzont 48h, zachowanie precyzji bez przedwczesnego zaokrąglania).
- Agregacja miksu dla 3 dni, w tym dni niepełnych, pustych oraz zmiany czasu w UK (46 / 48 / 50 slotów).
- Odświeżanie cache'u na granicach 30-minutowych slotów, tryb awaryjny (`isStale`) i `FailureCooldown` przy niedostępności API.
- Reguły tworzenia i anulowania rezerwacji (czas 1–6 h, zakaz przeszłości, limit 14 dni, stykające się vs nakładające się przedziały, blokada anulowania rozpoczętej lub już anulowanej rezerwacji).
- Rekomendacja najlepszego wolnego okna (pomijanie zajętych okien, wybór drugiej wolnej ładowarki w tym samym oknie, ignorowanie anulowanych rezerwacji, rozstrzyganie remisów między oknami przez najbliższą ładowarkę).

### Backend — testy integracyjne (`3` testy na `Testcontainers.PostgreSql` + `WebApplicationFactory`)
- Pełny cykl życia rezerwacji w prawdziwym PostgreSQL: utworzenie → kolizja `409` → anulowanie (`DELETE`) → ponowna rezerwacja zwolnionego terminu.
- Równoczesne wysłanie 5 żądań `POST /api/reservations` na tę samą ładowarkę i godzinę (dokładnie 1× `201` i 4× `409`).
- Kontrakt błędów walidacji HTTP `400 ProblemDetails`.

### Frontend — testy Vitest + React Testing Library (`14` testów)
- Mapowanie błędów `ProblemDetails` na polskie komunikaty (`409`, `400`, `503`, brak połączenia z API).
- Wyróżnianie najczystszego dnia, obsługa dni niepełnych i pustych oraz baner ostrzegawczy przy `isStale`.
- Przekazywanie wybranego terminu z rekomendacji do formularza i obsługa braku wolnych slotów.
- Tworzenie rezerwacji oraz wyświetlanie komunikatu błędu przy konflikcie `409`.
- Anulowanie przyszłej aktywnej rezerwacji oraz ukrywanie przycisku anulowania dla rezerwacji już rozpoczętych i anulowanych.

---

## Dodatki od siebie

- **Rekomendacja najlepszego *wolnego* okna ładowania** (`GET /api/reservations/recommended-slot`): łączy prognozę czystej energii z rzeczywistą dostępnością ładowarek; przy remisie czystości wybiera najbliższą ładowarkę (odległość Haversine) i pozwala jednym kliknięciem wypełnić formularz.
- **Interaktywna mapa OpenStreetMap (Leaflet):** wyświetla 6 ładowarek w Londynie i pozwala kliknięciem w dowolny punkt mapy (lub przez GPS) ustawić swoją lokalizację, przeliczając dystanse i wpływając na rekomendację.
- **Cache prognozy w PostgreSQL** z wyrównaniem do 30-minutowych slotów i trybem awaryjnym `stale` + `cooldown`.
- **Responsywny layout (desktop i mobile)** oraz własne zestawienia miksu (wykres źródeł + tabela dokładnych udziałów `%`).
- **Interaktywna dokumentacja Scalar OpenAPI** (`/scalar/v1`), gotowa **kolekcja Postman** (`postman/`) oraz pełny lokalny **Docker Compose** (`compose.local.yml`).

