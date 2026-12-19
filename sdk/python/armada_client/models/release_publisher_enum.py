from ..enums import OpenStrEnum


class ReleasePublisherEnum(OpenStrEnum):
    AGENT = "Agent"
    WORKFLOW_DISPATCH = "WorkflowDispatch"
    WORKFLOW_ON_TAG = "WorkflowOnTag"
