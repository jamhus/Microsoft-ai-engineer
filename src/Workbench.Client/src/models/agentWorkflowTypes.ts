// Mirrors Workbench.Contracts/Travel (camelCase JSON).

/** An agent is started, done or failed. The user's approval is waiting, done or expired. */
export type StepStatus = 'started' | 'done' | 'failed' | 'waiting' | 'expired';

export interface TravelStep {
  /** The agent's name, for example Weather, or Approval. */
  step: string;
  status: StepStatus;
  /** Seconds since the workflow started. */
  seconds: number;
  /** The agent's answer when it is done, or the city to approve. */
  text: string | null;
  /** Set only while the workflow waits for the user. */
  runId: string | null;
}

/** The city that a paused run wants the user to approve. */
export interface PendingApproval {
  runId: string;
  city: string;
}

/** What the page knows about one agent. No status means that it has not started. */
export interface AgentState {
  status?: StepStatus;
  startedAt?: number;
  doneAt?: number;
  text?: string;
}

export interface AgentDescription {
  name: string;
  label: string;
  icon: string;
  task: string;
}
