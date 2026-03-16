# Dashboard UI

React + TypeScript (Vite) front end for the Learning Dashboard API.

## Setup

```bash
npm install
```

## Dev

```bash
npm run dev
```

Open http://localhost:5173. Ensure the backend is running (see root [README](../README.md)); the dev server proxies `/api` to `https://localhost:5001` by default. If your API uses another URL, set `VITE_API_URL` (e.g. `VITE_API_URL=https://localhost:7168`).

## Build

```bash
npm run build
```

## Usage

Enter a learner ID (e.g. `L1`, `L2`) and click **Load dashboard**. The UI shows profile, CMS banner/blocks, recent events, top 5 recommendations, and metadata (correlation ID, from cache, errors).
