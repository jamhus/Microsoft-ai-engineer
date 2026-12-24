import type { AgentDescription } from './agentWorkflowTypes';

export const TRAVEL_PLAN_URL = '/api/agent-workflow/travel-plan';
export const approvalUrl = (runId: string) => `${TRAVEL_PLAN_URL}/${runId}/approval`;

export const TRAVEL_EXAMPLE = 'Planera en helg i Lissabon. Jag gillar historia och lokal mat.';

export const PLANNER = 'Planner';

const PLACE: AgentDescription = { name: 'Place', label: 'Plats', icon: 'bi-geo-alt', task: 'Föreslår stad' };
const APPROVAL: AgentDescription = { name: 'Approval', label: 'Du', icon: 'bi-person-check', task: 'Godkänner staden' };
const SIGHTS: AgentDescription = { name: 'Sights', label: 'Sevärdheter', icon: 'bi-bank', task: 'Tre förslag' };
const WEATHER: AgentDescription = {
  name: 'Weather',
  label: 'Väder',
  icon: 'bi-cloud-sun',
  task: 'Verktyg: GetForecast (OpenWeather)',
};
const FOOD: AgentDescription = { name: 'Food', label: 'Mat', icon: 'bi-cup-hot', task: 'Tre lokala rätter' };
const PLAN: AgentDescription = {
  name: PLANNER,
  label: 'Planerare',
  icon: 'bi-calendar-check',
  task: 'Skriver planen av de andras svar',
};

/** Each inner list is a column in the graph. Agents in the same column work at the same time. */
export const PARALLEL_GRAPH = [[PLACE], [APPROVAL], [SIGHTS, WEATHER, FOOD], [PLAN]];
export const SEQUENTIAL_GRAPH = [[PLACE], [WEATHER], [PLAN]];
