// Mirrors Workbench.Contracts/Travel (camelCase JSON).

export type StepStatus = 'started' | 'done' | 'failed';

export interface TravelStep {
  /** The agent's name, for example Weather. */
  step: string;
  status: StepStatus;
  /** Seconds since the workflow started. */
  seconds: number;
  /** The agent's answer when it is done. */
  text: string | null;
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
