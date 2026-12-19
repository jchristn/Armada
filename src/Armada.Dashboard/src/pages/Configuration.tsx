import { lazy, Suspense, type ReactNode } from 'react';
import { useSearchParams } from 'react-router-dom';
import { LegacyPageRedirect } from '../components/LegacyNavRedirects';
import Tabs, { type TabDef } from '../components/shared/Tabs';

const WorkflowProfiles = lazy(() => import('./WorkflowProfiles'));
const ProjectProfiles = lazy(() => import('./ProjectProfiles'));
const Skills = lazy(() => import('./Skills'));
const Pipelines = lazy(() => import('./Pipelines'));
const PromptTemplates = lazy(() => import('./PromptTemplates'));
const Playbooks = lazy(() => import('./Playbooks'));
const Endpoints = lazy(() => import('./Endpoints'));
const Harbors = lazy(() => import('./Harbors'));
const Memories = lazy(() => import('./Memories'));
const ToolServers = lazy(() => import('./ToolServers'));

function panel(node: ReactNode): ReactNode {
  return <Suspense fallback={<p className="text-dim" style={{ padding: '1rem' }}>Loading...</p>}>{node}</Suspense>;
}

/**
 * Configuration hub. Folds the "how work gets done" setup surfaces
 * (Workflow Profiles, Project Profiles, Skills, Pipelines, Prompts, Playbooks) into one tabbed page so rarely-touched configuration stops
 * competing for nav slots with daily-driver work. Each tab lazy-mounts the
 * existing page component; their detail routes are unchanged. Employees moved to
 * the Organization hub; the old tab address goes there.
 */
export default function Configuration() {
  const [searchParams] = useSearchParams();
  const tabs: TabDef[] = [
    { key: 'workflow-profiles', label: 'Workflow Profiles', tooltip: 'The lint, build, test, package, and deploy commands for a vessel, fleet, or every vessel. Checks and deployments run these.', render: () => panel(<WorkflowProfiles />) },
    { key: 'project-profiles', label: 'Project Profiles', tooltip: 'Per-project bundles of a pipeline, workflow profile, employee prompt overrides, and skills, applied to every vessel, a fleet, or one vessel.', render: () => panel(<ProjectProfiles />) },
    { key: 'skills', label: 'Skills', tooltip: 'Reusable capability snippets attached to projects and added to mission prompts.', render: () => panel(<Skills />) },
    { key: 'pipelines', label: 'Pipelines', tooltip: 'Ordered stages of employees a mission passes through, such as implement then review.', render: () => panel(<Pipelines />) },
    { key: 'prompts', label: 'Prompts', tooltip: 'The prompt templates Armada sends to captains. Edit one to change what every captain is told for that step.', render: () => panel(<PromptTemplates />) },
    { key: 'playbooks', label: 'Playbooks', tooltip: 'Written guidance attached to missions so captains follow your team\'s conventions.', render: () => panel(<Playbooks />) },
    { key: 'endpoints', label: 'Endpoints', tooltip: 'Model endpoints (API URL, model, and credentials) that API-based captains call.', render: () => panel(<Endpoints />) },
    { key: 'harbors', label: 'Harbors', tooltip: 'Machines running Armada Harbor, which run captains, git, and worktrees on a developer\'s computer.', render: () => panel(<Harbors />) },
    { key: 'memory', label: 'Memory', tooltip: 'Durable memories distilled from voyages (what happened, facts, and procedures) that later missions can draw on.', render: () => panel(<Memories />) },
    { key: 'tool-servers', label: 'Tool Servers', tooltip: 'Programs that give employees more tools than Armada\'s own, over MCP. You give one to an employee on its page.', render: () => panel(<ToolServers />) },
  ];

  if (searchParams.get('tab') === 'personas') return <LegacyPageRedirect to="/organization?tab=employees" />;
  return <Tabs tabs={tabs} defaultTabKey="workflow-profiles" ariaLabel="Configuration sections" />;
}
