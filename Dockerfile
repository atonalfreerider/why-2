# syntax=docker/dockerfile:1.7
# Lightweight, zero-Unity Docker image for the why-2 Probabilistic Cause-Effect Oracle.
# Bundles ONLY ~5 MB of required JSON corpora, 18 executable Python law eras,
# SHA-256 LOCK manifests, static Docs/theory web views, and Tools/oracle/.

FROM python:3.12-slim AS builder

WORKDIR /src
ENV PYTHONDONTWRITEBYTECODE=1 \
    PYTHONUNBUFFERED=1

COPY pyproject.toml ./
COPY Tools/oracle ./Tools/oracle
COPY Tools/laws/core.py Tools/laws/plan.py Tools/laws/results.json ./Tools/laws/
COPY Tools/laws/eras ./Tools/laws/eras
COPY Tools/laws/now ./Tools/laws/now
COPY Tools/laws/today ./Tools/laws/today
COPY Tools/laws/swarms ./Tools/laws/swarms
COPY Tools/laws/clock ./Tools/laws/clock
COPY Tools/frontier/predict/register/2026-12.json Tools/frontier/predict/register/2026-12.sha256 Tools/frontier/predict/register/score.py ./Tools/frontier/predict/register/
COPY Tools/frontier/predict/stops/stops.json Tools/frontier/predict/stops/PLAN.md Tools/frontier/predict/stops/PLAN.sha256 ./Tools/frontier/predict/stops/
COPY Tools/frontier/predict/year ./Tools/frontier/predict/year
COPY Assets/Resources/Data/graph/graph.json ./Assets/Resources/Data/graph/
COPY Assets/Resources/Data/laws/laws.json Assets/Resources/Data/laws/today.json Assets/Resources/Data/laws/clocks.json ./Assets/Resources/Data/laws/
COPY Assets/Resources/Data/frontier/months.json Assets/Resources/Data/frontier/said.json Assets/Resources/Data/frontier/future.json Assets/Resources/Data/frontier/chain.json Assets/Resources/Data/frontier/expert_predictions.json Assets/Resources/Data/frontier/predict.json Assets/Resources/Data/frontier/year.json Assets/Resources/Data/frontier/companies.json ./Assets/Resources/Data/frontier/
COPY Docs/theory/clocks ./Docs/theory/clocks
COPY Docs/theory/six-months ./Docs/theory/six-months
COPY Docs/theory/why ./Docs/theory/why
COPY Docs/theory/year ./Docs/theory/year

RUN python3 -m pip install --no-cache-dir --upgrade pip \
    && python3 -m pip install --no-cache-dir . \
    && python3 -m Tools.oracle.cli bundle --out /bundle \
    && WHY_ORACLE_DATA_DIR=/bundle why-oracle check-locks

FROM python:3.12-slim AS runtime

ENV PYTHONDONTWRITEBYTECODE=1 \
    PYTHONUNBUFFERED=1 \
    WHY_ORACLE_DATA_DIR=/app/bundle \
    WHY_ORACLE_HOST=0.0.0.0 \
    WHY_ORACLE_PORT=8000

RUN groupadd --system oracle && useradd --system --gid oracle --create-home oracle
WORKDIR /app

COPY --from=builder /usr/local/lib/python3.12/site-packages /usr/local/lib/python3.12/site-packages
COPY --from=builder /usr/local/bin/why-oracle* /usr/local/bin/
COPY --from=builder /usr/local/bin/uvicorn /usr/local/bin/uvicorn
COPY --from=builder /bundle /app/bundle

RUN chown -R oracle:oracle /app
USER oracle

EXPOSE 8000

HEALTHCHECK --interval=30s --timeout=5s --start-period=10s --retries=3 \
  CMD python3 -c "import urllib.request, sys; sys.exit(0 if urllib.request.urlopen('http://127.0.0.1:8000/health', timeout=3).status == 200 else 1)"

CMD ["why-oracle-api"]
