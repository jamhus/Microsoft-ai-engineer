import type { AgentDescription, AgentState } from '../../models/agentWorkflowTypes';

interface AgentCardProps {
  agent: AgentDescription;
  state: AgentState;
  /** The planner's text is the finished plan, which the page shows below the graph. */
  showText: boolean;
}

/** One step in the graph: an agent, or the user who approves the city. */
const AgentCard = ({ agent, state, showText }: AgentCardProps) => (
  <div className={`card ${borderClass(state)}`}>
    <div className="card-body p-3">
      <div className="d-flex flex-wrap align-items-center column-gap-2">
        <i className={`bi ${agent.icon}`} aria-hidden="true" />
        <span className="fw-semibold">{agent.label}</span>
        <span className="ms-auto">
          <StatusBadge state={state} />
        </span>
      </div>
      <div className="small text-secondary">{agent.task}</div>
      {state.startedAt !== undefined && (
        <div className="small text-secondary">
          {state.startedAt.toFixed(1)} s → {state.doneAt === undefined ? '…' : `${state.doneAt.toFixed(1)} s`}
        </div>
      )}
      {showText && state.text && (
        <div className="small mt-2 overflow-auto" style={{ whiteSpace: 'pre-wrap', maxHeight: 90 }}>
          {state.text}
        </div>
      )}
    </div>
  </div>
);

export default AgentCard;

const borderClass = ({ status }: AgentState) => {
  if (status === 'started') return 'border-primary';
  return status === 'waiting' ? 'border-warning' : '';
};

const StatusBadge = ({ state }: { state: AgentState }) => {
  switch (state.status) {
    case 'started':
      return (
        <span className="badge text-bg-primary">
          <span className="spinner-border spinner-border-sm me-1" style={{ width: 10, height: 10 }} aria-hidden="true" />
          Arbetar
        </span>
      );
    case 'done':
      return <span className="badge text-bg-success">Klar</span>;
    case 'failed':
      return <span className="badge text-bg-danger">Fel</span>;
    case 'waiting':
      return <span className="badge text-bg-warning">Din tur</span>;
    case 'expired':
      return <span className="badge text-bg-secondary">Inget svar</span>;
    default:
      return <span className="badge text-bg-secondary">Väntar</span>;
  }
};
