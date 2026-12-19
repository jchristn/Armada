import { lazy, type ReactNode } from 'react';
import { Routes, Route } from 'react-router-dom';
import { ConversationRedirect, LegacyPageRedirect, PersonaRedirect, PlanningRedirect } from './components/LegacyNavRedirects';
import AdminOnly from './components/shared/AdminOnly';
import MemberNote from './components/shared/MemberNote';

/*
 * Every dashboard page and its route, without a router or a shell. The browser dashboard renders them inside its
 * Layout under a BrowserRouter (App.tsx); the VS Code extension renders the same pages in editor tabs under a
 * MemoryRouter with its own slim shell (src/Armada.VSCode/webview/dashboard).
 */

const NotFound = lazy(() => import('./pages/NotFound'));
const ChatConnectionCreate = lazy(() => import('./pages/ChatConnectionCreate'));
const ChatConnectionDetail = lazy(() => import('./pages/ChatConnectionDetail'));
const Dashboard = lazy(() => import('./pages/Dashboard'));
const ObjectiveDetail = lazy(() => import('./pages/ObjectiveDetail'));
const FleetDetail = lazy(() => import('./pages/FleetDetail'));
const VesselDetail = lazy(() => import('./pages/VesselDetail'));
const VesselOnboarding = lazy(() => import('./pages/VesselOnboarding'));
const VesselHistory = lazy(() => import('./pages/VesselHistory'));
const CaptainDetail = lazy(() => import('./pages/CaptainDetail'));
const RuntimeLoginDetail = lazy(() => import('./pages/RuntimeLoginDetail'));
const MissionDetail = lazy(() => import('./pages/MissionDetail'));
const VoyageDetail = lazy(() => import('./pages/VoyageDetail'));
const VoyageCreate = lazy(() => import('./pages/VoyageCreate'));
const EventDetail = lazy(() => import('./pages/EventDetail'));
const DockDetail = lazy(() => import('./pages/DockDetail'));
const MergeQueueDetail = lazy(() => import('./pages/MergeQueueDetail'));
const EmployeeDetail = lazy(() => import('./pages/EmployeeDetail'));
const EmployeeTemplateDetail = lazy(() => import('./pages/EmployeeTemplateDetail'));
const PipelineDetail = lazy(() => import('./pages/PipelineDetail'));
const PromptTemplateDetail = lazy(() => import('./pages/PromptTemplateDetail'));
const PlaybookDetail = lazy(() => import('./pages/PlaybookDetail'));
const WorkflowProfileDetail = lazy(() => import('./pages/WorkflowProfileDetail'));
const ProjectProfileDetail = lazy(() => import('./pages/ProjectProfileDetail'));
const SkillDetail = lazy(() => import('./pages/SkillDetail'));
const Executives = lazy(() => import('./pages/Executives'));
const LineageDetail = lazy(() => import('./pages/LineageDetail'));
const FindingDetail = lazy(() => import('./pages/FindingDetail'));
const EscalationDetail = lazy(() => import('./pages/EscalationDetail'));
const ConsultDetail = lazy(() => import('./pages/ConsultDetail'));
const MessageThreadDetail = lazy(() => import('./pages/MessageThreadDetail'));
const AgentTaskDetail = lazy(() => import('./pages/AgentTaskDetail'));
const PeerDetail = lazy(() => import('./pages/PeerDetail'));
const StandingOrderDetail = lazy(() => import('./pages/StandingOrderDetail'));
const WakeDetail = lazy(() => import('./pages/WakeDetail'));
const TriggerDetail = lazy(() => import('./pages/TriggerDetail'));
const Inbox = lazy(() => import('./pages/Inbox'));
const CheckRunDetail = lazy(() => import('./pages/CheckRunDetail'));
const EnvironmentDetail = lazy(() => import('./pages/EnvironmentDetail'));
const DeploymentDetail = lazy(() => import('./pages/DeploymentDetail'));
const ReleaseDetail = lazy(() => import('./pages/ReleaseDetail'));
const IncidentDetail = lazy(() => import('./pages/IncidentDetail'));
const RunbookDetail = lazy(() => import('./pages/RunbookDetail'));
const Workspace = lazy(() => import('./pages/Workspace'));
const RequestHistory = lazy(() => import('./pages/RequestHistory'));
const ApiExplorer = lazy(() => import('./pages/ApiExplorer'));
const Configuration = lazy(() => import('./pages/Configuration'));
const Activity = lazy(() => import('./pages/Activity'));
const ServerHub = lazy(() => import('./pages/ServerHub'));
const InsightsHub = lazy(() => import('./pages/InsightsHub'));
const OrganizationHub = lazy(() => import('./pages/OrganizationHub'));
const ExecutiveCreate = lazy(() => import('./pages/ExecutiveCreate'));
const VesselsHub = lazy(() => import('./pages/VesselsHub'));
const CaptainsHub = lazy(() => import('./pages/CaptainsHub'));
const MissionsHub = lazy(() => import('./pages/MissionsHub'));
const DispatchHub = lazy(() => import('./pages/DispatchHub'));
const DeliveryHub = lazy(() => import('./pages/DeliveryHub'));
const FleetActions = lazy(() => import('./pages/FleetActions'));
const FleetActionRunDetail = lazy(() => import('./pages/FleetActionRunDetail'));
const BlackBoxEntry = lazy(() => import('./pages/BlackBoxEntry'));
const Evaluations = lazy(() => import('./pages/Evaluations'));
const EvaluationDetail = lazy(() => import('./pages/EvaluationDetail'));
const ArtifactDetail = lazy(() => import('./pages/ArtifactDetail'));
const PipelineCompose = lazy(() => import('./pages/PipelineCompose'));
const ScratchWorkspace = lazy(() => import('./pages/ScratchWorkspace'));
const ToolServerDetail = lazy(() => import('./pages/ToolServerDetail'));
const RegistryDetail = lazy(() => import('./pages/RegistryDetail'));
const ModelProfileDetail = lazy(() => import('./pages/ModelProfileDetail'));

/** The dashboard's routes; `layout` is the element every page renders inside (it must render an Outlet). */
export default function AppRoutes({ layout }: { layout: ReactNode }) {
  return (
    <Routes>
      <Route element={layout}>
        <Route index element={<Dashboard />} />
        <Route path="planning" element={<PlanningRedirect />} />
        <Route path="planning/:id" element={<PlanningRedirect />} />
        <Route path="dispatch" element={<DispatchHub />} />
        <Route path="backlog/:id" element={<ObjectiveDetail />} />
        <Route path="objectives/:id" element={<ObjectiveDetail />} />

        <Route path="fleets/:id" element={<FleetDetail />} />

        <Route path="organization" element={<OrganizationHub />} />
        <Route path="employees/:id" element={<EmployeeDetail />} />
        <Route path="employee-templates/:id" element={<EmployeeTemplateDetail />} />
        <Route path="executives/new" element={<ExecutiveCreate />} />
        {/* One component for the three addresses, so the page stays mounted while a new conversation gets its own. */}
        <Route path="executives" element={<Executives />} />
        <Route path="executives/:executiveId" element={<Executives />} />
        <Route path="conversations/:conversationId" element={<Executives />} />
        <Route path="ask" element={<LegacyPageRedirect to="/executives" />} />
        <Route path="ask/:conversationId" element={<ConversationRedirect />} />
        <Route path="personas" element={<LegacyPageRedirect to="/organization?tab=employees" />} />
        <Route path="personas/:name" element={<PersonaRedirect />} />

        <Route path="vessels" element={<VesselsHub />} />
        <Route path="vessels/import" element={<VesselsHub />} />
        <Route path="vessels/health" element={<VesselsHub />} />
        <Route path="vessels/:id" element={<VesselDetail />} />
        <Route path="vessels/:id/onboarding" element={<VesselOnboarding />} />
        <Route path="vessels/:id/history" element={<VesselHistory />} />
        <Route path="workspace/scratch/:id" element={<ScratchWorkspace />} />
        <Route path="workspace/:vesselId" element={<Workspace />} />
        <Route path="workspace/:vesselId/:panel" element={<Workspace />} />

        <Route path="captains" element={<CaptainsHub />} />
        <Route path="captains/logins/:id" element={<RuntimeLoginDetail />} />
        <Route path="captains/:id" element={<CaptainDetail />} />
        <Route path="evaluations" element={<Evaluations />} />
        <Route path="evaluations/:id" element={<EvaluationDetail />} />
        <Route path="model-profiles/:id" element={<ModelProfileDetail />} />

        <Route path="missions" element={<MissionsHub />} />
        <Route path="missions/:id" element={<MissionDetail />} />

        <Route path="voyages/create" element={<><MemberNote start /><AdminOnly><VoyageCreate /></AdminOnly></>} />
        <Route path="voyages/:id" element={<VoyageDetail />} />

        <Route path="activity" element={<Activity />} />
        <Route path="insights" element={<InsightsHub />} />
        <Route path="signals" element={<LegacyPageRedirect to="/activity?source=events" />} />
        <Route path="signals/:id" element={<LegacyPageRedirect to="/activity?source=events" />} />

        <Route path="events/:id" element={<EventDetail />} />

        <Route path="lineages/:id" element={<LineageDetail />} />
        <Route path="findings/:id" element={<FindingDetail />} />
        <Route path="escalations/:id" element={<EscalationDetail />} />
        <Route path="consults/:id" element={<ConsultDetail />} />
        <Route path="message-threads/:id" element={<MessageThreadDetail />} />
        <Route path="agent-tasks/:id" element={<AgentTaskDetail />} />
        <Route path="artifacts/:id" element={<ArtifactDetail />} />
        <Route path="tool-servers/:id" element={<ToolServerDetail />} />
        <Route path="peers/:id" element={<PeerDetail />} />
        <Route path="standing-orders/:id" element={<StandingOrderDetail />} />
        <Route path="wakes/:id" element={<WakeDetail />} />
        <Route path="triggers/:id" element={<TriggerDetail />} />

        <Route path="docks/:id" element={<DockDetail />} />

        <Route path="merge-queue/:id" element={<MergeQueueDetail />} />

        <Route path="configuration" element={<Configuration />} />
        <Route path="pipelines/compose" element={<PipelineCompose />} />
        <Route path="pipelines/:name" element={<PipelineDetail />} />
        <Route path="prompt-templates/create" element={<PromptTemplateDetail />} />
        <Route path="prompt-templates/:name" element={<PromptTemplateDetail />} />
        <Route path="playbooks/:id" element={<PlaybookDetail />} />
        <Route path="workflow-profiles/:id" element={<WorkflowProfileDetail />} />
        <Route path="project-profiles/:id" element={<ProjectProfileDetail />} />
        <Route path="skills/:id" element={<SkillDetail />} />
        <Route path="inbox" element={<Inbox />} />
        <Route path="blackbox/:id" element={<BlackBoxEntry />} />
        <Route path="delivery" element={<DeliveryHub />} />
        <Route path="fleet-actions" element={<FleetActions />} />
        <Route path="fleet-actions/runs/:id" element={<FleetActionRunDetail />} />
        <Route path="checks/:id" element={<CheckRunDetail />} />
        <Route path="environments/:id" element={<EnvironmentDetail />} />
        <Route path="deployments/:id" element={<DeploymentDetail />} />
        <Route path="releases/new" element={<ReleaseDetail />} />
        <Route path="releases/:id" element={<ReleaseDetail />} />
        <Route path="registries/:id" element={<RegistryDetail />} />
        <Route path="chat/connections/new" element={<ChatConnectionCreate />} />
        <Route path="chat/connections/:id" element={<ChatConnectionDetail />} />
        <Route path="incidents/:id" element={<IncidentDetail />} />
        <Route path="runbooks/:id" element={<RunbookDetail />} />
        <Route path="requests/:id" element={<RequestHistory />} />
        <Route path="api-explorer" element={<ApiExplorer />} />
        <Route path="api-explorer/:operationId" element={<ApiExplorer />} />

        <Route path="server" element={<ServerHub />} />
        <Route path="*" element={<NotFound />} />
      </Route>
    </Routes>
  );
}
