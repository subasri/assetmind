
```markdown
# AssetMind

**AI-Powered Industrial Asset Intelligence Platform**

> Real-time monitoring · Anomaly detection · RAG-powered AI copilot — built for industrial operations teams managing large-scale asset fleets.

![License](https://img.shields.io/badge/license-MIT-blue.svg)
![Status](https://img.shields.io/badge/status-In%20Development-yellow.svg)

---

## Problem Statement

Industrial operations teams manage hundreds of assets — pumps, motors, compressors, turbines — each emitting continuous sensor data. The challenge is not data availability. It is intelligence: knowing which asset needs attention, why it behaved the way it did, and what to do next — without drowning in noise.

AssetMind is a full-stack platform that ingests streaming sensor data, detects anomalies in real time, surfaces historical trends at scale, and answers natural language questions about asset health using a grounded AI copilot.

---

## Live Demo

> Coming soon after Azure deployment

---

## Architecture

```
[ Simulator Background Service ]
           │  (sensor readings every second)
                      ▼
                      [ ASP.NET Core Web API ]
                          ├── REST endpoints (assets, readings, anomalies)
                              ├── SignalR Hub (real-time broadcast)
                                  └── Anomaly Detection (threshold + statistical)
                                             │
                                                 ┌──────┴──────┐
                                                     ▼             ▼
                                                     [ PostgreSQL ]   [ React Frontend ]
                                                       + pgvector      ├── Live dashboard (SignalR)
                                                           │             ├── Virtual table (TanStack)
                                                               ▼             ├── Asset detail + charts
                                                               [ Semantic Kernel / Azure OpenAI ]
                                                                   ├── Embedding pipeline (anomaly summaries → vectors)
                                                                       ├── Vector similarity search (pgvector)
                                                                           └── RAG query → streamed GPT-4o response
                                                                           ```

                                                                           ---

                                                                           ## Tech Stack

                                                                           | Layer | Technology | Why |
                                                                           |---|---|---|
                                                                           | Frontend | React 18, TypeScript, MUI | Component-rich, type-safe, enterprise UI |
                                                                           | Real-time | SignalR (@microsoft/signalr) | WebSocket with auto-reconnect, .NET native |
                                                                           | Table | TanStack Table v8 + Virtual | Handles millions of rows without crashing browser |
                                                                           | Charts | Recharts | Lightweight, composable time-series charts |
                                                                           | Backend | ASP.NET Core Web API | Production-grade, strongly typed |
                                                                           | ORM | EF Core + PostgreSQL | Familiar, migration-driven schema management |
                                                                           | AI Orchestration | Semantic Kernel (C#) | .NET-native, avoids Python dependency for core app |
                                                                           | LLM + Embeddings | Azure OpenAI (GPT-4o + ada-002) | Enterprise-grade, integrates with existing Azure skills |
                                                                           | Vector Store | pgvector (PostgreSQL extension) | No separate vector DB needed, single infrastructure |
                                                                           | Containerisation | Docker Compose | One-command local setup |

                                                                           ---

                                                                           ## Features

                                                                           ### MVP (v1.0)

                                                                           #### 1. Data Simulation Engine
                                                                           - 50–100 simulated industrial assets (Pump, Motor, Compressor, Turbine)
                                                                           - Each asset emits readings every second: temperature, vibration, pressure, RPM, oil level
                                                                           - Asset metadata: ID, name, type, location, zone, criticality (High / Medium / Low)
                                                                           - Configurable anomaly spike frequency
                                                                           - Runs as .NET `IHostedService` background process

                                                                           #### 2. Anomaly Detection
                                                                           - Threshold-based: temperature > 95°C → Warning, > 110°C → Critical
                                                                           - Statistical: value > 2 standard deviations from rolling average → flagged
                                                                           - `AnomalyEvents` table persisted separately
                                                                           - Anomalies trigger immediate SignalR push to connected clients

                                                                           #### 3. Real-Time Streaming Dashboard
                                                                           - SignalR connection from React to `AssetHub`
                                                                           - Live asset cards: current readings, status badge (Healthy / Warning / Critical)
                                                                           - Health summary bar: `🟢 62 Healthy · 🟡 11 Warning · 🔴 4 Critical · Total: 77`
                                                                           - Connection state indicator with auto-reconnect logic

                                                                           #### 4. High-Performance Historical Table
                                                                           - TanStack Table v8 with row virtualisation
                                                                           - Server-side pagination, sorting, filtering (by asset, date range, severity, metric)
                                                                           - Anomalous rows highlighted in red/amber
                                                                           - Row count: `Showing 1–50 of 2,847,391 records`
                                                                           - CSV export endpoint

                                                                           #### 5. Asset Detail View
                                                                           - Asset profile card (type, zone, criticality, installation date)
                                                                           - Recharts time-series: last 24h of each metric on separate line charts
                                                                           - Anomaly timeline: all events with timestamp, metric, value, severity badge
                                                                           - Calculated health score (100 minus weighted anomaly count)

                                                                           #### 6. AI Copilot — RAG Pipeline
                                                                           - Anomaly summaries embedded via Azure OpenAI `text-embedding-ada-002`
                                                                           - Vectors stored in pgvector alongside source text and metadata
                                                                           - User question → embedded → similarity search → top 5 context chunks retrieved
                                                                           - RAG prompt sent to GPT-4o with streaming enabled
                                                                           - Frontend renders tokens word-by-word as they arrive
                                                                           - Sources section below each answer shows which anomaly records were used

                                                                           #### 7. Dockerised Local Setup
                                                                           - `docker-compose.yml` with 4 services: PostgreSQL + pgvector, .NET API, React app, init runner
                                                                           - Init service runs EF Core migrations and seeds data on first start
                                                                           - Single command: `docker-compose up`

                                                                           ---

                                                                           ### Planned Enhancements (v2.0)

                                                                           - [ ] JWT authentication with role-based access (Admin / Operator)
                                                                           - [ ] Azure deployment with GitHub Actions CI/CD pipeline
                                                                           - [ ] Predictive health score using time-series regression
                                                                           - [ ] Proactive AI daily summary — scheduled overnight health report
                                                                           - [ ] Maintenance log — engineers log activities against assets
                                                                           - [ ] Alert configuration UI — custom thresholds per asset type
                                                                           - [ ] Asset comparison view — side-by-side sensor trends for 2–3 assets
                                                                           - [ ] Unit tests: xUnit (.NET) + Jest (React)
                                                                           - [ ] Dark mode

                                                                           ---

                                                                           ## Build Phases

                                                                           | Phase | Focus | Status |
                                                                           |---|---|---|
                                                                           | Phase 1 | Data models, simulator, anomaly detection, REST API | 🔄 In Progress |
                                                                           | Phase 2 | SignalR hub, React dashboard, live asset cards | ⏳ Pending |
                                                                           | Phase 3 | TanStack table, asset detail page, Recharts | ⏳ Pending |
                                                                           | Phase 4 | Semantic Kernel, RAG pipeline, AI copilot UI | ⏳ Pending |
                                                                           | Phase 5 | Docker Compose, README, architecture diagram, demo GIF | ⏳ Pending |

                                                                           ---

                                                                           ## Running Locally

                                                                           ```bash
                                                                           # Prerequisites: Docker Desktop installed

                                                                           git clone https://github.com/[your-username]/asset-mind
                                                                           cd asset-mind
                                                                           docker-compose up
                                                                           ```

                                                                           - React dashboard: `http://localhost:3000`
                                                                           - API + Swagger: `http://localhost:5000/swagger`
                                                                           - PostgreSQL: `localhost:5432`

                                                                           ---

                                                                           ## Environment Variables

                                                                           ```env
                                                                           # .env (not committed — copy from .env.example)
                                                                           AZURE_OPENAI_ENDPOINT=
                                                                           AZURE_OPENAI_KEY=
                                                                           AZURE_OPENAI_DEPLOYMENT_CHAT=gpt-4o
                                                                           AZURE_OPENAI_DEPLOYMENT_EMBEDDING=text-embedding-ada-002
                                                                           POSTGRES_CONNECTION_STRING=
                                                                           ```

                                                                           ---

                                                                           ## Project Structure

                                                                           ```
                                                                           asset-mind/
                                                                           ├── backend/
                                                                           │   ├── AssetMind.API/
                                                                           │   │   ├── Controllers/         # Assets, Readings, Anomalies, Copilot
                                                                           │   │   ├── Hubs/                # AssetHub (SignalR)
                                                                           │   │   ├── Services/
                                                                           │   │   │   ├── SimulatorService.cs
                                                                           │   │   │   ├── AnomalyDetectionService.cs
                                                                           │   │   │   └── EmbeddingService.cs
                                                                           │   │   ├── Models/              # Asset, SensorReading, AnomalyEvent
                                                                           │   │   └── Data/                # EF Core DbContext, migrations
                                                                           ├── frontend/
                                                                           │   ├── src/
                                                                           │   │   ├── components/
                                                                           │   │   │   ├── AssetCard/
                                                                           │   │   │   ├── HealthSummaryBar/
                                                                           │   │   │   ├── AssetTable/
                                                                           │   │   │   ├── AssetDetail/
                                                                           │   │   │   └── AICopilot/
                                                                           │   │   ├── hooks/
                                                                           │   │   │   └── useSignalR.ts
                                                                           │   │   └── pages/
                                                                           │   │       ├── Dashboard.tsx
                                                                           │   │       └── AssetDetail.tsx
                                                                           ├── docker-compose.yml
                                                                           ├── .env.example
                                                                           └── README.md
                                                                           ```

                                                                           ---

                                                                           ## About

                                                                           Built as a portfolio project to demonstrate full-stack AI engineering capability in the industrial domain — combining 9+ years of asset performance management experience with modern AI integration patterns.

                                                                           Stack mirrors real-world industrial AI platforms (Siemens, Aveva, Honeywell) in both domain and architecture.

                                                                           ---

                                                                           *Built by Srividhya Seshadri — [LinkedIn](https://linkedin.com/in/srividhya-seshadri)*
                                                                           ```