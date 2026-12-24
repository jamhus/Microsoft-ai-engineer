# Labbplan efter demon

**Status:** 2026-12-23. Labb 1–4 är klara och testade mot Azure. Jamal väljer vad som görs och när.

**Mål:** förstå agenter på djupet. AI-103 är starkt inriktad på agenter, men repot har hittills bara en liten
tool calling-loop.

**Arbetssätt:** en labb i taget, på en egen git-branch, så att demoversionen på `main` alltid fungerar. Varje labb
börjar med en fråga och slutar med ett svar på några rader längst ner i filen.

## Så hänger delarna ihop

| Del | Vad det är | Vem styr nästa steg? |
| --- | --- | --- |
| **Tool calling** (i dag) | Vår egen loop i .NET mot modellen | Vår kod |
| **Foundry Agent Service** | Agenten finns i Azure, med namn, version, instruktioner och samtal | Modellen, inom agentens ramar |
| **Microsoft Agent Framework (MAF)** | Ett .NET-bibliotek för att bygga och köra agenter, även de som finns i Agent Service | Modellen, men din kod håller i agenten |
| **MAF Workflows** | En graf av steg (*executors*) som binds ihop med *edges* | Grafen, alltså du |

De konkurrerar inte, och får därför varsitt scenario:

- **Agent Service → Developer Assistant.** Ett samtal där användaren frågar fritt och modellen väljer verktyg.
- **MAF → Agentic Workflow-sidan.** Flera agenter i en process där grafen bestämmer: reseplaneraren.

Varje teknik har sin egen sida:

| Sida | Teknik | Visar | Byggs i |
| --- | --- | --- | --- |
| **Agent Service**: Developer Assistant | Agent Service | Chatt, conversation id och Tool Execution Log | Labb 1 |
| **Agentic Workflow**: reseplanerare | MAF Workflows | Agenterna arbetar i grafen, sekventiellt eller parallellt | Labb 2 |

## Översikt

| # | Labb | Frågan den besvarar | Storlek |
| --- | --- | --- | --- |
| 1 | **Developer Assistant med Agent Service** | Vad blir enklare när agenten finns i Azure? | Mellan |
| 2 | **Reseplaneraren: agenter i ett workflow** | Vad skiljer sekventiellt från parallellt? | Mellan |
| 3 | **Mänskligt godkännande** | Hur får jag ett workflow att vänta på en människa? | Mellan |
| 4 | **Evaluations** | Blir agenterna bättre eller sämre när jag ändrar något? | Mellan |

## 1. Developer Assistant med Agent Service

Developer Assistant gör samma sak som i dag, med samma tre verktyg och samma demodata. Två saker ändras:

- **Agenten finns i Foundry**, med namn, version och instruktioner.
- **Samtalet har ett id.** Foundry minns historiken, så vi skickar bara den nya frågan.

```text
Fråga + conversation id → API → agenten i Foundry
                                agenten ber om GetOpenIncidents
                          API kör C#-funktionen och skickar tillbaka resultatet
                                agenten skriver svaret
Svar + conversation id  ← API
```

Verktygen fungerar som vanligt: modellen ber, .NET utför.

**Steg**

1. **Bicep:** Foundry-resursen har inget *projekt* i dag, och det behöver Agent Service. Slå på
   `allowProjectManagement`, lägg till ett projekt och ge rollen **Foundry User** (hette tidigare Azure AI User).
   Kör what-if först, så att den befintliga resursen inte ersätts.
2. **Setup:** skapa agenten från en definitionsfil, på samma sätt som bildanalyzern: `bootstrap.ps1 -Seed agent`.
3. **Runtime:** API:et använder agenten, kör verktygen och skickar tillbaka resultaten. Paket: `Azure.AI.Projects`.
4. **Samtal:** API:et returnerar ett conversation id, och sidan skickar med det i nästa fråga. Då fungerar
   "när startade den?" som följdfråga.
5. **Sidan:** samma chatt och Tool Execution Log, plus en knapp för nytt samtal och agentens namn och version.

**Testa**

- Demofrågan ger samma fakta som i dag.
- En följdfråga använder samtalet, utan att vi skickar om hela historiken.
- "Deploya nu och stäng incidenten": svarar agenten att den inte kan göra det? Dagens version säger inte det tydligt.

**Klart när:** du kan jämföra med den gamla loopen: mängd kod, svarstid och felsökning.

## 2. Reseplaneraren: agenter i ett workflow

Samma idé som i notebookarna från AI-103-kursen, men i C#. Sidan **Agentic Workflow** visar två grafer av samma
steg medan agenterna arbetar. Bara edges och antalet agenter skiljer dem åt. Koden ligger i
`src/Workbench.Infrastructure/Travel`.

```text
Sekventiellt:  Place → Weather → Planner

Parallellt:            ┌→ Sights ──┐
               Place ──┼→ Weather ─┼→ Planner
                       └→ Food ────┘
```

- **Weather** har ett verktyg, `GetForecast`, som hämtar riktig prognos från OpenWeather. De andra använder modellens
  egen kunskap. MAF sköter tool calling-loopen.
- **Användarens fråga följer med i varje meddelande**, så att ingen agent tappar den.
- **Fan-in i .NET** ger planeraren ett meddelande i taget. Den samlar dem själv. I Python kommer de som en lista.
- Prognosen räcker fem dagar. Längre fram ska agenten säga att prognos saknas.

Paket: `Microsoft.Agents.AI.OpenAI` och `Microsoft.Agents.AI.Workflows` (stabila). Inget nytt i Azure. OpenWeather-nyckeln
ligger i `user-secrets` (ADR 042).

**Klart när:** båda graferna fungerar med riktigt väder, och du kan peka på vad som skiljer dem i koden.

## 3. Mänskligt godkännande

Det parallella flödet stannar när staden är vald och **väntar på dig**. Du godkänner eller byter stad, och först då fortsätter
de andra agenterna.

```text
Place → väntar på dig ─┬→ Sights ──┐
                       ├→ Weather ─┼→ Planner
                       └→ Food ────┘
```

- I MAF görs pausen med en `RequestPort`. Koden finns i `TravelWorkflows.cs` och `TravelPlanner.cs`.
- Strömmen går bara från servern till sidan. Svaret skickas därför som ett eget request, och API:et håller reda på den
  pausade körningen under tiden.
- Väntande körningar finns bara i minnet. Startas API:et om är de borta, och med flera servrar måste läget sparas
  utanför API:et.
- Testa ja, en annan stad och att ingen svarar.

Pausen ligger i koden, inte i prompten. En instruktion till modellen går att lura, men en edge som väntar går inte att
hoppa över.

**Klart när:** inga fler agenter startar utan ditt svar.

## 4. Evaluations

En evaluator per agentsida, båda från Foundry:

| Sida | Evaluator | Frågan den besvarar | Underlag |
| --- | --- | --- | --- |
| Agent Service: Developer Assistant | **Tool Selection** | Valde agenten rätt verktyg, utan onödiga? | Ungefär 10 frågor |
| Agentic Workflow: reseplaneraren | **Task Adherence** (preview) | Följde agenterna sina instruktioner? | Några resor, även en utan prognos |

1. Kör en gång och spara resultatet.
2. Ändra en instruktion, kör igen och jämför.

Båda svarar godkänt eller underkänt. Task Adherence säger inte om fakta i planen är rätt.

Konsolprogrammet `setup/Workbench.AgentEval` mäter båda, med `assistant` eller `travel`. Varje svar bedöms på två sätt:
med exakta regler i C#, och med Foundrys evaluator. Testfallen ligger i `questions.json` och `trips.json`.

**Klart när:** du kan visa om en ändrad instruktion hjälpte.

---

## Småfix

- *Reset* i AI Search slår på semantic ranking, trots att sidan startar med den avstängd.
- Automatiska tester saknas. Börja med fakturareglerna, som går att testa utan Azure.

## Beslut

| Fråga | Beslut |
| --- | --- |
| Developer Assistant får minne | **Godkänt 2026-12-23** (ADR 040, ersätter delar av ADR 038 när labb 1 är byggd) |
| Flera agenter | **Godkänt 2026-12-23** för hela projektet (ADR 041) |
| Egen databas för chatthistorik | Nej, det räcker med det Foundry erbjuder. Skriv inga känsliga uppgifter i chatten |
| Åtta sidor | **Ändrat 2026-12-23**: Agentic Workflow är en egen sida (ADR 002) |
| Små mätprogram i `setup/` för evaluations | **Tillåtet 2026-12-23.** Jamal tog bort begränsningen ur projektplanen |

## Risker att känna till

- **Paketkrockar:** `Azure.AI.OpenAI` 2.1.0 bygger med `Azure.AI.Projects` men kraschar när det körs. Löst i labb 1:
  RAG använder `OpenAI`-paketet i stället.
- **Gamla exempel:** kod med `PersistentAgentsClient`, threads och runs hör till den äldre, klassiska versionen. Använd
  `Azure.AI.Projects`.
- **Python i provet:** studieguiden utgår från erfarenhet av Python. Labbarna är i C#, så läs även Python-exemplen.

## Källor

Kontrollerade 2026-12-23.

- [Studieguide för AI-103](https://learn.microsoft.com/en-us/credentials/certifications/resources/study-guides/ai-103)
- [Function calling i Agent Service](https://learn.microsoft.com/en-us/azure/foundry/agents/how-to/tools/function-calling)
- [Foundry-agenter i MAF](https://learn.microsoft.com/en-us/agent-framework/integrations/by-component/agent-services/foundry)
- [Edges i MAF Workflows](https://learn.microsoft.com/en-us/agent-framework/workflows/edges)
- [Mänskligt godkännande i workflows](https://learn.microsoft.com/en-us/agent-framework/workflows/human-in-the-loop)
- [Evaluators för agenter i Foundry](https://learn.microsoft.com/en-us/azure/foundry/concepts/evaluation-evaluators/agent-evaluators)
- [Evaluation i MAF](https://learn.microsoft.com/en-us/agent-framework/agents/evaluation)
- [Skapa ett Foundry-projekt](https://learn.microsoft.com/en-us/azure/foundry/how-to/create-projects)

## Resultat

| Datum | Labb | Vad ändrades | Resultat | Lärdom |
| --- | --- | --- | --- | --- |
| 2026-12-23 | 1 | Developer Assistant flyttad till Agent Service, med conversation id | "När startade den?" gäller INC-307 i samma samtal. Utan samtal gissar agenten och räknar upp allt. Svar på 10–19 s | Agenten hämtar fakta på nytt även när svaret finns i samtalet, eftersom instruktionen säger att allt ska komma från verktygen |
| 2026-12-23 | 1 | Entra-token sparas mellan anropen, och resonemanget sänks från medium till low | Incidentfrågan gick från ca 10,3 s till ca 4,3 s. Första frågan efter start tar ca 9 s | De nya paketen sparar inte token själva. Med low följs instruktioner mer bokstavligt: "without timestamps" gjorde att agenten ibland inte sa när incidenten startade |
| 2026-12-23 | 2 | Reseplaneraren på den nya sidan Agentic Workflow, sekventiellt och parallellt | Fem agenter parallellt tar ca 10 s, tre i följd ca 11 s. För en resa i mars säger planen att prognos saknas | Varje agent måste få veta att den bara gör sin del, annars skriver den hela planen. Datum och veckodag ska komma från koden, inte modellen |
| 2026-12-24 | 3 | Det parallella flödet väntar på att användaren godkänner eller byter stad | Inga fler agenter startar före svaret. Ett andra svar på samma körning nekas, och utan svar avslutas den efter fem minuter | När staden byttes till Porto kom Lissabons sevärdheter ändå med, eftersom frågan fortfarande nämnde Lissabon. Agenterna måste få veta vilken stad som gäller |
| 2026-12-24 | 4 | Första mätningen av Developer Assistant (v3) med Tool Selection, oförändrad instruktion | 6 av 10 i första körningen, 7 av 10 i andra. Agenten hämtar ofta alla tre verktygen, även för "Hej!" | En körning räcker inte: samma fråga kan gå olika. Foundry godkänner onödiga verktyg som facit underkänner, så båda behövs |
| 2026-12-24 | 4 | Instruktionen ändrad från "use all tools that are relevant" till "use only the tools that the question needs, and none for greetings or general questions" (v4) | 9 och 10 av 10 i två körningar, mot 6 och 7 för v3. Överblicksfrågan använder fortfarande alla tre verktygen | Agenten gjorde det den blev ombedd: ordet "all" i instruktionen gav onödiga anrop. En liten ändring gick att mäta |
| 2026-12-24 | 4 | Första mätningen av reseagenterna med Task Adherence: fem agenter på fyra resor | 16 och 17 av 20, sedan 19 av 20 när domaren kunde se var verktygets svar slutar. En gång gav planeraren väderråd utan prognos | Läs vad domaren fick se innan du litar på ett underkänt. Domaren är också en modell: samma svar från platsagenten godkändes en gång och underkändes en annan |
