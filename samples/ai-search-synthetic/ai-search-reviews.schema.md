# ai-search-reviews.json — Data Schema

An array of **2000 fictional tourist reviews** from ten European cities, written by Claude agents
(generator: the separate `review-forge` folder). Businesses and reviews are invented.

| Field          | Type          | Notes |
|----------------|---------------|-------|
| `id`           | string        | 22 chars, unique. |
| `businessId`   | string        | 22 chars. 400 subjects, 5 reviews each. |
| `businessName` | string        | Business, or the subject (a metro line, a data plan, a neighbourhood). |
| `city`         | string        | Barcelona, Rome, Paris, Lisbon, Amsterdam, Berlin, Prague, Vienna, Athens, Stockholm. |
| `categories`   | string[]      | First is the main category. Restaurants add a cuisine, and `Halal` where it applies. |
| `rating`       | integer (1–5) | |
| `date`         | string        | `YYYY-MM-DD HH:MM:SS`. |
| `review`       | string        | English, at least 100 characters. |
| `useful`       | integer (≥ 0) | |

Main categories: Restaurants, Hotels, Bars, Clubs, Tours & Activities, Shopping Malls,
Locals & Hospitality, Car Rental, Internet & Connectivity, Public Transport, City Prices.

There is no `state` field.
