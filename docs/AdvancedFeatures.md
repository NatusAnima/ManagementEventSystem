# Advanced Features — Event & Session Management System

This document describes the advanced features added beyond the base requirements, how each was implemented, and
the external API used. Four features were implemented (the brief requires at least two).

## 1. Event administration UI (create / update / delete)
- **What:** A management screen (`Client/wwwroot/admin.html` + `js/admin.js`) with forms to create a new event,
  edit an existing one, and delete one.
- **How:** Calls the existing `POST /api/event`, `PUT /api/event/{id}`, and `DELETE /api/event/{id}` endpoints.
- **Delete-vs-sessions rule:** Deleting an event **cascades** to its sessions and their registrations, enforced by
  the `ON DELETE CASCADE` foreign keys in the database and relied on by `EventService.DeleteEventAsync`.

## 2. Session administration UI (create / update / delete)
- **What:** The same admin screen manages sessions of a selected event.
- **How:** Uses `POST /api/event/{eventId}/session` plus two endpoints added for this feature:
  `PUT /api/session/{id}` and `DELETE /api/session/{id}` (`SessionService.UpdateSessionAsync` /
  `DeleteSessionAsync`). Updates re-validate that the session times stay inside the parent event's date range.

## 3. Weather-based clothing recommendations
- **What:** On the event page, under the weather summary, the app shows clothing tips (e.g. "Hot day – wear light
  clothing", "Rain expected – bring an umbrella"), each linking to an online shop search for the item.
- **How:** `WeatherService.BuildClothingTips` maps the forecast (max/min temperature, precipitation, wind) to a
  list of `ClothingTipDto { Tip, ShopUrl }`. Returned as part of `GET /api/event/{id}/weather`.
- **External API:** **Open-Meteo** — free, no API key. Geocoding API resolves the event's location to
  coordinates; the Forecast API (near dates) or Archive API (past dates) returns daily weather. Results are cached
  in memory (`IMemoryCache`) for 5 minutes per `location|date` key to avoid redundant network calls.

## 4. Statistics dashboard
- **What:** A statistics page (`Client/wwwroot/stats.html`) showing total events, sessions, users and
  registrations, the average number of participants per session, and the number of events per month.
- **How:** `GET /api/stats` → `StatsService.GetStatsAsync`, which aggregates with LINQ (`GroupBy` on year+month
  for events-per-month, `Sum`/average for participants).

## External APIs used
- **Open-Meteo** (`geocoding-api.open-meteo.com`, `api.open-meteo.com`, `archive-api.open-meteo.com`) — weather
  and geocoding. Chosen because it is free and requires no API key, and it exposes both forecast and historical
  archive endpoints so past and upcoming events are both covered.
