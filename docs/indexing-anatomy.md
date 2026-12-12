# Azure AI Search: The Anatomy of Indexing

A technical walk-through of how **data sources, indexers, skillsets, skills, the enrichment tree, indexes, vector search profiles and vectorizers** work together. It is general study material. The examples use reviews and PDFs, but the principles apply to any content.

> Facts about the Document Layout skill and index field defaults were checked against Microsoft Learn (pages updated November 2026). Preview features change between API versions, so verify details on the current reference pages before relying on them.

## Contents

1. Two separate flows
2. What is a document?
3. What does `/document` mean?
4. What are `dimensions`?
5. Data source
6. Index
7. Skillset and skills
8. Indexer
9. Index-time embedding skill vs query-time vectorizer
10. Indexing PDFs: one file, many search documents
11. End-to-end examples
12. What happens at query time
13. Do you need all the components?
14. Common pitfalls
15. References

---

## 1. Two separate flows

**Indexing (preparation, runs ahead of time):**

```text
Source data in Blob Storage
        ↓
Data source definition (where is the data, how do I get access)
        ↓
Indexer reads the data
        ↓
1. Document cracking        (open the file, parse it into documents)
2. Field mappings           (source fields → index fields)
3. Skillset execution       (skills enrich the document)
4. Output field mappings    (enriched values → index fields)
        ↓
Search index (text, metadata, vectors)
```

**Querying (runtime):**

```text
User question
    ├── Text / BM25 ───────────────────┐
    └── Query-time vectorizer          │
              ↓                        │
         Query embedding               │
              ↓                        │
         Vector retrieval ─────────────┤
                                       ↓
                           Optional hybrid fusion (RRF)
                                       ↓
                           Optional semantic reranking
                                       ↓
                                 Search results
```

The indexer and skillset run during **indexing**, not for every query. A query-time vectorizer belongs to **querying**.

Chunked content (PDFs) uses **index projections** instead of step 4. See sections 7 and 10.

## 2. What is a document?

A **search document** is one record in the index, with a unique key field and other indexed fields. It is **not necessarily a physical file**.

If a blob contains a JSON array:

```json
[
  { "id": "r-001", "review": "Great coffee but loud music." },
  { "id": "r-002", "review": "Quiet seating and reliable Wi-Fi." }
]
```

...and the indexer has `parsingMode: "jsonArray"`, **each array element becomes a separate document**. Two reviews in one blob file become two search documents.

| `parsingMode` | One blob becomes                        |
| ------------- | --------------------------------------- |
| default       | one document per file                   |
| `json`        | one document (one JSON object per blob) |
| `jsonArray`   | one document per array element          |
| `jsonLines`   | one document per line                   |

A PDF is a different case: one file can be cracked, split into chunks, and each chunk indexed as its own search document (section 10).

### The document key

Every document needs a unique key (the one `key: true` field). Keys must be strings made of safe characters and **may not start with an underscore**. If your source IDs break these rules (some generated IDs start with `_` or `-`), map the key through the `base64Encode` function in a field mapping:

```json
"fieldMappings": [
  { "sourceFieldName": "id", "targetFieldName": "id",
    "mappingFunction": { "name": "base64Encode" } }
]
```

One invalid key makes that document fail. Whether the whole run fails depends on `maxFailedItems` (section 8).

## 3. What does `/document` mean?

`/document` is the **root node of the indexer's temporary enrichment tree** for the document currently being processed. It is a _path inside the processing structure_, not a folder, a URL, or a collection of all your reviews.

While review `r-001` is processed, the tree starts like this:

```text
/document
  id = "r-001"
  review = "Great coffee but loud music."
  rating = 3
```

A skill with this definition:

```json
{
  "context": "/document",
  "inputs": [{ "name": "text", "source": "/document/review" }]
}
```

...runs **once for the current document** and reads the text from its `review` field. When the next review is processed, a different logical `/document` holds that review's values.

After two skills the tree might look like this:

```text
/document
  id = "r-001"
  review = "Great coffee but loud music."
  rating = 3
  sentiment = "mixed"
  content_vector = [0.12, -0.07, ...]
```

If a document contains a collection (for example chunks), a skill can use a context like `/document/text_sections/*`. The `*` means **run once per element**.

```text
/document
  text_sections
    [0]  content = "...", locationMetadata/pageNumber = 1
    [1]  content = "...", locationMetadata/pageNumber = 1
    [2]  content = "...", locationMetadata/pageNumber = 2
```

**Important:** a skill output is first stored in this temporary tree. It reaches the permanent index only through an **output field mapping**, or an **index projection** for chunked content. A skill can run perfectly and its result still never appears in the index.

## 4. What are `dimensions`?

An embedding is a list of numbers representing content in a **vector space**.

```text
Text: "Quiet café with good Wi-Fi"
       ↓ embedding model
[0.021, -0.117, 0.044, ..., 0.209]   ← 1,536 numbers
```

A model that returns 1,536 numbers gives vectors with **1,536 dimensions**.

### What do the dimensions mean?

It is **not** the case that dimension 1 is noise level, dimension 2 is coffee and dimension 3 is Wi-Fi. Each dimension is a learned coordinate. **The meaning lies in the pattern across the whole vector.** Texts with similar meaning end up close to each other.

### Why must dimensions match?

The index field fixes the length:

```json
{
  "name": "content_vector",
  "type": "Collection(Edm.Single)",
  "searchable": true,
  "dimensions": 1536,
  "vectorSearchProfile": "my-profile"
}
```

Every stored vector must have exactly 1,536 values, and the query embedding must have the same length to be compared with them.

Matching length is not enough. **Document and query embeddings must come from the same model and configuration**, otherwise the distances carry no useful meaning.

### Are more dimensions always better?

No. More dimensions can capture more, but cost more storage and search time. Quality depends on the model, the data and the use case. Some models (for example `text-embedding-3-*`) let you request fewer dimensions than their maximum.

Raw float32 size, before index overhead and compression:

```text
1,536 dimensions × 4 bytes ≈ 6 KiB per vector
10,000 vectors ≈ 58.6 MiB
```

The HNSW graph and other index structures add to this. Quantization can shrink storage, but the field still has a fixed logical dimension count.

## 5. Data source

A **data source** tells the search service where the data lives and how to authenticate.

```json
{
  "name": "reviews-datasource",
  "type": "azureblob",
  "credentials": {
    "connectionString": "ResourceId=/subscriptions/.../storageAccounts/<account>;"
  },
  "container": { "name": "reviews" }
}
```

| Property      | Purpose                                                                                             |
| ------------- | --------------------------------------------------------------------------------------------------- |
| `name`        | Name the indexer refers to                                                                          |
| `type`        | Kind of source, for example `azureblob`                                                             |
| `credentials` | How to connect. `ResourceId=...;` contains no key: the search service uses its **managed identity** |
| `container`   | Which container to read (optionally `query` for a folder prefix)                                    |

With a `ResourceId` connection string, the search service's identity needs a data role on the storage account (for example **Storage Blob Data Reader**). Without the role, the indexer fails with an authorization error.

Blob indexers have built-in change detection based on each blob's last-modified time, so unchanged blobs are skipped on later runs.

## 6. Index

The index defines **which fields exist and what you can do with them**, and stores the search documents and the search structures built from them.

An index definition has these top-level parts:

```jsonc
{
  "name": "reviews-index",
  "fields": [ ... ],         // columns and what each one allows
  "vectorSearch": { ... },   // how vectors are stored, searched and created
  "semantic": { ... },       // which fields the semantic reranker reads
  "analyzers": [ ... ],      // optional: custom text analysis
  "scoringProfiles": [ ... ],// optional: boost by field or freshness
  "similarity": { ... }      // optional: BM25 (default) or classic
}
```

### Fields

```json
{
  "name": "reviews-index",
  "fields": [
    { "name": "id", "type": "Edm.String", "key": true },
    { "name": "businessName", "type": "Edm.String", "searchable": true },
    { "name": "review", "type": "Edm.String", "searchable": true },
    {
      "name": "city",
      "type": "Edm.String",
      "searchable": false,
      "filterable": true,
      "facetable": true
    },
    {
      "name": "rating",
      "type": "Edm.Int32",
      "filterable": true,
      "sortable": true,
      "facetable": true
    },
    {
      "name": "categories",
      "type": "Collection(Edm.String)",
      "searchable": true,
      "filterable": true,
      "facetable": true
    },
    {
      "name": "content_vector",
      "type": "Collection(Edm.Single)",
      "searchable": true,
      "dimensions": 1536,
      "vectorSearchProfile": "reviews-profile"
    }
  ]
}
```

| Property              | Meaning                                                                                                                     |
| --------------------- | --------------------------------------------------------------------------------------------------------------------------- |
| `name`                | Field name                                                                                                                  |
| `type`                | `Edm.String`, `Edm.Int32`, `Edm.Boolean`, `Collection(Edm.String)` (a list), `Collection(Edm.Single)` (a vector) and others |
| `key`                 | The unique document key. Exactly one string field                                                                           |
| `searchable`          | Full-text search on text fields. On vector fields: vector search                                                            |
| `filterable`          | Usable in exact OData filters (`city eq 'Rome'`)                                                                            |
| `sortable`            | Usable in `$orderby`                                                                                                        |
| `facetable`           | Usable to group and count values                                                                                            |
| `retrievable`         | May be returned in results                                                                                                  |
| `stored`              | Vector fields only: keep a copy of the vector for retrieval. Set at creation, cannot change                                 |
| `analyzer`            | How text is split into terms (`keyword` keeps the whole value as one term)                                                  |
| `dimensions`          | Vector length                                                                                                               |
| `vectorSearchProfile` | Which vector configuration this field uses                                                                                  |

### Omitted attributes are not "false"

In the REST API an attribute you leave out usually gets a **default of true**, so a field is as capable as possible unless you switch things off. Per the Create Index reference:

| Attribute     | Default when omitted                                                                     |
| ------------- | ---------------------------------------------------------------------------------------- |
| `key`         | false                                                                                    |
| `retrievable` | true for simple fields, **false for vector fields**                                      |
| `searchable`  | true for `Edm.String` and `Collection(Edm.String)`; must be false for other simple types |
| `filterable`  | true for simple fields                                                                   |
| `sortable`    | true for single-valued simple fields, false for collections                              |
| `facetable`   | true for simple fields (except `Edm.GeographyPoint`)                                     |

Consequences:

- In the example above, `businessName` is also filterable, sortable and facetable, because those were omitted. Each extra capability costs storage and indexing time.
- To switch something off, say so explicitly (`"searchable": false`).
- A vector field is **not returned in results by default**, which is usually what you want: vectors are large and rarely useful to a client.

### Changing a field later

You can add new fields to an existing index, but you cannot change or remove existing field definitions. A schema change means **dropping and rebuilding the index**, then re-running the indexer. (Plan for that cost: re-embedding everything is the expensive part.)

### Vector configuration

```json
{
  "vectorSearch": {
    "algorithms": [{ "name": "reviews-hnsw", "kind": "hnsw" }],
    "vectorizers": [
      {
        "name": "reviews-vectorizer",
        "kind": "azureOpenAI",
        "azureOpenAIParameters": {
          "resourceUri": "https://example.openai.azure.com",
          "deploymentId": "text-embedding-3-small",
          "modelName": "text-embedding-3-small"
        }
      }
    ],
    "profiles": [
      {
        "name": "reviews-profile",
        "algorithm": "reviews-hnsw",
        "vectorizer": "reviews-vectorizer"
      }
    ]
  }
}
```

The chain is: **field → profile → (algorithm + vectorizer)**.

```text
content_vector field
  └─ vectorSearchProfile: reviews-profile
       ├─ algorithm:  reviews-hnsw       how nearest vectors are found
       └─ vectorizer: reviews-vectorizer how a query becomes a vector
```

- **Algorithm:** `hnsw` (approximate nearest neighbour search over a graph) or `exhaustiveKnn` (compare against everything: exact but slow).
- **HNSW parameters** go in `hnswParameters`: `m` (default 4), `efConstruction` (default 400), `efSearch` (default 500) and `metric` (for example `cosine`; it should match the metric the embedding model was trained for).
- **Vectorizer:** turns the query text into an embedding at query time. `kind: azureOpenAI` with `resourceUri`, `deploymentId` and `modelName`. Without an `apiKey`, the search service's managed identity is used and needs an OpenAI-user role on the model resource.
- **Compression** (scalar or binary quantization) is a separate optional setting, not part of HNSW itself.

### Semantic configuration

The semantic ranker needs to know which fields to read:

```json
{
  "semantic": {
    "configurations": [
      {
        "name": "reviews-semantic",
        "prioritizedFields": {
          "titleField": { "fieldName": "businessName" },
          "prioritizedContentFields": [{ "fieldName": "review" }],
          "prioritizedKeywordsFields": [{ "fieldName": "categories" }]
        }
      }
    ]
  }
}
```

| Property                    | Meaning                                                    |
| --------------------------- | ---------------------------------------------------------- |
| `titleField`                | A short heading for the document                           |
| `prioritizedContentFields`  | The main text the ranker reads (first fields get priority) |
| `prioritizedKeywordsFields` | Tags or keywords that add context                          |

The configuration does nothing until a query asks for it by name (section 12).

## 7. Skillset and skills

A **skillset** is a named collection of **skills**. It runs inside the indexer after documents have been read and parsed.

Common skills:

| Skill                                  | Purpose                                                                          |
| -------------------------------------- | -------------------------------------------------------------------------------- |
| `Text.V3.SentimentSkill`               | Sentiment label of a text (positive, neutral, negative, mixed)                   |
| `Text.AzureOpenAIEmbeddingSkill`       | Embedding for a text                                                             |
| `Text.SplitSkill`                      | Split long text into smaller pages or chunks                                     |
| `Vision.OcrSkill`                      | Read text from images                                                            |
| `Util.DocumentIntelligenceLayoutSkill` | Read a PDF or Office file and return structured text (section 10)                |
| `Util.ShaperSkill`                     | Reshape existing nodes into a new structure (it does not create new information) |
| Custom Web API skill                   | Call your own code                                                               |

### The shape of every skill

```json
{
  "@odata.type": "#Microsoft.Skills.Text.AzureOpenAIEmbeddingSkill",
  "name": "embedding",
  "context": "/document",
  "resourceUri": "https://example.openai.azure.com",
  "deploymentId": "text-embedding-3-small",
  "modelName": "text-embedding-3-small",
  "dimensions": 1536,
  "inputs": [{ "name": "text", "source": "/document/review" }],
  "outputs": [{ "name": "embedding", "targetName": "content_vector" }]
}
```

| Property               | Purpose                                                                                                      |
| ---------------------- | ------------------------------------------------------------------------------------------------------------ |
| `@odata.type`          | Which skill this is                                                                                          |
| `name`                 | Name of this skill instance                                                                                  |
| `context`              | Where in the tree the skill runs, and how many times (`/document` once; `/document/chunks/*` once per chunk) |
| `inputs[].name`        | The input name the skill expects                                                                             |
| `inputs[].source`      | Path in the enrichment tree that supplies the value                                                          |
| `outputs[].name`       | The output name the skill produces                                                                           |
| `outputs[].targetName` | The node name the output gets in the tree                                                                    |

`context`, `source` and `targetName` are all just **addresses in the tree**. Skills can chain: one skill's `targetName` becomes another's `source`.

### Per-skill settings (examples)

- **Sentiment:** `defaultLanguageCode`, `includeOpinionMining`.
- **Embedding:** `resourceUri`, `deploymentId`, `modelName`, `dimensions`.
- **Layout:** `outputMode`, `outputFormat`, `markdownHeaderDepth`, `extractionOptions`, `chunkingProperties` (section 10).

### Authentication for skills

- **Built-in skills** (sentiment, layout and others) are billed through an Azure AI services resource. Attach it at the skillset level:

  ```json
  "cognitiveServices": {
    "@odata.type": "#Microsoft.Azure.Search.AIServicesByIdentity",
    "subdomainUrl": "https://example.services.ai.azure.com"
  }
  ```

  `AIServicesByIdentity` uses the search service's managed identity, which needs the right role on that resource. Without any attached resource you only get a small free allowance.

- **The embedding skill** calls the model itself through `resourceUri`. With no `apiKey` it uses the search service's managed identity, which needs an OpenAI-user role on that resource.

### Index projections: one document, many rows

Output field mappings write **one document to one index row**. When one source document should become **many rows** (PDF chunks), use `indexProjections`:

```json
"indexProjections": {
  "selectors": [
    {
      "targetIndexName": "docs-index",
      "parentKeyFieldName": "parent_id",
      "sourceContext": "/document/text_sections/*",
      "mappings": [
        { "name": "chunk", "source": "/document/text_sections/*/content" },
        { "name": "text_vector", "source": "/document/text_sections/*/text_vector" },
        { "name": "title", "source": "/document/metadata_storage_name" }
      ]
    }
  ],
  "parameters": { "projectionMode": "skipIndexingParentDocuments" }
}
```

| Property             | Meaning                                                                                                                                            |
| -------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------- |
| `targetIndexName`    | Index that receives the rows                                                                                                                       |
| `parentKeyFieldName` | Index field that stores the **parent document's key**, so you can tell which file a chunk came from                                                |
| `sourceContext`      | The tree path that yields **one row per element** (note the `*`)                                                                                   |
| `mappings`           | Which tree values fill which index fields                                                                                                          |
| `projectionMode`     | `skipIndexingParentDocuments`: only chunks are indexed, the parent file gets no row. `includeIndexingParentDocuments`: parent rows are indexed too |

The chunk's own key is generated by the service. That key field is typically defined with the `keyword` analyzer.

## 8. Indexer

An **indexer** ties together a data source, a target index and optionally a skillset. It reads, parses, enriches and writes.

```json
{
  "name": "reviews-indexer",
  "dataSourceName": "reviews-datasource",
  "targetIndexName": "reviews-index",
  "skillsetName": "reviews-skillset",
  "parameters": {
    "maxFailedItems": 0,
    "configuration": {
      "parsingMode": "jsonArray",
      "dataToExtract": "contentAndMetadata"
    }
  },
  "fieldMappings": [
    {
      "sourceFieldName": "id",
      "targetFieldName": "id",
      "mappingFunction": { "name": "base64Encode" }
    }
  ],
  "outputFieldMappings": [
    {
      "sourceFieldName": "/document/sentiment",
      "targetFieldName": "sentiment"
    },
    {
      "sourceFieldName": "/document/content_vector",
      "targetFieldName": "content_vector"
    }
  ]
}
```

| Property                                               | Purpose                                                                                                                |
| ------------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------- |
| `name`                                                 | Indexer name                                                                                                           |
| `dataSourceName`, `targetIndexName`, `skillsetName`    | What it connects                                                                                                       |
| `parameters.configuration.parsingMode`                 | How file content is parsed (`jsonArray`, `json`, `jsonLines`, default)                                                 |
| `parameters.configuration.dataToExtract`               | `contentAndMetadata` extracts file content plus metadata such as `metadata_storage_name`                               |
| `parameters.configuration.allowSkillsetToReadFileData` | `true` creates `/document/file_data` (the raw file) for skills that need it, such as the Layout skill. Azure Blob only |
| `fieldMappings`                                        | Source fields → index fields (step 2). Same-named fields map implicitly                                                |
| `outputFieldMappings`                                  | Enrichment-tree nodes → index fields (step 4)                                                                          |
| `parameters.maxFailedItems`                            | How many failed documents a run tolerates. **Default 0**                                                               |
| `parameters.batchSize`                                 | Documents per batch (source-dependent default)                                                                         |
| `schedule`                                             | Optional recurring run                                                                                                 |

### Field mappings vs output field mappings

```text
raw JSON: review ──────────────────→ index.review
             field mapping (often implicit, happens BEFORE skills)

embedding skill → /document/content_vector → index.content_vector
                   output field mapping (happens AFTER skills)
```

### Failures

With `maxFailedItems: 0`, one failing document (for example an invalid key) makes the whole run report a failure state, and a retry fails on the same document again. Set a higher value (or `-1` for no limit) only when you accept missing documents, and always read the execution result for item-level errors.

### Operating an indexer

| Action     | What it does                                                        |
| ---------- | ------------------------------------------------------------------- |
| **Run**    | Process new or changed documents                                    |
| **Reset**  | Forget progress so the next run reprocesses **everything**          |
| **Status** | Last result, items processed and failed, error and warning messages |

After you change a skillset, reset the indexer so existing documents are enriched again. Changing the data source's blobs alone does not need a reset, because change detection picks up modified blobs. A freshly created indexer starts running by itself, so an explicit run right afterwards may return "already running".

## 9. Index-time embedding skill vs query-time vectorizer

|                   | Embedding skill            | Vectorizer                 |
| ----------------- | -------------------------- | -------------------------- |
| When does it run? | During indexing            | During querying            |
| Input             | The document's text        | The query text             |
| Produces          | Document embeddings        | A query embedding          |
| Defined in        | Skillset                   | The index's `vectorSearch` |
| Triggered by      | The indexer                | A text-based vector query  |
| Storage           | Mapped into an index field | Normally not stored        |

It is the same transformation in **two phases**. Both must use the same compatible model and dimensions.

## 10. Indexing PDFs: one file, many search documents

A PDF cannot be indexed as one row: it is too long for an embedding model and too coarse for retrieval. The usual pipeline:

```text
PDF blob
  → Layout skill        (read the file, return structured pieces)
  → [Split skill]       (optional, to control size further)
  → Embedding skill     (one vector per piece, context ends in /*)
  → Index projection    (one index row per piece)
```

### The Document Intelligence Layout skill

`#Microsoft.Skills.Util.DocumentIntelligenceLayoutSkill` sends the file to Azure Document Intelligence and returns its content in a structured form. It needs the raw file, so the indexer must set `allowSkillsetToReadFileData: true` and the skill takes `/document/file_data` as input.

Its main properties:

| Property              | Values                                                                                            | Notes                                                   |
| --------------------- | ------------------------------------------------------------------------------------------------- | ------------------------------------------------------- |
| `outputMode`          | `oneToMany`                                                                                       | The only allowed value: the skill produces a collection |
| `outputFormat`        | `markdown` (default) or `text`                                                                    | The key decision, covered below                         |
| `markdownHeaderDepth` | `h1` to `h6` (default `h6`)                                                                       | **Markdown only**: how deep headings split sections     |
| `chunkingProperties`  | `unit: characters`, `maximumLength` (300–50,000), `overlapLength` (less than half of the maximum) | **Text only**                                           |
| `extractionOptions`   | `["images"]`, `["locationMetadata"]` or both                                                      | Extra content to extract                                |

### Markdown output vs text output

```json
// Markdown
{
  "@odata.type": "#Microsoft.Skills.Util.DocumentIntelligenceLayoutSkill",
  "name": "layout",
  "context": "/document",
  "outputMode": "oneToMany",
  "outputFormat": "markdown",
  "markdownHeaderDepth": "h3",
  "inputs": [{ "name": "file_data", "source": "/document/file_data" }],
  "outputs": [
    { "name": "markdown_document", "targetName": "markdown_document" }
  ]
}
```

```json
// Text
{
  "@odata.type": "#Microsoft.Skills.Util.DocumentIntelligenceLayoutSkill",
  "name": "layout",
  "context": "/document",
  "outputMode": "oneToMany",
  "outputFormat": "text",
  "extractionOptions": ["locationMetadata"],
  "chunkingProperties": {
    "unit": "characters",
    "maximumLength": 2000,
    "overlapLength": 200
  },
  "inputs": [{ "name": "file_data", "source": "/document/file_data" }],
  "outputs": [{ "name": "text_sections", "targetName": "text_sections" }]
}
```

What each mode produces:

```text
markdown mode                          text mode
/document                              /document
  markdown_document                      text_sections
    [0]                                    [0]
      content (markdown text)                id
      sections { h1, h2, h3 }                content (plain text)
      ordinal_position                       locationMetadata
    [1] ...                                    pageNumber
                                               ordinalPosition
                                               boundingPolygons
                                             sections (empty)
                                           [1] ...
```

|                    | Markdown mode                                                           | Text mode                                                                     |
| ------------------ | ----------------------------------------------------------------------- | ----------------------------------------------------------------------------- |
| Output node        | `markdown_document`                                                     | `text_sections`                                                               |
| Chunk boundaries   | By **headings**, down to `markdownHeaderDepth`                          | By **page**, then by a character window (`maximumLength` and `overlapLength`) |
| Chunk size         | Variable: follows the document structure, a section can be tiny or huge | Controlled by `chunkingProperties`                                            |
| Overlap            | None built in                                                           | Configurable                                                                  |
| Heading context    | `sections` holds the heading hierarchy (`h1`, `h2`, ...)                | `sections` is empty                                                           |
| Page number        | Not shown in the documented markdown output                             | `locationMetadata.pageNumber` (plus `ordinalPosition` and `boundingPolygons`) |
| Content formatting | Markdown syntax (headings and structure are kept in the text)           | Plain text, with section headers included in the text                         |
| Default            | Yes                                                                     | No                                                                            |

Two details worth understanding:

- **Why page numbers work in text mode:** text chunks are bounded by page (one page's text, then further split if needed), so a chunk never spans two pages and its `pageNumber` is exact.
- **Why markdown mode has no size control:** `chunkingProperties` applies only to text. If markdown sections can be very large, add a `SplitSkill` afterwards, because embedding models have an input limit (for `text-embedding-3-small`, 8,191 tokens).

How the two modes change the rest of the pipeline. The embedding skill's `context` and the projection's `sourceContext` follow the output node:

```json
// Text mode: keeps the page number
"sourceContext": "/document/text_sections/*",
"mappings": [
  { "name": "chunk", "source": "/document/text_sections/*/content" },
  { "name": "page", "source": "/document/text_sections/*/locationMetadata/pageNumber" },
  { "name": "text_vector", "source": "/document/text_sections/*/text_vector" },
  { "name": "title", "source": "/document/metadata_storage_name" }
]
```

```json
// Markdown mode: keeps the heading hierarchy (illustrative paths)
"sourceContext": "/document/markdown_document/*",
"mappings": [
  { "name": "chunk", "source": "/document/markdown_document/*/content" },
  { "name": "section", "source": "/document/markdown_document/*/sections/h1" },
  { "name": "text_vector", "source": "/document/markdown_document/*/text_vector" },
  { "name": "title", "source": "/document/metadata_storage_name" }
]
```

### Which one should you choose?

| If you care most about...                                    | Choose   |
| ------------------------------------------------------------ | -------- |
| Citations with **page numbers**                              | Text     |
| Predictable chunk sizes and overlap                          | Text     |
| Chunks that follow headings and sections                     | Markdown |
| Heading hierarchy as metadata (filter or display by chapter) | Markdown |
| Structure such as lists and tables staying in the text       | Markdown |

A worked example. A question-answering app over annual reports must show "source: report.pdf, page 43". That needs a reliable page number per chunk, so **text mode** wins, with controlled chunk size as a bonus. The price: a chunk begins wherever the page text begins, often with a running page header, so a snippet taken from the start of a chunk can look like noise. Cheap fixes: show the semantic ranker's **caption** (the most relevant passage) instead of the chunk start, or clean headers and footers before indexing.

The skill's page notes that `sections` is only filled when you use markdown output. Getting both page numbers **and** headings would mean running two Layout skills and aligning their different chunkings yourself. The Shaper skill does not help: it reshapes nodes that already exist, but cannot invent a page number for a markdown section.

The skill's page says little about how tables and lists are represented in either format, so test with your own documents if tables matter.

### Limits and costs to know (from the skill's page, November 2026)

- Supported inputs include PDF, images (JPEG, PNG, BMP, TIFF), DOCX, XLSX, PPTX and HTML.
- PDF and TIFF: up to 2,000 pages (2 pages on the Document Intelligence free tier). File size up to 500 MB on S0 (4 MB on F0).
- Password-protected PDFs must be unlocked first.
- A document needing more than five minutes of layout processing times out (and is still charged).
- Beyond 20 documents per indexer per day you must attach a billable AI services resource to the skillset, and the standard Document Intelligence price applies.
- The skill calls Document Intelligence 4.0 (2024-11-30).

## 11. End-to-end examples

### JSON reviews (one blob, many documents)

1. A blob contains a JSON array with 5,000 reviews.
2. The data source points to the container.
3. The indexer uses `jsonArray`, so it creates 5,000 logical documents.
4. For each document the skillset runs sentiment and embedding.
5. The enrichment tree gains `/document/sentiment` and `/document/content_vector`.
6. Output field mappings write them to the index fields `sentiment` and `content_vector`.
7. Azure AI Search builds its text and vector index structures.

### PDF (one blob, many chunks)

1. A blob contains a 200-page report.
2. The indexer sets `allowSkillsetToReadFileData`, which creates `/document/file_data`.
3. The Layout skill returns `text_sections` (or `markdown_document`).
4. The embedding skill runs once per section (`context: /document/text_sections/*`).
5. The index projection writes one index row per section, each with `parent_id` pointing to the file.
6. The parent file itself gets no row (`skipIndexingParentDocuments`).

**Key insight:** indexing prepares the documents; querying uses the already prepared index.

## 12. What happens at query time

```text
question
  ├─ BM25 text search over searchable text fields   → ranked list A
  └─ vectorizer → embedding → nearest-neighbour search → ranked list B
        ↓
  Reciprocal Rank Fusion (RRF)  merges A and B using RANKS, not raw scores
        ↓
  Semantic reranker (optional)  re-sorts the top candidates with a language model
```

- **BM25** matches words. It misses documents that express the idea in other words.
- **Vector search** matches meaning, so the same idea in different words (or even a different language) can still match. It matches the **topic, not the polarity**: "no smoking inside" is close to "smoking inside" in vector space.
- **Hybrid** runs both and fuses them with RRF. Raw scores from the two legs are not comparable, which is why fusion uses ranks.
- **Semantic ranker** re-scores the top results against the query using the fields from the semantic configuration. It returns a reranker score (on a 0–4 scale), and can return **captions** (the most relevant passage of each result). It needs a text query to work with.
- **Filters** (`filterable` fields) narrow the candidate set. Use them for facts the ranker cannot judge, such as city, rating or category.

A query asks for these features by name, for example the semantic configuration `reviews-semantic`, and for a vector query it names the vector field, whose profile supplies the vectorizer.

## 13. Do you need all the components?

No. The data source, indexer and skillset are required for this **pull / integrated vectorization** pipeline, but not for every solution. Your own code can create embeddings and **push finished documents** straight into an index. Then no indexer or skillset is involved.

|                                        | Pull (indexer)                              | Push (your code)                                 |
| -------------------------------------- | ------------------------------------------- | ------------------------------------------------ |
| Who reads and parses the source        | The indexer                                 | Your code                                        |
| Who enriches (chunk, embed, sentiment) | The skillset                                | Your code                                        |
| Strength                               | Change tracking, built-in skills, less code | Full control, any source, near real-time updates |

## 14. Common pitfalls

- **A skill ran but the field is empty:** the output was never mapped. Check the output field mapping or projection and the exact `targetName`.
- **One bad document makes the run fail:** `maxFailedItems` defaults to 0. Read the item-level errors in the indexer status.
- **Invalid document keys:** keys cannot start with an underscore. Use `base64Encode`.
- **Changed the skillset but nothing happened:** reset the indexer.
- **Needed a different field definition:** existing fields cannot change. Rebuild the index.
- **Vector results look random:** the document and query embeddings use different models, or different dimensions.
- **Wrong chunk context:** the embedding skill's `context` must end in `/*` when it should run per chunk, and the projection's `sourceContext` must match.
- **Semantic ranking changes nothing:** the semantic configuration exists but the query did not request it, or the query had no text.
- **Preview features:** several skills and options need a specific API version. A "not supported" error often means the `api-version` is too old.

## 15. References

- [Indexer overview](https://learn.microsoft.com/en-us/azure/search/search-indexer-overview)
- [Create an indexer](https://learn.microsoft.com/en-us/azure/search/search-how-to-create-indexers)
- [Create a skillset](https://learn.microsoft.com/en-us/azure/search/cognitive-search-defining-skillset)
- [Skillset concepts and the enrichment tree](https://learn.microsoft.com/en-us/azure/search/cognitive-search-working-with-skillsets)
- [Skill context and `/document` paths](https://learn.microsoft.com/en-us/azure/search/cognitive-search-skill-annotation-language)
- [Field mappings](https://learn.microsoft.com/en-us/azure/search/search-indexer-field-mappings)
- [Output field mappings](https://learn.microsoft.com/en-us/azure/search/cognitive-search-output-field-mapping)
- [Document Intelligence Layout skill](https://learn.microsoft.com/en-us/azure/search/cognitive-search-skill-document-intelligence-layout)
- [Create Index (REST)](https://learn.microsoft.com/en-us/rest/api/searchservice/indexes/create)
- [Create a vector index](https://learn.microsoft.com/en-us/azure/search/vector-search-how-to-create-index)
- [Integrated vectorization](https://learn.microsoft.com/en-us/azure/search/vector-search-integrated-vectorization)
- [Azure OpenAI vectorizer](https://learn.microsoft.com/en-us/azure/search/vector-search-vectorizer-azure-open-ai)
