import { Fragment, useEffect, useRef, useState, type SyntheticEvent } from 'react';
import { readEventStream } from '../helpers/eventStream';
import { readError } from '../helpers/invoiceFormat';
import {
  PARALLEL_GRAPH,
  PLANNER,
  SEQUENTIAL_GRAPH,
  TRAVEL_EXAMPLE,
  TRAVEL_PLAN_URL,
} from '../models/agentWorkflowConstants';
import type { AgentState, TravelStep } from '../models/agentWorkflowTypes';
import AgentCard from './agentWorkflowPageItems/AgentCard';

const INTERRUPTED = 'Körningen avbröts innan planen var klar. Försök igen.';

const MODES = [
  { parallel: false, label: 'Sekventiellt', icon: 'bi-arrow-right' },
  { parallel: true, label: 'Parallellt', icon: 'bi-diagram-3' },
];

/** Several agents plan a trip in a Microsoft Agent Framework workflow. The graph shows each one as it works. */
const AgentWorkflowPage = () => {
  const [request, setRequest] = useState(TRAVEL_EXAMPLE);
  const [parallel, setParallel] = useState(false);
  const [agents, setAgents] = useState<Record<string, AgentState>>({});
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Leaving the page stops a running workflow.
  const controller = useRef<AbortController | null>(null);
  useEffect(() => {
    const running = controller;
    return () => running.current?.abort();
  }, []);

  const chooseMode = (value: boolean) => {
    setParallel(value);
    setAgents({});
    setError(null);
  };

  const showStep = ({ step, status, seconds, text }: TravelStep) =>
    setAgents((current) => ({
      ...current,
      [step]:
        status === 'started'
          ? { status, startedAt: seconds }
          : { ...current[step], status, doneAt: seconds, text: text ?? undefined },
    }));

  const run = async (e: SyntheticEvent<HTMLFormElement>) => {
    e.preventDefault();
    setAgents({});
    setError(null);
    setBusy(true);
    controller.current = new AbortController();
    try {
      const response = await fetch(TRAVEL_PLAN_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ request, parallel }),
        signal: controller.current.signal,
      });
      if (!response.ok) throw new Error(await readError(response));

      let finished = false;
      await readEventStream<TravelStep>(
        response,
        (step) => {
          finished = step.step === PLANNER && step.status === 'done';
          showStep(step);
        },
        INTERRUPTED,
      );
      if (!finished) throw new Error(INTERRUPTED);
    } catch (e) {
      setError(e instanceof Error ? e.message : INTERRUPTED);
    } finally {
      setBusy(false);
    }
  };

  const graph = parallel ? PARALLEL_GRAPH : SEQUENTIAL_GRAPH;
  const plan = agents[PLANNER]?.text;

  return (
    <div>
      <h1 className="h4 mb-1">Agentic Workflow</h1>
      <p className="text-secondary">
        Flera agenter planerar en resa tillsammans. Grafen bestämmer ordningen, inte modellen (Microsoft
        Agent Framework). Vädret är riktigt; sevärdheter och mat kommer från modellens egen kunskap.
      </p>

      <div className="btn-group mb-3" role="group" aria-label="Läge">
        {MODES.map((m) => (
          <button
            key={m.label}
            type="button"
            className={`btn ${parallel === m.parallel ? 'btn-primary' : 'btn-outline-secondary'}`}
            disabled={busy}
            onClick={() => chooseMode(m.parallel)}
          >
            <i className={`bi ${m.icon} me-2`} aria-hidden="true" />
            {m.label}
          </button>
        ))}
      </div>

      <form className="input-group mb-4" onSubmit={(e) => void run(e)}>
        <input
          type="text"
          className="form-control"
          aria-label="Beskriv resan"
          placeholder="Beskriv resan…"
          maxLength={500}
          value={request}
          onChange={(e) => setRequest(e.target.value)}
          disabled={busy}
        />
        <button type="submit" className="btn btn-primary" disabled={busy || !request.trim()}>
          {busy ? 'Agenterna arbetar…' : 'Planera resan'}
        </button>
      </form>

      {error && (
        <div className="alert alert-danger" role="alert">
          {error}
        </div>
      )}

      <div className="d-flex flex-column flex-lg-row align-items-lg-center gap-3 mb-4">
        {graph.map((column, i) => (
          <Fragment key={column[0].name}>
            {i > 0 && <i className="bi bi-arrow-right fs-4 text-secondary d-none d-lg-block" aria-hidden="true" />}
            {/* The middle column has the longest answers, so it is wider. */}
            <div className="d-flex flex-column gap-3" style={{ flex: i === 1 ? '2 1 0' : '1 1 0', minWidth: 0 }}>
              {column.map((agent) => (
                <AgentCard
                  key={agent.name}
                  agent={agent}
                  state={agents[agent.name] ?? {}}
                  showText={agent.name !== PLANNER}
                />
              ))}
            </div>
          </Fragment>
        ))}
      </div>

      {plan && (
        <div className="card">
          <div className="card-header fw-semibold">
            <i className="bi bi-calendar-check me-2" aria-hidden="true" />
            Reseplan
          </div>
          <div className="card-body" style={{ whiteSpace: 'pre-wrap' }}>
            {plan}
          </div>
        </div>
      )}
    </div>
  );
};

export default AgentWorkflowPage;
